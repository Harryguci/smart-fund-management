FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy configuration files
COPY common.props NuGet.Config ./

# Copy all project files first for efficient caching
COPY src/*/*.csproj ./
RUN for file in $(ls *.csproj); do mkdir -p src/${file%.*}; mv $file src/${file%.*}/; done

# Specifically restore and publish the DbMigrator project
RUN dotnet restore src/InvestorProfileService.DbMigrator/InvestorProfileService.DbMigrator.csproj
COPY . .
RUN dotnet publish src/InvestorProfileService.DbMigrator/InvestorProfileService.DbMigrator.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install system dependencies
RUN apt-get update && apt-get install -y \
    libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_ENVIRONMENT=Development

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "InvestorProfileService.DbMigrator.dll"]