# 📂 NeoArchiveAI

> **Enterprise-ready Intelligent Document Management Backend built with ASP.NET Core 10, Clean Architecture and PostgreSQL.**

NeoArchiveAI is a backend application designed for intelligent document management systems. The project follows **Clean Architecture**, **SOLID principles**, and a **Use Case-driven** approach to build scalable, maintainable and reusable enterprise applications.

## Repository layout

The backend and Angular frontend are maintained as independent Git repositories. This repository contains the backend; the frontend has its own history and is obtained from its own remote repository:

```text
git@github.com:evidenciasponao/NeoArchiveAI.Web.git
```

The frontend directory may exist beside the backend in a local workspace, but it is not part of this repository's Git history. Git Submodules may be considered as a future improvement; they are not configured currently.

---

# 🚀 Current Status

## ✅ Completed

- Clean Architecture
- ASP.NET Core 10
- PostgreSQL
- Entity Framework Core
- Repository Pattern
- Unit of Work
- Dependency Injection
- FluentValidation
- Global Exception Middleware
- Local Storage
- SHA256 Hash Service

### Documents

- Upload, list, inspect, update, soft delete and download
- Per-user document isolation with administrator access
- Upload size, format, MIME and file-signature validation

### Categories

- CRUD

### Users

- Admin-only CRUD, password hashing and role management

### Authentication

- JWT Authentication
- Authorization

### OCR

- Tesseract Integration
- Text Extraction
- ExtractedText Persistence

### AI Analysis

- OpenAI document analysis
- Summary, keywords, suggested category, tags and confidence
- Results are returned and displayed, but are not persisted as analysis history

### Hardening

- Global exception handling and connected request validation
- Startup validation for required configuration and secrets
- Safe exception logging

---

## 🚧 Pending

- Persist and retrieve AI analysis history; structured information extraction
- Intelligent Search (title, description, OCR text and AI metadata)
- Remaining production and deployment work in `docs/ROADMAP.md`

---

# 🏗 Architecture

The project follows **Clean Architecture**.

```text
                Clients
          (Postman / Angular)
                    │
                    ▼
              ASP.NET Core API
                    │
                    ▼
        Application Layer (Use Cases)
                    │
                    ▼
       Domain Layer (Business Rules)
                    │
                    ▼
 Infrastructure (EF Core / Storage)
                    │
                    ▼
              PostgreSQL
```

---

# 📁 Project Structure

```text
NeoArchiveAI

src/
└── backend/
    ├── NeoArchiveAI.Api
    ├── NeoArchiveAI.Application
    ├── NeoArchiveAI.Domain
    └── NeoArchiveAI.Infrastructure

docs/
├── ARCHITECTURE.md
├── CONTRIBUTING.md
├── DATABASE.md
├── DOCKER.md
└── ROADMAP.md
```

---

# ⚙️ Tech Stack

- ASP.NET Core 10
- C#
- Entity Framework Core
- PostgreSQL
- Docker
- JWT Authentication
- Tesseract OCR
- FluentValidation
- BCrypt.Net
- Local Storage
- SHA256
- Clean Architecture

---

# ✨ Implemented Features

- ✅ Clean Architecture
- ✅ Repository Pattern
- ✅ Unit of Work
- ✅ Dependency Injection
- ✅ JWT Authentication
- ✅ Users CRUD
- ✅ Categories CRUD
- ✅ Documents CRUD
- ✅ Document Upload
- ✅ Document Download
- ✅ Local Storage
- ✅ SHA256 Hash
- ✅ OCR Extraction
- ✅ PostgreSQL
- ✅ Docker

---

# 📊 Project Progress

| Module | Status |
|----------|:------:|
| Architecture | ✅ |
| Documents | ✅ |
| Categories | ✅ |
| Users | ✅ |
| Authentication | ✅ |
| Local Storage | ✅ |
| OCR | ✅ |
| AI Analysis | ✅ (history persistence pending) |
| Hardening | ✅ |
| Intelligent Search | ⏳ |
| Angular Frontend | 🚧 |

---

# 📚 Documentation

| Document | Description |
|----------|-------------|
| ARCHITECTURE.md | System architecture |
| DATABASE.md | Database documentation |
| ROADMAP.md | Development roadmap |
| DOCKER.md | Docker configuration |
| CONTRIBUTING.md | Development guidelines |

---

# 🚀 Getting Started

Clone the repository.

```bash
git clone git@github.com:evidenciasponao/NeoArchiveAI.git
```

Go to the project.

```bash
cd NeoArchiveAI
```

Restore dependencies.

```bash
dotnet restore
```

Run the API.

```bash
dotnet run --project src/backend/NeoArchiveAI.Api
```

---

# 🔄 Development Workflow

Every feature follows the same workflow.

```text
Requirement
      │
      ▼
Architecture
      │
      ▼
Implementation
      │
      ▼
Build
      │
      ▼
Postman Validation
      │
      ▼
PostgreSQL Verification
      │
      ▼
Git Commit
```

---

# 🎯 Design Principles

The project is built around:

- Clean Architecture
- SOLID Principles
- Separation of Concerns
- Dependency Injection
- Repository Pattern
- Unit of Work
- Use Case Driven Development
- Maintainability
- Scalability
- Reusability

---

# 📌 Roadmap

Current milestone:

- ✅ Document Management
- ✅ Authentication
- ✅ OCR

Next incomplete roadmap objective:

- 🚧 Complete CU-008: structured information extraction and persistence/retrieval of AI analysis results
- ⏳ CU-009: Intelligent Search
- 🚧 Complete remaining CU-010 frontend work

For more details, see **docs/ROADMAP.md**.

---

# 📄 License

This project is licensed under the MIT License.
