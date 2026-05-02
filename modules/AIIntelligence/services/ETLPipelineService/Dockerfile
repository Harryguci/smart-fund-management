# Build Stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files for restore
COPY src/ETLPipelineService.Api/ETLPipelineService.Api.csproj src/ETLPipelineService.Api/
COPY src/ETLPipelineService.Core/ETLPipelineService.Core.csproj src/ETLPipelineService.Core/
COPY src/ETLPipelineService.Infrastructure/ETLPipelineService.Infrastructure.csproj src/ETLPipelineService.Infrastructure/
COPY src/ETLPipelineService.Extractors/ETLPipelineService.Extractors.csproj src/ETLPipelineService.Extractors/
COPY src/ETLPipelineService.Transformers/ETLPipelineService.Transformers.csproj src/ETLPipelineService.Transformers/
COPY src/ETLPipelineService.Loaders/ETLPipelineService.Loaders.csproj src/ETLPipelineService.Loaders/

# Restore dependencies
RUN dotnet restore "src/ETLPipelineService.Api/ETLPipelineService.Api.csproj"

# Copy the rest of the source code
COPY src/ src/

# Build and publish
RUN dotnet publish "src/ETLPipelineService.Api/ETLPipelineService.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Final Stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# Install system dependencies for ONNX Runtime and PostgreSQL
RUN apt-get update && apt-get install -y \
    libgomp1 \
    curl \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

# Environment variables
ENV ASPNETCORE_URLS=http://+:5202
ENV ASPNETCORE_ENVIRONMENT=Development
EXPOSE 5202

ENTRYPOINT ["dotnet", "ETLPipelineService.Api.dll"]
