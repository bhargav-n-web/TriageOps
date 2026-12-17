-- 002: atomic "save alert + outbox row". The caller's connection owns the transaction
-- (a single statement is atomic by itself); no COMMIT/ROLLBACK in here.
-- Returns the new alert id, or NULL when (tenant_id, dedup_key) already existed.
create or replace function receive_alert(
    p_tenant_id uuid,
    p_source_id uuid,
    p_dedup_key text,
    p_payload   jsonb
) returns uuid
language plpgsql
as $$
declare
    v_id uuid;
begin
    insert into raw_alerts (tenant_id, source_id, dedup_key, payload)
    values (p_tenant_id, p_source_id, p_dedup_key, p_payload)
    on conflict (tenant_id, dedup_key) do nothing
    returning id into v_id;

    if v_id is not null then
        insert into outbox (tenant_id, topic, payload)
        values (p_tenant_id, 'alerts.raw',
                jsonb_build_object('alert_id', v_id,
                                   'tenant_id', p_tenant_id,
                                   'source_id', p_source_id,
                                   'payload', p_payload));
    end if;

    return v_id;
end;
$$;
