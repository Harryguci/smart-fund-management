FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SmartFund.Notification.Contracts/SmartFund.Notification.Contracts.csproj SmartFund.Notification.Contracts/
COPY SmartFund.Audit.Contracts/SmartFund.Audit.Contracts.csproj SmartFund.Audit.Contracts/
COPY SmartFund.Audit.Ingest/SmartFund.Audit.Ingest.csproj SmartFund.Audit.Ingest/
COPY ComplianceService/src/ComplianceService.Api/ComplianceService.Api.csproj ComplianceService/src/ComplianceService.Api/
RUN dotnet restore ComplianceService/src/ComplianceService.Api/ComplianceService.Api.csproj

COPY SmartFund.Notification.Contracts/ SmartFund.Notification.Contracts/
COPY SmartFund.Audit.Contracts/ SmartFund.Audit.Contracts/
COPY SmartFund.Audit.Ingest/ SmartFund.Audit.Ingest/
COPY ComplianceService/ ComplianceService/
RUN dotnet publish ComplianceService/src/ComplianceService.Api/ComplianceService.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update && apt-get install -y \
    libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_ENVIRONMENT=Development
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "ComplianceService.Api.dll"]
