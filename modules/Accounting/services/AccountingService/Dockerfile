FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Accounting/services/AccountingService/common.props Accounting/services/AccountingService/NuGet.Config ./
COPY InvestorManagement/services/SmartFund.Notification.Contracts/ InvestorManagement/services/SmartFund.Notification.Contracts/
COPY Accounting/services/AccountingService/src/ Accounting/services/AccountingService/src/

RUN dotnet restore "Accounting/services/AccountingService/src/AccountingService.HttpApi.Host/AccountingService.HttpApi.Host.csproj" \
  && dotnet publish "Accounting/services/AccountingService/src/AccountingService.HttpApi.Host/AccountingService.HttpApi.Host.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update && apt-get install -y \
    libgssapi-krb5-2 \
    curl \
    tzdata \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "AccountingService.HttpApi.Host.dll"]
