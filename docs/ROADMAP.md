# 🗺️ ROADMAP

> **NeoArchiveAI Development Roadmap**
>
> This document tracks the current progress of the project and outlines the planned milestones for future development.

---

# 📋 Table of Contents

- Overview
- Current Status
- Architecture
- Completed Modules
- In Progress
- Planned Modules
- Future Improvements
- Long-Term Vision

---

# 📊 Current Status

| Area                    | Progress        |
| ----------------------- | --------------- |
| Architecture            | ✅ Completed     |
| Documents               | ✅ Completed     |
| Categories              | ✅ Completed     |
| Users                   | ✅ Completed     |
| Authentication          | ✅ Completed     |
| OCR                     | ✅ Completed     |
| API Testing             | ✅ Completed     |
| Artificial Intelligence | 🚧 In Progress   |
| Intelligent Search      | ⏳ Planned       |
| Angular Frontend        | 🚧 In Progress   |

---

# 🏛️ Architecture

## Foundation

- [x] Create Solution
- [x] Domain Layer
- [x] Application Layer
- [x] Infrastructure Layer
- [x] API Layer
- [x] PostgreSQL
- [x] Entity Framework Core
- [x] Repository Pattern
- [x] Unit of Work
- [x] Dependency Injection
- [x] Local Storage
- [x] SHA256 Hash Service
- [x] JWT Authentication
- [x] Global Exception Middleware
- [x] FluentValidation
- [x] Postman API Testing

---

# ✅ Completed Modules

## CU-001 — Create Document

- [x] Upload document
- [x] Store metadata
- [x] SHA256 generation
- [x] Local Storage
- [x] PostgreSQL persistence

---

## CU-002 — Download Document

- [x] Download document from Local Storage
- [x] Stream file to client
- [x] MIME type detection

---

## CU-003 — Documents CRUD

- [x] Get Documents
- [x] Get Document By Id
- [x] Update Document
- [x] Delete Document

---

## CU-004 — Categories

- [x] CRUD
- [x] Soft Delete
- [x] Required category name enforced by the domain
- [x] PostgreSQL verification
- [x] Angular Categories route and CRUD screen

> **Validation status:** Category CRUD is implemented in the API and Angular, and the Angular application build succeeds. The API's FluentValidation validators are registered but are not invoked by the Categories controller/handlers; do not treat their rules as API request validation.

---

## CU-005 — Users

- [x] CRUD
- [x] Password Hashing
- [x] Soft Delete
- [x] Validation
- [x] PostgreSQL verification

---

## CU-006 — Authentication

- [x] LoginCommand
- [x] LoginHandler
- [x] LoginValidator
- [x] JWT Service
- [x] JWT Configuration
- [x] Dependency Injection
- [x] AuthController
- [x] JWT generation
- [x] Protected endpoint authorization
- [x] Postman validation

---

## CU-007 — OCR

- [x] Tesseract Integration
- [x] Text Extraction
- [x] Store ExtractedText
- [x] Local Storage Integration
- [x] OCR Endpoint
- [x] File Type Validation
- [x] PostgreSQL persistence
- [x] Postman validation

> **Validation status:** OCR was invoked from Angular and displayed its response. A read-only PostgreSQL query confirmed a non-NULL `ExtractedText` value for the test document (1004 characters). The Angular build succeeds. The frontend test suite has two existing failures unrelated to OCR: the app title assertion and a missing `ActivatedRoute` provider in the dashboard test.

---

# 🚧 In Progress

## CU-008 — Artificial Intelligence

- [x] OpenAI Client Integration
- [x] OpenAI Service
- [x] AI Configuration
- [x] Prompt Builder
- [x] Structured AI Response Model
- [x] Analyze Document Command
- [x] Analyze Document Handler
- [x] AI Controller
- [x] AI Endpoint
- [x] Postman endpoint validation
- [x] Successful OpenAI analysis response
- [x] Automatic Summary
- [x] Automatic Keywords
- [x] Automatic Tags
- [x] Automatic Classification
- [ ] Structured Information Extraction
- [ ] Persist AI analysis results and retrieve them after reload

> **Validation status:** A successful end-to-end OpenAI analysis was manually verified. The response included Summary, Keywords, SuggestedCategory, Tags, and Confidence (0.92). Angular calls the protected analysis endpoint and displays those response fields in Document Details. Analysis results are held only in the current view and are not persisted.

---

## CU-009 — Intelligent Search

- [ ] Search by Title
- [ ] Search by Description
- [ ] Search by OCR Text
- [ ] Search by AI Metadata

---

## CU-010 — Angular Frontend

### Frontend Foundation

- [x] Angular project created
- [x] Angular dependencies installed
- [x] Development server validated
- [ ] Application shell
- [ ] Global layout
- [ ] Routing
- [ ] Core module structure
- [ ] Shared module structure
- [ ] Environment configuration
- [ ] API base URL configuration

### Authentication

- [ ] Login screen
- [ ] Authentication service
- [ ] JWT storage
- [ ] HTTP interceptor
- [ ] Authentication guard
- [ ] Logout

### Documents

- [ ] Documents dashboard
- [ ] Document listing
- [ ] Document details
- [ ] Upload documents
- [ ] Download documents
- [ ] Delete documents

### Categories

- [x] Categories route
- [x] Category listing
- [x] Create categories
- [x] Update categories
- [x] Delete categories (API soft delete)

### OCR

- [x] OCR action
- [x] OCR result viewer
- [x] Extracted text display

> **Known limitations:** The OCR result is kept in the current Document Details screen state and is not returned by `GET /api/Documents/{id}`, so it cannot be reloaded after leaving or reopening the screen. The backend accepts the `.pdf` extension, but PDF processing remains unvalidated: the OCR service copies input to a temporary `.png` file and does not convert PDF pages to images.

### Artificial Intelligence

- [x] AI analysis action
- [x] AI analysis viewer
- [x] Summary display
- [x] Keywords display
- [x] Suggested category display
- [x] Tags display
- [x] Confidence display

> **Known limitation:** AI analysis results exist only in the current Document Details screen state and disappear when the view is reloaded or reopened. The backend does not persist or expose a query for previous results.

### Search

- [ ] Search interface
- [ ] Search by metadata
- [ ] Search by OCR text
- [ ] Search by AI metadata

---

# 🚀 Future Improvements

- JWT Refresh Tokens
- Role-Based Authorization
- Azure Blob Storage
- Amazon S3 Storage
- Background Services
- Health Checks
- Logging with Serilog
- Redis Cache
- Docker Optimization
- CI/CD Pipeline
- GitHub Actions
- Azure Deployment
- Kubernetes
- OpenTelemetry
- Unit Tests
- Integration Tests

---

# 🎯 Long-Term Vision

NeoArchiveAI aims to become a reusable enterprise backend and full-stack template for intelligent document management systems built with:

- ASP.NET Core
- Angular
- Clean Architecture
- PostgreSQL
- Docker
- Entity Framework Core
- JWT Authentication
- OCR
- Artificial Intelligence
- REST APIs
- Postman
- CI/CD

The architecture is designed to be scalable, maintainable, and reusable for future enterprise applications.

---

# 📄 Notes

The roadmap is updated after every completed feature and should always reflect the current state of the project.

Backend API functionality is validated using Postman before being integrated into the Angular frontend.

The Angular frontend is currently under active development and will consume the existing ASP.NET Core API incrementally.
