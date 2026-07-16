FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /source

COPY ["global.json", "./"]
COPY ["Directory.Build.props", "./"]
COPY ["src/Sicad.Api/Sicad.Api.csproj", "src/Sicad.Api/"]
COPY ["src/Sicad.Api/packages.lock.json", "src/Sicad.Api/"]
RUN dotnet restore "src/Sicad.Api/Sicad.Api.csproj" --locked-mode

COPY ["src/Sicad.Api/", "src/Sicad.Api/"]
RUN dotnet publish "src/Sicad.Api/Sicad.Api.csproj" \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS final
RUN apk add --no-cache icu-libs krb5-libs tzdata
ENV DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    ASPNETCORE_URLS=http://+:8080
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=3s --start-period=10s --retries=3 \
    CMD wget -qO- http://127.0.0.1:8080/health/ready || exit 1
ENTRYPOINT ["dotnet", "Sicad.Api.dll"]
