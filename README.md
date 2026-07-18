# Inventory Module

Production-style inventory service for a multi-warehouse ERP (.NET 9, Clean Architecture, EF Core, SQL Server, SignalR).

## Business problems → approach

| Problem | Approach |
|---|---|
| **1. Track supplier/source of sold stock** | Each purchase creates a `StockBatch`. Sales deduct **FIFO** (oldest `ReceivedDate` first) and write `StockTransaction` rows linked to the batch + `SupplierId`. |
| **2. Concurrent sales / no negative stock** | DB transaction + **optimistic concurrency** via `StockBatch.RowVersion`. On conflict → `409`. Available qty is checked before deducting. |
| **3. Transfers between warehouses** | Two-step workflow, each step in its own DB transaction: `Initiate` (debit source → `InTransit`) then `Receive` (new destination batch → `Received`). Mid-step failure rolls back that step only; state stays consistent (`InTransit` until received). |
| **4. Real-time low stock** | After a sale, if remaining qty **≤ `LowStockThreshold`**, broadcast SignalR `LowStockWarning`. |
| **5. Reporting** | `GET /api/reports/inventory` and `/sales-by-supplier` with filters, `AsNoTracking()`, and indexes (below). |

## Architecture

```
API (Controllers) → Application (Services) → Infrastructure (EF / Repositories) → SQL Server
```

| Layer | Responsibility |
|---|---|
| **Domain** | Entities, enums, exceptions, domain events |
| **Application** | DTOs, FluentValidation, services (`IStockService`, `ITransferService`, `IReportService`, `ICatalogService`), repository interfaces + `IUnitOfWork` |
| **Infrastructure** | EF Core `DbContext`, repository implementations, audit/soft-delete interceptor, SignalR notifier, seed/migrations |
| **API** | Controllers, JWT auth, `ApiResponse` wrapper, exception middleware, Swagger, static UIs |

**Not used:** CQRS / MediatR — classic service layer for simplicity.

**Trade-offs:** Optimistic locking is simple; under high contention clients retry. Transfers are explicit two-step so operations can confirm arrival (real warehouse practice).

## Assumptions

- Soft delete + audit on entities (`CreatedAt/By`, `LastModifiedAt/By`, `IsDeleted`).
- FIFO for stock attribution (not FEFO/LIFO).
- Transfer receive creates **one** destination batch using weighted average unit cost captured at initiate.
- Audit user comes from JWT identity when authenticated; otherwise `system`.
- Demo users live in `appsettings.json` (not a full user store).

## Indexes

| Index | Why |
|---|---|
| `StockBatch (ProductId, WarehouseId, RemainingQuantity)` | FIFO sell + availability |
| `StockBatch (SupplierId, ReceivedDate)` | Remaining stock from a supplier/shipment |
| `StockTransaction (CreatedAt, SupplierId)` | Sales-by-supplier reports |
| `StockTransaction (ProductId, Type, CreatedAt)` | Product sales history |
| `Product.Sku` unique / `Product.Category` | Lookup + category filter |

## How to run (for reviewers)

### Recommended: full stack with Docker Compose

Requires **Docker Desktop**. From the repo root:

```bash
docker compose up --build
```

Wait until SQL is healthy and the API starts (first run may take a few minutes while images download).

Then open:

| UI | URL |
|---|---|
| Swagger | http://localhost:8080/swagger |
| SignalR low-stock page | http://localhost:8080/ |
| Log management | http://localhost:8080/logs |

Login: `admin` / `Admin@123`

Stop:

```bash
docker compose down
```

> Compose starts **SQL Server** + **API** together. The API connection string is injected via environment variables (no manual config needed).

### Alternative: API on host + SQL in Docker

```bash
docker compose up -d sqlserver
```

Set `Inventory.API/appsettings.json` → `DefaultConnection` to:

```text
Server=localhost,1433;Database=InventoryDb;User Id=sa;Password=Your_strong_Password123;TrustServerCertificate=True;
```

Then:

```bash
dotnet run --project Inventory.API
```

URLs use port **5146** (see `launchSettings.json`).

### Alternative: local SQL Server (Windows auth)

Keep the default connection string in `appsettings.json`:

```text
Server=.;Database=InventoryDb;Trusted_Connection=True;TrustServerCertificate=True;
```

```bash
dotnet run --project Inventory.API
```

## Auth (JWT)

Business endpoints require `Authorization: Bearer {token}`. Login is anonymous.

```http
POST /api/auth/login
Content-Type: application/json

{ "username": "admin", "password": "Admin@123" }
```

Demo users:

| Username | Password | Role |
|---|---|---|
| `admin` | `Admin@123` | Admin |
| `staff` | `Staff@123` | User |

In Swagger: **Authorize** → paste the token (with or without the `Bearer ` prefix depending on UI; scheme is HTTP Bearer).

## API response shape

All endpoints return a unified JSON envelope:

```json
{
  "success": true,
  "message": "Sale completed",
  "statusCode": 200,
  "data": { }
}
```

Errors use the same shape with `success: false` and optional `errors[]`.

## Endpoints

| Method | Path | Notes |
|---|---|---|
| `POST` | `/api/auth/login` | Get JWT |
| `GET` | `/api/catalog/products` | |
| `GET` | `/api/catalog/warehouses` | |
| `GET` | `/api/catalog/suppliers` | |
| `POST` | `/api/stock/receive` | Create purchase batch |
| `POST` | `/api/stock/sell` | FIFO sell + low-stock alert |
| `POST` | `/api/transfers/initiate` | Debit source → `InTransit` |
| `POST` | `/api/transfers/{id}/receive` | Credit destination → `Received` |
| `GET` | `/api/reports/inventory` | Filters: warehouse, supplier, category, dates |
| `GET` | `/api/reports/sales-by-supplier` | “How much of X came from Y?” |
| `POST` | `/api/alerts/test` | Send a test SignalR low-stock message |
| `GET` | `/api/logs` | Buffered application logs |
| `DELETE` | `/api/logs` | Clear log buffer |

SignalR hub: `/hubs/notifications` (JWT via `?access_token=`).

## Quick manual test checklist

1. Login → Authorize in Swagger  
2. Catalog + inventory report (see two batches / suppliers)  
3. Sell across FIFO boundary → check `sales-by-supplier`  
4. Transfer initiate → receive → verify both warehouses  
5. Open `/` → Login & Connect → `POST /api/alerts/test` (or sell until qty ≤ 10)  
6. Open `/logs` → Login → browse/filter logs  
7. `dotnet test`

## Tests

```bash
dotnet test
```

- FIFO attribution across batches  
- Concurrent double-sell on qty = 1 → one success, one failure, never negative stock  

## Submission checklist

1. Push this repo to a **public GitHub** repository  
2. Share the repo link  
3. In the README (or email), tell them they can run:

```bash
docker compose up --build
```

→ http://localhost:8080/swagger  

4. Mention demo login: `admin` / `Admin@123`  
5. Optionally mention `dotnet test` for automated concurrency/FIFO tests  

Seed data is applied automatically on API startup (migrations + demo product/batches).
