# Request–Response Integration Demo

A production-style sample for this flow:

```text
Angular field-service app → .NET Customer API → Billing System → Immediate response
```

The technician checks a customer’s account status before creating a service request. The .NET API calls the Billing service synchronously and returns a clear, correlated response to Angular.

## What is included

- **Angular 18 standalone client** with a simple field-service screen.
- **.NET 8 Customer API** that exposes versioned REST endpoints.
- **.NET 8 mock Billing API** with seeded active, suspended, past-due, missing, error, and timeout scenarios.
- **Request–response safeguards:** input validation, request timeout, retry for transient failures, in-memory circuit breaker, correlation IDs, problem-details errors, rate limiting, CORS, and optional API-key middleware.
- **Automated tests** for the orchestration service and a smoke-test script for the running Docker stack.
- **Docker Compose** and a GitHub Actions CI workflow.

## Architecture

```text
Browser (Angular @ http://localhost:4200)
  └── GET /api/v1/customers/{customerId}/account-status
      POST /api/v1/service-requests
             │
             ▼
Customer API (.NET @ http://localhost:8080)
  ├── validates request / applies rate limit / attaches correlation ID
  ├── 3-second downstream timeout
  ├── transient retry (up to 2 attempts)
  └── circuit breaker (opens after 3 transient failures)
             │
             ▼
Billing API (.NET mock @ http://localhost:8081)
```

## Quick start with Docker

Prerequisites: Docker Desktop and Docker Compose.

```bash
cp .env.example .env
docker compose up --build
```

Open **http://localhost:4200**.

The Angular client proxies `/api` requests to the Customer API. You can also call the APIs directly:

```bash
curl http://localhost:8080/api/v1/customers/CUST-1001/account-status
curl http://localhost:8081/api/billing/accounts/CUST-1001
```

Stop the stack:

```bash
docker compose down --volumes
```

## Demo IDs

| Customer ID | Expected behavior |
|---|---|
| `CUST-1001` | Active; service request can be created |
| `CUST-1002` | Suspended; service request is blocked |
| `CUST-1003` | Past Due; service request is blocked |
| `CUST-404` | Billing returns 404 |
| `CUST-ERROR` | Billing returns 500; retry and fallback response |
| `CUST-TIMEOUT` | Billing waits 10 seconds; Customer API times out after 3 seconds |

## Run tests

### API unit tests

```bash
dotnet test tests/CustomerApi.Tests/CustomerApi.Tests.csproj
```

### Browser build

```bash
cd src/AngularClient
npm install
npm run build
```

### Deployed smoke test

After `docker compose up --build` reports healthy:

```bash
./scripts/smoke-test.sh
```

On Windows PowerShell, use the equivalent requests shown in the script or run it through Git Bash/WSL.

## API contract

### Get account status

```http
GET /api/v1/customers/{customerId}/account-status
X-Correlation-ID: optional-client-generated-id
```

A successful response:

```json
{
  "customerId": "CUST-1001",
  "accountStatus": "Active",
  "balance": 0,
  "availableCredit": 5000,
  "canCreateServiceRequest": true,
  "correlationId": "...",
  "checkedAtUtc": "2026-06-29T00:00:00+00:00"
}
```

When Billing is unavailable, the API deliberately returns **503** and never assumes that an account is active. This is the safe fallback for a field-service workflow.

### Create service request

```http
POST /api/v1/service-requests
Content-Type: application/json

{
  "customerId": "CUST-1001",
  "serviceType": "HVAC repair",
  "description": "No cooling from upstairs unit"
}
```

The Customer API checks Billing synchronously before returning `201 Created`.

## Local development without Docker

Prerequisites: .NET 8 SDK and Node.js 20+.

```bash
# Terminal 1
cd src/BillingApi
dotnet run --urls http://localhost:8081

# Terminal 2
cd src/CustomerApi
dotnet run --urls http://localhost:8080

# Terminal 3
cd src/AngularClient
npm install
npm start
```

Open **http://localhost:4200**. The Angular dev server uses `proxy.conf.json` to forward `/api` to `http://localhost:8080`.

## Security notes for a real deployment

- Put the API behind an API gateway or ingress with TLS, WAF rules, OAuth/OIDC, and centralized rate limiting.
- Do not expose a long-lived API key in a browser application. The optional API-key middleware is included only to demonstrate server-side protection.
- Use managed identity, OAuth client credentials, or mTLS from Customer API to Billing API.
- Store secrets in a vault; never commit `.env` files or credentials.
- Replace the in-memory circuit breaker with a distributed resilience solution when the API has multiple instances.
- Add idempotency keys and durable persistence before creating real work orders.

## GitHub publication

This folder is already initialized as a local Git repository. To publish it under your own GitHub account:

```bash
git remote add origin https://github.com/YOUR-GITHUB-USER/request-response-integration-demo.git
git branch -M main
git push -u origin main
```

Create the empty repository on GitHub first, without a README, `.gitignore`, or license. The included CI workflow runs API tests and the Angular production build on every push and pull request.
