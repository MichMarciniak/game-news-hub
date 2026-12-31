# Game News Hub

Game News Hub is a project focused on aggregating and personalizing video game event/news.

# How To Run

## Prerequisites

- .NET 10 SDK
- Docker
- node

## Containers

### Full application in Docker

From the repository root, copy `.env.example` to `.env` and configure the values.

```sh
docker compose up -d --build
```

Mailpit is included in the main stack so registration emails can be delivered locally.
To include the optional pgAdmin developer tool, merge the tools file:

```sh
docker compose -f docker-compose.yml -f docker-compose.tools.yml up -d --build
```

Use both `-f` options for subsequent commands managing this stack, including `down`.
The tools file extends the main configuration and cannot run independently.

- Application: <https://localhost:3000>
- Mailpit: <http://localhost:8025>; SMTP from the host: `localhost:10250`.
- pgAdmin: <http://localhost:5050>. Log in with `PGADMIN_DEFAULT_EMAIL` and
  `PGADMIN_DEFAULT_PASSWORD` from `.env` (defaults: `admin@example.com` / `changeme`).
  These credentials initialize pgAdmin on its first start; changing them later
  does not update an existing account in the persistent volume.

The `Game News Hub` database connection is preconfigured in pgAdmin on first start.
When connecting, enter `POSTGRES_PASSWORD` from `.env` (default: `changeme`).
The connection uses host `postgres`, port `5432`, database and user `game_news_hub`.
Mailpit messages and pgAdmin settings persist in named volumes.
The API sends mail to `mailpit:1025` in both configurations.
All services, including optional pgAdmin, share the project's default bridge network.

### Infrastructure for running the backend locally

Run in `backend` dir
```sh
docker compose -f docker-compose.yml up -d
```

## Backend
### 1) Configure secrets/env vars

In Sync project:
- `Api:ClientId`
- `Api:ClientSecret`

### 2) Migrate db

Run `Migrator` project or update db manually (should work)
```sh
dotnet ef database update --project GameNewsHub.Data --startup-project GameNewsHub.Api
```

### 3) Start api

in `Api` project run
```sh
dotnet run
```

### 4) Endpoints

- Scalar: `http://localhost:5190/scalar`

## Frontend
In `frontend-vue` run `npm i` and `npm run dev`

### Generate api from backend docs
Backend must be running/docs must be available
`orval.config.ts` - `input: {target: url}`
```sh
npm run generate:api
```
It will create api hooks in `src/api/generated`
