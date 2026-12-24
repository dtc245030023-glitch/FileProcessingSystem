# Dockerfile cho ProcessingWorker
# Build context la thu muc goc solution:
# docker build -f src/ProcessingWorker/Dockerfile -t processingworker:latest .

# ---------- Stage 1: restore & publish ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj truoc de tan dung layer cache khi restore
COPY src/FileProcessing.Shared/FileProcessing.Shared.csproj src/FileProcessing.Shared/
COPY src/ProcessingWorker/ProcessingWorker.csproj src/ProcessingWorker/

# Restore Worker (tu dong restore ca FileProcessing.Shared qua ProjectReference)
RUN dotnet restore src/ProcessingWorker/ProcessingWorker.csproj

# Copy ma nguon cua hai project Worker can
COPY src/FileProcessing.Shared/ src/FileProcessing.Shared/
COPY src/ProcessingWorker/ src/ProcessingWorker/

RUN dotnet publish src/ProcessingWorker/ProcessingWorker.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ---------- Stage 2: runtime ----------
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

# Thu muc du lieu dung chung voi FileApi (upload, SQLite, results)
RUN mkdir -p /app/storage/results && chown -R "$APP_UID" /app/storage

ENV DOTNET_ENVIRONMENT=Production

# Chay bang user khong phai root (APP_UID=1654 co san trong image .NET)
USER $APP_UID

ENTRYPOINT ["dotnet", "ProcessingWorker.dll"]
