# 🌐 API

> **NeoArchiveAI REST API Documentation**

Version: **v1**

This document describes the current REST API exposed by NeoArchiveAI.

---

# 📋 Table of Contents

- Overview
- Base URL
- Technology Stack
- Authentication
- Request & Response
- HTTP Status Codes
- Endpoints
- Validation
- File Upload
- OCR
- Postman
- Best Practices
- Future Improvements

---

# 📖 Overview

NeoArchiveAI exposes a RESTful API built with ASP.NET Core following Clean Architecture principles.

Current capabilities include:

- JWT Authentication
- Documents CRUD
- Categories CRUD
- Users CRUD
- Document Upload
- Document Download
- OCR Extraction
- AI Document Analysis

---

# 🌐 Base URL

Development

```text
http://localhost:5263/api
```

Production

```text
https://your-domain/api
```

---

# ⚙️ Technology Stack

- ASP.NET Core 10
- Entity Framework Core
- PostgreSQL
- JWT Authentication
- Clean Architecture
- Repository Pattern
- Unit Of Work
- FluentValidation
- Tesseract OCR

---

# 🔐 Authentication

NeoArchiveAI uses JWT Bearer Authentication.

Login

```http
POST /api/Auth/login
```

Example

```http
Authorization: Bearer <token>
```

All protected endpoints require a valid JWT.

---

# 📦 Request & Response

The API uses JSON for most requests and responses.

File uploads use:

```text
multipart/form-data
```

Example response

```json
{
    "id": "...",
    "title": "My Document"
}
```

---

# 📄 HTTP Status Codes

| Code | Meaning |
|------|---------|
| 200 | OK |
| 201 | Created |
| 204 | No Content |
| 400 | Bad Request |
| 401 | Unauthorized |
| 404 | Not Found |
| 500 | Internal Server Error |

---

# 🚀 Endpoints

## Authentication

| Method | Endpoint |
|---------|----------|
| POST | /api/Auth/login |

---

## Documents

| Method | Endpoint |
|---------|----------|
| GET | /api/Documents |
| GET | /api/Documents/{id} |
| POST | /api/Documents |
| PUT | /api/Documents/{id} |
| DELETE | /api/Documents/{id} |
| GET | /api/Documents/{id}/download |

---

## Categories

| Method | Endpoint |
|---------|----------|
| GET | /api/Categories |
| GET | /api/Categories/{id} |
| POST | /api/Categories |
| PUT | /api/Categories/{id} |
| DELETE | /api/Categories/{id} |

All Categories endpoints require a Bearer token. Category responses use this shape:

```json
{
  "id": "GUID",
  "name": "Contracts",
  "description": "Legal documents"
}
```

`GET /api/Categories` returns an array of these objects with `200 OK`. `GET /api/Categories/{id}` returns one object with `200 OK`, or `404 Not Found` when the category does not exist.

Create a category with `POST /api/Categories`:

```json
{
  "name": "Contracts",
  "description": "Legal documents"
}
```

The endpoint returns the created category with `200 OK`. `PUT /api/Categories/{id}` accepts the same request body and returns the updated category with `200 OK`, or `404 Not Found` when the category does not exist. `DELETE /api/Categories/{id}` returns `200 OK` with `{ "id": "GUID" }`; deletion is soft, so the category is marked deleted and omitted from normal category queries.

The Category entity rejects a blank name. Although FluentValidation validators are registered, the Categories controller delegates directly to the handlers and does not invoke them; their other rules are not guaranteed to run for API requests. The Angular form checks the name and description lengths before submission.

---

## Users

| Method | Endpoint |
|---------|----------|
| GET | /api/Users |
| GET | /api/Users/{id} |
| POST | /api/Users |
| PUT | /api/Users/{id} |
| DELETE | /api/Users/{id} |

---

## OCR

| Method | Endpoint |
|---------|----------|
| POST | /api/Ocr/{documentId} |

Extracts text from supported document formats using Tesseract OCR.

This protected endpoint requires a Bearer token. It takes the document GUID in the route and has no request body:

```http
POST /api/Ocr/{documentId}
```

Successful response (`200 OK`):

```json
{
  "documentId": "GUID",
  "extractedText": "Text extracted from the document"
}
```

The handler stores the extracted text in the document's PostgreSQL `ExtractedText` column before returning it. A missing document returns `404 Not Found`. The document lookup endpoint (`GET /api/Documents/{id}`) does not include `ExtractedText`, so the OCR result cannot currently be retrieved through that endpoint after the extraction response is gone.

The handler accepts files whose extensions are `.png`, `.jpg`, `.jpeg`, `.bmp`, `.tif`, `.tiff`, and `.pdf`. PDF processing is pending validation: the current OCR service copies the input stream into a temporary file named with a `.png` extension and does not convert PDF pages to images. Extension acceptance therefore does not confirm successful OCR for PDFs.

---

## AI Document Analysis

| Method | Endpoint |
|---------|----------|
| POST | /api/ai/analyze/{documentId} |

This protected endpoint requires a valid JWT Bearer token. It accepts the document GUID in the route and does not require a request body:

```http
POST /api/ai/analyze/{documentId}
Authorization: Bearer <token>
```

The document must already have non-empty OCR text stored in its `ExtractedText` field. Run `POST /api/Ocr/{documentId}` first when OCR text has not been extracted. The AI handler reads that persisted text and sends it to the configured OpenAI service.

A successful response (`200 OK`) contains the document identifier and the analysis result:

```json
{
  "documentId": "GUID",
  "analysis": {
    "summary": "string",
    "keywords": ["string"],
    "suggestedCategory": "string",
    "tags": ["string"],
    "confidence": 0.92
  }
}
```

`confidence` is a JSON number. The example value reflects a manually verified OpenAI response; values depend on the analysis.

Known error cases:

| Status | Condition |
|--------|-----------|
| 400 | The document exists but has no extracted OCR text. The response includes validation details. |
| 401 | The request has no valid JWT Bearer token. |
| 404 | No active document exists for the supplied identifier. |
| 500 | The OpenAI request fails, returns no usable content, or returns content that cannot be parsed as the expected JSON. |

Application errors are formatted by the global exception middleware. OpenAI/network and invalid-response errors currently surface as `500 ServerError`; there is no AI-specific error response contract.

The analysis result is returned to the caller but is not persisted in PostgreSQL. Angular displays it in the current Document Details view only; reloading or reopening the view loses the result, and there is no endpoint to retrieve a previous analysis.

---

# ✅ Validation

Current validation includes:

- FluentValidation
- Domain validation
- Business rules
- Global Exception Middleware

---

# 📤 File Upload

Upload documents using:

```http
POST /api/Documents
```

Content-Type

```text
multipart/form-data
```

Uploaded files are:

- Stored in Local Storage
- Hashed using SHA256
- Registered in PostgreSQL

---

# 🔍 OCR

OCR endpoint

```http
POST /api/Ocr/{documentId}
```

Workflow

```text
Document

↓

Storage

↓

Tesseract

↓

ExtractedText

↓

PostgreSQL
```

Supported formats

- PNG
- JPG
- JPEG
- BMP
- TIF
- TIFF
- PDF (extension accepted; processing pending validation)

---

# 📬 Postman

NeoArchiveAI is validated using Postman.

Typical workflow

```text
Login

↓

JWT

↓

Protected Endpoint

↓

PostgreSQL Verification
```

---

# 🎯 Best Practices

- Keep controllers thin
- Business logic belongs to Application
- Validate every request
- Use asynchronous operations
- Return appropriate HTTP status codes
- Follow REST conventions

---

# 🚀 Future Improvements

- Intelligent Search
- Refresh Tokens
- Role-Based Authorization
- API Versioning
- Rate Limiting
- Health Checks
- Serilog
- OpenTelemetry

---

# 📄 Notes

This document reflects the current API implementation and evolves together with the project.
