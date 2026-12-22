-- Demo users, remote MCP servers, and projects. Requires their initialization migrations.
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

-- Remote MCP server catalog. Credentials must be configured separately.
-- McpAuthenticationType: None=0, BearerToken=1, Basic=2.
-- Basic demo and Jira gateway endpoints are disabled placeholders; replace them before enabling.
-- Jira REST Basic authentication is not the same as Atlassian's hosted MCP authentication.
INSERT INTO mcp_servers (id, name, endpoint, icon, is_active, authentication_type, created_at_utc)
VALUES
    (md5('yumes-demo-mcp-microsoft-learn')::uuid, 'Microsoft Learn', 'https://learn.microsoft.com/api/mcp', 'tool-mcp', true, 0, now()),
    (md5('yumes-demo-mcp-github')::uuid, 'GitHub', 'https://api.githubcopilot.com/mcp/', 'tool-mcp', true, 1, now()),
    (md5('yumes-demo-mcp-context7')::uuid, 'Context7', 'https://mcp.context7.com/mcp', 'tool-mcp', true, 0, now()),
    (md5('yumes-demo-mcp-deepwiki')::uuid, 'DeepWiki', 'https://mcp.deepwiki.com/mcp', 'tool-mcp', true, 0, now()),
    (md5('yumes-demo-mcp-astro')::uuid, 'Astro Docs', 'https://mcp.docs.astro.build/mcp', 'tool-mcp', true, 0, now()),
    (md5('yumes-demo-mcp-cloudflare')::uuid, 'Cloudflare API', 'https://mcp.cloudflare.com/mcp', 'tool-mcp', true, 1, now()),
    (md5('yumes-demo-mcp-postman')::uuid, 'Postman', 'https://mcp.postman.com/minimal', 'tool-mcp', true, 1, now()),
    (md5('yumes-demo-mcp-basic')::uuid, 'Basic Auth Demo (configure endpoint)', 'https://mcp.example.com/mcp', 'tool-mcp', false, 2, now()),
    (md5('yumes-demo-mcp-supabase')::uuid, 'Supabase', 'https://mcp.supabase.com/mcp', 'tool-mcp', true, 1, now()),
    (md5('yumes-demo-mcp-exa')::uuid, 'Exa', 'https://mcp.exa.ai/mcp', 'tool-mcp', true, 0, now()),
    (md5('yumes-demo-mcp-jira')::uuid, 'Jira MCP (Basic gateway)', 'https://jira-mcp.example.com/mcp', 'tool-mcp', false, 2, now())
ON CONFLICT DO NOTHING;

-- Fictional project scenarios for FDE demonstrations.
INSERT INTO projects (id, name, description, logo_url, project_manager_id, is_active, created_at_utc)
SELECT md5('yumes-workspace-project-' || n)::uuid, name, description,
       'https://api.dicebear.com/9.x/initials/svg?seed=' || name,
       (SELECT id FROM users WHERE id = md5('yumes-workspace-user-' || CASE WHEN n IN (1,4) THEN 1 WHEN n IN (2,5) THEN 6 ELSE 11 END)::uuid), true,
       now() - interval '4 months' + n * interval '7 days'
FROM (VALUES
    (1, 'YuMes', 'Human-led agentic workspace for Forward Deployed Engineers.'),
    (2, 'Atlas', 'Legacy application modernization and service migration.'),
    (3, 'Nexus', 'Enterprise API integration and partner onboarding.'),
    (4, 'Sentinel', 'Observability, incident response, and operational reliability.'),
    (5, 'Pulse', 'Engineering analytics and delivery reporting.'),
    (6, 'Horizon', 'AI-assisted customer onboarding and workflow automation.')
) data(n, name, description)
ON CONFLICT DO NOTHING;

-- Assign demo managers and generated initials project logos on initial insert.
-- Project membership roles: User=1, ProjectManager=2.
INSERT INTO project_members (id, project_id, user_id, role, created_at_utc)
SELECT md5('yumes-workspace-membership-' || p.n || '-' || u.n)::uuid,
       p.id, u.id, CASE WHEN u.n = p.manager THEN 2 ELSE 1 END, now()
FROM (VALUES (1,1),(2,6),(3,11),(4,1),(5,6),(6,11)) AS mapping(n,manager)
JOIN projects p0 ON p0.id = md5('yumes-workspace-project-' || mapping.n)::uuid
CROSS JOIN LATERAL (SELECT mapping.n, mapping.manager, p0.id) p
CROSS JOIN generate_series(1,15) AS numbers(n)
JOIN users u0 ON u0.id = md5('yumes-workspace-user-' || numbers.n)::uuid
CROSS JOIN LATERAL (SELECT numbers.n, u0.id) u
WHERE u.n = p.manager OR (u.n NOT IN (1,6,11) AND mod(u.n+p.n,5) IN (0,1))
ON CONFLICT DO NOTHING;

-- Project integrations: authenticated servers remain disabled until credentials are configured.
INSERT INTO project_mcp_servers (id, project_id, mcp_server_id, is_enabled, settings, created_at_utc)
SELECT md5('yumes-demo-project-mcp-' || mapping.n || '-' || mapping.server)::uuid,
       p.id, s.id, s.is_active AND s.authentication_type = 0, '{}', now()
FROM (VALUES
    (1,'microsoft-learn'),(1,'github'),(1,'context7'),(1,'jira'),
    (2,'github'),(2,'deepwiki'),(2,'microsoft-learn'),
    (3,'postman'),(3,'github'),(3,'basic'),
    (4,'cloudflare'),(4,'github'),(4,'jira'),
    (5,'supabase'),(5,'exa'),(5,'github'),
    (6,'astro'),(6,'context7'),(6,'exa')
) mapping(n,server)
JOIN projects p ON p.id = md5('yumes-workspace-project-' || mapping.n)::uuid
JOIN mcp_servers s ON s.id = md5('yumes-demo-mcp-' || mapping.server)::uuid
ON CONFLICT DO NOTHING;

COMMIT;
