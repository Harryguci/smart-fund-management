FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SmartFund.Audit.Contracts/SmartFund.Audit.Contracts.csproj SmartFund.Audit.Contracts/
COPY SmartFund.Audit.Ingest/SmartFund.Audit.Ingest.csproj SmartFund.Audit.Ingest/
COPY PaymentService/src/PaymentService.Api/PaymentService.Api.csproj PaymentService/src/PaymentService.Api/
RUN dotnet restore PaymentService/src/PaymentService.Api/PaymentService.Api.csproj

COPY SmartFund.Audit.Contracts/ SmartFund.Audit.Contracts/
COPY SmartFund.Audit.Ingest/ SmartFund.Audit.Ingest/
COPY PaymentService/ PaymentService/
RUN dotnet publish PaymentService/src/PaymentService.Api/PaymentService.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update && apt-get install -y \
    libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_ENVIRONMENT=Development
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "PaymentService.Api.dll"]
