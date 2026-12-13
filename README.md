# Inventory Management API

![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![C%23](https://img.shields.io/badge/C%23-Programming-239120)
![SQLite](https://img.shields.io/badge/Database-SQLite-003B57)
![REST API](https://img.shields.io/badge/API-REST-009688)
![JWT](https://img.shields.io/badge/Authentication-JWT-orange)
![Swagger](https://img.shields.io/badge/Documentation-Swagger-85EA2D)

## Overview

Inventory Management API is a RESTful backend application
designed to manage products, categories, warehouse inventory,
and stock movements.

Built with ASP.NET Core, Entity Framework Core, and SQLite,
the project demonstrates backend development, relational
database design, authentication, authorization, business
logic, and REST API documentation.

## Key Features

- Product and category management
- Stock-in and stock-out operations
- Stock movement history
- Automatic low-stock detection
- Unique SKU validation
- Product search and advanced filtering
- Sorting and pagination
- JWT-based authentication
- Admin and Staff user roles
- Secure password hashing with ASP.NET Core Identity
- Transaction-based stock management
- Database integrity constraints
- Global exception handling
- Interactive Swagger UI documentation

## Technology Stack

| Technology | Purpose |
|---|---|
| C# | Backend programming |
| .NET 10 | Application framework |
| ASP.NET Core Web API | REST API development |
| Entity Framework Core | Object-relational mapping |
| SQLite | Relational database |
| ASP.NET Core Identity | User and role management |
| JWT | Authentication |
| Swagger / OpenAPI | API documentation |
| PowerShell | API smoke and functional testing |
| Git | Version control |

## Project Structure

```text
InventoryApi/
├── Controllers/    # REST API endpoints
├── Data/           # Database context and identity seeding
├── DTOs/           # Request and response objects
├── Interfaces/     # Service contracts
├── Migrations/     # Database migrations
├── Models/         # Database entities
├── OpenApi/        # API documentation configuration
├── Services/       # Business logic and JWT generation
├── Program.cs     # Application configuration
└── appsettings.json
```

## Architecture

The application separates HTTP request handling, data
transfer objects, business logic, and database access.

```mermaid
flowchart TD
    A[Client / Swagger UI] --> B[JWT Authentication]
    B --> C[API Controllers]
    C --> D[Stock and Authentication Services]
    C --> E[Entity Framework Core]
    D --> E
    E --> F[(SQLite Database)]
```

## Database Design

```mermaid
erDiagram
    Categories ||--o{ Products : contains
    Products ||--o{ StockMovements : records

    Categories {
        int Id PK
        string Name UK
        string Description
        datetime CreatedAt
    }

    Products {
        int Id PK
        string Name
        string SKU UK
        string Description
        int UnitPriceInCents
        int StockQuantity
        int MinimumStockLevel
        bool IsActive
        int CategoryId FK
    }

    StockMovements {
        int Id PK
        int ProductId FK
        string Type
        int Quantity
        int PreviousStock
        int NewStock
        string Note
        datetime CreatedAt
    }
```

ASP.NET Core Identity manages additional user,
role, claim, login, and token tables.

## API Endpoints

### Authentication

| Method | Endpoint | Access |
|---|---|---|
| POST | /api/auth/login | Public |
| POST | /api/auth/register | Admin |

### Categories

| Method | Endpoint | Access |
|---|---|---|
| GET | /api/categories | Admin, Staff |
| GET | /api/categories/{id} | Admin, Staff |
| POST | /api/categories | Admin |
| PUT | /api/categories/{id} | Admin |
| DELETE | /api/categories/{id} | Admin |

### Products

| Method | Endpoint | Access |
|---|---|---|
| GET | /api/products | Admin, Staff |
| GET | /api/products/{id} | Admin, Staff |
| GET | /api/products/low-stock | Admin, Staff |
| POST | /api/products | Admin |
| PUT | /api/products/{id} | Admin |
| DELETE | /api/products/{id} | Admin |

### Stock Management

| Method | Endpoint | Access |
|---|---|---|
| POST | /api/stock/in | Admin, Staff |
| POST | /api/stock/out | Admin, Staff |
| GET | /api/stock/movements | Admin, Staff |
| GET | /api/stock/movements/{productId} | Admin, Staff |

## Search, Filtering and Pagination

The products endpoint supports multiple query parameters
that can be combined in a single request.

| Parameter | Description |
|---|---|
| search | Search product names, SKUs, descriptions, and categories |
| categoryId | Filter by category |
| minPrice | Minimum price in cents |
| maxPrice | Maximum price in cents |
| isActive | Filter by active status |
| lowStock | Filter by low-stock status |
| sortBy | Sort by name, price, stock, or date |
| descending | Enable descending sorting |
| page | Page number |
| pageSize | Results per page, maximum 100 |

Example request:

```http
GET /api/products?search=keyboard&isActive=true&sortBy=price&page=1&pageSize=10
```

Example response:

```json
{
  "items": [
    {
      "id": 1,
      "name": "Mechanical Keyboard",
      "sku": "DEMO-KB-001",
      "unitPriceInCents": 6999,
      "stockQuantity": 45,
      "minimumStockLevel": 10,
      "isLowStock": false,
      "isActive": true,
      "categoryName": "Electronics"
    }
  ],
  "page": 1,
  "pageSize": 10,
  "totalCount": 1,
  "totalPages": 1,
  "hasPreviousPage": false,
  "hasNextPage": false
}
```

The example response is abbreviated for readability.

## Stock Management

Stock changes are handled through dedicated endpoints
rather than direct product updates.

Example stock-in request:

```json
{
  "productId": 1,
  "quantity": 50,
  "note": "Warehouse delivery"
}
```

Example response:

```json
{
  "id": 1,
  "productId": 1,
  "productName": "Mechanical Keyboard",
  "type": "In",
  "quantity": 50,
  "previousStock": 0,
  "newStock": 50,
  "note": "Warehouse delivery"
}
```

Each successful stock operation records the previous
quantity, new quantity, movement type, and timestamp.

### Business Rules

- Stock quantities cannot become negative.
- Stock movements require a positive quantity.
- Inactive products cannot receive stock movements.
- Duplicate SKUs are rejected.
- Products must reference an existing category.
- Categories containing products cannot be deleted.
- Products with stock or movement history cannot be deleted.
- Stock updates and movement records are committed together.
- Product prices are stored as integer cents.

## Authentication and Authorization

The API uses JWT Bearer authentication and role-based
authorization.

| Permission | Admin | Staff |
|---|---|---|
| View products | Yes | Yes |
| Manage products | Yes | No |
| View categories | Yes | Yes |
| Manage categories | Yes | No |
| Manage stock | Yes | Yes |
| View stock history | Yes | Yes |
| Create staff accounts | Yes | No |

Access tokens expire after 60 minutes.

Protected requests require the following HTTP header:

```http
Authorization: Bearer YOUR_ACCESS_TOKEN
```

## Testing

The application has been tested locally using PowerShell
and Swagger UI.

Verified scenarios include:

- Valid and invalid authentication tokens
- Unauthorized API access
- Product and category CRUD operations
- Negative product price validation
- Duplicate SKU prevention
- Invalid category validation
- Category and product deletion protection
- Insufficient stock prevention
- Inactive product protection
- Search, filtering, sorting, and pagination
- Basic concurrent stock withdrawal testing

During a concurrent withdrawal test, two requests attempted
to withdraw the same available stock. One request succeeded
with HTTP 200, while the other was rejected with HTTP 409.
The remaining stock was correctly recorded as zero.

A comprehensive set of 14 HTTP status-code checks also
passed during local functional testing.

## Security

- Passwords are hashed using ASP.NET Core Identity.
- JWT signing keys are stored outside the source code.
- Local development uses HTTPS.
- Access to protected endpoints requires authentication.
- Administrative operations require the Admin role.
- Unexpected errors are handled centrally.
- Local databases and secrets are excluded from Git.

## Getting Started

### Prerequisites

- .NET 10 SDK
- Git
- PowerShell
- A trusted ASP.NET Core development certificate

### 1. Open the Project

Download or clone this repository and open a terminal
in the project directory containing InventoryApi.csproj.

### 2. Restore Dependencies

```powershell
dotnet restore
```

### 3. Install Entity Framework Core CLI

If the EF Core CLI is not already installed:

```powershell
dotnet tool install --global dotnet-ef --version 10.0.16
```

### 4. Configure Development Secrets

Enable the development environment:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
```

Initialize User Secrets if necessary:

```powershell
dotnet user-secrets init
```

Generate a random JWT signing key and configure
the initial administrator account:

```powershell
$bytes = New-Object byte[] 32
$rng = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$rng.GetBytes($bytes)
$rng.Dispose()

$jwtKey = [Convert]::ToBase64String($bytes)

$securePassword = Read-Host "Create admin password" -AsSecureString
$password = [System.Net.NetworkCredential]::new("", $securePassword).Password

@{
    "Jwt:Key" = $jwtKey
    "Admin:Email" = "admin@inventory.example"
    "Admin:Password" = $password
} | ConvertTo-Json -Compress | dotnet user-secrets set

Remove-Variable jwtKey, password, securePassword, bytes
```

The administrator password must contain at least
12 characters, including uppercase and lowercase
letters, a number, and a special character.

User Secrets are intended for local development only.
Do not commit real credentials or signing keys.

Configure these secrets before starting the application
for the first time. Changing the configured password
does not reset an existing administrator account.

### 5. Initialize the Database

Apply the included Entity Framework Core migrations:

```powershell
dotnet ef database update
```

The SQLite database will be created automatically.

### 6. Configure HTTPS

Trust the ASP.NET Core development certificate:

```powershell
dotnet dev-certs https --trust
```

### 7. Run the Application

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"

dotnet run --no-launch-profile -- --urls "https://localhost:7214"
```

### 8. Open Swagger UI

Open the following address in your browser:

https://localhost:7214/swagger

The administrator account is created automatically
when the application starts in the development environment.

### 9. Authenticate

Execute the following endpoint in Swagger:

```http
POST /api/auth/login
```

Request body:

```json
{
  "email": "admin@inventory.example",
  "password": "YOUR_ADMIN_PASSWORD"
}
```

Copy the returned access token, click the Authorize
button in Swagger, and paste the token into the Bearer
authentication field.

### 10. Generate Demo Data

Keep the application running and open a second
PowerShell terminal in the project directory.

Run:

```powershell
.\Scripts\Seed-DemoData.ps1
```

Enter the configured administrator password when prompted.

The script creates three sample categories, six products,
and their initial stock movements through the API.

Existing demo products are skipped without modifying
their stock quantities.

### Demo Inventory

| Product | Category | Price (USD) | Stock |
|---|---|---:|---:|
| Mechanical Keyboard | Electronics | 69.99 | 45 |
| 27-inch Monitor | Electronics | 149.99 | 20 |
| Notebook | Office Supplies | 4.99 | 120 |
| Desk Organizer | Office Supplies | 24.99 | 3 |
| USB-C Cable | Accessories | 19.99 | 2 |
| Laptop Sleeve | Accessories | 39.99 | 0 |

Laptop Sleeve is intentionally inactive to demonstrate
product status filtering and stock movement restrictions.

## Project Status

This project is a functional backend portfolio application.

Production deployment, token revocation, distributed
scaling, and extensive load testing are outside its
current scope.

## Author

**Emre Türk**

Computer Engineering Student

Sakarya University

GitHub: [emreturk1](https://github.com/emreturk1)

---

Developed as a backend portfolio project demonstrating
REST API development, database management, authentication,
and inventory business logic.