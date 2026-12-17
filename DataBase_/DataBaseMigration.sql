select  rolname, rolsuper, rolcreaterole, rolcreatedb, rolcanlogin 
from pg_roles 
where rolname =current_user;

create table tenants(
	id uuid primary key default gen_random_uuid(),
	name text not null unique,
	created_at timestamptz not null default now()
);

create table alert_sources(
	id uuid primary key default gen_random_uuid(),
	tenant_id uuid not null references tenants(id),
	name text not null,
	kind text not null check(kind in ('generic','azure_monitor','grafana')),
	secret_hash text not null,
	is_active boolean not null default true,
	created_at timestamptz not null default now(),
	unique (tenant_id,name)
);

create table raw_alerts(
	id uuid primary key default gen_random_uuid(),
	tenant_id uuid not null references tenants(id),
	source_id uuid not null references alert_sources(id),
	dedup_key text not null,
	payload jsonb not null,
	fired_at timestamptz,
	recieved_at timestamptz not null default now(),
	unique(tenant_id,dedup_key)
);

create table outbox(
	id bigserial primary key,
	tenant_id uuid not null,
	topic text not null,
	payload jsonb not null,
	created_at timestamptz not null default now(),
	published_at timestamptz,
	attempts int not null default 0,
	last_error text
);
create index outbox_unpublished on outbox (id) where published_at is null;--partial index to find
--unfiletered ones

select * from tenants;
select * from outbox;
