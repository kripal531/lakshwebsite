namespace Laksh.Domain.Common;

/// <summary>Base entity with primary key and audit fields. All timestamps are stored in UTC.</summary>
public abstract class BaseEntity
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }
    public string? UpdatedBy { get; set; }
}

/// <summary>Entities whose history must be preserved use soft delete instead of physical delete.</summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }
    DateTime? DeletedAt { get; set; }
}

public interface ISeoEntity
{
    string? MetaTitle { get; set; }
    string? MetaDescription { get; set; }
}
