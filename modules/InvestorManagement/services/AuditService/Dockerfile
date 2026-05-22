FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SmartFund.Audit.Contracts/SmartFund.Audit.Contracts.csproj SmartFund.Audit.Contracts/
COPY AuditService/src/AuditService.Api/AuditService.Api.csproj AuditService/src/AuditService.Api/
RUN dotnet restore AuditService/src/AuditService.Api/AuditService.Api.csproj

COPY SmartFund.Audit.Contracts/ SmartFund.Audit.Contracts/
COPY AuditService/ AuditService/
RUN dotnet publish AuditService/src/AuditService.Api/AuditService.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update && apt-get install -y \
    libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_ENVIRONMENT=Development
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "AuditService.Api.dll"]
