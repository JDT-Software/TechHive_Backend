# Create and write content to README.md
@"
# TechHive Backend - User Management API

Enterprise-grade ASP.NET Core Web API for managing user records with comprehensive middleware stack.

## Features

- Complete CRUD Operations - Create, Read, Update, Delete users
- Token-Based Authentication - Secure API endpoints with middleware
- Global Error Handling - Consistent error responses across all endpoints
- Request/Response Logging - Full audit trail for compliance
- Enhanced Input Validation - Robust data validation and sanitization
- Enterprise-Ready - Production-ready middleware pipeline

## Technology Stack

- **ASP.NET Core 8.0** - Web API framework
- **Entity Framework Core** - ORM with In-Memory database
- **Swagger/OpenAPI** - Interactive API documentation
- **Custom Middleware** - Authentication, logging, error handling

## API Authentication

Use these tokens in the X-API-Key header:
- **Admin**: TechHive-Admin-Token-2024
- **HR**: TechHive-HR-Token-2024
- **IT**: TechHive-IT-Token-2024
- **Manager**: TechHive-Manager-Token-2024

## Quick Start

```bash
git clone https://github.com/JDT-Software/TechHive_Backend.git
cd TechHive_Backend
dotnet restore
dotnet run