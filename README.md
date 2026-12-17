# TriageOps

An AI incident triage copilot. Monitoring tools send alerts, TriageOps stores them safely, groups related alerts into incidents, and (in later phases) suggests a likely root cause using runbooks and past incidents.

> **Status:** work in progress. The Ingestion API is built. The Outbox worker, Python pipeline, and AI layer are planned. See the [roadmap](#roadmap).

This is a learning project, built to practice system design: reliable ingestion, idempotency, the outbox pattern, multi-tenancy, event streaming, and AI evaluation.

---

## The problem

When production breaks, monitoring tools can fire hundreds of alerts in minutes. Most are duplicates or symptoms of one underlying problem. The on-call engineer spends the first 30+ minutes working out what is related, what changed, and what to do.

## What TriageOps does

1. **Receives** alerts from tools such as Grafana and Azure Monitor through webhooks
2. **Stores each alert once**, even if the sender retries
3. **Never loses an alert**, even if the service crashes mid-request
4. **Groups** alerts into incidents *(planned)*
5. **Suggests a cause** with evidence from runbooks and past incidents *(planned)*
6. **Keeps each team's data separate** (multi-tenant)

---

## Architecture

```mermaid
flowchart TD
    A[Alert sources<br/>Grafana, Azure Monitor, webhooks] --> B[Ingestion API<br/>ASP.NET Core Minimal APIs]
    B -->|one transaction| C[(PostgreSQL<br/>raw_alerts + outbox)]
    C --> D[Outbox worker<br/>.NET - planned]
    D --> E[Kafka API<br/>Redpanda - planned]
    E --> F[Pipeline service<br/>Python - planned]
    F --> G[AI service<br/>RAG and agent - planned]
    G --> H[Dashboard and chat alerts<br/>planned]
```

**Built so far:** Alert sources, Ingestion API, and the PostgreSQL tables.
**Planned:** everything after the database.

### How one alert is handled

1. A tool sends `POST /v1/webhooks/{sourceId}` with an `X-Api-Key` header.
2. The API looks up the source and checks that it is active and the key matches (hashed, constant-time comparison).
3. The API reads the body, checks it is valid JSON, and builds a **dedup key**.
4. In **one database transaction** (the `receive_alert` SQL function), it inserts the alert into `raw_alerts` and a message into `outbox`.
5. It replies **202 Accepted**, whether the alert was new or a duplicate.

---

## Key design decisions

| Decision | Why |
|---|---|
| **Outbox pattern** | The alert and the "send to Kafka" message are saved in one transaction, so a crash cannot leave an alert that is never forwarded. |
| **Idempotent inserts** | `UNIQUE (tenant_id, dedup_key)` plus `ON CONFLICT DO NOTHING`. The database refuses duplicates, so concurrent retries are safe. |
| **202 for duplicates** | The sender only needs to know the alert was received. It stops retrying and learns nothing it does not need. |
| **Same 401 for every auth failure** | Unknown source, inactive source, and wrong key look identical, so an attacker cannot discover which sources exist. |
| **Hashed API keys, constant-time compare** | A database leak does not expose keys, and response timing does not reveal partial matches. |
| **Tenant comes from the database, not the request** | A caller cannot claim to be another tenant. |
| **Dapper in the ingestion path** | Exact SQL control for `ON CONFLICT` and transactions, with no change-tracking overhead. |
| **SQL migrations own the schema** | Needed for features ORMs handle poorly (row-level security, partitioning, vector indexes), and shared with the Python services later. |
| **Separate Outbox worker** | Keeps the request path fast and lets publishing scale and fail independently. |

Decisions are recorded as short ADRs in [`docs/adr`](docs/adr).

---

## Tech stack

| Area | Now | Planned |
|---|---|---|
| API | ASP.NET Core Minimal APIs (.NET), Dapper, Npgsql | Controllers + EF Core for the management API, YARP gateway, SignalR |
| Database | PostgreSQL | pgvector, row-level security, time partitioning |
| Messaging | n/a | Redpanda (Kafka API) |
| Pipeline and AI | n/a | Python, FastAPI, LangGraph, MCP tools |
| Auth | API keys per source | Keycloak (OIDC) |
| Cache and limits | n/a | Redis |
| Frontend | n/a | React, TypeScript |
| Delivery | n/a | Docker, Kubernetes, Terraform, GitHub Actions |
| Observability | Structured logs, trace IDs | OpenTelemetry, Grafana, Loki, Tempo |

---

## Database schema

| Table | Purpose |
|---|---|
| `tenants` | One row per customer team |
| `alert_sources` | Connected monitoring tools, with a **hashed** API key and an active flag |
| `raw_alerts` | Every alert received, stored as `jsonb`, unique per `(tenant_id, dedup_key)` |
| `outbox` | Messages waiting to be published, with `published_at`, `attempts`, and `last_error` |

A partial index on unsent outbox rows keeps "oldest unsent" queries fast as the table grows.

---

## API

### `POST /v1/webhooks/{sourceId}`

Receive an alert.

**Headers**

| Header | Required | Notes |
|---|---|---|
| `X-Api-Key` | yes | The source's key |
| `Content-Type: application/json` | yes | |
| `Idempotency-Key` | no | If sent, used as the dedup key (max 200 characters) |

**Responses**

| Status | Meaning |
|---|---|
| `202` | Accepted (new alert or duplicate) |
| `400` | Invalid JSON, or `Idempotency-Key` too long |
| `401` | Unknown source, inactive source, or missing/wrong key |
| `413` | Body larger than the configured limit (default 1 MB) |
| `415` | Content type is not JSON |
| `503` | Database unavailable after quick retries. Includes `Retry-After`. |

Every response includes an `X-Trace-Id` header for debugging.

### `GET /health`

Liveness. Returns `200` if the process is running.

### `GET /health/ready`

Readiness. Returns `200` if the database is reachable, otherwise `503`.

---

## Getting started

### Prerequisites

- .NET SDK (the version in `IngestionApi.csproj`)
- PostgreSQL 14 or newer, **or** Docker (see the shortcut below)
- A Postgres client such as pgAdmin
- `curl`

### 1. Create the database

```sql
CREATE ROLE triageops LOGIN PASSWORD '<choose-a-dev-password>';
CREATE DATABASE triageops OWNER triageops;
```

*Docker shortcut:* put `POSTGRES_PASSWORD=<choose-a-dev-password>` in a git-ignored `.env` file and run `docker compose up -d`. It creates the database and applies steps 2 and 3 for you on first start (`docker compose down -v` to re-apply).

### 2. Run the migrations

Apply the SQL files in `db/migrations` in numeric order (pgAdmin's Query Tool works).

### 3. Load development data (optional)

Run `db/seed/dev_seed.sql` to create a sample tenant and source. The seed key is **for local development only**. The file documents the key and the source id.

### 4. Set the connection string (kept out of Git)

```bash
cd src/IngestionApi
dotnet user-secrets init
dotnet user-secrets set "ConnectionStrings:Postgres" "Host=localhost;Port=5432;Database=triageops;Username=triageops;Password=<your-dev-password>"
cd ../..
```

Alternative: copy `appsettings.Development.example.json` to `appsettings.Development.json` (git-ignored).

### 5. Run

```bash
dotnet run --project src/IngestionApi
```

### 6. Try it

```bash
curl -i -X POST http://localhost:<port>/v1/webhooks/<source-id> \
  -H "X-Api-Key: <your-dev-key>" \
  -H "Content-Type: application/json" \
  -d '{"status":"firing","fingerprint":"abc123","startsAt":"2026-12-13T02:03:00Z"}'
```

Send it twice. Both calls return `202`, but only one row appears in `raw_alerts` and one in `outbox`.

---

## Configuration

Settings live in `appsettings.json` under `Ingestion`:

| Setting | Default | Meaning |
|---|---|---|
| `MaxBodyBytes` | `1048576` | Largest accepted request body |
| `MaxSaveAttempts` | `3` | Quick retries for temporary database errors |
| `RetryDelayMs` | `200` | Base delay between retries (grows with each attempt) |
| `RetryAfterSeconds` | `5` | Value of the `Retry-After` header on a `503` |

Secrets (connection strings) belong in **user-secrets** locally, never in committed files.

---

## Project layout

```
TriageOps/
  src/
    IngestionApi/        ASP.NET Core Minimal API
  db/
    migrations/          Numbered SQL files, applied in order
    seed/                Development-only sample data
  docs/
    adr/                 Architecture decision records
    learning-log.md      What I learned each day
  docker-compose.yml     Local PostgreSQL
  README.md
```

---

## Roadmap

| Phase | Goal | Status |
|---|---|---|
| 1 | Ingestion API: auth, dedup, transactional save with outbox | Done |
| 1 | Outbox worker publishing to Kafka (Redpanda) | Next |
| 1 | Python consumer with duplicate-safe processing | Planned |
| 1 | Tests, CI (GitHub Actions), Dockerfiles | Planned |
| 2 | Alert correlation into incidents, retries, dead-letter queue, rate limiting, load tests | Planned |
| 3 | Management API, gateway (YARP), Keycloak, row-level security, SignalR | Planned |
| 4 | Runbook search (RAG with pgvector), hypothesis generation | Planned |
| 5 | Guarded tool-calling agent, evaluation harness, incident replay | Planned |
| 6 | React dashboard | Planned |
| 7 | Kubernetes, Terraform, short Azure deployment | Planned |

Optional extras: nginx load balancing across several Ingestion API instances, and a Postgres read replica exercise.

---

## Known limitations

- Dedup keys are computed from top-level fields. Real Grafana webhooks wrap alerts in an `alerts` array, which will be handled once real payloads are captured.
- The body-hash fallback only catches exact resends.
- No rate limiting yet.
- No automated tests yet.
- Alerts accumulate in `outbox` until the worker exists.

---

## License

Not yet chosen.
