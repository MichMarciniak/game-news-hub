FROM mcr.microsoft.com/dotnet/runtime:10.0 AS base
USER $APP_UID
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src

COPY ["GameNewsHub.Migrator/GameNewsHub.Migrator.csproj", "GameNewsHub.Migrator/"]
COPY ["GameNewsHub.Data/GameNewsHub.Data.csproj", "GameNewsHub.Data/"]
COPY ["GameNewsHub.Contracts/GameNewsHub.Contracts.csproj", "GameNewsHub.Contracts/"]
COPY ["GameNewsHub.Hosting/GameNewsHub.Hosting.csproj", "GameNewsHub.Hosting/"]

RUN dotnet restore "GameNewsHub.Migrator/GameNewsHub.Migrator.csproj"

COPY . .
WORKDIR "/src/GameNewsHub.Migrator"
RUN dotnet build "./GameNewsHub.Migrator.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./GameNewsHub.Migrator.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "GameNewsHub.Migrator.dll"]