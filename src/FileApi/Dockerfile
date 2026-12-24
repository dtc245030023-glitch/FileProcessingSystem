# Dockerfile cho FileApi - build context la thu muc goc solution
# Build: docker build -f src/FileApi/Dockerfile -t fileapi:latest .

# ---------- Stage 1: restore & publish ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj truoc de tan dung layer cache khi restore
COPY src/FileProcessing.Shared/FileProcessing.Shared.csproj src/FileProcessing.Shared/
COPY src/FileApi/FileApi.csproj src/FileApi/

# Restore FileApi (tu dong restore ca FileProcessing.Shared qua ProjectReference)
RUN dotnet restore src/FileApi/FileApi.csproj

# Copy toan bo ma nguon (bin/obj/storage/.env da bi .dockerignore loai tru)
COPY src/ src/

RUN dotnet publish src/FileApi/FileApi.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ---------- Stage 2: runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

COPY --from=build /app/publish .

# Thu muc du lieu (upload + SQLite), se duoc gan volume khi chay
RUN mkdir -p /app/storage && chown -R "$APP_UID" /app/storage

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Chay bang user khong phai root (APP_UID=1654 co san trong image aspnet)
USER $APP_UID

ENTRYPOINT ["dotnet", "FileApi.dll"]
