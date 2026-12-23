-- Demo users, remote MCP servers, projects, agents, and project versions. Requires all initialization migrations.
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

-- Seed the membership corresponding to each demo project's assigned manager.
INSERT INTO project_members (id, project_id, user_id, role, created_at_utc)
SELECT md5('yumes-workspace-project-member-' || p.id::text || '-' || p.project_manager_id::text)::uuid,
       p.id, p.project_manager_id, 2, now()
FROM projects p
JOIN users u ON u.id = p.project_manager_id AND u.is_active
WHERE p.id IN (SELECT md5('yumes-workspace-project-' || n)::uuid FROM generate_series(1,6) n)
  AND u.id IN (SELECT md5('yumes-workspace-user-' || n)::uuid FROM unnest(ARRAY[1,6,11]) n)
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

-- Native tool implemented by YuMes.
INSERT INTO tools (id, name, display_name, description, type, is_active, created_at_utc, input_schema)
VALUES ('e5c726a3-83df-49f0-82c1-fd2f97a1b501', 'list_engineering_agents',
        'List Engineering Agents',
        'Lists configured YuMes agents with their IDs, names, disciplines, descriptions and availability in the selected project. Does not indicate duty or workload availability.',
        0, true, CURRENT_TIMESTAMP, '{"type":"object","properties":{}}'::jsonb)
ON CONFLICT DO NOTHING;

-- Illustrative remote tool catalog snapshots; discover live schemas before execution.
WITH catalog(server, name, display_name, description, schema) AS (VALUES
    ('microsoft-learn','microsoft_docs_search','Microsoft Docs Search','Search Microsoft documentation.','{"type":"object","properties":{"query":{"type":"string"}},"required":["query"]}'::jsonb),
    ('deepwiki','read_wiki_structure','Read Wiki Structure','List documentation topics for a repository.','{"type":"object","properties":{"repoName":{"type":"string"}},"required":["repoName"]}'::jsonb),
    ('deepwiki','read_wiki_contents','Read Wiki Contents','Read repository documentation.','{"type":"object","properties":{"repoName":{"type":"string"}},"required":["repoName"]}'::jsonb),
    ('deepwiki','ask_question','Ask Repository Question','Ask a question about a repository.','{"type":"object","properties":{"repoName":{"type":"string"},"question":{"type":"string"}},"required":["repoName","question"]}'::jsonb),
    ('github','get_me','Get GitHub User','Read the authenticated GitHub user profile.','{"type":"object","properties":{}}'::jsonb),
    ('microsoft-learn','microsoft_docs_fetch','Microsoft Docs Fetch','Fetch a Microsoft documentation page.','{"type":"object","properties":{"url":{"type":"string"}},"required":["url"]}'::jsonb),
    ('microsoft-learn','microsoft_code_sample_search','Microsoft Code Sample Search','Search Microsoft code samples.','{"type":"object","properties":{"query":{"type":"string"},"language":{"type":"string"}},"required":["query"]}'::jsonb),
    ('github','search_repositories','Search Repositories','Search GitHub repositories.','{"type":"object","properties":{"query":{"type":"string"}},"required":["query"]}'::jsonb),
    ('github','search_issues','Search Issues','Search GitHub issues.','{"type":"object","properties":{"query":{"type":"string"}},"required":["query"]}'::jsonb),
    ('github','search_pull_requests','Search Pull Requests','Search GitHub pull requests.','{"type":"object","properties":{"query":{"type":"string"}},"required":["query"]}'::jsonb),
    ('github','search_code','Search Code','Search GitHub source code.','{"type":"object","properties":{"query":{"type":"string"}},"required":["query"]}'::jsonb),
    ('github','get_file_contents','Get File Contents','Read a repository file or directory.','{"type":"object","properties":{"owner":{"type":"string"},"repo":{"type":"string"},"path":{"type":"string"}},"required":["owner","repo","path"]}'::jsonb),
    ('github','list_branches','List Branches','List repository branches.','{"type":"object","properties":{"owner":{"type":"string"},"repo":{"type":"string"}},"required":["owner","repo"]}'::jsonb),
    ('github','list_commits','List Commits','List repository commits.','{"type":"object","properties":{"owner":{"type":"string"},"repo":{"type":"string"}},"required":["owner","repo"]}'::jsonb),
    ('github','list_issues','List Issues','List repository issues.','{"type":"object","properties":{"owner":{"type":"string"},"repo":{"type":"string"}},"required":["owner","repo"]}'::jsonb),
    ('github','list_pull_requests','List Pull Requests','List repository pull requests.','{"type":"object","properties":{"owner":{"type":"string"},"repo":{"type":"string"}},"required":["owner","repo"]}'::jsonb),
    ('context7','resolve-library-id','Resolve Library ID','Resolve a library to a Context7 identifier.','{"type":"object","properties":{"libraryName":{"type":"string"},"query":{"type":"string"}},"required":["libraryName","query"]}'::jsonb),
    ('context7','query-docs','Query Library Docs','Retrieve relevant library documentation.','{"type":"object","properties":{"libraryId":{"type":"string"},"query":{"type":"string"}},"required":["libraryId","query"]}'::jsonb),
    ('exa','web_search_exa','Web Search','Search the web for relevant information.','{"type":"object","properties":{"query":{"type":"string"}},"required":["query"]}'::jsonb)
), inserted AS (
    INSERT INTO tools (id, name, display_name, description, type, is_active, created_at_utc, input_schema)
    SELECT md5('yumes-demo-tool-' || c.server || '-' || c.name)::uuid,
           c.name, c.display_name, c.description, 1, true, now(), c.schema
    FROM catalog c
    JOIN mcp_servers s ON s.id = md5('yumes-demo-mcp-' || c.server)::uuid
    WHERE NOT EXISTS (SELECT 1 FROM mcp_tools m WHERE m.mcp_server_id = s.id AND m.remote_name = c.name)
    ON CONFLICT DO NOTHING
    RETURNING id
)
INSERT INTO mcp_tools (id, tool_id, mcp_server_id, remote_name, created_at_utc)
SELECT md5('yumes-demo-mcp-tool-' || c.server || '-' || c.name)::uuid,
       i.id, s.id, c.name, now()
FROM catalog c
JOIN inserted i ON i.id = md5('yumes-demo-tool-' || c.server || '-' || c.name)::uuid
JOIN mcp_servers s ON s.id = md5('yumes-demo-mcp-' || c.server)::uuid
ON CONFLICT DO NOTHING;

-- Tool permissions: Owner=0, User=1, ProjectManager=2.
-- Scope grants to the demo catalog; do not modify unrelated tools.
WITH demo_tools AS (
    SELECT t.id, t.type, s.name AS server_name
    FROM tools t
    LEFT JOIN mcp_tools m ON m.tool_id = t.id
    LEFT JOIN mcp_servers s ON s.id = m.mcp_server_id
    WHERE t.is_active AND (
        (t.type = 0 AND t.id = 'e5c726a3-83df-49f0-82c1-fd2f97a1b501'::uuid)
        OR (t.type = 1 AND t.id = md5('yumes-demo-tool-' ||
            CASE s.name WHEN 'Microsoft Learn' THEN 'microsoft-learn'
                        WHEN 'DeepWiki' THEN 'deepwiki' WHEN 'GitHub' THEN 'github'
                        WHEN 'Context7' THEN 'context7' WHEN 'Exa' THEN 'exa' END
            || '-' || m.remote_name)::uuid)
    )
)
INSERT INTO tool_permissions (id, tool_id, role, created_at_utc)
SELECT md5('yumes-demo-tool-permission-' || t.id::text || '-' || r.role)::uuid,
       t.id, r.role, now()
FROM demo_tools t
CROSS JOIN (VALUES (0),(1),(2)) r(role)
WHERE r.role IN (0,2) OR t.server_name IN ('Microsoft Learn','DeepWiki','Context7','Exa')
ON CONFLICT DO NOTHING;

-- Project tools: Active=0, Disabled=1.
-- Enable native tools and tools on enabled, unauthenticated project integrations.
WITH demo_projects AS (
    SELECT p.id FROM generate_series(1,6) n
    JOIN projects p ON p.id = md5('yumes-workspace-project-' || n)::uuid
    WHERE p.is_active
), assignments AS (
    SELECT p.id AS project_id, t.id AS tool_id, 0 AS status
    FROM demo_projects p
    CROSS JOIN tools t
    WHERE t.id = 'e5c726a3-83df-49f0-82c1-fd2f97a1b501'::uuid AND t.type = 0 AND t.is_active
    UNION ALL
    SELECT p.id, t.id,
           CASE WHEN pm.is_enabled AND s.is_active AND s.authentication_type = 0 THEN 0 ELSE 1 END
    FROM demo_projects p
    JOIN project_mcp_servers pm ON pm.project_id = p.id
    JOIN mcp_servers s ON s.id = pm.mcp_server_id
    JOIN mcp_tools m ON m.mcp_server_id = s.id
    JOIN tools t ON t.id = m.tool_id AND t.type = 1 AND t.is_active
    WHERE t.id = md5('yumes-demo-tool-' ||
        CASE s.name WHEN 'Microsoft Learn' THEN 'microsoft-learn'
                    WHEN 'DeepWiki' THEN 'deepwiki' WHEN 'GitHub' THEN 'github'
                    WHEN 'Context7' THEN 'context7' WHEN 'Exa' THEN 'exa' END
        || '-' || m.remote_name)::uuid
)
INSERT INTO project_tools (id, project_id, tool_id, status, created_at_utc)
SELECT md5('yumes-demo-project-tool-' || project_id::text || '-' || tool_id::text)::uuid,
       project_id, tool_id, status, now()
FROM assignments
ON CONFLICT DO NOTHING;

-- Functional disciplines.
INSERT INTO disciplines (id,name,description,is_active,created_at_utc)
SELECT md5('yumes-workspace-discipline-' || n)::uuid,name,description,true,
       now() - interval '5 months' + n * interval '1 day'
FROM (VALUES
    (1,'Engineering','Builds and maintains software systems.'),
    (2,'Quality Assurance','Tests products to ensure they work as expected.'),
    (3,'DevOps','Manages deployment and development infrastructure.'),
    (4,'Design','Shapes user experiences and interfaces.'),
    (5,'Product','Defines product goals and priorities.'),
    (6,'Security','Protects systems, data, and access.')
) data(n,name,description)
ON CONFLICT DO NOTHING;

-- Agents are affiliated with the seeded disciplines by discipline number.
INSERT INTO agents (id,name,description,discipline_id,is_active,created_at_utc,updated_at_utc)
SELECT md5('yumes-workspace-agent-' || n)::uuid,'' || name,description,md5('yumes-workspace-discipline-' || discipline_number)::uuid,true,
       now() - interval '5 months' + n * interval '3 days',now() - n * interval '1 day'
FROM (VALUES
(1,'Product Manager','Defines product goals, priorities, and acceptance criteria.',5),
(2,'Backend Engineer','Backend implementation and API development.',1),
(3,'Code Reviewer','Code quality and maintainability reviews.',1),
(4,'Test Engineer','Automated testing and regression analysis.',2),
(5,'Solution Architect','Architecture design and technical decisions.',1),
(6,'DevOps Engineer','CI/CD and deployment workflows.',3),
(7,'Security Analyst','Security analysis and risk assessment.',6),
(8,'UX/UI Designer','Designs accessible interfaces and user journeys.',4),
(9,'Database Engineer','Database design and query optimization.',1),
(10,'API Engineer','API contracts and integration.',1),
(11,'Performance Analyst','Performance and scalability analysis.',1),
(12,'Integration Tester','Integration and contract testing.',2),
(13,'Cloud Architect','Cloud infrastructure architecture.',1),
(14,'Release Engineer','Release management and delivery.',3),
(15,'Dependency Auditor','Dependency and vulnerability reviews.',6),
(16,'UX Researcher','Studies user needs and validates experience assumptions.',4),
(17,'Sprint Planner','Sprint planning and prioritization.',5),
(18,'Refactoring Engineer','Code modernization and refactoring.',1),
(19,'Quality Reviewer','Engineering quality assessment.',2),
(20,'Reliability Engineer','Reliability and operational readiness.',3)
) data(n,name,description,discipline_number)
ON CONFLICT DO NOTHING;

-- Version history: archived, active, draft. Verify model availability;
-- configure a supported runtime model before executing these agents.
INSERT INTO agent_versions (id,agent_id,version_number,instructions,model,temperature,status,created_at_utc,updated_at_utc,activated_at_utc)
SELECT md5('yumes-workspace-version-' || a.n || '-' || v.n)::uuid,a.id,v.n,
       concat('You are ',a.name,'. ',a.description,' Provide clear, actionable and verifiable results.'),
       'gpt-4.1-mini',0.20,CASE v.n WHEN 1 THEN 2 WHEN 2 THEN 1 ELSE 0 END,
       a.created_at_utc + (v.n-1)*interval '20 days',
       a.created_at_utc + v.n*interval '20 days',
       CASE WHEN v.n IN (1,2) THEN a.created_at_utc+(v.n-1)*interval '20 days'+interval '2 days' END
FROM (SELECT n,id,name,description,created_at_utc FROM generate_series(1,20) n JOIN agents ON id=md5('yumes-workspace-agent-' || n)::uuid) a
CROSS JOIN generate_series(1,3) v(n)
ON CONFLICT DO NOTHING;

-- Grant read-only tools to demo agents according to their discipline.
INSERT INTO agent_tools (id, agent_id, tool_id, created_at_utc)
SELECT md5('yumes-workspace-agent-tool-' || a.id::text || '-' || t.id::text)::uuid,
       a.id, t.id, now()
FROM generate_series(1,20) n
JOIN agents a ON a.id = md5('yumes-workspace-agent-' || n)::uuid AND a.is_active
CROSS JOIN tools t
LEFT JOIN mcp_tools m ON m.tool_id = t.id
LEFT JOIN mcp_servers s ON s.id = m.mcp_server_id
WHERE t.is_active AND (
    (t.id = 'e5c726a3-83df-49f0-82c1-fd2f97a1b501'::uuid AND n IN (1,5,13,17))
    OR (t.id = md5('yumes-demo-tool-' ||
        CASE s.name WHEN 'Microsoft Learn' THEN 'microsoft-learn'
                    WHEN 'DeepWiki' THEN 'deepwiki' WHEN 'GitHub' THEN 'github'
                    WHEN 'Context7' THEN 'context7' WHEN 'Exa' THEN 'exa' END
        || '-' || m.remote_name)::uuid
        AND ((a.discipline_id IN (SELECT md5('yumes-workspace-discipline-' || discipline_number)::uuid FROM (VALUES (1),(2),(3),(6)) AS disciplines(discipline_number)) AND s.name IN ('Microsoft Learn','DeepWiki','Context7','GitHub'))
          OR (a.discipline_id IN (SELECT md5('yumes-workspace-discipline-' || discipline_number)::uuid FROM (VALUES (4),(5)) AS disciplines(discipline_number)) AND s.name IN ('DeepWiki','Exa'))))
)
ON CONFLICT DO NOTHING;

-- Assign the nine team agent profiles to each demo project.
INSERT INTO project_agents (id, project_id, agent_id, status, created_at_utc)
SELECT md5('yumes-workspace-project-agent-' || p.id::text || '-' || a.id::text)::uuid,
       p.id, a.id, 0, now()
FROM generate_series(1,6) n
JOIN projects p ON p.id = md5('yumes-workspace-project-' || n)::uuid AND p.is_active
CROSS JOIN generate_series(1,20) AS slots(agent_number)
JOIN agents a ON a.id = md5('yumes-workspace-agent-' || slots.agent_number)::uuid AND a.is_active
WHERE slots.agent_number IN (1,2,3,4,5,6,7,8,10)
ON CONFLICT DO NOTHING;

-- Initialize independent project version histories from the active catalog version.
-- Only demo registrations are seeded; existing project version histories are preserved.
-- Version status: Draft=0, Active=1, Archived=2.
INSERT INTO project_agent_versions
    (id, project_agent_id, source_catalog_version_id, version_number, instructions,
     model, temperature, status, created_at_utc, updated_at_utc, activated_at_utc)
SELECT md5('yumes-workspace-project-agent-version-' || pa.id::text || '-1')::uuid,
       pa.id, av.id, 1, av.instructions, av.model, av.temperature, 1,
       now(), now(), now()
FROM project_agents pa
JOIN projects p ON p.id = pa.project_id AND p.is_active
JOIN agents a ON a.id = pa.agent_id AND a.is_active
JOIN agent_versions av ON av.agent_id = a.id AND av.status = 1
WHERE pa.id = md5('yumes-workspace-project-agent-' || p.id::text || '-' || a.id::text)::uuid
  AND p.id IN (SELECT md5('yumes-workspace-project-' || n)::uuid FROM generate_series(1,6) n)
  AND a.id IN (SELECT md5('yumes-workspace-agent-' || n)::uuid FROM unnest(ARRAY[1,2,3,4,5,6,7,8,10]) n)
  AND NOT EXISTS (SELECT 1 FROM project_agent_versions pv WHERE pv.project_agent_id = pa.id)
ON CONFLICT DO NOTHING;

-- Six fictional project teams, each covering Product, Design, Engineering, Quality Assurance, DevOps, and Security.
-- Duty states are fictional fixture values, not evidence of running agent executions.
-- Insert leaders first so reporting references always exist.
INSERT INTO team_members (id,name,icon,description,additional_instructions,project_id,agent_id,discipline_id,reports_to_id,status,is_active,created_at_utc,updated_at_utc)
SELECT md5('yumes-workspace-team-' || p.n || '-1')::uuid,
       (ARRAY['Atlas','Morgan','Jordan','Taylor','Casey','Riley'])[p.n],
       'avatar-' || lpad(p.n::text,2,'0'),
       'Coordinates delivery, prioritizes the backlog and reviews acceptance criteria for ' || p.name || '.',
       'Coordinate the team and require human approval for releases.',p.id,a.id,d.id,NULL,1,true,
       greatest(p.created_at_utc,a.created_at_utc,d.created_at_utc)+interval '1 day',now()-interval '2 hours'
FROM generate_series(1,6) n
JOIN projects p0 ON p0.id=md5('yumes-workspace-project-' || n)::uuid
CROSS JOIN LATERAL (SELECT n AS n,p0.id,p0.name,p0.created_at_utc) p
JOIN agents a ON a.id=md5('yumes-workspace-agent-1')::uuid
JOIN disciplines d ON d.id=a.discipline_id
ON CONFLICT DO NOTHING;

INSERT INTO team_members (id,name,icon,description,additional_instructions,project_id,agent_id,discipline_id,reports_to_id,status,is_active,created_at_utc,updated_at_utc)
SELECT md5('yumes-workspace-team-' || p.n || '-' || s.slot)::uuid,
       s.member_name,'avatar-' || lpad((mod(p.n*7+s.slot,24)+1)::text,2,'0'),
       s.responsibility || ' Project: ' || p.name || '.',
       'Work within the project scope; report evidence and blockers to the delivery lead.',
       p.id,a.id,d.id,lead.id,1,true,
       greatest(lead.created_at_utc,a.created_at_utc,d.created_at_utc)+interval '1 day',now()-interval '1 hour'
FROM generate_series(1,6) n
JOIN projects p0 ON p0.id=md5('yumes-workspace-project-' || n)::uuid
CROSS JOIN LATERAL (SELECT n AS n,p0.id,p0.name) p
CROSS JOIN (VALUES
 (2,'Alex',5,1,'Maintains architecture decisions and reviews service boundaries.'),
 (3,'Sam',2,1,'Implements backlog items and maintains service APIs.'),
 (4,'Jamie',10,1,'Owns integration contracts and partner interfaces.'),
 (5,'Drew',4,2,'Maintains regression suites and validates acceptance criteria.'),
 (6,'Robin',3,1,'Reviews changes and tracks engineering quality.'),
 (7,'Cameron',6,3,'Maintains delivery pipelines and release readiness.'),
 (8,'Avery',8,4,'Designs user journeys and reviews interface usability.'),
 (9,'Blair',7,6,'Reviews security risks and recommends safeguards.')
) s(slot,member_name,agent_number,discipline_number,responsibility)
JOIN agents a ON a.id=md5('yumes-workspace-agent-' || s.agent_number)::uuid
JOIN disciplines d ON d.id=a.discipline_id
JOIN team_members lead ON lead.id=md5('yumes-workspace-team-' || p.n || '-1')::uuid AND lead.project_id=p.id AND lead.is_active
ON CONFLICT DO NOTHING;

COMMIT;
