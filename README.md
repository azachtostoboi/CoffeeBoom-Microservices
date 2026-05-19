# CoffeeBoom Microservices Project

CoffeeBoom is my final ASP.NET project. It is a backend system for a small coffee shop.

The project shows how several microservices can work together with API Gateway, PostgreSQL, Redis, RabbitMQ and Docker.

## Technologies

- C#
- ASP.NET Core Web API
- Entity Framework Core
- PostgreSQL
- Redis
- RabbitMQ
- Docker
- Docker Compose
- YARP Reverse Proxy
- JWT Authentication
- Swagger

## Services

The project has these main services:

- ApiGateway
- CatalogService
- OrderingService
- IdentityService
- Frontend

Also, Docker Compose starts:

- PostgreSQL
- Redis
- RabbitMQ

## ApiGateway

ApiGateway is the single entry point of the system.

Gateway URL:

```text
http://localhost:5220
```

Gateway Swagger:

```text
http://localhost:5220/swagger
```

Routes:

```text
/catalog -> CatalogService
/orders  -> OrderingService
/auth    -> IdentityService
```

The Gateway Swagger page documents the public demo API that goes through YARP:

```text
GET    /catalog
POST   /catalog
GET    /catalog/{id}
PUT    /catalog/{id}
DELETE /catalog/{id}

GET    /orders
POST   /orders
GET    /orders/{id}

POST   /auth/register
POST   /auth/login
GET    /auth/profile
GET    /auth/admin-only
```

## Frontend

The frontend is a pragmatic Next.js console for the exam demo.

Frontend URL:

```text
http://localhost:3000
```

It demonstrates:

- Catalog list, filters and product creation
- Order creation with stock validation
- JWT register/login flow
- Protected profile and Admin endpoint checks
- Microservices interaction overview

## CatalogService

CatalogService is responsible for products and stock.

It supports:

- get all products
- get product by id
- create product
- update product
- delete product
- cache products in Redis
- update product stock after order event

Swagger:

```text
http://localhost:5100/swagger
```

Main endpoints:

```text
GET    /api/Product
GET    /api/Product/{id}
POST   /api/Product
PUT    /api/Product/{id}
DELETE /api/Product/{id}
```

## OrderingService

OrderingService is responsible for customer orders.

It supports:

- get all orders
- get order by id
- create order
- calculate total amount
- use bonus points
- calculate earned bonus points
- validate product existence and stock through CatalogService before saving an order
- publish OrderCreatedEvent to RabbitMQ

Swagger:

```text
http://localhost:5264/swagger
```

Main endpoints:

```text
GET  /api/Order
GET  /api/Order/{id}
POST /api/Order
```

## IdentityService

IdentityService is responsible for users and authentication.

It supports:

- user registration
- user login
- PBKDF2 password hashing
- JWT token generation
- user profile endpoint
- admin-only endpoint
- role-based authorization

Swagger:

```text
http://localhost:5003/swagger
```

Main endpoints:

```text
POST /api/Auth/register
POST /api/Auth/login
GET  /api/Auth/profile
GET  /api/Auth/admin-only
```

## PostgreSQL

PostgreSQL is used as the main database.

It stores:

- products
- orders
- order items
- users

The compose stack creates separate service databases:

```text
coffeeboom_catalog
coffeeboom_ordering
coffeeboom_identity
```

Each service applies EF Core migrations on startup.

## Redis

Redis is used in CatalogService for product caching.

Cache key:

```text
catalog:products
```

How it works:

1. CatalogService first checks Redis when product list is requested.
2. If Redis has data, products are returned from cache.
3. If Redis is empty, products are loaded from PostgreSQL.
4. Products are saved to Redis for 5 minutes.
5. After create, update, delete or stock update, cache is cleared.

## RabbitMQ

RabbitMQ is used for communication between OrderingService and CatalogService.

Flow:

1. User creates an order in OrderingService.
2. OrderingService saves the order in PostgreSQL.
3. OrderingService publishes OrderCreatedEvent to RabbitMQ.
4. CatalogService receives this event.
5. CatalogService decreases product stock.
6. CatalogService clears Redis cache.

Exchange:

```text
orders.exchange
```

Queue:

```text
catalog.order-created.queue
```

RabbitMQ UI:

```text
http://localhost:15672
```

Login:

```text
guest
```

Password:

```text
guest
```

## Docker

Run the whole project:

```bash
docker compose up --build
```

This command starts:

- PostgreSQL
- Redis
- RabbitMQ
- ApiGateway
- CatalogService
- OrderingService
- IdentityService
- Frontend

## Ports

| Service | Port |
|---|---|
| ApiGateway | 5220 |
| CatalogService | 5100 |
| OrderingService | 5264 |
| IdentityService | 5003 |
| PostgreSQL | 5432 |
| Redis | 6379 |
| RabbitMQ | 5672 |
| RabbitMQ UI | 15672 |
| Frontend | 3000 |

## How to Run

1. Start Docker Desktop.
2. Open terminal in the project folder.
3. Run:

```bash
docker compose up --build
```

4. Open Gateway:

```text
http://localhost:5220
```

5. Open Frontend:

```text
http://localhost:3000
```

6. Open Swagger pages:

```text
http://localhost:5100/swagger
http://localhost:5264/swagger
http://localhost:5003/swagger
```

## Demo Scenario

### 1. Check products

Open:

```text
http://localhost:5220/catalog
```

Example:

```json
[
  {
    "id": 1,
    "name": "Cappuccino",
    "category": "Coffee",
    "price": 1300,
    "stock": 40
  },
  {
    "id": 2,
    "name": "Americano",
    "category": "Coffee",
    "price": 1000,
    "stock": 30
  }
]
```

### 2. Create order

Open:

```text
http://localhost:5264/swagger
```

Use endpoint:

```text
POST /api/Order
```

Example request:

```json
{
  "customerName": "Mukha",
  "orderType": "Takeaway",
  "tableNumber": null,
  "usedBonusPoints": 0,
  "items": [
    {
      "productId": 1,
      "productName": "Cappuccino",
      "unitPrice": 1300,
      "quantity": 2
    }
  ]
}
```

### 3. Check stock again

Open again:

```text
http://localhost:5220/catalog
```

If Cappuccino stock was 40, after order it becomes 38.

This shows that RabbitMQ event communication works correctly.

## Authentication Demo

Open:

```text
http://localhost:5003/swagger
```

Register example:

```json
{
  "fullName": "Mukha Admin",
  "email": "admin@coffeeboom.kz",
  "password": "12345",
  "role": "Admin"
}
```

Login example:

```json
{
  "email": "admin@coffeeboom.kz",
  "password": "12345"
}
```

After login, IdentityService returns JWT token.

Passwords are stored as PBKDF2 hashes. The registration response returns public user data only.

## Short Architecture Explanation

I separated the system into different services because each service has its own responsibility.

CatalogService works with products.  
OrderingService works with orders.  
IdentityService works with users and tokens.  
ApiGateway connects all services through one entry point.

Redis is used for caching products.  
RabbitMQ is used for asynchronous communication.  
PostgreSQL is used for storing data.  
Docker Compose is used to run the full system.

## Defense Summary

CoffeeBoom is a microservice backend system for a coffee shop.

The main process is order creation. When a user creates an order, OrderingService saves it and sends OrderCreatedEvent to RabbitMQ. CatalogService receives this event, decreases product stock and clears Redis cache.

## Unit Tests and Code Coverage

I added unit tests using xUnit and Moq.

The tests check the main business logic of OrderingService, CatalogService and IdentityService:

- successful order creation
- total amount calculation
- bonus point discount
- empty order validation
- invalid order type validation
- DineIn order validation without table number
- missing product validation
- insufficient stock validation
- Catalog stock update behavior
- password hashing
- JWT login service behavior

For tests I used EF Core InMemory database.  
RabbitMQ publisher is mocked with Moq, because unit tests should not depend on real RabbitMQ.

Run tests:

```bash
dotnet test CoffeeBoom.slnx --collect:"XPlat Code Coverage" --settings coverlet.runsettings
```

Latest checked result:

```text
Passed: 16 / 16
Line coverage: 47.03%
```

This project demonstrates ASP.NET Core Web API, microservices, API Gateway, PostgreSQL, Redis, RabbitMQ, JWT authentication, Next.js frontend and Docker deployment.
