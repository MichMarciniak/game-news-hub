FROM mcr.microsoft.com/dotnet/runtime:10.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["GameNewsHub.Sync/GameNewsHub.Sync.csproj", "GameNewsHub.Sync/"]
COPY ["GameNewsHub.Sync.Core/GameNewsHub.Sync.Core.csproj", "GameNewsHub.Sync.Core/"]
COPY ["GameNewsHub.Data/GameNewsHub.Data.csproj", "GameNewsHub.Data/"]
COPY ["GameNewsHub.Contracts/GameNewsHub.Contracts.csproj", "GameNewsHub.Contracts/"]
COPY ["GameNewsHub.Hosting/GameNewsHub.Hosting.csproj", "GameNewsHub.Hosting/"]
COPY ["GameNewsHub.External.Igdb/GameNewsHub.External.Igdb.csproj", "GameNewsHub.External.Igdb/"]
COPY ["GameNewsHub.External.Steam/GameNewsHub.External.Steam.csproj", "GameNewsHub.External.Steam/"]

RUN dotnet restore "GameNewsHub.Sync/GameNewsHub.Sync.csproj"

COPY . .
WORKDIR "/src/GameNewsHub.Sync"
RUN dotnet build "./GameNewsHub.Sync.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./GameNewsHub.Sync.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
COPY GameNewsHub.Sync/entrypoint.sh .
ENTRYPOINT ["sh", "entrypoint.sh"]