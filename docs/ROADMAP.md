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
| OCR                     | ✅ Implemented; previously validated |
| AI Analysis             | ✅ Implemented; manually validated; history persistence pending |
| Hardening (Feature 12)  | ✅ Implemented; test execution not confirmed in this update |
| Intelligent Search      | ⏳ Planned       |
| Angular Frontend        | 🚧 In Progress; core flows implemented |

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

## FEATURE 12 — Hardening

**Implementation status:** Complete in the current working tree. Focused test cases exist for these areas; this documentation update did not execute them, so their current pass status is not asserted.

- [x] **12.1 Global exception handling:** middleware maps validation, not-found, conflict, unauthorized and unexpected failures to controlled HTTP responses.
- [x] **12.2 Validations:** command handlers invoke validators for login, users, categories, documents, OCR and AI requests. Upload checks cover size, allowed extension, MIME compatibility and file signatures.
- [x] **12.3 File security:** upload validates content signatures before storage and hashing; download is served through the API.
- [x] **12.4 Authorization and document isolation:** authenticated document operations scope records by user; administrators can access all documents. User management is admin-only; categories are shared among authenticated users.
- [x] **12.5 Configuration and secrets:** startup validates JWT, database and enabled AI settings. Development uses User Secrets; production secrets are supplied by environment/deployment configuration.
- [x] **12.6 Safe logging:** exception responses omit unexpected internal details; middleware logging omits exception messages and exception objects.

**Test evidence:** `NeoArchiveAI.Tests` contains tests for middleware responses and safe logging, connected handler validation, startup configuration validation, document authorization, API authorization policy, and PostgreSQL-backed HTTP authorization. These are test definitions; execution/pass status is not confirmed here. Previously reported checks retained from project notes: successful manual OpenAI analysis response (including summary, keywords, suggested category, tags and confidence 0.92); OCR called from Angular with a read-only PostgreSQL confirmation of 1004 persisted characters; Angular build reported successful. The prior report also noted two frontend test failures unrelated to OCR: app title assertion and missing `ActivatedRoute` provider in dashboard test. No checks were rerun for this update.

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

> **Status:** Authenticated API CRUD and the Angular category screen are implemented. Category command handlers invoke their validators. The Angular build was previously reported successful; this update did not rerun it.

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

> **Previously reported validation:** OCR was invoked from Angular and displayed its response. A read-only PostgreSQL query confirmed a non-NULL `ExtractedText` value for the test document (1004 characters), and the Angular build was reported successful. The frontend test suite had two reported failures unrelated to OCR: app title assertion and missing `ActivatedRoute` provider in the dashboard test. These checks were not rerun for this update.

---

# ✅ Implemented Modules

### Documents

- [x] Authenticated upload, metadata persistence, SHA256 and local file storage
- [x] List, detail, update, soft delete and download endpoints
- [x] Owner-scoped document access; administrators can access all documents
- [x] Upload validation for size, allowed format, MIME type and file signature

### Users

- [x] User CRUD and password hashing
- [x] Admin-only user management API
- [x] User roles and administrator promotion flow
- [x] Command validation and protection against deleting the last active administrator

### OCR

- [x] Tesseract extraction and persistence in `Documents.ExtractedText`
- [x] Authenticated, owner-scoped OCR endpoint and supported-file validation

> **Reported validation:** OCR was invoked from Angular and displayed its response. A read-only PostgreSQL query confirmed a non-NULL `ExtractedText` value for the test document (1004 characters). The Angular build was reported successful. The frontend suite had two reported failures unrelated to OCR: app title assertion and missing `ActivatedRoute` provider in the dashboard test. These checks were not rerun for this update. PDF page conversion remains unvalidated; the OCR service does not convert PDF pages to images.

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

> **Previously reported validation:** A successful end-to-end OpenAI analysis was manually verified. The response included Summary, Keywords, SuggestedCategory, Tags, and Confidence (0.92). Angular calls the protected analysis endpoint and displays those response fields in Document Details. Analysis results are held only in the current view and are not persisted. This check was not rerun for this update.

> The endpoint is authenticated and checks document ownership (administrators can access any document). Structured extraction, persistence, and retrieval of prior analysis remain pending.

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
- [x] Application shell and global layout
- [x] Routing and core service structure
- [x] Environment configuration and API base URL

### Authentication

- [x] Login screen and authentication service
- [x] JWT storage and HTTP interceptor
- [x] Authentication guard and logout

### Documents

- [x] Dashboard, document listing and details
- [x] Upload, download and delete documents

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

> **Known limitations:** OCR output is persisted in the database, but `GET /api/Documents/{id}` does not return `ExtractedText`; the frontend holds the immediate OCR result only in current screen state. PDF processing remains unvalidated: the OCR service does not convert PDF pages to images.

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

The repository includes hardening unit/integration test cases, but the overall testing objectives remain pending; this update does not establish that the full suites pass.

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

The Angular frontend has implemented authentication, document and category flows, OCR display, and AI analysis display. Intelligent search and persistence/reload of OCR and AI results remain incomplete.
