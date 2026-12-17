-- DEV ONLY. Creates one tenant and one source.
-- API key for this source:  dev-api-key-change-me
insert into tenants (id, name) values ('11111111-1111-1111-1111-111111111111', 'dev-tenant')
on conflict do nothing;

insert into alert_sources (id, tenant_id, name, kind, secret_hash)
values ('22222222-2222-2222-2222-222222222222', '11111111-1111-1111-1111-111111111111',
        'dev-source', 'generic',
        encode(sha256(convert_to('dev-api-key-change-me', 'UTF8')), 'hex'))
on conflict do nothing;
