-- Demo users and remote MCP server catalog. Requires users and MCP server initialization migrations.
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

COMMIT;
