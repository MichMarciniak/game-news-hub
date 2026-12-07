FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*

USER $APP_UID

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

# Copy all project files
COPY ["GameNewsHub.Api/GameNewsHub.Api.csproj", "GameNewsHub.Api/"]
COPY ["GameNewsHub.Data/GameNewsHub.Data.csproj", "GameNewsHub.Data/"]
COPY ["GameNewsHub.Contracts/GameNewsHub.Contracts.csproj", "GameNewsHub.Contracts/"]
COPY ["GameNewsHub.Hosting/GameNewsHub.Hosting.csproj", "GameNewsHub.Hosting/"]
COPY ["GameNewsHub.Recommendation/GameNewsHub.Recommendation.csproj", "GameNewsHub.Recommendation/"]
COPY ["GameNewsHub.External.Igdb/GameNewsHub.External.Igdb.csproj", "GameNewsHub.External.Igdb/"]
COPY ["GameNewsHub.External.Steam/GameNewsHub.External.Steam.csproj", "GameNewsHub.External.Steam/"]
COPY ["GameNewsHub.Sync.Core/GameNewsHub.Sync.Core.csproj", "GameNewsHub.Sync.Core/"]

RUN dotnet restore "GameNewsHub.Api/GameNewsHub.Api.csproj"

COPY . .
WORKDIR "/src/GameNewsHub.Api"
RUN dotnet build "./GameNewsHub.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./GameNewsHub.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "GameNewsHub.Api.dll"]