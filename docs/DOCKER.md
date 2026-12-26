# NeoArchiveAI — Docker Compose Guide

This document describes how to install, operate, maintain, and troubleshoot the NeoArchiveAI Docker environment.

NeoArchiveAI runs PostgreSQL 17, an ASP.NET Core 10 API, an Angular frontend served by Nginx, and an administrative CLI service.

## Table of Contents

1. Requirements
2. Environment Configuration
3. First Installation
4. Access from the Local Network (LAN)
5. Services, Network, and Persistence
6. Daily Operation
7. Container Management
8. Logs and Troubleshooting
9. PostgreSQL Administration
10. Data Protection and Maintenance
11. Important Docker Commands

## 1. Requirements

The following software is required:

- Windows 10/11, Linux, or another supported Docker host.
- Docker Desktop with the Linux container engine, or Docker Engine.
- Docker Compose v2.
- Internet access for OpenAI API functionality.
- An OpenAI API key.

For Windows, Docker Desktop requires WSL2 and must be configured to use Linux containers.

Verify the installation:

```bash
docker --version
docker compose version
docker info
```

## 2. Environment Configuration

From the repository root, create the local environment file:

```bash
cp .env.example .env.local
```

Edit `.env.local` and configure:

- `POSTGRES_PASSWORD`
- `JWT_SECRET`
- `OPENAI_API_KEY`
- `OPENAI_MODEL`
- `FRONTEND_PORT` (optional)

Keep `.env.local` private. It is ignored by Git and excluded from Docker build contexts.

Use a long alphanumeric PostgreSQL password so it can be embedded safely in the Npgsql connection string. The JWT secret must contain at least 32 UTF-8 bytes.

The default AI model is:

```env
OPENAI_MODEL=gpt-5.4-mini
```

You can override it if another compatible model is available to your API key.

The frontend port defaults to:

```env
FRONTEND_PORT=8080
```

The API requires `Jwt__SecretKey`, `ConnectionStrings__DefaultConnection`, and `Ai__ApiKey`. Docker Compose supplies these values from `.env.local`.

The JWT issuer and audience default to `NeoArchiveAI`. OCR uses Tesseract with the image defaults `/usr/bin/tesseract` and `spa+eng`.

Validate the configuration without displaying resolved secrets:

```bash
docker compose --env-file .env.local config --quiet
```

## 3. First Installation

Build and start PostgreSQL, API, and frontend:

```bash
docker compose --env-file .env.local up -d --build
```

Check the containers:

```bash
docker compose --env-file .env.local ps
```

PostgreSQL uses a healthcheck. Compose waits for the database to become healthy before starting the API.

### Database migrations

The API does not automatically apply migrations at startup.

Apply migrations explicitly:

```bash
docker compose --env-file .env.local --profile ops run --rm admin migrate
```

### Create the first administrator

Run:

```bash
docker compose --env-file .env.local --profile ops run --rm -it admin bootstrap-admin
```

AdminCli interactively requests the administrator's name, email, and password. Password input is not echoed.

Only one active administrator is allowed by the database rule.

The `ops` profile keeps administrative operations outside normal application startup. The `run --rm` command removes the temporary administrative container after execution.

The migrations create the database schema only. No sample users, categories, or documents are inserted.

After creating the administrator, access the application:

```text
http://localhost:8080
```

If `FRONTEND_PORT` was changed, use the configured port.

## 4. Access from the Local Network (LAN)

The frontend is published on all host network interfaces.

Other devices connected to the same trusted local network can access NeoArchiveAI using the IPv4 address of the computer running Docker.

Example:

```text
http://192.168.1.29:8080
```

Replace the example IP address with the actual IPv4 address of the host computer.

### Windows Firewall

Allow inbound TCP traffic on the configured frontend port through the Windows Private network profile.

Open PowerShell as Administrator:

```powershell
New-NetFirewallRule -DisplayName "NeoArchiveAI LAN 8080" -Direction Inbound -Protocol TCP -LocalPort 8080 -Action Allow -Profile Private
```

If `FRONTEND_PORT` changes, adjust the firewall rule accordingly.

Only allow access on trusted private networks. Do not expose NeoArchiveAI directly to the public Internet without an appropriate security and deployment configuration.

## 5. Services, Network, and Persistence

Docker Compose manages four services:

| Service | Responsibility |
|---|---|
| postgres | PostgreSQL 17 database |
| api | ASP.NET Core 10 backend |
| frontend | Angular application served by Nginx |
| admin | Administrative CLI operations |

### PostgreSQL

- Uses PostgreSQL 17.
- Internal port: `5432`.
- Persistent volume: `neoarchiveai-v1-postgres-data`.
- Port is not published directly to the host.

### API

- ASP.NET Core 10.
- Internal port: `8080`.
- Connects to PostgreSQL through `postgres:5432`.
- Document storage is mounted at `/app/Storage`.
- Persistent volume: `neoarchiveai-v1-documents-data`.

### Frontend

- Angular application served by Nginx.
- Container port: `80`.
- Host port: configurable through `FRONTEND_PORT`.
- `/api/` requests are proxied to the API at `api:8080`.

### AdminCli

- Reuses the backend image.
- Runs administrative commands such as migrations and administrator creation.
- Available through the `ops` Compose profile.
- Does not restart automatically.

### Docker Network

Compose creates a private bridge network for communication between services.

The API retains outbound network access to communicate with OpenAI.

### Persistent Storage

The PostgreSQL database and uploaded documents use independent named Docker volumes.

Both volumes persist across container restarts, container recreation, and normal Compose shutdown.

Removing containers does not automatically remove application data.

## 6. Daily Operation

After restarting Windows or Docker Desktop, wait until the Docker engine is running.

Open PowerShell or a terminal in the NeoArchiveAI project directory.

Start the existing application:

```bash
docker compose --env-file .env.local up -d
```

Check the services:

```bash
docker compose --env-file .env.local ps
```

Open:

```text
http://localhost:8080
```

There is no need to rebuild the images every time the computer starts.

### Stop the application

```bash
docker compose --env-file .env.local stop
```

This stops the containers while preserving database and document volumes.

### Start stopped containers

```bash
docker compose --env-file .env.local start
```

### Restart all services

```bash
docker compose --env-file .env.local restart
```

## 7. Container Management

### List application containers

```bash
docker compose --env-file .env.local ps
```

### List all running Docker containers

```bash
docker ps
```

### List all containers, including stopped ones

```bash
docker ps -a
```

### Rebuild application images

When application source code or Docker configuration changes:

```bash
docker compose --env-file .env.local up -d --build
```

This recreates containers when necessary and preserves named volumes.

### Remove containers and the Compose network

```bash
docker compose --env-file .env.local down
```

Named volumes are preserved.

Do not add `-v` unless intentionally deleting application data.

## 8. Logs and Troubleshooting

### View service status

```bash
docker compose --env-file .env.local ps
```

### Follow all application logs

```bash
docker compose --env-file .env.local logs -f
```

### View specific service logs

```bash
docker compose --env-file .env.local logs -f postgres
docker compose --env-file .env.local logs -f api
docker compose --env-file .env.local logs -f frontend
```

### View the last 100 log lines

```bash
docker compose --env-file .env.local logs --tail 100 api
```

### Database connection problems

Check PostgreSQL readiness:

```bash
docker compose --env-file .env.local exec postgres pg_isready
```

### API startup problems

Verify:

- `.env.local` exists.
- The JWT secret contains at least 32 UTF-8 bytes.
- PostgreSQL is healthy.
- The OpenAI API key is configured.
- The API logs do not report configuration or database errors.

### Nginx HTTP 502 errors

A temporary HTTP 502 can occur immediately after startup because the API container may be running before the API finishes initializing.

Check:

```bash
docker compose --env-file .env.local logs api
```

Wait for API startup to finish and retry.

### LAN access problems

Verify:

- The host computer and client device are on the same trusted network.
- The host IPv4 address is correct.
- The configured frontend port is correct.
- Windows Firewall permits inbound TCP traffic on the Private profile.
- Docker Desktop is running.

## 9. PostgreSQL Administration

Open an interactive PostgreSQL shell:

```bash
docker compose --env-file .env.local exec postgres sh
```

Then connect using the configured database credentials:

```bash
psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"
```

To leave PostgreSQL:

```sql
\q
```

Then exit the container shell:

```bash
exit
```

For database migrations, use AdminCli:

```bash
docker compose --env-file .env.local --profile ops run --rm admin migrate
```

Migrations are not automatically applied during normal startup.

## 10. Data Protection and Maintenance

### Important persistent volumes

| Volume | Contents |
|---|---|
| `neoarchiveai-v1-postgres-data` | Database information |
| `neoarchiveai-v1-documents-data` | Uploaded documents |

### List Docker volumes

```bash
docker volume ls
```

### Inspect application volumes

```bash
docker volume inspect neoarchiveai-v1-postgres-data
docker volume inspect neoarchiveai-v1-documents-data
```

### Important warning

The following command permanently removes the Compose containers, network, and associated named volumes:

```bash
docker compose --env-file .env.local down -v
```

This deletes the PostgreSQL database and uploaded document storage.

Never execute it on an installation containing information that must be retained.

Before upgrading an application version that introduces database schema changes, back up the database and document storage.

A normal restart does not rerun migrations or create another administrator.

## 11. Important Docker Commands

| Operation | Command |
|---|---|
| Start application | `docker compose --env-file .env.local up -d` |
| First installation/build | `docker compose --env-file .env.local up -d --build` |
| Stop containers | `docker compose --env-file .env.local stop` |
| Start stopped containers | `docker compose --env-file .env.local start` |
| Restart services | `docker compose --env-file .env.local restart` |
| View status | `docker compose --env-file .env.local ps` |
| View logs | `docker compose --env-file .env.local logs -f` |
| Stop and remove containers | `docker compose --env-file .env.local down` |
| Apply migrations | `docker compose --env-file .env.local --profile ops run --rm admin migrate` |

---

**NeoArchiveAI v1.0**

Docker Compose deployment and operations guide.