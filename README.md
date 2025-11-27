# User Management API - Complete Documentation

## ?? Overview
A production-ready RESTful API for managing users, built with ASP.NET Core 10, Entity Framework Core, and SQLite.

## ?? Features

### Core Functionality
- ? **CRUD Operations**: Create, Read, Update, Delete users
- ? **JWT Authentication**: Token-based authentication with Bearer tokens
- ? **Interactive API Documentation**: Scalar UI for testing and exploring endpoints
- ? **Data Validation**: Comprehensive input validation with DTOs
- ? **Service Layer**: Clean architecture with interface-based services
- ? **Entity Framework**: SQLite database with code-first approach
- ? **Error Handling**: Global exception handler with consistent responses
- ? **Request/Response Logging**: Serilog-based HTTP logging middleware
- ? **Token Validation**: Custom middleware for JWT token validation
- ? **Security**: Sensitive data redaction in logs, protected endpoints

## ??? Architecture

```
UserManagementAPI/
??? Controllers/
?   ??? UsersController.cs          # User CRUD endpoints
?   ??? AuthController.cs           # Authentication endpoints
??? Services/
?   ??? IUserService.cs              # Service interface
?   ??? UserService.cs               # Service implementation
?   ??? ITokenService.cs             # Token service interface
?   ??? TokenService.cs              # JWT token service
??? Models/
?   ??? User.cs                      # User entity
??? DTOs/
?   ??? UserDto.cs                   # Data transfer objects
??? Data/
?   ??? ApplicationDbContext.cs      # EF Core DbContext
??? Configuration/
?   ??? JwtSettings.cs               # JWT configuration
??? Exceptions/
?   ??? UserExceptions.cs            # Custom exceptions
??? Middleware/
?   ??? GlobalExceptionHandlerMiddleware.cs
?   ??? HttpLoggingMiddleware.cs
?   ??? TokenValidationMiddleware.cs
??? Program.cs                       # Application startup
```

## ?? Authentication

### Register a New User
```http
POST /api/auth/register
Content-Type: application/json

{
  "firstName": "John",
  "lastName": "Doe",
  "email": "john.doe@example.com",
  "phoneNumber": "+1234567890"
}
```

**Response (201 Created):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "userId": 1,
  "email": "john.doe@example.com",
  "firstName": "John",
  "lastName": "Doe",
  "expiresAt": "2024-01-15T11:30:45.123Z"
}
```

### Login
```http
POST /api/auth/login
Content-Type: application/json

{
  "email": "john.doe@example.com"
}
```

**Response (200 OK):**
```json
{
  "token": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "userId": 1,
  "email": "john.doe@example.com",
  "firstName": "John",
  "lastName": "Doe",
  "expiresAt": "2024-01-15T11:30:45.123Z"
}
```

## ?? API Endpoints

### Base URL
```
https://localhost:5001/api
```

### Authentication Endpoints (Public)
- `POST /api/auth/register` - Register new user
- `POST /api/auth/login` - Login and get token

### User Endpoints (Protected - Requires Token)
All user endpoints require a valid JWT token in the Authorization header.

#### 1. Get All Users
```http
GET /api/users
Authorization: Bearer <your_token>
```

**Response (200 OK):**
```json
[
  {
    "id": 1,
    "firstName": "John",
    "lastName": "Doe",
    "email": "john.doe@example.com",
    "phoneNumber": "+1234567890",
    "createdAt": "2024-01-15T10:30:00Z",
    "updatedAt": null
  }
]
```

**Response (401 Unauthorized - No Token):**
```json
{
  "error": "Authorization header is missing or invalid.",
  "statusCode": 401,
  "timestamp": "2024-01-15T10:30:45.123Z",
  "requestId": "abc-123-def-456",
  "path": "GET /api/users"
}
```

---

#### 2. Get User by ID
```http
GET /api/users/{id}
Authorization: Bearer <your_token>
```

**Response (200 OK):**
```json
{
  "id": 1,
  "firstName": "John",
  "lastName": "Doe",
  "email": "john.doe@example.com",
  "phoneNumber": "+1234567890",
  "createdAt": "2024-01-15T10:30:00Z",
  "updatedAt": null
}
```

**Response (404 Not Found):**
```json
{
  "error": "User with ID 999 was not found.",
  "statusCode": 404,
  "timestamp": "2024-01-15T10:30:45.123Z",
  "requestId": "abc-123-def-456",
  "path": "GET /api/users/999"
}
```

---

#### 3. Create User
```http
POST /api/users
Authorization: Bearer <your_token>
Content-Type: application/json

{
  "firstName": "Jane",
  "lastName": "Smith",
  "email": "jane.smith@example.com",
  "phoneNumber": "+9876543210"
}
```

**Response (201 Created):**
```json
{
  "id": 2,
  "firstName": "Jane",
  "lastName": "Smith",
  "email": "jane.smith@example.com",
  "phoneNumber": "+9876543210",
  "createdAt": "2024-01-15T11:00:00Z",
  "updatedAt": null
}
```

---

#### 4. Update User
```http
PUT /api/users/{id}
Authorization: Bearer <your_token>
Content-Type: application/json

{
  "firstName": "Jane",
  "lastName": "Smith-Updated",
  "email": "jane.updated@example.com",
  "phoneNumber": "+1111111111"
}
```

**Response (200 OK):**
```json
{
  "id": 2,
  "firstName": "Jane",
  "lastName": "Smith-Updated",
  "email": "jane.updated@example.com",
  "phoneNumber": "+1111111111",
  "createdAt": "2024-01-15T11:00:00Z",
  "updatedAt": "2024-01-15T11:30:00Z"
}
```

---

#### 5. Delete User
```http
DELETE /api/users/{id}
Authorization: Bearer <your_token>
```

**Response (204 No Content)**
- Empty body

---

## ?? Data Models

### User Entity
```csharp
public class User
{
    public int Id { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }
    public required string Email { get; set; }
    public string? PhoneNumber { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}
```

### Validation Rules

| Field | Required | Max Length | Additional Rules |
|-------|----------|------------|------------------|
| FirstName | Yes | 100 | Min 1 character |
| LastName | Yes | 100 | Min 1 character |
| Email | Yes | 255 | Valid email format, Unique |
| PhoneNumber | No | 20 | Valid phone format |

---

## ?? Configuration

### appsettings.json
```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Data Source=usermanagement.db"
  },
  "JwtSettings": {
    "SecretKey": "YourSuperSecretKeyThatIsAtLeast32CharactersLongForHS256Algorithm",
    "Issuer": "UserManagementAPI",
    "Audience": "UserManagementAPIClients",
    "ExpirationMinutes": 60
  },
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "Microsoft": "Warning"
      }
    },
    "WriteTo": [
      { "Name": "Console" },
      { "Name": "File", "Args": { "path": "Logs/log-.txt" } }
    ]
  }
}
```

**Important:** Change the `JwtSettings:SecretKey` in production!

---

## ?? Getting Started

### Prerequisites
- .NET 10 SDK
- SQLite (included)

### Installation

1. **Clone/Download the project**

2. **Restore packages:**
```bash
dotnet restore
```

3. **Run the application:**
```bash
dotnet run
```

4. **Access the API:**
```
https://localhost:5001
```

5. **View API Documentation (Scalar UI):**
```
https://localhost:5001/scalar/v1
```

6. **OpenAPI Specification:**
```
https://localhost:5001/openapi/v1.json
```

### Using the Interactive API Documentation

The easiest way to explore and test the API is through the **Scalar UI**:

1. Navigate to `https://localhost:5001/scalar/v1`
2. Use `/api/auth/register` to create an account and get a token
3. Click the "Authentication" button and paste your token
4. Test all endpoints interactively!

See [Scalar API Documentation Guide](SCALAR_API_DOCUMENTATION.md) for detailed instructions.

---

## ?? Testing with cURL

### 1. Register and Get Token
```bash
curl -X POST https://localhost:5001/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "John",
    "lastName": "Doe",
    "email": "john.doe@example.com",
    "phoneNumber": "+1234567890"
  }'
```

**Save the token from the response.**

### 2. Use Token to Get All Users
```bash
TOKEN="<your_token_here>"

curl https://localhost:5001/api/users \
  -H "Authorization: Bearer $TOKEN"
```

### 3. Create User with Token
```bash
curl -X POST https://localhost:5001/api/users \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "Jane",
    "lastName": "Smith",
    "email": "jane.smith@example.com",
    "phoneNumber": "+9876543210"
  }'
```

### 4. Update User
```bash
curl -X PUT https://localhost:5001/api/users/1 \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "John",
    "lastName": "Doe Updated",
    "email": "john.updated@example.com",
    "phoneNumber": "+9999999999"
  }'
```

### 5. Delete User
```bash
curl -X DELETE https://localhost:5001/api/users/1 \
  -H "Authorization: Bearer $TOKEN"
```

### 6. Test Without Token (Should Fail)
```bash
curl https://localhost:5001/api/users
```

---

## ?? Error Response Format

All errors follow this consistent format:

### Production
```json
{
  "error": "Error message",
  "statusCode": 404,
  "timestamp": "2024-01-15T10:30:45.123Z",
  "requestId": "unique-request-id",
  "path": "GET /api/users/999"
}
```

### Development (includes debugging info)
```json
{
  "error": "Error message",
  "statusCode": 404,
  "details": "Stack trace...",
  "exceptionType": "UserNotFoundException",
  "timestamp": "2024-01-15T10:30:45.123Z",
  "requestId": "unique-request-id",
  "path": "GET /api/users/999"
}
```

---

## ?? Log Files

### Location
```
Logs/log-20240115.txt
```

### Log Format
```
[2024-01-15 10:30:45.123 +00:00] [INF] Token validated successfully | UserId: 1 | Email: john@example.com
[2024-01-15 10:30:45.456 +00:00] [INF] HTTP Request: abc-123... POST https://localhost:5001/api/users
[2024-01-15 10:30:45.789 +00:00] [INF] HTTP Response: abc-123... 201 | Duration: 333ms
```

### Request Correlation
Use the `RequestId` to correlate:
- Token validation logs
- HTTP request logs
- Application logs
- HTTP response logs
- Error logs

---

## ?? Security Features

1. **JWT Authentication**: Token-based authentication with Bearer tokens
2. **Protected Endpoints**: All user endpoints require valid tokens
3. **Token Expiration**: Tokens expire after configured time (default: 60 minutes)
4. **Sensitive Data Redaction**: Authorization headers, cookies, and API keys redacted from logs
5. **Email Normalization**: Emails stored in lowercase for consistency
6. **Input Validation**: Multi-layer validation before processing
7. **Error Message Sanitization**: Stack traces only shown in Development mode
8. **Unique Constraints**: Email addresses must be unique

---

## ?? Best Practices Implemented

1. ? **Separation of Concerns**: Controllers, Services, Data layers
2. ? **Dependency Injection**: All dependencies injected via DI
3. ? **DTOs**: Separate models for API contracts
4. ? **Async/Await**: All database operations are asynchronous
5. ? **Logging**: Comprehensive structured logging with Serilog
6. ? **Error Handling**: Global exception handler with custom exceptions
7. ? **Validation**: Multi-layer validation (DTOs + Service layer)
8. ? **Performance**: AsNoTracking for read operations
9. ? **Documentation**: ProducesResponseType attributes for OpenAPI
10. ? **Security**: JWT token validation and protected endpoints

---

## ?? Middleware Pipeline

The middleware is executed in this order:

```
1. GlobalExceptionHandler    ? Catches all unhandled exceptions
2. HttpLogging               ? Logs HTTP requests and responses
3. TokenValidation           ? Validates JWT tokens
4. HttpsRedirection          ? Redirects to HTTPS
5. Authorization             ? Authorization checks
6. Controllers               ? Route to controllers
```

---

## ?? Additional Documentation

- [**Scalar API Documentation**](SCALAR_API_DOCUMENTATION.md) - **Start here to explore the API!**
- [Middleware Configuration Guide](MIDDLEWARE_CONFIGURATION.md) - Important middleware ordering
- [HTTP Logging Middleware](HTTP_LOGGING_README.md)
- [Global Exception Handler](EXCEPTION_HANDLER_README.md)
- [Token Validation Middleware](TOKEN_VALIDATION_README.md)

---

## ?? Troubleshooting

### Database Not Created
The database is automatically created on startup. Check logs for errors.

### Port Already in Use
Modify `launchSettings.json` to use a different port.

### Logging Not Working
Verify `appsettings.json` Serilog configuration and ensure the `Logs/` directory is writable.

### Token Validation Failing
- Ensure the JWT secret key is at least 32 characters
- Verify the token is included in the Authorization header as `Bearer <token>`
- Check that the token hasn't expired

### All Requests Return 401
- Verify you're including the token in the Authorization header
- Check that you're using `/api/auth/login` or `/api/auth/register` to get a valid token
- Ensure the token hasn't expired (default: 60 minutes)

---

## ?? License
This is a sample project for demonstration purposes.
