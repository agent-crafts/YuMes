using YuMes.Agentic.Mcp.Authentication;
using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using System.Text.Json;
using System.Xml.Linq;
using YuMes.Domain.Catalogs;
using YuMes.Domain.Enums;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using YuMes.Infrastructure.Persistence;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using YuMes.Agentic.Mcp;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.IntegrationTests.Repositories;

namespace YuMes.IntegrationTests.Web;

public sealed class McpServerMediatorTests
{
    private const string TestToken = "test-token";

    [PostgreSqlFact]
    public async Task Owner_can_register_a_server_without_connecting_then_save_credentials_and_test_it()
    {
        var owner = User.CreateOwner("mcp-test-owner", "mcp-owner@example.org");
        var name = $"MCP test {Guid.NewGuid():N}";
        var endpoint = $"https://example.org/mcp/{Guid.NewGuid():N}";
        Guid? serverId = null;
        Guid? linkedToolId = null;
        var connectionString = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES");

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:YuMes"] = connectionString }));
            builder.ConfigureServices(services =>
            {
                services.AddScoped<IUserRepository>(_ => new UserAccessTests.DirectoryStub(owner));
                services.AddSingleton<IMcpToolDiscovery, TestDiscovery>();
            });
        });

        try
        {
            using var client = CreateOwnerClient(factory, owner);
            const string catalog = "/studio/integration";
            var integrationsHtml = await client.GetStringAsync(catalog);
            Assert.Contains("name=\"icon\"", integrationsHtml);
            Assert.Contains("value=\"github\"", integrationsHtml);
            var spriteLinks = Regex.Matches(integrationsHtml, @"href=""(?<url>[^""]*/images/connectors/brands\.svg\?v=[^#""&]+)#(?<id>[^""]+)""")
                .Select(match => (Url: match.Groups["url"].Value, Id: match.Groups["id"].Value)).ToArray();
            var spriteUrl = Assert.Single(spriteLinks.Select(link => link.Url).Distinct());
            Assert.Equal(McpServerIcons.BrandOptions.Select(icon => icon.Id).OrderBy(id => id),
                spriteLinks.Select(link => link.Id).Distinct().OrderBy(id => id));
            Assert.DoesNotContain("/images/connectors/github.svg", integrationsHtml);
            using var spriteResponse = await client.GetAsync(spriteUrl);
            Assert.Equal(HttpStatusCode.OK, spriteResponse.StatusCode);
            Assert.Equal("image/svg+xml", spriteResponse.Content.Headers.ContentType?.MediaType);
            var sprite = XDocument.Parse(await spriteResponse.Content.ReadAsStringAsync());
            XNamespace svg = "http://www.w3.org/2000/svg";
            var symbols = sprite.Root!.Elements(svg + "symbol").ToArray();
            Assert.Equal(McpServerIcons.BrandOptions.Select(icon => icon.Id).OrderBy(id => id),
                symbols.Select(symbol => (string)symbol.Attribute("id")!).OrderBy(id => id));
            Assert.All(symbols, symbol => Assert.NotNull(symbol.Attribute("viewBox")));
            var allIds = sprite.Descendants().Attributes("id").Select(id => id.Value).ToArray();
            Assert.Equal(allIds.Length, allIds.Distinct(StringComparer.Ordinal).Count());
            Assert.DoesNotContain("name=\"icon\" value=\"server-cog\"", integrationsHtml);
            Assert.DoesNotContain("name=\"icon\" value=\"tool-mcp\"", integrationsHtml);
            Assert.Contains("data-icon-picker", integrationsHtml);
            Assert.Contains("popover=\"manual\"", integrationsHtml);
            Assert.Contains("data-icon-picker-popover", integrationsHtml);
            Assert.Contains("Choose integration icon", integrationsHtml);
            Assert.Contains("Manage credentials, connectivity, and tools in the integration profile.", integrationsHtml);
            Assert.DoesNotContain("name=\"bearerToken\"", integrationsHtml);
            var registrationToken = Regex.Match(integrationsHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            Assert.NotEmpty(registrationToken);
            using var rejectedForm = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = registrationToken,
                ["name"] = name,
                ["endpoint"] = endpoint,
                ["authenticationType"] = "BearerToken",
                ["icon"] = "server-cog"
            });
            using var rejectedResponse = await client.PostAsync($"{catalog}/register", rejectedForm);
            Assert.Equal(HttpStatusCode.OK, rejectedResponse.StatusCode);
            Assert.Contains("choose a brand icon", await rejectedResponse.Content.ReadAsStringAsync());
            Assert.DoesNotContain(name, await client.GetStringAsync(catalog));

            using var registrationForm = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = registrationToken,
                ["name"] = name,
                ["endpoint"] = endpoint,
                ["authenticationType"] = "BearerToken",
                ["icon"] = "github"
            });
            using var registrationResponse = await client.PostAsync($"{catalog}/register", registrationForm);
            Assert.Equal(HttpStatusCode.OK, registrationResponse.StatusCode);
            using var registrationResult = JsonDocument.Parse(await registrationResponse.Content.ReadAsStringAsync());
            var profile = registrationResult.RootElement.GetProperty("redirect").GetString()!;
            serverId = Guid.Parse(profile.Split('/').Last());

            var discovery = (TestDiscovery)factory.Services.GetRequiredService<IMcpToolDiscovery>();
            Assert.Equal(0, discovery.Calls);
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var saved = await scope.ServiceProvider.GetRequiredService<IMcpServerRepository>().GetByIdAsync(serverId.Value);
                Assert.NotNull(saved);
                Assert.Equal(McpAuthenticationType.BearerToken, saved.AuthenticationType);
                Assert.Equal("github", saved.Icon);
                Assert.True(saved.IsActive);
            }

            Assert.Contains(name, await client.GetStringAsync(catalog));
            Assert.Contains("id=\"integrations-heading\"", integrationsHtml);
            Assert.Contains("Workspace Integrations", integrationsHtml);
            Assert.Contains("Integration name", integrationsHtml);
            Assert.Contains("Add integration", integrationsHtml);
            Assert.DoesNotContain("MCP Server", integrationsHtml);
            Assert.DoesNotContain("tool-catalog-tabs", integrationsHtml);
            Assert.Matches(@"<a[^>]*href=""/studio/integration""[^>]*aria-current=""page""|<a[^>]*aria-current=""page""[^>]*href=""/studio/integration""", integrationsHtml);
            var nativeToolsHtml = await client.GetStringAsync("/studio/tools");
            Assert.Contains("id=\"tools-heading\"", nativeToolsHtml);
            Assert.DoesNotContain("tool-catalog-tabs", nativeToolsHtml);
            var mcpToolsHtml = await client.GetStringAsync($"/studio/tools?type=Mcp&serverId={serverId.Value}");
            Assert.Contains("id=\"tools-heading\"", mcpToolsHtml);
            Assert.Contains("tools-heading", mcpToolsHtml);
            Assert.DoesNotContain("id=\"add-tool-dialog\"", mcpToolsHtml);

            var profileHtml = await client.GetStringAsync(profile);
            Assert.Contains("Integrations", profileHtml);
            Assert.Contains($"href=\"{spriteUrl}#github\"", profileHtml);
            Assert.DoesNotContain("/images/connectors/github.svg", profileHtml);
            Assert.Contains("Integration information", profileHtml);
            Assert.Contains("Delete integration", profileHtml);
            Assert.DoesNotContain("<h2>Manage integration</h2>", profileHtml);
            Assert.Contains("data-mcp-button-loading=\"Testing…\"", profileHtml);
            Assert.Contains("data-mcp-button-label", profileHtml);
            Assert.DoesNotContain("data-skip-initial-loader=\"true\"", profileHtml);
            Assert.Contains("aria-controls=\"mcp-edit-dialog\"", profileHtml);
            Assert.Contains("id=\"edit-mcp-name\"", profileHtml);
            Assert.Contains("id=\"edit-mcp-endpoint\"", profileHtml);
            Assert.DoesNotContain("MCP Server", profileHtml);
            var antiforgeryToken = Regex.Match(profileHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            Assert.NotEmpty(antiforgeryToken);

            using var testForm = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = antiforgeryToken,
                ["temporary"] = "true",
                ["bearerToken"] = TestToken
            });
            using var testResponse = await client.PostAsync($"{profile}/test", testForm);

            Assert.Equal(HttpStatusCode.Redirect, testResponse.StatusCode);
            var testedProfile = await client.GetStringAsync(testResponse.Headers.Location!);
            Assert.Contains("1 tools discovered.", testedProfile);
            Assert.Contains("data-skip-initial-loader=\"true\"", testedProfile);
            Assert.DoesNotContain("data-skip-initial-loader=\"true\"", await client.GetStringAsync(profile));
            Assert.Equal(1, discovery.Calls);

            client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
            using var inlineTest = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = antiforgeryToken,
                ["temporary"] = "true",
                ["bearerToken"] = TestToken
            });
            using var inlineTestResponse = await client.PostAsync($"{profile}/test", inlineTest);
            Assert.Equal(HttpStatusCode.OK, inlineTestResponse.StatusCode);
            using var inlineResult = JsonDocument.Parse(await inlineTestResponse.Content.ReadAsStringAsync());
            Assert.True(inlineResult.RootElement.GetProperty("success").GetBoolean());
            Assert.Equal(2, discovery.Calls);
            client.DefaultRequestHeaders.Remove("X-Requested-With");

            var editedName = name + " edited";
            using var renameForm = EditForm(antiforgeryToken, editedName, endpoint, "BearerToken", "github");
            using var renameResponse = await client.PostAsync($"{profile}/edit", renameForm);
            Assert.Equal(HttpStatusCode.Redirect, renameResponse.StatusCode);
            Assert.Contains(editedName, await client.GetStringAsync(profile));
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var saved = await scope.ServiceProvider.GetRequiredService<IMcpServerRepository>().GetByIdAsync(serverId.Value);
                Assert.NotNull(saved);
                Assert.Equal(editedName, saved.Name);
                Assert.True(saved.IsActive);
            }

            using var invalidForm = EditForm(antiforgeryToken, editedName, "http://example.org/mcp", "BearerToken", "github");
            using var invalidResponse = await client.PostAsync($"{profile}/edit", invalidForm);
            Assert.Equal(HttpStatusCode.OK, invalidResponse.StatusCode);
            var invalidHtml = await invalidResponse.Content.ReadAsStringAsync();
            Assert.Contains("data-mcp-edit-error=\"true\"", invalidHtml);
            Assert.Contains("Check the name, HTTPS endpoint", invalidHtml);
            Assert.Contains("http://example.org/mcp", invalidHtml);

            var newEndpoint = endpoint + "/updated";
            using var connectionEditForm = EditForm(antiforgeryToken, editedName, newEndpoint, "Basic", "github");
            using var connectionEditResponse = await client.PostAsync($"{profile}/edit", connectionEditForm);
            Assert.Equal(HttpStatusCode.Redirect, connectionEditResponse.StatusCode);
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var saved = await scope.ServiceProvider.GetRequiredService<IMcpServerRepository>().GetByIdAsync(serverId.Value);
                Assert.NotNull(saved);
                Assert.Equal(newEndpoint, saved.Endpoint);
                Assert.Equal(McpAuthenticationType.Basic, saved.AuthenticationType);
                Assert.True(saved.IsActive);
            }
            Assert.Equal(2, discovery.Calls);

            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var services = scope.ServiceProvider;
                var server = await services.GetRequiredService<IMcpServerRepository>().GetByIdAsync(serverId.Value);
                var tool = Tool.Create("test_linked_tool", "Linked test tool", "Test", ToolType.Mcp, """{"type":"object"}""");
                services.GetRequiredService<IToolRepository>().Add(tool);
                services.GetRequiredService<IMcpToolRepository>().Add(McpTool.Create(tool, server!, tool.Name));
                await services.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
                linkedToolId = tool.Id;
            }
            using var blockedForm = EditForm(antiforgeryToken, editedName, newEndpoint + "/different", "Basic", "github");
            using var blockedResponse = await client.PostAsync($"{profile}/edit", blockedForm);
            Assert.Equal(HttpStatusCode.OK, blockedResponse.StatusCode);
            Assert.Contains("Remove imported tools before changing the endpoint.", await blockedResponse.Content.ReadAsStringAsync());
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var saved = await scope.ServiceProvider.GetRequiredService<IMcpServerRepository>().GetByIdAsync(serverId.Value);
                Assert.Equal(newEndpoint, saved!.Endpoint);
            }
        }
        finally
        {
            await using var scope = factory.Services.CreateAsyncScope();
            var servers = scope.ServiceProvider.GetRequiredService<IMcpServerRepository>();

            if (linkedToolId is { } toolId)
            {
                var remoteTools = scope.ServiceProvider.GetRequiredService<IMcpToolRepository>();
                var tools = scope.ServiceProvider.GetRequiredService<IToolRepository>();
                if (await remoteTools.GetByToolIdAsync(toolId) is { } remote) remoteTools.Remove(remote);
                if (await tools.GetByIdAsync(toolId) is { } tool) tools.Remove(tool);
                await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
            }

            if (serverId is { } id && await servers.GetByIdAsync(id) is { } saved)
            {
                servers.Remove(saved);
                await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChangesAsync();
            }
        }
    }

    [PostgreSqlFact]
    public async Task Project_profile_sections_show_project_integrations_beside_navigation()
    {
        var owner = User.CreateOwner("project-profile-owner", "project-profile-owner@example.org");
        var project = Project.Create($"Profile {Guid.NewGuid():N}");
        var server = McpServer.Create($"Integration {Guid.NewGuid():N}", "https://example.org/mcp");
        var otherProject = Project.Create($"Other {Guid.NewGuid():N}");

        var connectionString = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES");
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:YuMes"] = connectionString }));
            builder.ConfigureServices(services => services.AddScoped<IUserRepository>(_ => new UserAccessTests.DirectoryStub(owner)));
        });
        await using (var setup = factory.Services.CreateAsyncScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<YuMes.Infrastructure.Persistence.YuMesDbContext>();
            db.AddRange(project, otherProject, server, ProjectMcpServer.Create(project.Id, server.Id, true, "{}"));
            await db.SaveChangesAsync();
        }
        try
        {
            using var client = CreateOwnerClient(factory, owner);
            using var projectRedirect = await client.GetAsync($"/projects/{project.Id}/integrations/{server.Id}");
            Assert.Equal(HttpStatusCode.Redirect, projectRedirect.StatusCode);
            var enabledProfile = await client.GetStringAsync(projectRedirect.Headers.Location!);
            var disabledProfile = await client.GetStringAsync($"/studio/integration/{server.Id}?projectId={otherProject.Id}");
            var configuration = await client.GetStringAsync($"/studio/integration/{server.Id}?projectId={project.Id}&tab=configurations");
            Assert.Contains("data-mcp-profile-tab=\"configurations\"", configuration);
            Assert.Contains("data-mcp-profile-panel=\"configurations\"", configuration);
            Assert.Contains("data-integration-dialog=\"project-status-dialog\"", enabledProfile);
            Assert.Contains("Integration availability", enabledProfile);
            Assert.Contains("Disable Integration", enabledProfile);
            Assert.Contains("data-integration-dialog=\"project-status-dialog\"", disabledProfile);
            Assert.Contains("Enable Integration", disabledProfile);
            Assert.Contains("This integration is disabled in the selected project.", disabledProfile);
            var overview = await client.GetStringAsync($"/Projects/Profile/{project.Id}");
            Assert.Contains("Project profile sections", overview);
            Assert.Contains("data-project-profile-panel=\"overview\"", overview);
            var agents = await client.GetStringAsync($"/Projects/Profile/{project.Id}?tab=agents");
            Assert.Matches(@"data-project-profile-tab=""agents""[^>]*aria-current=""page""|aria-current=""page""[^>]*data-project-profile-tab=""agents""", agents);
            Assert.Contains("data-project-profile-panel=\"agents\"", agents);
            var integrations = await client.GetStringAsync($"/Projects/Profile/{project.Id}?tab=integrations");
            Assert.Matches(@"data-project-profile-tab=""integrations""[^>]*aria-current=""page""|aria-current=""page""[^>]*data-project-profile-tab=""integrations""", integrations);
            Assert.Contains(server.Name, integrations);
            Assert.Contains($"/studio/integration/{server.Id}?projectId={project.Id}", integrations, StringComparison.OrdinalIgnoreCase);
            var members = await client.GetStringAsync($"/Projects/Profile/{project.Id}?tab=members");
            Assert.Matches(@"data-project-profile-tab=""members""[^>]*aria-current=""page""|aria-current=""page""[^>]*data-project-profile-tab=""members""", members);
            Assert.Contains("Assigned members", members);
        }
        finally
        {
            await using var cleanup = factory.Services.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<YuMes.Infrastructure.Persistence.YuMesDbContext>();
            db.ProjectMcpServers.RemoveRange(db.ProjectMcpServers.Where(x => x.ProjectId == project.Id));
            await db.SaveChangesAsync();
            db.McpServers.Remove(server);
            db.Projects.RemoveRange(project, otherProject);
            await db.SaveChangesAsync();
        }
    }

    [PostgreSqlFact]
    public async Task Tools_controller_dispatches_catalog_profile_and_mutations_through_mediator()
    {
        var owner = User.CreateOwner("tools-mediator-owner", "tools-mediator-owner@example.org");
        var suffix = Guid.NewGuid().ToString("N");
        var tool = Tool.Create($"tool_{suffix}", $"Tool {suffix}", "Synthetic test tool", ToolType.Native, """{"type":"object"}""");
        var project = Project.Create($"Native project {suffix}");
        var agent = Agent.Create($"Engineer {suffix}", AgentRole.SoftwareEngineer, "Synthetic test agent");
        var connectionString = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES");

        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:YuMes"] = connectionString }));
            builder.ConfigureServices(services => services.AddScoped<IUserRepository>(_ => new UserAccessTests.DirectoryStub(owner)));
        });

        await using (var setup = factory.Services.CreateAsyncScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<YuMesDbContext>();
            db.AddRange(tool, agent, project);
            await db.SaveChangesAsync();
        }

        try
        {
            using var client = CreateOwnerClient(factory, owner);
            const string catalog = "/studio/tools?type=Native";
            var profile = $"/studio/tools/{tool.Id}";
            Assert.Contains(tool.DisplayName, await client.GetStringAsync(catalog));
            var profileHtml = await client.GetStringAsync($"{profile}?projectId={project.Id}");
            Assert.Contains("id=\"tool-heading\"", profileHtml);
            Assert.Contains(agent.Name, await client.GetStringAsync($"{profile}/agents/search?query={suffix}"));
            Assert.Contains("Available native tools", await client.GetStringAsync("/studio/tools/native/available"));

            var token = Regex.Match(profileHtml, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            Assert.NotEmpty(token);

            async Task<HttpResponseMessage> Post(string path, params (string Name, string Value)[] fields)
            {
                using var content = new FormUrlEncodedContent(fields
                    .Append(("__RequestVerificationToken", token))
                    .Select(field => new KeyValuePair<string, string>(field.Item1, field.Item2)));
                return await client.PostAsync(path, content);
            }

            using var rejectedRegistration = await Post("/studio/tools/native/register", ("selected", $"unknown_{suffix}"));
            Assert.Equal(HttpStatusCode.Conflict, rejectedRegistration.StatusCode);

            using var invalidAssignment = await Post($"{profile}/permissions", ("agentIds", Guid.Empty.ToString()));
            Assert.Equal(HttpStatusCode.BadRequest, invalidAssignment.StatusCode);
            using var assignment = await Post($"{profile}/permissions", ("agentIds", agent.Id.ToString()));
            Assert.Equal(HttpStatusCode.Redirect, assignment.StatusCode);
            using var userPermissions = await Post($"{profile}/user-permissions", ("roles", UserRole.Owner.ToString()));
            Assert.Equal(HttpStatusCode.Redirect, userPermissions.StatusCode);

            var renamed = $"Renamed {suffix}";
            using var rename = await Post($"{profile}/rename", ("displayName", renamed));
            Assert.Equal(HttpStatusCode.Redirect, rename.StatusCode);
            Assert.Contains(renamed, await client.GetStringAsync(profile));

            using var mismatch = await Post($"{profile}/manage?projectId={project.Id}", ("operation", "Enable"), ("confirmationName", tool.DisplayName));
            Assert.Equal(HttpStatusCode.Redirect, mismatch.StatusCode);
            await using (var check = factory.Services.CreateAsyncScope())
            {
                var saved = await check.ServiceProvider.GetRequiredService<IToolRepository>().GetByIdAsync(tool.Id);
                Assert.NotNull(saved);
                Assert.Null(await check.ServiceProvider.GetRequiredService<YuMesDbContext>().ProjectTools.SingleOrDefaultAsync(x => x.ProjectId == project.Id && x.ToolId == tool.Id));
                Assert.Equal(renamed, saved.DisplayName);
                Assert.Equal(agent.Id, Assert.Single(saved.Permissions).AgentId);
                Assert.Equal(UserRole.Owner, Assert.Single(saved.UserPermissions).Role);
            }

            using var enable = await Post($"{profile}/manage?projectId={project.Id}", ("operation", "Enable"), ("confirmationName", renamed));
            Assert.Equal(HttpStatusCode.Redirect, enable.StatusCode);
            await using (var check = factory.Services.CreateAsyncScope())
            {
                var saved = await check.ServiceProvider.GetRequiredService<YuMesDbContext>().ProjectTools.SingleAsync(x => x.ProjectId == project.Id && x.ToolId == tool.Id);
                Assert.Equal(ToolStatus.Active, saved.Status);
            }

            using var disable = await Post($"{profile}/manage?projectId={project.Id}", ("operation", "Disable"), ("confirmationName", renamed));
            Assert.Equal(HttpStatusCode.Redirect, disable.StatusCode);
            await using (var check = factory.Services.CreateAsyncScope())
            {
                var saved = await check.ServiceProvider.GetRequiredService<YuMesDbContext>().ProjectTools.SingleAsync(x => x.ProjectId == project.Id && x.ToolId == tool.Id);
                Assert.Equal(ToolStatus.Disabled, saved.Status);
            }

            using var remove = await Post($"{profile}/manage?projectId={project.Id}", ("operation", "Delete"), ("confirmationName", renamed));
            Assert.Equal(HttpStatusCode.Redirect, remove.StatusCode);
            using var missingProfile = await client.GetAsync(profile);
            Assert.Equal(HttpStatusCode.NotFound, missingProfile.StatusCode);
            using var missingSearch = await client.GetAsync($"{profile}/agents/search?query={suffix}");
            Assert.Equal(HttpStatusCode.NotFound, missingSearch.StatusCode);
        }
        finally
        {
            await using var cleanup = factory.Services.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<YuMesDbContext>();
            db.Tools.RemoveRange(await db.Tools.IgnoreQueryFilters().Where(item => item.Id == tool.Id).ToListAsync());
            await db.SaveChangesAsync();
            db.Agents.RemoveRange(await db.Agents.Where(item => item.Id == agent.Id).ToListAsync());
            db.Projects.Remove(project);
            await db.SaveChangesAsync();
        }
    }

    [PostgreSqlFact]
    public async Task Integration_profile_tools_support_discovery_and_server_scoped_lifecycle_for_owners()
    {
        var owner = User.CreateOwner("integration-tools-owner", "integration-tools-owner@example.org");
        var suffix = Guid.NewGuid().ToString("N");
        var server = McpServer.Create($"Tools {suffix}", $"https://example.org/mcp/{suffix}");
        var other = McpServer.Create($"Other {suffix}", $"https://example.org/mcp/other/{suffix}");
        var remoteName = $"remote_{suffix}";
        var project = Project.Create($"Tools project {suffix}");
        var secondProject = Project.Create($"Other project {suffix}");
        var manager = User.CreateMember($"manager-{suffix}", $"manager-{suffix}@example.org");
        typeof(User).GetField("<Role>k__BackingField", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!
            .SetValue(manager, UserRole.ProjectManager);
        project.AssignProjectManager(manager.Id);
        var connectionString = Environment.GetEnvironmentVariable("YUMES_TEST_POSTGRES");
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) => config.AddInMemoryCollection(
                new Dictionary<string, string?> { ["ConnectionStrings:YuMes"] = connectionString }));
            builder.ConfigureServices(services =>
            {
                services.AddScoped<IUserRepository>(_ => new UserAccessTests.DirectoryStub(owner));
                services.AddSingleton<IMcpToolDiscovery>(new AnonymousDiscovery(remoteName));
            });
        });
        await using (var setup = factory.Services.CreateAsyncScope())
        {
            var db = setup.ServiceProvider.GetRequiredService<YuMesDbContext>();
            db.AddRange(server, other, project, secondProject, manager,
                ProjectMember.Create(project.Id, manager.Id, UserRole.ProjectManager),
                ProjectMcpServer.Create(project.Id, server.Id, true, "{}"),
                ProjectMcpServer.Create(secondProject.Id, server.Id, true, "{}"));
            await db.SaveChangesAsync();
        }

        try
        {
            using var client = CreateOwnerClient(factory, owner);
            var profile = $"/studio/integration/{server.Id}";
            var toolsUrl = $"{profile}?projectId={project.Id}&tab=tools";
            var html = await client.GetStringAsync(toolsUrl);
            Assert.Equal(new[] { "overview", "tools", "configurations", "playground" },
                Regex.Matches(html, @"data-mcp-profile-tab=""([^""]+)""").Select(m => m.Groups[1].Value));
            Assert.Matches(@"<a[^>]*data-mcp-profile-tab=""tools""[^>]*aria-current=""page""", html);
            Assert.Contains("No tools imported", html);
            using var legacy = await client.GetAsync($"{profile}/tools?projectId={project.Id}");
            Assert.Equal(HttpStatusCode.Redirect, legacy.StatusCode);
            Assert.Contains("tab=tools", legacy.Headers.Location!.OriginalString);
            Assert.Contains($"projectId={project.Id}", legacy.Headers.Location.OriginalString);

            var token = Regex.Match(html, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""").Groups[1].Value;
            Assert.NotEmpty(token);
            Task<HttpResponseMessage> Post(string path, params (string Key, string Value)[] fields) =>
                client.PostAsync(path, new FormUrlEncodedContent(fields.Append(("__RequestVerificationToken", token))
                    .Select(field => new KeyValuePair<string, string>(field.Item1, field.Item2))));

            using var fallback = await Post($"{profile}/discover-tools?projectId={project.Id}");
            Assert.Equal(HttpStatusCode.OK, fallback.StatusCode);
            var fallbackHtml = await fallback.Content.ReadAsStringAsync();
            Assert.Contains("data-mcp-profile-panel=\"tools\"", fallbackHtml);
            Assert.Contains("data-mcp-discovery-dialog", fallbackHtml);
            Assert.Contains(remoteName, fallbackHtml);

            client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
            using var discovery = await Post($"{profile}/discover-tools?projectId={project.Id}");
            Assert.Equal(HttpStatusCode.OK, discovery.StatusCode);
            var discoveryHtml = await discovery.Content.ReadAsStringAsync();
            Assert.Contains("data-mcp-discovery-dialog", discoveryHtml);
            Assert.DoesNotContain("data-mcp-profile-tab", discoveryHtml);
            using var imported = await Post($"{profile}/add-tools?projectId={project.Id}", ("selected", remoteName));
            Assert.Equal(HttpStatusCode.OK, imported.StatusCode);
            Assert.Contains("Tools imported.", await imported.Content.ReadAsStringAsync());
            client.DefaultRequestHeaders.Remove("X-Requested-With");

            Guid toolId;
            string displayName;
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
                var remote = await db.McpTools.SingleAsync(t => t.McpServerId == server.Id);
                var tool = await db.Tools.SingleAsync(t => t.Id == remote.ToolId);
                toolId = tool.Id;
                displayName = tool.DisplayName;
                Assert.False(await db.ProjectTools.AnyAsync(x => x.ToolId == toolId));
            }
            html = await client.GetStringAsync(toolsUrl);
            Assert.Contains($"/studio/tools/{toolId}", html);
            Assert.Contains($"status-{toolId}", html);
            Assert.Contains("1 imported", html);
            Assert.Contains("Disabled", html);

            var status = $"{profile}/tool-status?projectId={project.Id}";
            Task<HttpResponseMessage> ChangeStatus(string path, string operation, string confirmation) =>
                Post(path, ("toolId", toolId.ToString()), ("operation", operation), ("confirmationName", confirmation));

            using var csrf = await client.PostAsync(status, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["toolId"] = toolId.ToString(), ["operation"] = "Enable", ["confirmationName"] = displayName
            }));
            Assert.Equal(HttpStatusCode.BadRequest, csrf.StatusCode);
            using var wrongServer = await ChangeStatus($"/studio/integration/{other.Id}/tool-status?projectId={project.Id}", "Enable", displayName);
            Assert.Equal(HttpStatusCode.NotFound, wrongServer.StatusCode);
            using var invalidOperation = await ChangeStatus(status, "Delete", displayName);
            Assert.Equal(HttpStatusCode.BadRequest, invalidOperation.StatusCode);
            using var mismatch = await ChangeStatus(status, "Enable", "wrong name");
            Assert.Equal(HttpStatusCode.Redirect, mismatch.StatusCode);
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
                Assert.False(await db.ProjectTools.AnyAsync(t => t.ToolId == toolId));
            }

            using var enable = await ChangeStatus(status, "Enable", displayName);
            Assert.Equal(HttpStatusCode.Redirect, enable.StatusCode);
            Assert.Contains("tab=tools", enable.Headers.Location!.OriginalString);
            Assert.Contains($"projectId={project.Id}", enable.Headers.Location.OriginalString);
            Assert.Contains("Tool enabled.", await client.GetStringAsync(enable.Headers.Location!));
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
                Assert.Equal(ToolStatus.Active, (await db.ProjectTools.SingleAsync(t => t.ToolId == toolId && t.ProjectId == project.Id)).Status);
                Assert.False(await db.ProjectTools.AnyAsync(t => t.ToolId == toolId && t.ProjectId == secondProject.Id));
            }
            using var disable = await ChangeStatus(status, "Disable", displayName);
            Assert.Equal(HttpStatusCode.Redirect, disable.StatusCode);
            Assert.Contains("Tool disabled.", await client.GetStringAsync(disable.Headers.Location!));
            await using (var scope = factory.Services.CreateAsyncScope())
            {
                var db = scope.ServiceProvider.GetRequiredService<YuMesDbContext>();
                Assert.Equal(ToolStatus.Disabled, (await db.ProjectTools.SingleAsync(t => t.ToolId == toolId && t.ProjectId == project.Id)).Status);
            }

            client.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
            using var sync = await Post($"{profile}/discover-tools?projectId={project.Id}");
            Assert.Equal(HttpStatusCode.OK, sync.StatusCode);
            Assert.Contains("Already imported", await sync.Content.ReadAsStringAsync());
            client.DefaultRequestHeaders.Remove("X-Requested-With");

            await using var managerFactory = factory.WithWebHostBuilder(builder => builder.ConfigureServices(services =>
                services.AddScoped<IUserRepository>(_ => new UserAccessTests.DirectoryStub(manager))));
            using var managerClient = CreateOwnerClient(managerFactory, manager);
            var managerHtml = await managerClient.GetStringAsync(toolsUrl);
            Assert.Contains("data-mcp-profile-tab=\"tools\"", managerHtml);
            Assert.Contains("data-mcp-tools-panel", managerHtml);
            Assert.DoesNotContain("data-mcp-discover-trigger", managerHtml);
            Assert.DoesNotContain("data-mcp-dialog-open aria-controls=\"remove-", managerHtml);
            var managerToken = Regex.Match(managerHtml, @"name=""__RequestVerificationToken""[^>]*value=""([^""]+)""").Groups[1].Value;
            FormUrlEncodedContent ManagerStatus() => new(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = managerToken, ["toolId"] = toolId.ToString(),
                ["operation"] = "Enable", ["confirmationName"] = displayName
            });
            using var forbidden = await managerClient.GetAsync($"{profile}/tools");
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);
            using var unauthorizedProject = await managerClient.PostAsync($"{profile}/tool-status?projectId={secondProject.Id}", ManagerStatus());
            Assert.Equal(HttpStatusCode.NotFound, unauthorizedProject.StatusCode);
            using var allowedStatus = await managerClient.PostAsync(status, ManagerStatus());
            Assert.Equal(HttpStatusCode.Redirect, allowedStatus.StatusCode);
            using var forbiddenImport = await managerClient.PostAsync($"{profile}/add-tools", ManagerStatus());
            Assert.Equal(HttpStatusCode.Forbidden, forbiddenImport.StatusCode);

            using var remove = await Post($"{profile}/remove-tool?projectId={project.Id}",
                ("toolId", toolId.ToString()), ("confirmationName", displayName));
            Assert.Equal(HttpStatusCode.Redirect, remove.StatusCode);
            Assert.Contains("tab=tools", remove.Headers.Location!.OriginalString);
            Assert.Contains("No tools imported", await client.GetStringAsync(remove.Headers.Location!));
            using var missingProfile = await client.GetAsync($"/studio/tools/{toolId}");
            Assert.Equal(HttpStatusCode.NotFound, missingProfile.StatusCode);
        }
        finally
        {
            await using var cleanup = factory.Services.CreateAsyncScope();
            var db = cleanup.ServiceProvider.GetRequiredService<YuMesDbContext>();
            var remotes = await db.McpTools.IgnoreQueryFilters().Where(t => t.McpServerId == server.Id).ToListAsync();
            var toolIds = remotes.Select(t => t.ToolId).ToArray();
            db.McpTools.RemoveRange(remotes);
            await db.SaveChangesAsync();
            db.Tools.RemoveRange(await db.Tools.IgnoreQueryFilters().Where(t => toolIds.Contains(t.Id)).ToListAsync());
            db.ProjectMcpServers.RemoveRange(await db.ProjectMcpServers.Where(x => x.McpServerId == server.Id).ToListAsync());
            db.ProjectMembers.RemoveRange(await db.ProjectMembers.Where(x => x.ProjectId == project.Id).ToListAsync());
            await db.SaveChangesAsync();
            db.McpServers.RemoveRange(server, other);
            db.Projects.RemoveRange(project, secondProject);
            await db.SaveChangesAsync();
            db.Users.Remove(manager);
            await db.SaveChangesAsync();
        }
    }

    private sealed class AnonymousDiscovery(string name) : IMcpToolDiscovery
    {
        public Task<IReadOnlyList<McpToolMetadata>> DiscoverAsync(McpConnectionOptions connection,
            IMcpCredentialProvider? credentialProvider = null, CancellationToken cancellationToken = default)
        {
            Assert.False(connection.RequiresAuthentication);
            return Task.FromResult<IReadOnlyList<McpToolMetadata>>([new(name, "Test tool", """{"type":"object"}""")]);
        }
    }

    private static FormUrlEncodedContent EditForm(string token, string name, string endpoint, string authenticationType, string icon) =>
        new(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["name"] = name,
            ["endpoint"] = endpoint,
            ["authenticationType"] = authenticationType,
            ["icon"] = icon
        });

    private sealed class TestDiscovery : IMcpToolDiscovery
    {
        private int calls;
        public int Calls => Volatile.Read(ref calls);
        public async Task<IReadOnlyList<McpToolMetadata>> DiscoverAsync(
            McpConnectionOptions connection,
            IMcpCredentialProvider? credentialProvider = null,
            CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref calls);
            Assert.True(connection.RequiresAuthentication);
            Assert.NotNull(credentialProvider);
            Assert.Equal(TestToken, Assert.IsType<BearerCredential>(await credentialProvider.GetCredentialAsync(connection, cancellationToken)).Token);

            return [new McpToolMetadata("test_tool", "Test tool", "{}")];
        }
    }

    private static HttpClient CreateOwnerClient(WebApplicationFactory<Program> factory, User owner)
    {
        const string scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        var options = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, owner.Id.ToString()), new Claim(ClaimTypes.Role, owner.Role.ToString())],
            scheme));
        var cookie = options.TicketDataFormat.Protect(new AuthenticationTicket(principal, scheme));

        var origin = new Uri("https://localhost");
        var cookies = new CookieContainer();
        cookies.SetCookies(origin, $"{options.Cookie.Name}={cookie}");
        var client = factory.CreateDefaultClient(new TestCookieHandler(cookies));
        client.BaseAddress = origin;
        return client;
    }
    private sealed class TestCookieHandler(CookieContainer cookies) : DelegatingHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var uri = request.RequestUri!;
            request.Headers.Remove("Cookie");
            request.Headers.TryAddWithoutValidation("Cookie", cookies.GetCookieHeader(uri));
            var response = await base.SendAsync(request, cancellationToken);
            if (response.Headers.TryGetValues("Set-Cookie", out var values))
                foreach (var value in values)
                    cookies.SetCookies(uri, value);
            return response;
        }
    }

}
