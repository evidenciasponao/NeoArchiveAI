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

The development infrastructure consists of three main components.

| Component | Technology | Port |
|---|---|---|
| Backend API | ASP.NET Core 10 | 5263 |
| Frontend | Angular 22 | 4200 |
| Database | PostgreSQL 17 | 5432 |

**Server network address:**

```text
192.168.1.34
```

**Application endpoints:**

```text
Frontend:
http://192.168.1.34:4200

Backend:
http://192.168.1.34:5263
```

All devices accessing the application through these addresses must be connected to the same local network, with the required ports accessible.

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

Configuration file:

```text
src/backend/NeoArchiveAI.Api/appsettings.Development.json
```

Verify the following settings:

- PostgreSQL connection string.
- Database name and credentials.
- JWT signing key.
- JWT expiration settings.
- Storage configuration.
- OpenAI configuration when AI functionality is enabled.

**Important:** JWT signing keys must contain a valid, sufficiently long secret. Never commit production secrets to Git.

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
http://192.168.1.34:5263
```

Check both authentication and document services.

---

# 🐳 Start Docker

Start PostgreSQL.

From the project root:

```bash
docker compose up -d
```

Verify the container.

```bash
docker ps
```

Expected container:

```text
neoarchive-postgres
```

The database uses PostgreSQL 17.

To inspect its logs:

```bash
docker logs neoarchive-postgres
```

---

# 🗄️ Apply Migrations

Navigate to the Infrastructure project.

```bash
cd /home/master/projects/NeoArchiveAI/src/backend/NeoArchiveAI.Infrastructure
```

Apply Entity Framework Core migrations.

```bash
dotnet ef database update \
    --startup-project ../NeoArchiveAI.Api
```

If the EF CLI is not installed:

```bash
dotnet tool install --global dotnet-ef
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

The API will be accessible through:

```text
http://192.168.1.34:5263
```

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
http://192.168.1.34:4200/
```

Keep this terminal running.

---

# 🌐 Access NeoArchiveAI

Open a browser on the development computer.

```text
http://localhost:4200
```

Or access the application using the server IP:

```text
http://192.168.1.34:4200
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
master@192.168.1.34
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
http://192.168.1.34:4200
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

Storage root:

```text
src/backend/NeoArchiveAI.Api/Storage/
```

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

Connect to PostgreSQL inside Docker.

```bash
docker exec -it neoarchive-postgres psql -U postgres
```

Connect to the database.

```sql
\c neoarchiveai
```

List database tables.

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
docker compose up -d
```

## Verify container status

```bash
docker ps
```

## View PostgreSQL logs

```bash
docker logs neoarchive-postgres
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
| ASP.NET Core 10 API | Tested |
| Angular 22 frontend | Tested |
| JWT authentication | Tested |
| Document upload | Tested |
| PostgreSQL persistence | Tested |
| Document listing | Tested |
| Document details | Tested |
| Android upload | Tested |
| Physical file storage | Verified |
| SHA256 integrity | Verified |
| Original file download | Pending |
| Original file visualization | Pending |

---

# 📌 Next Development Milestone

Implement the document retrieval functionality.

Planned capabilities:

- Download original document.
- View supported documents in the browser.
- Retrieve files securely using document IDs.
- Validate file existence before retrieval.
- Preserve authorization requirements.

These capabilities will complete the document lifecycle.

---

# 📄 License

This document is part of the NeoArchiveAI project and describes the recommended installation and development process.