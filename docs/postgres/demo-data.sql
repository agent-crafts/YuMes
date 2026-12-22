-- Fictional operating-workspace fixtures for an isolated, migrated development database.
-- Project delivery narratives and duty states are illustrative, not execution or deployment evidence.
-- No real identities, owner changes, or execution history. Do not run against production.
-- Requires all initialization migrations. Existing fixture records are not overwritten.
BEGIN;

INSERT INTO users (id, google_subject, display_name, email, role, is_active, created_at_utc)
SELECT md5('yumes-workspace-user-' || n)::uuid, 'yumes-workspace-subject-' || n,
       names[n], 'workspace.user' || n || '@example.com', CASE WHEN n IN (1, 6, 11) THEN 2 ELSE 1 END, true,
       now() - interval '5 months' + n * interval '2 days'
FROM generate_series(1,15) AS n
CROSS JOIN (SELECT ARRAY['Adam Morgan','Sarah Mitchell','Omar Hassan','Emma Wilson','Daniel Brooks','Lina Ahmed','James Carter','Sophia Clark','Youssef Ali','Olivia Parker','Noah Bennett','Maya Ibrahim','Lucas Reed','Nora Khaled','Ethan Cooper'] AS names) data
ON CONFLICT DO NOTHING;

INSERT INTO departments (id,name,description,is_active,created_at_utc)
SELECT md5('yumes-workspace-department-' || n)::uuid,name,description,true,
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

INSERT INTO projects (id,name,description,logo_url,is_active,created_at_utc,updated_at_utc)
SELECT md5('yumes-workspace-project-' || n)::uuid,name,description,NULL,true,
       now() - interval '14 months' + n * interval '25 days',now() - n * interval '2 days'
FROM (VALUES
(1,'YuMes','A workspace for organizing teams, projects, and AI-powered work.'),
(2,'Atlas','Modernization program with migrated service boundaries and contract tests; current work covers remaining legacy integrations.'),
(3,'Nexus','Established integration platform with versioned API contracts and gateway policies; current work covers partner onboarding.'),
(4,'Sentinel','Operational monitoring platform with alert routing and service dashboards; current work covers trace coverage and incident readiness.'),
(5,'Pulse','Engineering analytics workspace with delivery dashboards and recurring reporting; current work covers data quality and trend analysis.'),
(6,'Horizon','Active delivery program with specification and review workflows; current work covers automated acceptance checks.')
) data(n,name,description)
ON CONFLICT DO NOTHING;

INSERT INTO project_members (id,project_id,user_id,created_at_utc)
SELECT md5('yumes-workspace-membership-' || p.n || '-' || u.n)::uuid,p.id,u.id,
       greatest(p.created_at_utc,u.created_at_utc) + interval '1 day'
FROM (SELECT n,id,created_at_utc FROM generate_series(1,6) n JOIN projects ON id=md5('yumes-workspace-project-' || n)::uuid) p
CROSS JOIN (SELECT n,id,created_at_utc FROM generate_series(1,15) n JOIN users ON id=md5('yumes-workspace-user-' || n)::uuid AND google_subject='yumes-workspace-subject-' || n) u
WHERE mod(u.n+p.n,5) IN (0,1)
ON CONFLICT DO NOTHING;

-- AgentRole: ProductManager=8, Designer=9, SoftwareEngineer=10,
-- QaEngineer=11, DevOpsEngineer=12, SecurityAnalyst=13.
INSERT INTO agents (id,name,description,role,department_id,is_active,created_at_utc,updated_at_utc)
SELECT md5('yumes-workspace-agent-' || n)::uuid,'' || name,description,role,md5('yumes-workspace-department-' || CASE role WHEN 8 THEN 5 WHEN 9 THEN 4 WHEN 10 THEN 1 WHEN 11 THEN 2 WHEN 12 THEN 3 WHEN 13 THEN 6 END)::uuid,true,
       now() - interval '5 months' + n * interval '3 days',now() - n * interval '1 day'
FROM (VALUES
(1,'Product Manager','Defines product goals, priorities, and acceptance criteria.',8),
(2,'Backend Engineer','Backend implementation and API development.',10),
(3,'Code Reviewer','Code quality and maintainability reviews.',10),
(4,'Test Engineer','Automated testing and regression analysis.',11),
(5,'Solution Architect','Architecture design and technical decisions.',10),
(6,'DevOps Engineer','CI/CD and deployment workflows.',12),
(7,'Security Analyst','Security analysis and risk assessment.',13),
(8,'UX/UI Designer','Designs accessible interfaces and user journeys.',9),
(9,'Database Engineer','Database design and query optimization.',10),
(10,'API Engineer','API contracts and integration.',10),
(11,'Performance Analyst','Performance and scalability analysis.',10),
(12,'Integration Tester','Integration and contract testing.',11),
(13,'Cloud Architect','Cloud infrastructure architecture.',10),
(14,'Release Engineer','Release management and delivery.',12),
(15,'Dependency Auditor','Dependency and vulnerability reviews.',13),
(16,'UX Researcher','Studies user needs and validates experience assumptions.',9),
(17,'Sprint Planner','Sprint planning and prioritization.',8),
(18,'Refactoring Engineer','Code modernization and refactoring.',10),
(19,'Quality Reviewer','Engineering quality assessment.',11),
(20,'Reliability Engineer','Reliability and operational readiness.',12)
) data(n,name,description,role)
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

-- Six fictional project teams, each covering Product, Design, Engineering, Quality Assurance, DevOps, and Security.
-- Duty states are fictional fixture values, not evidence of running agent executions.
-- Insert leaders first so reporting references always exist.
INSERT INTO team_members (id,name,icon,description,additional_instructions,project_id,agent_id,department_id,reports_to_id,status,is_active,created_at_utc,updated_at_utc)
SELECT md5('yumes-workspace-team-' || p.n || '-1')::uuid,
       (ARRAY['Atlas','Morgan','Jordan','Taylor','Casey','Riley'])[p.n],
       'avatar-' || lpad(p.n::text,2,'0'),
       'Coordinates delivery, prioritizes the backlog and reviews acceptance criteria for ' || p.name || '.',
       'Coordinate the team and require human approval for releases.',p.id,a.id,d.id,NULL,2,true,
       greatest(p.created_at_utc,a.created_at_utc,d.created_at_utc)+interval '1 day',now()-interval '2 hours'
FROM generate_series(1,6) n
JOIN projects p0 ON p0.id=md5('yumes-workspace-project-' || n)::uuid
CROSS JOIN LATERAL (SELECT n AS n,p0.id,p0.name,p0.created_at_utc) p
JOIN agents a ON a.id=md5('yumes-workspace-agent-1')::uuid
JOIN departments d ON d.id=md5('yumes-workspace-department-5')::uuid
ON CONFLICT DO NOTHING;

INSERT INTO team_members (id,name,icon,description,additional_instructions,project_id,agent_id,department_id,reports_to_id,status,is_active,created_at_utc,updated_at_utc)
SELECT md5('yumes-workspace-team-' || p.n || '-' || s.slot)::uuid,
       s.member_name,'avatar-' || lpad((mod(p.n*7+s.slot,24)+1)::text,2,'0'),
       s.responsibility || ' Project: ' || p.name || '.',
       'Work within the project scope; report evidence and blockers to the delivery lead.',
       p.id,a.id,d.id,lead.id,CASE WHEN mod(p.n+s.slot,4)=0 THEN 1 ELSE 2 END,true,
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
) s(slot,member_name,agent_number,department_number,responsibility)
JOIN agents a ON a.id=md5('yumes-workspace-agent-' || s.agent_number)::uuid
JOIN departments d ON d.id=md5('yumes-workspace-department-' || s.department_number)::uuid
JOIN team_members lead ON lead.id=md5('yumes-workspace-team-' || p.n || '-1')::uuid AND lead.project_id=p.id AND lead.is_active
ON CONFLICT DO NOTHING;

-- Enable only the synthetic agents assigned to the six synthetic teams.
INSERT INTO project_agents (id, project_id, agent_id, status, created_at_utc)
SELECT DISTINCT md5('yumes-workspace-project-agent-' || m.project_id::text || '-' || m.agent_id::text)::uuid,
       m.project_id, m.agent_id, 0, transaction_timestamp()
FROM team_members m
JOIN projects p ON p.id = m.project_id AND p.is_active
JOIN agents a ON a.id = m.agent_id AND a.is_active
WHERE m.is_active
  AND m.project_id IN (SELECT md5('yumes-workspace-project-' || n)::uuid FROM generate_series(1,6) n)
  AND m.agent_id IN (SELECT md5('yumes-workspace-agent-' || n)::uuid FROM generate_series(1,20) n)
  AND m.id IN (SELECT md5('yumes-workspace-team-' || p || '-' || s)::uuid
               FROM generate_series(1,6) p CROSS JOIN generate_series(1,9) s)
ON CONFLICT DO NOTHING;

-- Native tool catalog: Native=0. Preserve existing catalog settings.
INSERT INTO tools (id, name, display_name, description, type, is_active, created_at_utc, input_schema)
VALUES ('e5c726a3-83df-49f0-82c1-fd2f97a1b501', 'list_engineering_agents',
        'List Engineering Agents',
        'Lists configured YuMes agents with their IDs, names, roles, descriptions and availability in the selected project. Does not indicate duty or workload availability.',
        0, true, CURRENT_TIMESTAMP, '{"type":"object","properties":{}}'::jsonb)
ON CONFLICT DO NOTHING;

-- Populate the known parameterless native tool snapshot without changing permissions or status.
UPDATE tools SET input_schema = '{"type":"object","properties":{}}'::jsonb
WHERE name = 'list_engineering_agents' AND type = 0 AND is_active AND input_schema IS NULL;

-- Enable only the synthetic tool in the six synthetic projects; preserve existing project settings.
INSERT INTO project_tools (id, project_id, tool_id, status, created_at_utc)
SELECT md5('yumes-workspace-project-tool-' || p.id::text || '-' || t.id::text)::uuid,
       p.id, t.id, 0, CURRENT_TIMESTAMP
FROM generate_series(1,6) n
JOIN projects p ON p.id = md5('yumes-workspace-project-' || n)::uuid AND p.is_active
JOIN tools t ON t.id = 'e5c726a3-83df-49f0-82c1-fd2f97a1b501' AND t.type = 0 AND t.is_active
ON CONFLICT DO NOTHING;

-- Assign only the two fixture software engineers responsible for architecture; never grant access to real agents.
INSERT INTO agent_tools (id, agent_id, tool_id, created_at_utc)
SELECT md5('yumes-workspace-agent-tool-' || a.id::text || '-' || t.id::text)::uuid,
       a.id, t.id, CURRENT_TIMESTAMP
FROM (VALUES (5), (13)) fixture(n)
JOIN agents a ON a.id = md5('yumes-workspace-agent-' || fixture.n)::uuid
JOIN tools t ON t.name = 'list_engineering_agents' AND t.type = 0
WHERE a.role = 10 AND a.is_active AND t.is_active
ON CONFLICT DO NOTHING;

-- User-role permissions remain explicit; no automatic grants.

COMMIT;
