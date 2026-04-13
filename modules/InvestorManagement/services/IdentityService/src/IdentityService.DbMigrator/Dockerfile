FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy configuration files
COPY common.props NuGet.Config ./

# Copy solution and project files
COPY IdentityService.slnx ./
COPY src src

# Publish the migrator
RUN dotnet publish "src/IdentityService.DbMigrator/IdentityService.DbMigrator.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install system dependencies
RUN apt-get update && apt-get install -y \
    libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_ENVIRONMENT=Development

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "IdentityService.DbMigrator.dll"]