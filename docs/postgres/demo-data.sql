-- Demo user fixtures only. Requires the users initialization migration.
-- Fictional identities for local development; not Google sign-in accounts.
-- Do not run against production. Existing records are not overwritten.
BEGIN;

INSERT INTO users (id, google_subject, display_name, email, role, is_active, created_at_utc)
SELECT md5('yumes-workspace-user-' || n)::uuid, 'yumes-workspace-subject-' || n,
       names[n], 'workspace.user' || n || '@example.com', CASE WHEN n IN (1, 6, 11) THEN 2 ELSE 1 END, true,
       now() - interval '5 months' + n * interval '2 days'
FROM generate_series(1,15) AS n
CROSS JOIN (SELECT ARRAY['Adam Morgan','Sarah Mitchell','Omar Hassan','Emma Wilson','Daniel Brooks','Lina Ahmed','James Carter','Sophia Clark','Youssef Ali','Olivia Parker','Noah Bennett','Maya Ibrahim','Lucas Reed','Nora Khaled','Ethan Cooper'] AS names) data
ON CONFLICT DO NOTHING;

COMMIT;
