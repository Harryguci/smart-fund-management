FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project file and restore
COPY src/FundBalanceService.Api/FundBalanceService.Api.csproj src/FundBalanceService.Api/
RUN dotnet restore src/FundBalanceService.Api/FundBalanceService.Api.csproj

# Copy the rest and publish
COPY . .
RUN dotnet publish src/FundBalanceService.Api/FundBalanceService.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install system dependencies
RUN apt-get update && apt-get install -y \
    libgssapi-krb5-2 \
    fontconfig \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_ENVIRONMENT=Development
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "FundBalanceService.Api.dll"]
