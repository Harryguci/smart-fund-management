FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy configuration files
COPY common.props NuGet.Config ./

# Copy project files
COPY src src

# Restore and publish the HTTP API host
RUN dotnet restore "src/AccountingService.HttpApi.Host/AccountingService.HttpApi.Host.csproj" \
  && dotnet publish "src/AccountingService.HttpApi.Host/AccountingService.HttpApi.Host.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install system dependencies
RUN apt-get update && apt-get install -y \
    libgssapi-krb5-2 \
    curl \
    && rm -rf /var/lib/apt/lists/*

# Listen on HTTP on port 8080 inside the container (set ASPNETCORE_ENVIRONMENT at runtime)
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "AccountingService.HttpApi.Host.dll"]
