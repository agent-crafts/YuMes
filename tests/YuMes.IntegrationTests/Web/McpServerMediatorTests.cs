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
                services.AddScoped<IProjectRepository, TestProjects>();
                services.AddSingleton<IMcpToolDiscovery, TestDiscovery>();
            });
        });

        try
        {
            using var client = CreateOwnerClient(factory, owner);
            const string catalog = "/studio/mcp-servers";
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
                Assert.False(saved.IsActive);
            }

            Assert.Contains(name, await client.GetStringAsync($"{catalog}?enabled=false"));
            Assert.DoesNotContain(name, await client.GetStringAsync($"{catalog}?enabled=true"));
            Assert.Contains("id=\"integrations-heading\"", integrationsHtml);
            Assert.Contains("Workspace Integrations", integrationsHtml);
            Assert.Contains("Integration name", integrationsHtml);
            Assert.Contains("Add integration", integrationsHtml);
            Assert.DoesNotContain("MCP Server", integrationsHtml);
            Assert.Contains("data-add-tool-panel=\"Mcp\"", integrationsHtml);
            Assert.DoesNotContain("data-add-tool-panel=\"Native\"", integrationsHtml);
            Assert.DoesNotContain("tool-catalog-tabs", integrationsHtml);
            Assert.Matches(@"<a[^>]*href=""/studio/mcp-servers""[^>]*aria-current=""page""|<a[^>]*aria-current=""page""[^>]*href=""/studio/mcp-servers""", integrationsHtml);
            var nativeToolsHtml = await client.GetStringAsync("/studio/tools");
            Assert.Contains("id=\"tools-heading\"", nativeToolsHtml);
            Assert.Contains("data-add-tool-panel=\"Native\"", nativeToolsHtml);
            Assert.DoesNotContain("data-add-tool-panel=\"Mcp\"", nativeToolsHtml);
            Assert.DoesNotContain("tool-catalog-tabs", nativeToolsHtml);
            var mcpToolsHtml = await client.GetStringAsync($"/studio/tools?type=Mcp&serverId={serverId.Value}");
            Assert.Contains("aria-label=\"Manage integrations\"", mcpToolsHtml);
            Assert.DoesNotContain("id=\"add-tool-dialog\"", mcpToolsHtml);

            var profileHtml = await client.GetStringAsync(profile);
            Assert.Contains(">Integrations</a>", profileHtml);
            Assert.Contains($"href=\"{spriteUrl}#github\"", profileHtml);
            Assert.DoesNotContain("/images/connectors/github.svg", profileHtml);
            Assert.Contains("Integration information", profileHtml);
            Assert.Contains("for workspace", profileHtml);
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

            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = antiforgeryToken,
                ["confirmationName"] = name,
                ["enabled"] = "true"
            });
            using var response = await client.PostAsync($"{profile}/status", form);

            Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
            Assert.Equal(profile, response.Headers.Location?.OriginalString);
            var enabledProfile = await client.GetStringAsync(profile);
            Assert.Contains("data-skip-initial-loader=\"true\"", enabledProfile);
            Assert.DoesNotContain("data-skip-initial-loader=\"true\"", await client.GetStringAsync(profile));
            Assert.Contains(name, await client.GetStringAsync($"{catalog}?enabled=true"));
            Assert.DoesNotContain(name, await client.GetStringAsync($"{catalog}?enabled=false"));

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
            foreach (var enabled in new[] { false, true })
            {
                using var inlineStatus = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["__RequestVerificationToken"] = antiforgeryToken,
                    ["confirmationName"] = name,
                    ["enabled"] = enabled.ToString()
                });
                using var inlineStatusResponse = await client.PostAsync($"{profile}/status", inlineStatus);
                Assert.Equal(HttpStatusCode.OK, inlineStatusResponse.StatusCode);
                using var statusResult = JsonDocument.Parse(await inlineStatusResponse.Content.ReadAsStringAsync());
                Assert.Equal(enabled, statusResult.RootElement.GetProperty("enabled").GetBoolean());
            }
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
                Assert.False(saved.IsActive);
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
        server.Enable();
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
            var enabledProfile = await client.GetStringAsync($"/projects/{project.Id}/integrations/{server.Id}");
            var disabledProfile = await client.GetStringAsync($"/projects/{otherProject.Id}/integrations/{server.Id}");
            Assert.Contains("Manage integration", enabledProfile);
            Assert.Contains("Disable for this project", enabledProfile);
            Assert.DoesNotContain("Manage integration", disabledProfile);
            Assert.Contains("Enable for this project", disabledProfile);
            var overview = await client.GetStringAsync($"/Projects/Profile/{project.Id}");
            Assert.Contains("Project profile sections", overview);
            Assert.Contains("data-project-profile-panel=\"overview\"", overview);
            var integrations = await client.GetStringAsync($"/Projects/Profile/{project.Id}?tab=integrations");
            Assert.Matches(@"data-project-profile-tab=""integrations""[^>]*aria-current=""page""|aria-current=""page""[^>]*data-project-profile-tab=""integrations""", integrations);
            Assert.Contains(server.Name, integrations);
            Assert.Contains($"/projects/{project.Id}/integrations/{server.Id}", integrations, StringComparison.OrdinalIgnoreCase);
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
