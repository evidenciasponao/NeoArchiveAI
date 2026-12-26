# 🚀 NeoArchiveAI — Installation & Development Guide

> **NeoArchiveAI Installation Guide**
>
> This document explains how to install, configure, run, and test NeoArchiveAI in a development environment using Ubuntu Server, Docker, ASP.NET Core, and Angular.

---

# 📋 Table of Contents

1. Overview
2. System Requirements
3. Infrastructure Overview
4. Clone Repository
5. Restore Packages
6. Configure Environment
7. Start Docker
8. Apply Migrations
9. Run the Backend API
10. Run the Frontend
11. Access NeoArchiveAI
12. Remote Development with VS Code
13. Android Testing
14. Document Storage
15. Verify PostgreSQL
16. Verify File Integrity
17. Troubleshooting
18. Development Workflow

---

# Overview

NeoArchiveAI is an intelligent document management system built with ASP.NET Core and Angular.

The development environment runs on an Ubuntu Server and supports remote development, document uploads, database persistence, and testing from external devices on the same local network.

The current environment supports:

- PostgreSQL database running in Docker.
- ASP.NET Core 10 Web API.
- Angular 22 frontend.
- JWT authentication.
- Document upload and metadata persistence.
- Physical document storage on the server.
- SHA256 file integrity verification.
- Remote development using VS Code.
- Mobile testing using Android devices.

---

# 💻 System Requirements

## Server Infrastructure

| Component | Version |
|---|---|
| Operating System | Ubuntu Server 24.04.4 LTS |
| .NET SDK | 10.0.111 |
| Node.js | 22.23.2 |
| npm | 10.9.8 |
| Angular | 22.x |
| PostgreSQL | 17 |
| Docker | Installed |
| Visual Studio Code | Remote SSH |

## Verify installations

```bash
dotnet --version
node --version
npm --version
docker --version
docker compose version
```

---

# 🖥️ Infrastructure Overview

The Docker Compose installation runs PostgreSQL 17, the ASP.NET Core 10 API, and Angular served by Nginx. PostgreSQL and API ports are internal to the Compose network; only the frontend is published to the host (default `localhost:8080`). The API reaches PostgreSQL at `postgres:5432`, while Nginx proxies `/api/` to `api:8080`.

For local source development, the API and Angular development server can still be run separately using the sections below.

---

# 📥 Clone Repository

Clone the project repository.

```bash
git clone https://github.com/your-user/NeoArchiveAI.git
```

Enter the project directory.

```bash
cd NeoArchiveAI
```

For an existing installation:

```bash
cd /home/master/projects/NeoArchiveAI
```

---

# 📦 Restore Packages

## Backend

```bash
cd /home/master/projects/NeoArchiveAI

dotnet restore
```

## Frontend

```bash
cd /home/master/projects/NeoArchiveAI/src/frontend/NeoArchiveAI.Web

npm install
```

---

# ⚙️ Configure Environment

## Backend configuration

Development secrets are stored with .NET User Secrets, not in the versioned
`appsettings.Development.json`. From the API project directory, set the three
required values with the .NET Secret Manager:

```text
dotnet user-secrets set "Jwt:SecretKey" "<local-value-at-least-32-UTF8-bytes>"
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "<local-PostgreSQL-connection-string>"
dotnet user-secrets set "Ai:ApiKey" "<local-OpenAI-key>"
```

Replace each angle-bracketed placeholder with the value for your local
environment; do not commit those values. `Jwt:SecretKey` must contain at least
32 UTF-8 bytes. AI is currently enabled, so `Ai:ApiKey` is required at startup.
The API project already has a `UserSecretsId`, and ASP.NET Core loads its User
Secrets automatically in Development.

For Production, provide these variables through the deployment platform's
secret configuration (the double underscore maps to a configuration section):

| Environment variable | Required value |
| --- | --- |
| `Jwt__SecretKey` | JWT signing key of at least 32 UTF-8 bytes |
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string |
| `Ai__ApiKey` | OpenAI API key |

The API rejects startup when any required setting is empty or invalid. ASP.NET
Core's normal configuration precedence remains in effect: environment variables
override JSON configuration, and Development User Secrets override JSON files.

## Backend network configuration

File:

```text
src/backend/NeoArchiveAI.Api/Properties/launchSettings.json
```

The HTTP development profile uses port:

```text
5263
```

For remote network access, the API must listen on:

```text
0.0.0.0:5263
```

## Frontend configuration

Frontend services are located in:

```text
src/frontend/NeoArchiveAI.Web/src/app/core/services/
```

Verify that the API URLs point to the server address:

```text
http://<server-host>:5263
```

Check both authentication and document services.

---

# 🐳 Docker Compose Installation

## Requirements

Install Docker Engine or Docker Desktop with Docker Compose v2. The API also needs outbound Internet access for OpenAI functionality.

## Configure external values

From the repository root, create a private local environment file:

```bash
cp .env.example .env.local
```

Replace the placeholders in `.env.local` with a PostgreSQL user, database and long alphanumeric password, a unique JWT signing secret of at least 32 UTF-8 bytes, and an OpenAI API key. `.env.local` is excluded from Git and Docker build contexts. Never add real secrets to Dockerfiles or commit them. The optional `FRONTEND_PORT` defaults to `8080` and the frontend binds to localhost.

The API requires the PostgreSQL connection string, `JWT_SECRET`, and `OPENAI_API_KEY`. Compose builds the PostgreSQL connection string with host `postgres`; the API image listens on internal port `8080`. Tesseract uses the image defaults for Spanish and English.

Check Compose configuration without printing interpolated values:

```bash
docker compose --env-file .env.local config --quiet
```

## Build and start

```bash
docker compose --env-file .env.local up -d --build
docker compose --env-file .env.local ps
docker compose --env-file .env.local logs postgres api frontend
```

Compose waits for PostgreSQL's healthcheck before starting the API. PostgreSQL data uses the persistent volume `neoarchiveai-v1-postgres-data`; uploaded documents use the separate `neoarchiveai-v1-documents-data` volume mounted at `/app/Storage`.

## First installation: migrate and bootstrap

A new database has no application tables. The API does not migrate automatically. Run the explicit one-shot AdminCli operation:

```bash
docker compose --env-file .env.local --profile ops run --rm admin migrate
```

Then create the initial administrator interactively:

```bash
docker compose --env-file .env.local --profile ops run --rm -it admin bootstrap-admin
```

The CLI prompts for the profile, email, password and confirmation. Password characters are not echoed. Bootstrap is rejected if an active administrator already exists. No users, categories or documents are seeded. The `ops` profile keeps AdminCli out of normal startup, and `--rm` removes its one-shot container after it exits.

Open the application at `http://localhost:<FRONTEND_PORT>` (default `http://localhost:8080`) and sign in.

## Normal restart and persistence

Stop containers without deleting data:

```bash
docker compose --env-file .env.local stop
```

Start stopped containers:

```bash
docker compose --env-file .env.local start
```

Rebuild/recreate services while retaining PostgreSQL and document volumes:

```bash
docker compose --env-file .env.local up -d --build
```

A normal restart does not re-run migrations or bootstrap. When deploying a version that introduces a schema migration, take backups and then run `docker compose --env-file .env.local --profile ops run --rm admin migrate` explicitly. `docker compose --env-file .env.local down` preserves named volumes. Do not use `docker compose --env-file .env.local down -v` for data you want to keep.

To check PostgreSQL readiness:

```bash
docker compose --env-file .env.local exec postgres pg_isready -U "$POSTGRES_USER" -d "$POSTGRES_DB"
```

---

# ▶️ Run the Backend API

Open a dedicated VS Code terminal.

Navigate to the API project.

```bash
cd /home/master/projects/NeoArchiveAI/src/backend/NeoArchiveAI.Api
```

Start the application.

```bash
ASPNETCORE_ENVIRONMENT=Development \
dotnet run --no-launch-profile --urls http://0.0.0.0:5263
```

Expected output:

```text
Application started.

Hosting environment: Development
```

The API is available internally to Compose services at `http://api:8080`; it is not published to the host in the Compose installation.

Keep this terminal running.

---

# 🅰️ Run the Frontend

Open another VS Code terminal.

Navigate to the Angular project.

```bash
cd /home/master/projects/NeoArchiveAI/src/frontend/NeoArchiveAI.Web
```

Start the development server.

```bash
npm start -- --host 0.0.0.0
```

Expected output:

```text
Local:
http://localhost:4200/

Network:
http://<server-host>:4200/
```

Keep this terminal running.

---

# 🌐 Access NeoArchiveAI

For the Docker Compose installation, open `http://localhost:8080` (or the configured `FRONTEND_PORT`). For the source development server, open `http://localhost:4200`.

Or access the application using the server IP:

```text
http://<server-host>:4200
```

The application should display the login page.

After successful authentication, the dashboard provides access to:

- Documents
- Categories
- AI Analysis

---

# 🔌 Remote Development with VS Code

NeoArchiveAI runs on Ubuntu Server and is developed remotely using Visual Studio Code.

## Connect to the server

1. Open Visual Studio Code.
2. Open Remote Explorer.
3. Select SSH.
4. Connect to the configured Ubuntu server.

Connection:

```text
master@<server-host>
```

Project directory:

```text
/home/master/projects/NeoArchiveAI
```

## Verify the connection

```bash
hostname
whoami
ip addr
```

The server's current LAN address can be checked using:

```bash
hostname -I
```

---

# 📱 Android Testing

NeoArchiveAI supports testing from Android devices connected to the same Wi-Fi network as the Ubuntu Server.

## Access the application

Open a browser on Android.

```text
http://<server-host>:4200
```

Log in using the development account.

## Document upload test

1. Open Documents.
2. Select Upload Document.
3. Enter the document title.
4. Enter a description.
5. Enter a valid Category ID.
6. Select an image or document from Android.
7. Upload the document.
8. Return to Documents.
9. Verify that the uploaded document appears.
10. Open its details.

## Successful validation

The following operations have been tested:

- Uploading a document from Android.
- Receiving the document through the ASP.NET Core API.
- Saving the original file on Ubuntu Server.
- Persisting document metadata in PostgreSQL.
- Retrieving the document in the Angular application.
- Viewing document details.
- Verifying the physical file using SHA256.

---

# 📂 Document Storage

Uploaded files are physically stored on the Ubuntu Server.

In Docker Compose, document files are stored under `/app/Storage` in the API container and persisted in `neoarchiveai-v1-documents-data`. For source development, the default path is `src/backend/NeoArchiveAI.Api/Storage/`.

The directory structure follows a date-based organization.

Example:

```text
Storage/
└── 2026/
    └── 11/
        └── 05/
            └── document-guid.png
```

Example stored file:

```text
src/backend/NeoArchiveAI.Api/Storage/2026/11/05/71eaec37-d3fd-43f9-9165-fb7c094dcdad.png
```

## Locate a document

From the project root:

```bash
find . -type f -name "71eaec37-d3fd-43f9-9165-fb7c094dcdad.png"
```

## Verify file existence

```bash
ls -lh src/backend/NeoArchiveAI.Api/Storage/2026/11/05/
```

---

# 🐘 Verify PostgreSQL

Connect to the new PostgreSQL database inside Docker.

```bash
docker compose --env-file .env.local exec postgres psql -U "$POSTGRES_USER" -d "$POSTGRES_DB"
```

On a genuinely new PostgreSQL volume, the application database has no application tables until the explicit AdminCli migration step. Migrations do not seed users, categories, documents, or files. Existing persistent volumes retain their own data.

```sql
\dt
```

Inspect categories.

```sql
SELECT * FROM "Categories";
```

Inspect documents.

```sql
SELECT * FROM "Documents"
ORDER BY "CreatedAt" DESC;
```

The database stores document metadata, including:

- Document ID.
- File name.
- Title.
- Description.
- Extension.
- MIME type.
- Size.
- Storage path.
- SHA256 hash.
- Category ID.
- Uploaded by.
- Status.
- Creation date.

Exit PostgreSQL:

```sql
\q
```

---

# 🔐 Verify File Integrity

NeoArchiveAI uses SHA256 to calculate a document hash.

Example:

```bash
sha256sum src/backend/NeoArchiveAI.Api/Storage/2026/11/05/71eaec37-d3fd-43f9-9165-fb7c094dcdad.png
```

Compare the generated hash with the value stored in PostgreSQL.

The values must match.

This validates that the stored file corresponds to the recorded integrity hash.

---

# 🛠 Troubleshooting

## Docker container is not running

```bash
docker compose --env-file .env.local up -d --build
```

## Verify container status

```bash
docker compose --env-file .env.local ps
```

## View PostgreSQL logs

```bash
docker compose --env-file .env.local logs postgres
```

## Port 5263 is already in use

Check the process:

```bash
sudo lsof -i :5263
```

If the API is already running, do not start another instance.

To stop an existing process, identify its PID and terminate it only when appropriate:

```bash
kill <PID>
```

## Port 4200 is already in use

```bash
sudo lsof -i :4200
```

## Check server IP

```bash
hostname -I
```

## Restore NuGet packages

```bash
dotnet restore
```

## Restore Angular packages

```bash
npm install
```

## Rebuild the backend

```bash
dotnet build
```

---

# 🚀 Development Workflow

```text
Connect to Ubuntu Server
          |
          v
Open NeoArchiveAI with VS Code SSH
          |
          v
Verify Server IP
          |
          v
Verify PostgreSQL Docker Container
          |
          v
Start ASP.NET Core API
          |
          v
Start Angular Frontend
          |
          v
Open NeoArchiveAI in Browser
          |
          v
Authenticate
          |
          v
Upload Document
          |
          v
Persist Metadata in PostgreSQL
          |
          v
Store Original File in Ubuntu
          |
          v
Verify SHA256 Integrity
          |
          v
Verify Document in Windows / Android
```

---

# 🧪 Current Development Status

| Functionality | Status |
|---|---|
| Ubuntu Server infrastructure | Completed |
| VS Code Remote SSH | Completed |
| PostgreSQL 17 with Docker | Completed |
| ASP.NET Core 10 API | Implemented; prior manual/API checks reported |
| Angular 22 frontend | Core flows implemented; prior build reported successful |
| JWT authentication and role authorization | Implemented; prior checks reported |
| Document upload, list, detail, update, delete and download | Implemented |
| PostgreSQL metadata and OCR text persistence | Implemented; prior read-only OCR query reported |
| Physical file storage and SHA256 | Implemented; prior integrity check reported |
| AI analysis response | Implemented; prior manual end-to-end response reported |
| AI analysis history | Pending; results are not persisted |
| Intelligent Search | Pending |
| Original file inline visualization | Not established by this audit |

The status labels above describe implementation and checks previously recorded
in project documentation. This documentation update did not rerun builds,
tests, API calls or database checks. Feature 12 test cases are present in
`src/backend/NeoArchiveAI.Tests`; their current execution/pass status is not
confirmed here.

---

# 📌 Next Development Milestone

Complete the remaining CU-008 AI analysis work, following the existing roadmap.

Planned capabilities:

- Structured information extraction.
- Persist AI analysis results and retrieve them after reload.

After CU-008, CU-009 Intelligent Search remains planned. CU-010 frontend work
also remains in progress, especially the search interface and search flows.

---

# 📄 License

This document is part of the NeoArchiveAI project and describes the recommended installation and development process.
