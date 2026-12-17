# 0002: Idempotent insert in a SQL function

**Status:** accepted

## Context
Senders retry, and two retries can arrive at the same time. "Check, then insert" in C# has a race.

## Decision
`UNIQUE (tenant_id, dedup_key)` plus `INSERT ... ON CONFLICT DO NOTHING` inside the `receive_alert` function (`db/migrations/002_receive_alert_function.sql`). It returns the new id, or NULL for a duplicate, and writes the outbox row only for new alerts. One function call is one atomic statement, so there is no COMMIT/ROLLBACK in it.

## Consequences
- Concurrent duplicates are safe because the database decides.
- Business logic lives partly in SQL and must ship as a migration.
