# 🔒 SECURITY

> **NeoArchiveAI Security Policy**

This document describes the current security implementation and the planned security improvements for NeoArchiveAI.

---

# 📋 Table of Contents

- Overview
- Security Principles
- Authentication
- Authorization
- Password Security
- Document Security
- API Security
- Database Security
- Secrets Management
- Logging
- Dependency Management
- Reporting Vulnerabilities
- Security Roadmap

---

# 📖 Overview

Security is a core aspect of NeoArchiveAI.

The project follows secure development practices to protect user data, document integrity and API access.

Current security implementation includes:

- JWT Authentication
- BCrypt Password Hashing
- SHA256 File Integrity
- FluentValidation
- Global Exception Middleware

---

# 🛡️ Security Principles

NeoArchiveAI follows:

- Least Privilege
- Defense in Depth
- Secure by Default
- Separation of Concerns
- Input Validation
- Secure Coding Practices

---

# 🔐 Authentication

## Current Implementation

- JWT Bearer Authentication
- Protected API Endpoints
- Token Expiration
- Login Endpoint

Authentication Flow

```text
User

↓

Login

↓

JWT

↓

Bearer Token

↓

Protected Endpoints
```

---

# 👥 Authorization

Current implementation

- JWT Authorization
- `[Authorize]` protected endpoints
- Administrator role policy for user management
- Owner-scoped document access; administrators can access all documents
- Shared authenticated category access

Further authorization work

- Additional claims/resource policies as required by future features

---

# 🔑 Password Security

Current implementation

- BCrypt Password Hashing
- Password Verification
- Plain-text passwords are never stored

Future improvements

- Password complexity rules
- Account lockout
- Password reset
- MFA

---

# 📄 Document Security

Current implementation

- Local Storage
- SHA256 File Hash
- File metadata stored in PostgreSQL
- Upload limits and checks for extension, MIME type and file signature
- Owner-scoped document retrieval, download, update, delete, OCR and AI access

Future improvements

- Digital signatures
- File encryption
- Secure cloud storage

---

# 🌐 API Security

Current implementation

- JWT Authentication
- Authorization
- FluentValidation
- Global Exception Middleware
- Startup validation of required JWT, database and AI configuration
- Safe exception responses and logging
- Standard HTTP Status Codes

Future improvements

- HTTPS Enforcement
- Rate Limiting
- CORS Policies
- Security Headers

---

# 🗄️ Database Security

Current implementation

- PostgreSQL
- Entity Framework Core
- Parameterized Queries
- Soft Delete

Future improvements

- Database encryption
- Read-only users
- Automated backups

---

# 🔑 Secrets Management

Never commit secrets to the repository.

Use .NET User Secrets for local Development and the deployment platform's
secret store or environment variables for Production. Do not put credentials in
`appsettings.Development.json` or other versioned configuration files.

The API requires `Jwt:SecretKey` (at least 32 UTF-8 bytes),
`ConnectionStrings:DefaultConnection`, and `Ai:ApiKey` at startup. For
Production, the corresponding environment variable names are:

- `Jwt__SecretKey`
- `ConnectionStrings__DefaultConnection`
- `Ai__ApiKey`

ASP.NET Core maps double underscores to configuration section separators. Its
default precedence is preserved: environment variables override JSON files;
Development User Secrets are loaded above JSON files.

Never store:

- Database passwords
- JWT Secret Keys
- API Keys
- Production Connection Strings

---

# 📋 Logging

Current implementation

- ASP.NET Core Logging
- Global Exception Middleware

Future improvements

- Serilog
- Structured Logging
- Audit Logs
- Security Event Logging

Sensitive information must never be logged.

---

# 📦 Dependency Management

Recommendations

- Keep NuGet packages updated
- Remove unused packages
- Review security vulnerabilities regularly

Useful commands

```bash
dotnet list package

dotnet list package --outdated
```

---

# 🚨 Reporting Vulnerabilities

If you discover a security issue:

1. Report it privately.
2. Include reproduction steps.
3. Include logs if available.
4. Allow time for remediation before public disclosure.

---

# 🚀 Security Roadmap

Completed

- ✅ JWT Authentication
- ✅ BCrypt Password Hashing
- ✅ SHA256 File Integrity
- ✅ FluentValidation
- ✅ Global Exception Middleware
- ✅ Request validation in command handlers
- ✅ Upload content checks and size limits
- ✅ Owner-scoped document authorization and admin policy
- ✅ Startup configuration validation and secret handling guidance
- ✅ Safe exception logging

Planned

- Refresh Tokens
- Rate Limiting
- HTTPS Enforcement
- Security Headers
- Azure Key Vault
- Production secret-store integration
- Audit Logging
- Password Reset
- Multi-Factor Authentication

---

# 📄 Notes

Security is continuously reviewed as NeoArchiveAI evolves.

Every new feature should follow the project's security principles and integrate with the existing authentication and validation mechanisms.
