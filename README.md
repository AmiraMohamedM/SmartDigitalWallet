# Smart Digital Wallet API

A digital wallet backend built with ASP.NET Core 9, following Clean Architecture.
Users can register, verify their email, recharge their wallet, and transfer money
to other users safely — with database transactions, optimistic concurrency, and
idempotency handling built in from the start.

> **Status: Phase 1 in progress** — Authentication, Wallet, Recharge, Transfer.
> QR Payment, Notifications, Cashback, Refunds, and Admin features come in later phases.

## Architecture

```
Wallet.Domain          -> Entities, enums. No dependencies on anything else.
Wallet.Application     -> Interfaces, DTOs, business logic, validators.
Wallet.Infrastructure  -> EF Core, Identity, JWT, Email, concrete service implementations.
Wallet.API             -> Controllers, middleware, composition root (Program.cs).
```

## Tech Stack

- ASP.NET Core 9 Web API
- Entity Framework Core 9 + SQL Server
- ASP.NET Identity + JWT (access + refresh tokens)
- FluentValidation
- Serilog (console + rolling file)
- Swagger / OpenAPI

## Getting Started

### Prerequisites
- .NET 9 SDK
- SQL Server (LocalDB is fine for development)

### 1. Restore & build
```bash
dotnet restore
dotnet build
```

### 2. Configure secrets
Update `Wallet.API/appsettings.Development.json` with your own JWT secret and
connection string. For email (registration/reset flows), either:
- Set up a free [Mailtrap](https://mailtrap.io) sandbox and fill in `SmtpSettings`, or
- Ignore email errors during early development — they're logged, not thrown.

### 3. Apply migrations
```bash
cd Wallet.Infrastructure
dotnet ef migrations add InitialCreate --startup-project ../Wallet.API
dotnet ef database update --startup-project ../Wallet.API
```

### 4. Run the API
```bash
cd Wallet.API
dotnet run
```
Swagger UI opens automatically at `https://localhost:5001/swagger`.

## Key Design Decisions

- **Optimistic concurrency**: `Wallets.RowVersion` (SQL `rowversion`) means two
  simultaneous transfers from the same wallet can't silently corrupt the balance.
  `WalletService` retries automatically on conflict.
- **Idempotency**: every recharge/transfer requires a client-supplied
  `IdempotencyKey`. Resubmitting the same key returns the original result instead
  of double-charging.
- **Atomicity**: transfers wrap the debit, credit, and transaction record in a
  single database transaction — commit or nothing happens.
- **Wallet creation**: every user gets a wallet in the same operation as
  registration, so no user can end up without one.

## API Overview

| Area | Endpoints |
|---|---|
| Auth | `POST /api/auth/register`, `login`, `refresh-token`, `logout`, `verify-email`, `forgot-password`, `reset-password`, `change-password` |
| Wallet | `GET /api/wallet`, `GET /api/wallet/balance`, `POST /api/wallet/recharge`, `POST /api/wallet/transfer`, `GET /api/wallet/history` |

Full request/response schemas are in Swagger once the API is running.

## Roadmap

- [x] Phase 1: Auth + Wallet + Recharge + Transfer
- [ ] Phase 2: QR Payment + Notifications (SignalR)
- [ ] Phase 3: Cashback + Refunds + Admin Dashboard
- [ ] Phase 4: Redis + Hangfire + Docker + Deployment
