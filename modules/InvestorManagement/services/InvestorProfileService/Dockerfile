FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy configuration files
COPY common.props NuGet.Config ./

# Copy all project files first for efficient caching
COPY src/*/*.csproj ./
RUN for file in $(ls *.csproj); do mkdir -p src/${file%.*}; mv $file src/${file%.*}/; done

# Specifically restore the Web project
RUN dotnet restore src/InvestorProfileService.Web/InvestorProfileService.Web.csproj

# Copy the rest
COPY . .

# Publish
RUN dotnet publish src/InvestorProfileService.Web/InvestorProfileService.Web.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install system dependencies
RUN apt-get update && apt-get install -y \
    libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_ENVIRONMENT=Development
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "InvestorProfileService.Web.dll"]
