using Laksh.Application.Common;
using Laksh.Application.DTOs;
using Laksh.Application.Interfaces;
using Laksh.Application.Mapping;
using Laksh.Domain.Entities;
using Laksh.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;

namespace Laksh.Application.Services;

public class AuthService(
    IRepository<AdminUser> users,
    IUnitOfWork uow,
    IPasswordHasher<AdminUser> hasher,
    ITokenService tokens,
    ICurrentUserService currentUser,
    ILogger<AuthService> logger)
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = (await users.ListAsync(u => u.Email == email, ct)).FirstOrDefault();
        const string generic = "Invalid email or password.";

        if (user is null || !user.IsActive)
        {
            // Run a hash anyway to keep timing similar for unknown accounts.
            hasher.HashPassword(new AdminUser(), request.Password);
            logger.LogWarning("Failed admin login for unknown/inactive account {Email}", email);
            throw new AuthenticationFailedException(generic);
        }

        if (user.LockoutEndAt is { } until && until > DateTime.UtcNow)
            throw new AuthenticationFailedException("Account temporarily locked after repeated failed attempts. Please try again later.");

        var result = hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= MaxFailedAttempts)
            {
                user.LockoutEndAt = DateTime.UtcNow.Add(LockoutDuration);
                user.FailedLoginCount = 0;
                logger.LogWarning("Admin account {UserId} locked out after repeated failures", user.Id);
            }
            await uow.SaveChangesAsync(ct);
            throw new AuthenticationFailedException(generic);
        }

        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.PasswordHash = hasher.HashPassword(user, request.Password);

        user.FailedLoginCount = 0;
        user.LockoutEndAt = null;
        user.LastLoginAt = DateTime.UtcNow;
        await uow.SaveChangesAsync(ct);

        var (token, expires) = tokens.CreateToken(user);
        logger.LogInformation("Admin {UserId} logged in", user.Id);
        return new LoginResponse(token, expires, user.ToDto());
    }

    public async Task LogoutAsync(CancellationToken ct)
    {
        var user = await GetCurrentAsync(ct);
        user.SecurityStamp = Guid.NewGuid().ToString("N"); // revokes all issued tokens
        await uow.SaveChangesAsync(ct);
    }

    public async Task<AdminUserDto> MeAsync(CancellationToken ct) => (await GetCurrentAsync(ct)).ToDto();

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken ct)
    {
        var user = await GetCurrentAsync(ct);
        if (hasher.VerifyHashedPassword(user, user.PasswordHash, request.CurrentPassword) == PasswordVerificationResult.Failed)
            throw new BusinessRuleException("Current password is incorrect.");
        user.PasswordHash = hasher.HashPassword(user, request.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        await uow.SaveChangesAsync(ct);
        logger.LogInformation("Admin {UserId} changed password", user.Id);
    }

    public async Task<bool> IsTokenStampValidAsync(int userId, string? stamp, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(userId, ct);
        return user is { IsActive: true } && user.SecurityStamp == stamp;
    }

    private async Task<AdminUser> GetCurrentAsync(CancellationToken ct)
    {
        var id = currentUser.UserId ?? throw new AuthenticationFailedException("Not signed in.");
        return await users.GetByIdAsync(id, ct) ?? throw new AuthenticationFailedException("Not signed in.");
    }
}

public class AdminUserService(
    IRepository<AdminUser> users, IUnitOfWork uow, IPasswordHasher<AdminUser> hasher, ICurrentUserService currentUser)
{
    public async Task<List<AdminUserDto>> ListAsync(CancellationToken ct) =>
        (await users.ListAsync(null, ct)).OrderBy(u => u.FullName).Select(u => u.ToDto()).ToList();

    public async Task<AdminUserDto> CreateAsync(CreateAdminUserRequest r, CancellationToken ct)
    {
        var email = r.Email.Trim().ToLowerInvariant();
        if (await users.AnyAsync(u => u.Email == email, ct)) throw new ConflictException("A user with this email already exists.");
        var user = new AdminUser { Email = email, FullName = r.FullName.Trim(), Role = r.Role };
        user.PasswordHash = hasher.HashPassword(user, r.Password);
        await users.AddAsync(user, ct);
        await uow.SaveChangesAsync(ct);
        return user.ToDto();
    }

    public async Task<AdminUserDto> UpdateAsync(int id, UpdateAdminUserRequest r, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(id, ct) ?? throw new NotFoundException("User not found.");
        if (id == currentUser.UserId && (!r.IsActive || r.Role != AdminRole.Admin))
            throw new BusinessRuleException("You cannot deactivate or demote your own account.");
        user.FullName = r.FullName.Trim();
        user.Role = r.Role;
        if (user.IsActive && !r.IsActive) user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.IsActive = r.IsActive;
        await uow.SaveChangesAsync(ct);
        return user.ToDto();
    }

    public async Task ResetPasswordAsync(int id, ResetPasswordRequest r, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(id, ct) ?? throw new NotFoundException("User not found.");
        user.PasswordHash = hasher.HashPassword(user, r.NewPassword);
        user.SecurityStamp = Guid.NewGuid().ToString("N");
        user.LockoutEndAt = null;
        user.FailedLoginCount = 0;
        await uow.SaveChangesAsync(ct);
    }
}
