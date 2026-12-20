-- Development fixture. Run in pgAdmin or psql after initMigrations.
-- Dates span the preceding year. Model identifiers are synthetic; no provider is called.
-- Reruns skip existing agents and never reset their metadata, version history, or deletion status.
BEGIN;

WITH roster (n, name, role, status, age, retired_days_ago, mission, stages) AS (
    VALUES
        (1, 'Demo · Mira Chen', 'planner', 'active', interval '1 year', NULL::int,
         'Build a delivery plan with owners, dependencies, and acceptance criteria.', ARRAY['archived','archived','active','draft']),
        (2, 'Demo · Theo Park', 'architect', 'active', interval '11 months', NULL,
         'Compare design options and document trade-offs in an architecture decision record.', ARRAY['archived','archived','active']),
        (3, 'Demo · Imani Cole', 'coder', 'active', interval '10 months', NULL,
         'Prepare a scoped change and report the checks used to validate it.', ARRAY['archived','active','draft']),
        (4, 'Demo · Leo Silva', 'qa', 'active', interval '9 months', NULL,
         'Map acceptance criteria to test cases and report reproducible failures.', ARRAY['archived','active']),
        (5, 'Demo · Ava Brooks', 'reviewer', 'disabled', interval '8 months', 32,
         'Review proposed changes and separate blocking findings from suggestions.', ARRAY['archived','active']),
        (6, 'Demo · Sam Reed', 'designer', 'active', interval '7 months', NULL,
         'Design accessible user journeys and validate interface assumptions.', ARRAY['active','draft']),
        (7, 'Demo · Elena Torres', 'docs', 'active', interval '4 months', NULL,
         'Draft release notes and check examples against the documented behavior.', ARRAY['active']),
        (8, 'Demo · Noah Shah', 'devops', 'active', interval '12 days', NULL,
         'Draft deployment checklists and flag steps that require human approval.', ARRAY['draft']),
        (9, 'Demo · Priya Kapoor', 'planner', 'disabled', interval '10 months', 45,
         'Maintain the original weekly planning checklist before the team consolidated.', ARRAY['archived','active'])
), agents_to_seed AS (
    SELECT *, ('53250000-ca42-40ef-8080-' || lpad(n::text, 12, '0'))::uuid AS id,
           transaction_timestamp() - age AS created_at,
           transaction_timestamp() - retired_days_ago * interval '1 day' AS retired_at
    FROM roster
), timeline AS (
    SELECT a.*, v.stage, v.number::integer AS version_number,
           a.created_at + (v.number - 1) * (a.age - interval '10 days') / cardinality(a.stages) AS version_created_at
    FROM agents_to_seed a
    CROSS JOIN LATERAL unnest(a.stages) WITH ORDINALITY AS v(stage, number)
), history AS (
    SELECT *, CASE WHEN stage <> 'draft' THEN version_created_at + interval '2 days' END AS activated_at,
           CASE stage
               WHEN 'archived' THEN lead(version_created_at) OVER (PARTITION BY id ORDER BY version_number) + interval '2 days'
               WHEN 'active' THEN version_created_at + interval '2 days'
               ELSE version_created_at + interval '1 day'
           END AS version_updated_at
    FROM timeline
), inserted_agents AS (
    INSERT INTO public.agents (id, name, role, description, status, created_at_utc, updated_at_utc, deleted_at_utc)
    SELECT a.id, a.name, CASE a.role
               WHEN 'architect' THEN 10 WHEN 'coder' THEN 10 WHEN 'qa' THEN 11 WHEN 'reviewer' THEN 13
               WHEN 'designer' THEN 9 WHEN 'docs' THEN 8 WHEN 'devops' THEN 12 WHEN 'planner' THEN 8 END,
           a.mission, CASE a.status WHEN 'active' THEN 0 WHEN 'disabled' THEN 1 END, a.created_at,
           COALESCE(a.retired_at, (SELECT max(h.version_updated_at) FROM history h WHERE h.id = a.id)),
           CASE WHEN a.n = 9 THEN a.retired_at END
    FROM agents_to_seed a
    ON CONFLICT DO NOTHING
    RETURNING id
)
INSERT INTO public.agent_versions
    (id, agent_id, version_number, status, instructions, model, temperature, created_at_utc, updated_at_utc, activated_at_utc)
SELECT ('53250000-ca42-40ef-9080-' || lpad((h.n * 100 + h.version_number)::text, 12, '0'))::uuid,
       h.id, h.version_number, CASE h.stage WHEN 'draft' THEN 0 WHEN 'active' THEN 1 WHEN 'archived' THEN 2 END,
       h.mission || E'\n\n' || CASE h.version_number
           WHEN 1 THEN 'Produce a short written handoff and list unanswered questions.'
           WHEN 2 THEN 'Include the supporting evidence and state any assumptions in the handoff.'
           WHEN 3 THEN 'Include evidence, assumptions, and a checklist for the human reviewer.'
           ELSE 'Trial revision: add examples and explain when to escalate to the human reviewer.'
       END,
       CASE WHEN h.version_number <= 2 THEN 'demo-model-2025' ELSE 'demo-model-2026' END,
       CASE WHEN h.role IN ('qa', 'reviewer', 'devops') THEN 0.10 ELSE 0.20 + 0.05 * (h.version_number - 1) END,
       h.version_created_at, h.version_updated_at, h.activated_at
FROM history h
JOIN inserted_agents a ON a.id = h.id;

COMMIT;

-- Expected on first run with no conflicts: 9 agents, 8 visible (7 active and 1 disabled), 1 soft-deleted.
-- 20 versions: 8 archived, 8 active (including one retained on the deleted agent), and 4 drafts.
SELECT a.name, a.role, a.status AS agent_status, a.deleted_at_utc IS NOT NULL AS soft_deleted,
       count(*) FILTER (WHERE v.status = 0) AS drafts,
       count(*) FILTER (WHERE v.status = 1) AS active_versions,
       count(*) FILTER (WHERE v.status = 2) AS archived_versions
FROM public.agents a
LEFT JOIN public.agent_versions v ON v.agent_id = a.id
WHERE a.id::text IN (SELECT '53250000-ca42-40ef-8080-' || lpad(n::text, 12, '0') FROM generate_series(1, 9) AS n)
GROUP BY a.id
ORDER BY a.name;
