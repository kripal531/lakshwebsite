# Single-container build: React site + ASP.NET Core API served from one service.

# ---------- 1. Build the React frontend ----------
FROM node:22-bookworm-slim AS web
WORKDIR /src
COPY laksh-client/package.json laksh-client/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY laksh-client/ ./
RUN npm run build

# ---------- 2. Publish the .NET API ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS api
WORKDIR /src
COPY backend/ ./
RUN dotnet publish Laksh.WebApi/Laksh.WebApi.csproj -c Release -o /app/publish

# ---------- 3. Runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=api /app/publish ./
COPY --from=web /src/dist ./wwwroot
# Upload folder must be writable by the non-root app user.
RUN mkdir -p /app/wwwroot/uploads && chown -R $APP_UID /app/wwwroot/uploads
ENV ASPNETCORE_ENVIRONMENT=Production \
    PORT=10000 \
    Hosting__TrustAllProxies=true \
    Hosting__HttpsRedirection=false
EXPOSE 10000
USER $APP_UID
ENTRYPOINT ["dotnet", "Laksh.WebApi.dll"]
