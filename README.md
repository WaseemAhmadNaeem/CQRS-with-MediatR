# CQRS with MediatR — Project Wiki

A minimal **ASP.NET Core Web API (.NET 10)** that demonstrates the **CQRS pattern** (Command Query Responsibility Segregation) implemented with the **MediatR** library. The domain is a simple *Orders* service, kept deliberately thin so the architecture is the focus rather than business logic.

> **Naming note:** The project/solution is spelled `CRQS`. The pattern it demonstrates is **CQRS**. The letters are transposed in the folder and namespace names only — the implementation is standard CQRS.

---

## Table of Contents

1. [Overview](#overview)
2. [Tech Stack](#tech-stack)
3. [Core Concepts](#core-concepts)
4. [Project Structure](#project-structure)
5. [Request Lifecycle](#request-lifecycle)
6. [Components in Detail](#components-in-detail)
7. [API Reference](#api-reference)
8. [Getting Started](#getting-started)
9. [Design Decisions & Trade-offs](#design-decisions--trade-offs)
10. [Known Limitations](#known-limitations)
11. [Glossary](#glossary)

---

## Overview

This service exposes a small REST API for managing orders (list, get-by-id, create). Instead of putting logic in controllers or a service layer, every operation is modeled as a **message** (a Command, Query, or Notification) that is dispatched through **MediatR** to a dedicated **handler**.

The benefits this demonstrates:

- **Separation of reads and writes** — queries and commands are distinct types with distinct handlers.
- **Thin controllers** — the controller only translates HTTP into messages; it holds no business logic.
- **Single Responsibility** — each handler does exactly one thing.
- **Cross-cutting concerns** — logging is applied to every request via a pipeline behavior, without touching any handler.
- **Decoupled side-effects** — inventory updates happen via a published notification, not a direct call.

---

## Tech Stack

| Component | Version | Purpose |
|-----------|---------|---------|
| .NET | 10.0 | Target framework |
| ASP.NET Core | 10.0 | Web API host |
| MediatR | 14.2.0 | In-process messaging / CQRS dispatch |
| Microsoft.AspNetCore.OpenApi | 10.0.9 | OpenAPI document generation |
| Microsoft.EntityFrameworkCore.InMemory | 10.0.9 | Referenced (see [Known Limitations](#known-limitations)) |

Language features in use: `record` types, nullable reference types (`<Nullable>enable</Nullable>`), and implicit usings (`<ImplicitUsings>enable</ImplicitUsings>`).

---

## Core Concepts

MediatR provides three messaging primitives. This project uses all three:

### 1. Requests — `Send` (one-to-one)
A **Request** (`IRequest<TResponse>`) is dispatched with `ISender.Send(...)`. It is handled by **exactly one** `IRequestHandler` and returns a value. In CQRS terms, a Request is either a **Command** (a write) or a **Query** (a read).

### 2. Notifications — `Publish` (one-to-many)
A **Notification** (`INotification`) is dispatched with `IPublisher.Publish(...)`. It is handled by **zero or more** `INotificationHandler`s and returns nothing. This is publish/subscribe — used here for the "update inventory" side-effect.

### 3. Pipeline Behaviors (middleware)
An `IPipelineBehavior<TRequest, TResponse>` wraps **every** request, forming a pipeline around the handler (like ASP.NET middleware or the decorator pattern). Used here for logging.

| Primitive | Interface | Dispatched by | Handlers | Returns |
|-----------|-----------|---------------|----------|---------|
| Command | `IRequest<T>` | `ISender.Send` | 1 | `T` |
| Query | `IRequest<T>` | `ISender.Send` | 1 | `T` |
| Notification | `INotification` | `IPublisher.Publish` | 0..N | `void` |
| Behavior | `IPipelineBehavior<,>` | (automatic) | wraps all | pass-through |

---

## Project Structure

```
CRQS-with-MediatR/
├── Program.cs                  # App bootstrap + DI registration
├── CRQS.csproj                 # Project file / dependencies
├── CRQS.http                   # Sample HTTP requests
│
├── Controllers/
│   └── OrderController.cs       # REST endpoints; dispatches messages via MediatR
│
├── Commands/                    # ── WRITE side ──
│   └── AddOrderCommand.cs        # IRequest<Order>
│
├── Queries/                     # ── READ side ──
│   ├── GetOrdersQuery.cs         # IRequest<IEnumerable<Order>>
│   └── GetOrderByIdQuery.cs      # IRequest<Order>
│
├── Handlers/                    # One handler per message
│   ├── AddOrderHandler.cs        # IRequestHandler<AddOrderCommand, Order>
│   ├── GetOrdersHandler.cs       # IRequestHandler<GetOrdersQuery, IEnumerable<Order>>
│   ├── GetOrderByIdHandler.cs    # IRequestHandler<GetOrderByIdQuery, Order>
│   └── UpdateInventoryHandler.cs # INotificationHandler<UpdateInventoryNotification>
│
├── Notifications/
│   └── UpdateInventoryNotification.cs  # INotification
│
├── Behaviours/
│   └── LoggingBehavior.cs        # IPipelineBehavior — logs every request
│
├── Models/
│   └── Order.cs                  # Domain model (Id, Address, ItemCount)
│
└── Data/
    └── FakeDataStore.cs          # In-memory data store (stands in for a DB)
```

The folder layout **is** the architecture: `Commands/` and `Queries/` are physically separated, making the CQRS split visible at a glance.

---

## Request Lifecycle

### Read path — `GET /api/Orders/1`

```
HTTP GET /api/Orders/1
      │
      ▼
OrderController.GetOrder(1)
      │  _sender.Send(new GetOrderByIdQuery(1))
      ▼
LoggingBehavior  ── logs "Handling request" ──┐
      │                                        │
      ▼                                        │
GetOrderByIdHandler.Handle(...)                │
      │  _fakeDataStore.GetOrderById(1)        │
      ▼                                        │
FakeDataStore  ── returns Order ──────────────┘
      │
      ▼  LoggingBehavior logs "Handled request ... with response"
Order returned to client as JSON
```

### Write path — `POST /api/Orders`

```
HTTP POST /api/Orders  { id, address, itemCount }
      │
      ▼
OrderController.CreateOrder(order)
      │
      ├─ 1. _sender.Send(new AddOrderCommand(order))
      │        └─▶ LoggingBehavior ─▶ AddOrderHandler ─▶ FakeDataStore.AddOrder(...)
      │            returns the created Order
      │
      └─ 2. _publisher.Publish(new UpdateInventoryNotification(createdOrder))
               └─▶ UpdateInventoryHandler ─▶ FakeDataStore.UpdateInventoryAsync(...)
                   (decrements ItemCount)
      │
      ▼
Created Order returned to client as JSON
```

Note the two distinct dispatches: **`Send`** performs the write and returns the order; **`Publish`** fires the inventory side-effect independently.

---

## Components in Detail

### `Program.cs` — Bootstrap & Dependency Injection

```csharp
builder.Services.AddMediatR(cfg => cfg.RegisterServicesFromAssembly(typeof(Program).Assembly));
builder.Services.AddSingleton<CRQS.Data.FakeDataStore>();
builder.Services.AddSingleton(typeof(IPipelineBehavior<,>), typeof(CRQS.Behaviours.LoggingBehavior<,>));
```

- `AddMediatR(...)` scans the assembly and **auto-registers every handler** (`IRequestHandler`, `INotificationHandler`). No manual registration per handler.
- `FakeDataStore` is a **singleton** so its in-memory list persists across requests (a real app would use a scoped DbContext).
- `LoggingBehavior` is registered as an **open generic** (`IPipelineBehavior<,>`), so it applies to requests of any type.

### `OrderController.cs` — Thin HTTP Adapter

Injects `ISender` (for requests) and `IPublisher` (for notifications). Each endpoint builds a message and dispatches it. There is **no business logic** here — that is the entire point.

### Commands & Queries — The Messages

```csharp
public record AddOrderCommand(Order Order) : IRequest<Order>;           // write
public record GetOrdersQuery : IRequest<IEnumerable<Order>>;            // read (all)
public record GetOrderByIdQuery(int Id) : IRequest<Models.Order>;       // read (one)
```

Immutable `record` types — messages are data, not behavior.

### Handlers — The Logic

Each handler is a single class implementing `IRequestHandler<TRequest, TResponse>`, injected with `FakeDataStore`, doing exactly one operation. Example:

```csharp
public class AddOrderHandler : IRequestHandler<AddOrderCommand, Order>
{
    private readonly FakeDataStore _fakeDataStore;
    public AddOrderHandler(FakeDataStore fakeDataStore) => _fakeDataStore = fakeDataStore;

    public async Task<Order> Handle(AddOrderCommand request, CancellationToken cancellationToken)
    {
        _fakeDataStore.AddOrder(request.Order);
        return request.Order;
    }
}
```

### `UpdateInventoryNotification` & Handler — Side-Effects via Pub/Sub

```csharp
public record UpdateInventoryNotification(Order Order) : INotification;
```

Published after an order is created. `UpdateInventoryHandler` reacts to it and decrements the item count. Because it is a notification, more subscribers (e.g. email confirmation, audit log) could be added **without changing the controller**.

### `LoggingBehavior.cs` — Cross-Cutting Concern

```csharp
public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
{
    _logger.LogInformation("Handling request: {Request}", request);
    var response = await next();     // invoke the next behavior or the handler
    _logger.LogInformation("Handled request: {Request} with response: {Response}", request, response);
    return response;
}
```

Wraps every request with before/after logging. Adding validation, caching, or timing later means adding another behavior — no handler changes.

### `FakeDataStore.cs` — In-Memory Persistence

An in-memory `List<Order>` seeded with three orders, exposing CRUD + `UpdateInventoryAsync`. Stands in for a database so the demo runs with no external dependencies.

---

## API Reference

Base path: `/api/Orders`

### List all orders
```
GET /api/Orders
```
**200 OK** → `Order[]`

### Get order by ID
```
GET /api/Orders/{id}
```
**200 OK** → `Order` &nbsp;|&nbsp; throws if the id does not exist (see [Known Limitations](#known-limitations))

### Create an order
```
POST /api/Orders
Content-Type: application/json

{ "id": 4, "address": "1 Melno Park", "itemCount": 6 }
```
**200 OK** → the created `Order`. Also triggers the inventory-update notification.

### `Order` model
```json
{ "id": 4, "address": "1 Melno Park", "itemCount": 6 }
```

Ready-to-run examples are in [`CRQS.http`](./CRQS.http).

---

## Getting Started

### Prerequisites
- [.NET 10 SDK](https://dotnet.microsoft.com/download)

### Run
```bash
dotnet restore
dotnet run
```

The API starts on the port configured in `Properties/launchSettings.json` (the sample requests assume `http://localhost:5004`). In Development, the OpenAPI document is served at `/openapi/v1.json`.

### Try it
Use the [`CRQS.http`](./CRQS.http) file (VS Code REST Client / Visual Studio) or curl:

```bash
curl http://localhost:5004/api/Orders
curl http://localhost:5004/api/Orders/1
curl -X POST http://localhost:5004/api/Orders \
  -H "Content-Type: application/json" \
  -d '{"id":4,"address":"1 Melno Park","itemCount":6}'
```

---

## Design Decisions & Trade-offs

| Decision | Rationale | Trade-off |
|----------|-----------|-----------|
| **MediatR for dispatch** | Decouples controllers from handlers; enforces single-responsibility | Adds a layer of indirection; more files per feature |
| **CQRS folder split** | Reads and writes evolve independently; intent is explicit | Overkill for trivial CRUD |
| **Pipeline behavior for logging** | Cross-cutting concerns stay out of handlers | Behaviors run on *every* request — watch performance |
| **Notification for inventory** | Side-effects are decoupled and extensible | Fire-and-forget: no built-in transaction with the command |
| **In-memory `FakeDataStore`** | Zero setup; demo runs anywhere | Not persistent, not thread-safe, not production-ready |

---

## Known Limitations

These are intentional simplifications for a demo. In a production system you would address:

1. **`CRQS` vs `CQRS` naming** — the namespace/folder transposes the letters.
2. **`GetOrderById` uses `.Single()`** — throws (HTTP 500) for a missing id instead of returning **404 Not Found**.
3. **`async` handlers without real awaits** — several handlers wrap synchronous work in `Task.FromResult`, producing compiler warnings.
4. **Unused dependency** — `Microsoft.EntityFrameworkCore.InMemory` is referenced but never used; `FakeDataStore` is a plain list. I will implement that as well
5. **Singleton mutable store is not thread-safe** — concurrent writes to the shared `List<Order>` could corrupt state.
6. **No input validation** — a `FluentValidation` pipeline behavior would be the idiomatic addition.
7. **No error handling / no `ProblemDetails`** — exceptions surface as raw 500s.
8. **No tests** — handlers are trivially unit-testable; none are included.
9. **Command/notification are not transactional** — if the inventory notification failed, the created order would remain.

---

## Glossary

- **CQRS** — Command Query Responsibility Segregation. Separates operations that *change* state (commands) from operations that *read* state (queries), often with different models for each.
- **Command** — a message that changes state; returns little or nothing.
- **Query** — a message that reads state; has no side-effects.
- **Notification** — a message broadcast to any number of subscribers; fire-and-forget.
- **Handler** — the class that processes a specific message.
- **Pipeline Behavior** — middleware that wraps request handling (logging, validation, caching, timing).
- **MediatR** — an in-process mediator library that routes messages to handlers, removing direct dependencies between senders and handlers.
- **`ISender` / `IPublisher`** — MediatR's dispatch interfaces for requests and notifications respectively.
