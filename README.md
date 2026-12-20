# Inventory API

![CI](https://github.com/yuhancano33-blip/inventory-api/actions/workflows/ci.yml/badge.svg)

An inventory management API built with **ASP.NET Core 8** and **SQL Server**, organized with **Clean Architecture**. It manages products, stock entries and exits, low-stock alerts and a full movement history.

The goal of this project is to show how I separate business rules from frameworks: the domain knows nothing about HTTP or databases, so the rules are easy to test and to change.

## Architecture

```
src/
├── Inventory.Domain          Entities and business rules (no dependencies)
├── Inventory.Application     Use cases, DTOs and ports (interfaces)
├── Inventory.Infrastructure  EF Core + SQL Server, repository, unit of work
└── Inventory.Api             Controllers, error handling, Swagger, health checks
tests/
├── Inventory.UnitTests         Domain rules and use cases with an in-memory fake
└── Inventory.IntegrationTests  Real HTTP calls against a real SQL Server (Testcontainers)
```

Dependencies point inwards: `Api → Infrastructure → Application → Domain`.

### Business rules (in the domain)

- SKUs are unique and normalized (`kb-001` → `KB-001`)
- Stock can never go below zero; an exit larger than the available stock is rejected
- Every stock change is stored as a movement (in/out, quantity, reason, date)
- A product below its minimum stock is flagged as `isBelowMinimum`
- Deleting a product deactivates it, so its history is kept

## Tech stack

- C# / .NET 8, ASP.NET Core Web API
- Entity Framework Core 8 with SQL Server (retry on transient failures)
- RFC 7807 problem details: `404` not found, `409` duplicate SKU, `422` business rule violated
- Swagger / OpenAPI, health check with database probe
- xUnit, `WebApplicationFactory` and **Testcontainers** (SQL Server in Docker during tests)
- Docker Compose (API + SQL Server) and GitHub Actions

## Run it

### With Docker Compose (API + SQL Server)

```bash
docker compose up --build
```

Open `http://localhost:8080/swagger`. The database is created on first start.

### With .NET 8 and your own SQL Server

Set the connection string in `src/Inventory.Api/appsettings.json` (or the `ConnectionStrings__Inventory` environment variable), then:

```bash
dotnet run --project src/Inventory.Api
```

### Tests

```bash
dotnet test tests/Inventory.UnitTests
dotnet test tests/Inventory.IntegrationTests   # requires Docker running
```

## Endpoints

| Method | Route | Description |
|---|---|---|
| GET | `/api/products?search=&lowStock=&page=&pageSize=` | List active products |
| GET | `/api/products/{id}` | Get one product |
| POST | `/api/products` | Create a product (optional initial stock) |
| PUT | `/api/products/{id}` | Update name, price and minimum stock |
| POST | `/api/products/{id}/stock/in` | Register incoming stock |
| POST | `/api/products/{id}/stock/out` | Register outgoing stock |
| GET | `/api/products/{id}/movements` | Stock history |
| DELETE | `/api/products/{id}` | Deactivate a product |
| GET | `/health` | Health check (includes database) |

### Example

```json
POST /api/products
{ "sku": "kb-001", "name": "Mechanical keyboard", "price": 250000, "minimumStock": 5, "initialStock": 12 }

POST /api/products/1/stock/out
{ "quantity": 20, "reason": "Sale" }

422 Unprocessable Entity
{ "title": "Business rule violated", "detail": "Not enough stock for KB-001. Available: 12, requested: 20." }
```

## Author

**Yorlan Marroquín Cano** · .NET Developer · Medellín, Colombia
[LinkedIn](https://www.linkedin.com/in/yorlan-cano) · [GitHub](https://github.com/yuhancano33-blip)
