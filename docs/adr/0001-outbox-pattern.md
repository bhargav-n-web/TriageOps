# 0001: Outbox pattern for publishing alerts

**Status:** accepted

## Context
After saving an alert we must publish it to Kafka. Writing to the database and to Kafka are two systems, so a crash between them could lose the message.

## Decision
Save the alert and an `outbox` row in one database transaction. A separate worker publishes unsent rows and marks `published_at`.

## Consequences
- No lost alerts after a crash. Delivery is at-least-once, so consumers must tolerate duplicates.
- The `outbox` table grows until the worker exists; it needs a retention policy later.
