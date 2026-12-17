CREATE OR REPLACE PROCEDURE receive_alerts(
    param_tenant_id UUID,
    param_source_id UUID,
    param_dedup_key TEXT,
    param_payload JSONB,
    INOUT param_result TEXT DEFAULT NULL,
    INOUT param_alert_id UUID DEFAULT NULL
)
LANGUAGE plpgsql
AS $$
BEGIN
    -- 1. Attempt insert into raw_alerts; skip cleanly if (tenant_id, dedup_key) already exists
    INSERT INTO raw_alerts (
        tenant_id, 
        source_id, 
        dedup_key, 
        payload
    )
    VALUES (
        param_tenant_id, 
        param_source_id, 
        param_dedup_key, 
        param_payload
    )
    ON CONFLICT (tenant_id, dedup_key) DO NOTHING
    RETURNING id INTO param_alert_id;

    -- 2. If no ID was returned, the row was a duplicate
    IF param_alert_id IS NULL THEN
        param_result := 'duplicate';
        RETURN;
    END IF;

    -- 3. Insert into outbox (runs in the same atomic transaction)
    INSERT INTO outbox (
        tenant_id, 
        topic, 
        payload
    )
    VALUES (
        param_tenant_id, 
        param_topic, 
        param_payload
    );

    param_result := 'success';

EXCEPTION
    WHEN OTHERS THEN
        -- Automatically rolls back both inserts if anything fails (e.g., invalid foreign key)
        RAISE;
END;
$$;