FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SmartFund.Notification.Contracts/SmartFund.Notification.Contracts.csproj SmartFund.Notification.Contracts/
COPY FundBalanceService/src/FundBalanceService.Api/FundBalanceService.Api.csproj FundBalanceService/src/FundBalanceService.Api/
RUN dotnet restore FundBalanceService/src/FundBalanceService.Api/FundBalanceService.Api.csproj

COPY SmartFund.Notification.Contracts/ SmartFund.Notification.Contracts/
COPY FundBalanceService/ FundBalanceService/
RUN dotnet publish FundBalanceService/src/FundBalanceService.Api/FundBalanceService.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update && apt-get install -y \
    libgssapi-krb5-2 \
    fontconfig \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_ENVIRONMENT=Development
ENV ASPNETCORE_URLS=http://+:8080

EXPOSE 8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "FundBalanceService.Api.dll"]
