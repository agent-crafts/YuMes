using System.Net;
using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.IntegrationTests.Web;

public class AgentManagementTests
{
    [Fact]
    public async Task Roster_renders_filterable_cards_sorted_by_role_then_name()
    {
        var agents = new AgentsStub();
        var zara = Agent.Create("Zara", AgentRole.SoftwareEngineer, null);
        zara.Update(zara.Name, zara.Role, zara.Description, AgentStatus.Disabled);
        await agents.AddAsync(zara, default);
        var morgan = Agent.Create("Morgan", AgentRole.ProductManager, null);
        morgan.Activate(morgan.AddDraft("Make a plan.", "published-model", 0.2m));
        morgan.AddDraft("Make a revised plan.", "draft-model", 0.2m);
        await agents.AddAsync(morgan, default);
        await agents.AddAsync(Agent.Create("Ada", AgentRole.SoftwareEngineer, null), default);
        var owner = User.CreateOwner("owner", "owner@example.org");
        await using var factory = CreateFactory(owner, agents);
        using var client = CreateClient(factory, owner);

        var html = await client.GetStringAsync("/studio/agents");
        Assert.Matches("<div class=\"studio-roster-controls\">\\s*<span role=\"status\" data-agent-roster-count>2 active · 1 disabled</span>\\s*<select[^>]*aria-controls=\"studio-card-grid\" data-agent-role-filter hidden>", html);
        Assert.Contains("<option value=\"\">All roles</option>", html);
        Assert.Contains("<option value=\"SoftwareEngineer\">Software Engineer</option>", html);
        Assert.Contains("<option value=\"ProductManager\">Product Manager</option>", html);
        var cards = Regex.Matches(html, "(?s)<li class=\"panel studio-agent-card\".*?</li>");
        Assert.Equal(3, cards.Count);
        Assert.Contains(">Ada</a>", cards[1].Value);
        Assert.Contains("<span class=\"studio-model-badge\">No model</span>", cards[1].Value);
        Assert.Contains("data-agent-role=\"SoftwareEngineer\" data-agent-status=\"Active\"", cards[1].Value);
        Assert.Contains(">Zara</a>", cards[2].Value);
        Assert.Contains("data-agent-role=\"SoftwareEngineer\" data-agent-status=\"Disabled\"", cards[2].Value);
        Assert.Contains("data-status=\"Disabled\">Disabled</span>", cards[2].Value);
        Assert.Contains("<p class=\"studio-card-role\">Software Engineer</p>", cards[2].Value);
        Assert.Contains(">Morgan</a>", cards[0].Value);
        Assert.Contains($"href=\"/studio/agents/{morgan.Id}\">Morgan</a>", cards[0].Value);
        Assert.Contains("data-agent-role=\"ProductManager\"", cards[0].Value);
        Assert.Contains("<span class=\"studio-model-badge\">Model: published-model</span>", cards[0].Value);
        Assert.DoesNotContain("draft-model", cards[0].Value);
    }

    [Fact]
    public async Task Owner_can_list_add_edit_and_soft_delete_agents()
    {
        var agents = new AgentsStub();
        var owner = User.CreateOwner("owner", "owner@example.org");
        await using var factory = CreateFactory(owner, agents);
        using var client = CreateClient(factory, owner);
        const string list = "/studio/agents";
        const string create = list + "/new";
        var emptyList = await client.GetStringAsync(list);
        Assert.Contains("No agents registered", emptyList);
        Assert.Contains("/css/agents.css", emptyList);
        Assert.Contains("id=\"main\" class=\"agent-studio-main\"", emptyList);
        Assert.Contains("class=\"panel studio-roster-header\"", emptyList);
        Assert.Contains("class=\"panelhead flex-wrap border-0\"", emptyList);
        Assert.Contains("id=\"agents-heading\" class=\"m-0 text-[18px] tracking-tight\"", emptyList);
        Assert.Matches($"</p>\\s*</div>\\s*</div>\\s*<a class=\"btn primary studio-add-agent studio-icon-button\"(?=[^>]*aria-label=\"Add agent\")(?=[^>]*title=\"Add agent\")(?=[^>]*data-agent-dialog-link)(?=[^>]*href=\"{create}\")[^>]*>\\s*<svg[^>]*aria-hidden=\"true\"[^>]*>[\\s\\S]*?</svg>\\s*</a>\\s*</div>\\s*</div>", emptyList);
        Assert.Contains(".studio-card-grid", await client.GetStringAsync("/css/agents.css"));
        Assert.DoesNotContain("data-agent-role-filter", emptyList);
        Assert.Contains("id=\"agent-profile-dialog\"", emptyList);
        var form = await client.GetStringAsync(create);
        Assert.Contains($"action=\"{create}\"", form);
        using var modalRequest = new HttpRequestMessage(HttpMethod.Get, create);
        modalRequest.Headers.Add("X-YuMes-Agent-Dialog", "1");
        using var modalResponse = await client.SendAsync(modalRequest);
        modalResponse.EnsureSuccessStatusCode();
        var modal = await modalResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("<!doctype", modal);
        Assert.Contains($"action=\"{create}\"", modal);
        Assert.Contains("data-agent-save", modal);
        Assert.Contains("<svg data-save-icon", modal);
        Assert.Contains("class=\"save-spinner\" aria-hidden=\"true\" hidden", modal);
        foreach (var field in new[] { "Name", "Role", "Description" }) Assert.Contains($"name=\"{field}\"", modal);
        foreach (var field in new[] { "Instructions", "Model", "Temperature", "Status" }) Assert.DoesNotContain($"name=\"{field}\"", modal);
        using var untokened = await client.PostAsync(create, new FormUrlEncodedContent([]));
        Assert.Equal(HttpStatusCode.BadRequest, untokened.StatusCode);

        using var invalid = await PostAsync(client, create, Token(form), "   ");
        Assert.Equal(HttpStatusCode.OK, invalid.StatusCode);
        var invalidPage = await invalid.Content.ReadAsStringAsync();
        Assert.Contains("The Name field is required.", invalidPage);
        Assert.Contains("data-agent-profile-fallback", invalidPage);
        Assert.DoesNotContain("data-toast", invalidPage);
        Assert.Contains("class=\"btn primary\" type=\"submit\">", invalidPage);
        Assert.Empty(agents.Records);

        using var added = await PostAsync(client, create, Token(form), "Mira Chen");
        Assert.Equal(HttpStatusCode.Redirect, added.StatusCode);
        Assert.Equal(list, added.Headers.Location?.OriginalString);
        var agent = Assert.Single(agents.Records.Values);
        Assert.Empty(agent.Versions);
        var edit = $"{list}/{agent.Id}/edit";
        var profile = $"{list}/{agent.Id}";
        var delete = $"{list}/{agent.Id}/delete";
        var roster = await client.GetStringAsync(list);
        Assert.Contains("Agent added.", roster);
        Assert.Contains("id=\"toast\" role=\"status\" data-toast", roster);
        Assert.Contains("data-dismiss-toast", roster);
        Assert.Contains("<li class=\"panel studio-agent-card\"", roster);
        Assert.Contains("aria-label=\"Versions for Mira Chen: No published version\"", roster);
        Assert.Contains($"href=\"{profile}\"", roster);
        Assert.DoesNotContain($"href=\"{edit}\"", roster);
        Assert.DoesNotContain($"href=\"{delete}\"", roster);
        Assert.Contains($"data-playground-url=\"{profile}/playground\"", roster);

        var initialProfile = await client.GetStringAsync(profile);
        Assert.Contains("No published version yet", initialProfile);
        Assert.Contains($"href=\"{edit}\"", initialProfile);
        var managementProfile = await client.GetStringAsync($"{profile}?tab=management");
        Assert.Contains($"href=\"{delete}\"", managementProfile);
        Assert.Contains($"data-playground-url=\"{profile}/playground\"", initialProfile);
        var editForm = await client.GetStringAsync(edit);
        Assert.Contains("Mira Chen", editForm);
        Assert.Contains($"action=\"{edit}\"", editForm);
        using var updated = await PostAsync(client, edit, Token(editForm), "Mira Updated");
        Assert.Equal(HttpStatusCode.Redirect, updated.StatusCode);
        Assert.Equal(profile, updated.Headers.Location?.OriginalString);
        var updatedProfile = await client.GetStringAsync(profile);
        Assert.Contains("Mira Updated", updatedProfile);
        Assert.Contains("Agent updated.", updatedProfile);
        Assert.Contains("id=\"toast\" role=\"status\" data-toast", updatedProfile);
        Assert.Contains("data-dismiss-toast", updatedProfile);
        Assert.DoesNotContain("class=\"studio-notice\" role=\"status\"", updatedProfile);
        Assert.DoesNotContain("Agent updated.", await client.GetStringAsync(profile));

        var versions = $"{list}/{agent.Id}/versions";
        Assert.Contains("No versions yet", await client.GetStringAsync(versions));
        var firstDraftForm = await client.GetStringAsync($"{versions}/new");
        using var firstDraft = await client.PostAsync($"{versions}/new", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token(firstDraftForm), ["Instructions"] = "First plan.", ["Model"] = "test-model", ["Temperature"] = "0.20"
        }));
        Assert.Equal(HttpStatusCode.Redirect, firstDraft.StatusCode);
        var version = Assert.Single(agent.Versions);
        var draftEdit = $"{versions}/{version.Id}/edit";
        var activate = $"{versions}/{version.Id}/activate";
        var versionsPage = await client.GetStringAsync(versions);
        Assert.Contains("id=\"toast\" role=\"status\" data-toast", versionsPage);
        Assert.Contains("Draft saved.", versionsPage);
        Assert.Contains("<h2>Version 1</h2>", versionsPage);
        Assert.Contains("data-status=\"Draft\">Draft</span>", versionsPage);
        Assert.Contains($"href=\"{versions}/new\"", versionsPage);
        var draftForm = await client.GetStringAsync(draftEdit);
        Assert.Contains($"action=\"{draftEdit}\"", draftForm);
        using var draftSaved = await client.PostAsync(draftEdit, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token(draftForm), ["Instructions"] = "Revised plan.", ["Model"] = "test-model", ["Temperature"] = "0.35"
        }));
        Assert.Equal(HttpStatusCode.Redirect, draftSaved.StatusCode);
        Assert.Equal(0.35m, version.Temperature);
        var activatePage = await client.GetStringAsync(activate);
        using var activated = await ConfirmAsync(client, activate, Token(activatePage), "Mira Updated");
        Assert.Equal(HttpStatusCode.Redirect, activated.StatusCode);
        Assert.Equal(AgentVersionStatus.Active, version.Status);
        var publishedRoster = await client.GetStringAsync(list);
        Assert.Contains("aria-label=\"Versions for Mira Updated: Published version 1\"", publishedRoster);
        Assert.Contains("<span>v1</span>", publishedRoster);
        Assert.Contains($"href=\"{versions}\"", publishedRoster);
        using var publishedEdit = await client.GetAsync(draftEdit);
        Assert.Equal(HttpStatusCode.Conflict, publishedEdit.StatusCode);

        var newDraft = $"{versions}/new";
        var newDraftForm = await client.GetStringAsync(newDraft);
        Assert.Contains($"action=\"{newDraft}\"", newDraftForm);
        using var secondDraft = await client.PostAsync(newDraft, new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token(newDraftForm), ["Instructions"] = "Next plan.", ["Model"] = "test-model", ["Temperature"] = "0.20"
        }));
        Assert.Equal(HttpStatusCode.Redirect, secondDraft.StatusCode);
        Assert.Contains("<h2>Version 2</h2>", await client.GetStringAsync(versions));

        var manage = await client.GetStringAsync($"{profile}?tab=management");
        Assert.Contains("Prevent version activation without removing the agent or its configuration.", manage);
        Assert.Contains("Remove the agent from the roster.", manage);
        foreach (var action in new[] { "disable", "delete" })
        {
            var path = $"{profile}/{action}";
            Assert.Contains($"href=\"{path}\"", manage);
            using var dialogRequest = new HttpRequestMessage(HttpMethod.Get, path);
            dialogRequest.Headers.Add("X-YuMes-Agent-Dialog", "1");
            using var dialogResponse = await client.SendAsync(dialogRequest);
            dialogResponse.EnsureSuccessStatusCode();
            var dialog = await dialogResponse.Content.ReadAsStringAsync();
            Assert.DoesNotContain("<!doctype", dialog);
            Assert.Contains("data-expected-name=\"Mira Updated\"", dialog);
            Assert.DoesNotContain("Coordinates plans.", dialog);
            Assert.Contains("data-save-icon", dialog);
        }
        var disable = $"{profile}/status";
        var disableToken = Token(await client.GetStringAsync($"{profile}/disable"));
        using var rejectedDisable = await ConfirmAsync(client, disable, disableToken, "mira updated", "Disabled");
        Assert.Equal(HttpStatusCode.BadRequest, rejectedDisable.StatusCode);
        Assert.Contains("The name must match", await rejectedDisable.Content.ReadAsStringAsync());
        Assert.Equal(AgentStatus.Active, agent.Status);
        using var disabled = await ConfirmAsync(client, disable, disableToken, "Mira Updated", "Disabled");
        Assert.Equal(HttpStatusCode.Redirect, disabled.StatusCode);
        Assert.Equal(profile, disabled.Headers.Location?.OriginalString);
        var disabledProfile = await client.GetStringAsync(profile);
        Assert.Contains("This agent is disabled.", disabledProfile);
        var disabledManagement = await client.GetStringAsync($"{profile}?tab=management");
        Assert.Contains("Allow versions to be activated again.", disabledManagement);
        using var profileUpdated = await PostAsync(client, edit, Token(editForm), "Mira Updated");
        Assert.Equal(HttpStatusCode.Redirect, profileUpdated.StatusCode);
        Assert.Equal(AgentStatus.Disabled, agent.Status);

        var enablePath = $"{profile}/enable";
        Assert.Contains($"data-agent-dialog-link href=\"{enablePath}\"", disabledManagement);
        using var enableRequest = new HttpRequestMessage(HttpMethod.Get, enablePath);
        enableRequest.Headers.Add("X-YuMes-Agent-Dialog", "1");
        using var enableResponse = await client.SendAsync(enableRequest);
        enableResponse.EnsureSuccessStatusCode();
        var enableDialog = await enableResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("<!doctype", enableDialog);
        Assert.Contains("Enable Mira Updated?", enableDialog);
        Assert.DoesNotContain("Coordinates plans.", enableDialog);
        Assert.Contains("name=\"status\" value=\"Active\"", enableDialog);
        var enableToken = Token(enableDialog);
        using var rejectedEnable = await ConfirmAsync(client, disable, enableToken, null, "Active");
        Assert.Equal(HttpStatusCode.BadRequest, rejectedEnable.StatusCode);
        Assert.Contains("Enable Mira Updated?", await rejectedEnable.Content.ReadAsStringAsync());
        Assert.Equal(AgentStatus.Disabled, agent.Status);
        using var enabled = await ConfirmAsync(client, disable, enableToken, "Mira Updated", "Active");
        Assert.Equal(HttpStatusCode.Redirect, enabled.StatusCode);
        Assert.Equal(profile, enabled.Headers.Location?.OriginalString);
        Assert.Equal(AgentStatus.Active, agent.Status);
        Assert.Contains("data-toast", await client.GetStringAsync(profile));

        var confirmation = await client.GetStringAsync(delete);
        Assert.Contains("Delete Mira Updated?", confirmation);
        Assert.Contains($"action=\"{delete}\"", confirmation);
        Assert.Null(agent.DeletedAtUtc);
        using var rejectedDelete = await ConfirmAsync(client, delete, Token(confirmation), null);
        Assert.Equal(HttpStatusCode.BadRequest, rejectedDelete.StatusCode);
        Assert.Null(agent.DeletedAtUtc);
        using var deleted = await ConfirmAsync(client, delete, Token(confirmation), "Mira Updated");
        Assert.Equal(HttpStatusCode.Redirect, deleted.StatusCode);
        Assert.NotNull(agents.Records[agent.Id].DeletedAtUtc);
        Assert.DoesNotContain("Mira Updated", await client.GetStringAsync(list));
        using var missingProfile = await client.GetAsync(profile);
        Assert.Equal(HttpStatusCode.NotFound, missingProfile.StatusCode);
        using var missing = await client.GetAsync(edit);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        using var rejected = await PostAsync(client, edit, Token(editForm), "Should not return");
        Assert.Equal(HttpStatusCode.NotFound, rejected.StatusCode);
    }

    [Fact]
    public async Task Archived_versions_can_be_activated_directly_and_published_versions_can_be_copied_to_new_drafts()
    {
        var agents = new AgentsStub();
        var agent = Agent.Create("Morgan", AgentRole.ProductManager, null);
        var first = agent.AddDraft("Original plan.", "original-model", 0.35m);
        agent.Activate(first);
        var publishedAt = first.ActivatedAtUtc;
        var second = agent.AddDraft("Updated plan.", "updated-model", 0.2m);
        agent.Activate(second);
        await agents.AddAsync(agent, default);
        var other = Agent.Create("Ada", AgentRole.ProductManager, null);
        var foreignVersion = other.AddDraft("Foreign instructions.", "test-model", 0.2m);
        await agents.AddAsync(other, default);
        var owner = User.CreateOwner("owner", "owner@example.org");
        await using var factory = CreateFactory(owner, agents);
        using var client = CreateClient(factory, owner);
        var versions = $"/studio/agents/{agent.Id}/versions";
        var history = await client.GetStringAsync(versions);
        Assert.Contains($"{versions}/new?sourceVersionId={first.Id}", history);
        Assert.Contains($"{versions}/new?sourceVersionId={second.Id}", history);
        var activate = $"{versions}/{first.Id}/activate";
        Assert.Contains($"data-agent-dialog-link href=\"{activate}\"", history);
        Assert.DoesNotContain($"href=\"{versions}/{second.Id}/activate\"", history);
        using var request = new HttpRequestMessage(HttpMethod.Get, activate);
        request.Headers.Add("X-YuMes-Agent-Dialog", "1");
        using var modal = await client.SendAsync(request);
        modal.EnsureSuccessStatusCode();
        var confirmation = await modal.Content.ReadAsStringAsync();
        Assert.DoesNotContain("<!doctype", confirmation);
        Assert.Contains("Version 1 will become active and version 2 will be archived.", confirmation);
        Assert.Contains("data-expected-name=\"Morgan\"", confirmation);
        Assert.Contains($"href=\"{versions}\"", confirmation);
        var token = Token(confirmation);
        foreach (var name in new[] { null, "morgan" })
        {
            using var rejected = await ConfirmAsync(client, activate, token, name);
            Assert.Equal(HttpStatusCode.BadRequest, rejected.StatusCode);
            Assert.Contains("The name must match", await rejected.Content.ReadAsStringAsync());
            Assert.Equal(AgentVersionStatus.Archived, first.Status);
            Assert.Equal(AgentVersionStatus.Active, second.Status);
        }
        using var activated = await ConfirmAsync(client, activate, token, "Morgan");
        Assert.Equal(HttpStatusCode.Redirect, activated.StatusCode);
        Assert.Equal(AgentVersionStatus.Active, first.Status);
        Assert.Equal(AgentVersionStatus.Archived, second.Status);
        Assert.Equal(publishedAt, first.ActivatedAtUtc);

        foreach (var url in new[] { $"{versions}/new", $"{versions}/new?sourceVersionId={second.Id}" })
        {
            using var draftRequest = new HttpRequestMessage(HttpMethod.Get, url);
            draftRequest.Headers.Add("X-YuMes-Agent-Dialog", "1");
            using var draftResponse = await client.SendAsync(draftRequest);
            draftResponse.EnsureSuccessStatusCode();
            var draftModal = await draftResponse.Content.ReadAsStringAsync();
            Assert.DoesNotContain("<!doctype", draftModal);
            Assert.Contains("studio-draft-form", draftModal);
            Assert.Matches("for=\"Model\"[\\s\\S]*for=\"Temperature\"[\\s\\S]*for=\"Instructions\"", draftModal);
            if (url.Contains('?')) Assert.Contains("value=\"updated-model\"", draftModal);
        }

        var copy = await client.GetStringAsync($"{versions}/new?sourceVersionId={second.Id}");
        Assert.Contains("New draft from version 2", copy);
        Assert.Contains("Updated plan.", copy);
        Assert.Contains("value=\"updated-model\"", copy);
        Assert.Contains($"action=\"{versions}/new\"", copy);
        Assert.Equal(2, agent.Versions.Count);
        using var invalidCopy = await client.PostAsync($"{versions}/new", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token(copy), ["sourceVersionId"] = second.Id.ToString(), ["Instructions"] = "Keep this text.", ["Temperature"] = "0.20"
        }));
        var invalidHtml = await invalidCopy.Content.ReadAsStringAsync();
        Assert.Contains("data-agent-profile-fallback", invalidHtml);
        Assert.Contains("New draft from version 2", invalidHtml);
        Assert.Contains("Keep this text.", invalidHtml);
        Assert.Equal(2, agent.Versions.Count);
        using var saved = await client.PostAsync($"{versions}/new", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = Token(copy), ["Instructions"] = "Edited copy.", ["Model"] = "updated-model", ["Temperature"] = "0.20"
        }));
        Assert.Equal(HttpStatusCode.Redirect, saved.StatusCode);
        Assert.Equal("Updated plan.", second.Instructions);
        var draft = Assert.Single(agent.Versions, v => v.Status == AgentVersionStatus.Draft);
        Assert.Equal(3, draft.VersionNumber);
        Assert.Equal("Edited copy.", draft.Instructions);
        using var foreign = await client.GetAsync($"{versions}/new?sourceVersionId={foreignVersion.Id}");
        Assert.Equal(HttpStatusCode.NotFound, foreign.StatusCode);
        using var archivedEdit = await client.GetAsync($"{versions}/{second.Id}/edit");
        Assert.Equal(HttpStatusCode.Conflict, archivedEdit.StatusCode);
    }

    [Fact]
    public async Task Profile_shows_published_configuration_separately_from_drafts_and_history()
    {
        var agents = new AgentsStub();
        var agent = Agent.Create("Morgan", AgentRole.ProductManager, "Coordinates release plans.");
        agent.Activate(agent.AddDraft("Previous instructions.", "archived-model", 0.2m));
        agent.Activate(agent.AddDraft("Review <script> examples.", "published-model", 0.35m));
        var draft = agent.AddDraft("Unpublished instructions.", "draft-model", 0.2m);
        await agents.AddAsync(agent, default);
        var owner = User.CreateOwner("owner", "owner@example.org");
        await using var factory = CreateFactory(owner, agents);
        using var client = CreateClient(factory, owner);
        var profile = $"/studio/agents/{agent.Id}";

        var html = await client.GetStringAsync(profile);
        Assert.DoesNotContain("Back to agents", html);
        Assert.Matches("<nav class=\"crumb\" aria-label=\"Breadcrumb\">\\s*<span>Workspace</span><em[^>]*>/</em>\\s*<a href=\"/studio/agents\">Agents</a><em[^>]*>/</em>\\s*<b aria-current=\"page\">Agent profile</b>", html);
        Assert.DoesNotContain("AGENT STUDIO / PROFILE", html);
        Assert.Matches("<a[^>]*studio-icon-button[^>]*aria-label=\"Edit profile\" title=\"Edit profile\"[^>]*><svg[\\s\\S]*?</svg>\\s*</a>", html);
        Assert.DoesNotContain($"href=\"{profile}/versions/new\"", html);
        Assert.Contains("Agent Configuration", html);
        Assert.Contains("Version 2", html);
        Assert.Contains("class=\"studio-metadata studio-published-stats\"", html);
        Assert.Matches("<dt>Model</dt>\\s*<dd>\\s*<code>published-model</code>\\s*</dd>", html);
        Assert.Contains("<dt>Temperature</dt><dd>0.35</dd>", html);
        Assert.Contains("<dt>Published</dt><dd><time datetime=", html);
        Assert.Contains("Review &lt;script&gt; examples.", html);
        Assert.Contains("<details class=\"studio-instructions\"><summary>Instructions</summary>", html);
        Assert.DoesNotContain("Unpublished instructions.", html);
        Assert.DoesNotContain("Previous instructions.", html);
        Assert.Contains("1 draft · 1 archived", html);
        Assert.DoesNotContain($"href=\"{profile}/versions/{draft.Id}/edit\"", html);
        using var editRequest = new HttpRequestMessage(HttpMethod.Get, $"{profile}/versions/{draft.Id}/edit");
        editRequest.Headers.Add("X-YuMes-Agent-Dialog", "1");
        using var editResponse = await client.SendAsync(editRequest);
        editResponse.EnsureSuccessStatusCode();
        var editModal = await editResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain("<!doctype", editModal);
        Assert.Contains("studio-draft-form", editModal);
        Assert.Contains("Unpublished instructions.", editModal);
        Assert.Contains($"action=\"{profile}/versions/{draft.Id}/edit\"", editModal);
        Assert.Contains("<dt>Tools</dt>", html);
        Assert.Contains("<dt>Skills</dt>", html);
        Assert.Contains("Not tracked", html);
        Assert.DoesNotContain("Runtime &amp; activity", html);

        var history = await client.GetStringAsync($"{profile}/versions");
        Assert.Contains($"data-agent-dialog-link href=\"{profile}/versions/{draft.Id}/edit\">Edit draft</a>", history);
        Assert.Contains("class=\"panelhead studio-profile-hero flex-wrap border-0\"", history);
        Assert.Contains("<h1 id=\"agent-heading\">Morgan</h1>", history);
        Assert.DoesNotContain("AGENT STUDIO / VERSIONS", history);
        Assert.Matches("<a[^>]*studio-icon-button[^>]*aria-label=\"New draft\" title=\"New draft\"[^>]*><svg[\\s\\S]*?</svg>\\s*</a>", history);
        Assert.Contains("class=\"studio-metadata studio-published-stats\"", history);
        Assert.Contains("<details class=\"studio-instructions\"><summary>Instructions</summary>", history);
        Assert.Contains("Unpublished instructions.", history);
        Assert.Contains("Previous instructions.", history);
        Assert.DoesNotContain("Back to profile", history);
        Assert.Matches($"<nav class=\"crumb\" aria-label=\"Breadcrumb\">\\s*<span>Workspace</span><em[^>]*>/</em>\\s*<a href=\"/studio/agents\">Agents</a><em[^>]*>/</em>\\s*<a href=\"{profile}\">Morgan</a><em[^>]*>/</em>\\s*<b aria-current=\"page\">Agent versions</b>", history);
    }

    [Fact]
    public async Task Members_cannot_post_agent_changes()
    {
        var agents = new AgentsStub();
        var member = User.CreateMember("member", "member@example.org");
        await using var factory = CreateFactory(member, agents);
        using var client = CreateClient(factory, member);
        var id = Guid.NewGuid();
        using var profile = await client.GetAsync($"/studio/agents/{id}");
        Assert.Equal(HttpStatusCode.Forbidden, profile.StatusCode);
        foreach (var path in new[] { "/studio/agents/new", $"/studio/agents/{id}/edit", $"/studio/agents/{id}/delete" })
        {
            using var response = await client.PostAsync(path, new FormUrlEncodedContent([]));
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }
        Assert.Empty(agents.Records);
    }

    private static WebApplicationFactory<Program> CreateFactory(User user, AgentsStub agents) =>
        new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.ConfigureServices(services =>
        {
            services.AddScoped<IUnitOfWork, TestUnitOfWork>();
            services.AddScoped<IProjectRepository, TestProjects>();
            services.AddScoped<IUserRepository>(_ => new UserAccessTests.DirectoryStub(user));
            services.AddSingleton<IAgentRepository>(agents);
        }));

    private static HttpClient CreateClient(WebApplicationFactory<Program> factory, User user)
    {
        var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        const string scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        var options = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()), new Claim(ClaimTypes.Role, user.Role.ToString())
        }, scheme));
        var cookie = options.TicketDataFormat.Protect(new AuthenticationTicket(principal, scheme));
        client.DefaultRequestHeaders.Add("Cookie", $"{options.Cookie.Name}={cookie}");
        return client;
    }

    private static string Token(string html)
    {
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEmpty(token);
        return token;
    }

    private static async Task<HttpResponseMessage> PostAsync(HttpClient client, string path, string token, string? name = null)
    {
        var values = new Dictionary<string, string> { ["__RequestVerificationToken"] = token };
        if (name is not null)
        {
            values["Name"] = name;
            values["Role"] = "ProductManager";
            values["Description"] = "Coordinates plans.";
        }
        using var content = new FormUrlEncodedContent(values);
        return await client.PostAsync(path, content);
    }

    private static async Task<HttpResponseMessage> ConfirmAsync(HttpClient client, string path, string token, string? name, string? status = null)
    {
        var values = new Dictionary<string, string> { ["__RequestVerificationToken"] = token };
        if (name is not null) values["confirmationName"] = name;
        if (status is not null) values["status"] = status;
        using var content = new FormUrlEncodedContent(values);
        return await client.PostAsync(path, content);
    }

    private sealed class AgentsStub : IAgentRepository
    {
        public Dictionary<Guid, Agent> Records { get; } = new();

        public Task<bool> ExistAllAsync(IReadOnlyCollection<Guid> ids, CancellationToken token = default) =>
            Task.FromResult(ids.All(id => Records.TryGetValue(id, out var agent) && agent.DeletedAtUtc is null));
        public Task<IReadOnlyList<AgentSummary>> ListAsync(CancellationToken token) =>
            Task.FromResult<IReadOnlyList<AgentSummary>>(Records.Values.Where(a => a.DeletedAtUtc is null)
                .Select(a => new AgentSummary(a.Id, a.Name, a.Role, a.Status,
                    a.Versions.SingleOrDefault(v => v.Status == AgentVersionStatus.Active)?.VersionNumber,
                    a.Versions.SingleOrDefault(v => v.Status == AgentVersionStatus.Active)?.Model)).ToList());

        public Task<Agent?> GetByIdAsync(Guid id, CancellationToken token) =>
            Task.FromResult(Records.TryGetValue(id, out var agent) && agent.DeletedAtUtc is null ? agent : null);

        public Task<AgentSaveResult> AddAsync(Agent agent, CancellationToken token)
        {
            Records.Add(agent.Id, agent);
            return Task.FromResult(AgentSaveResult.Saved);
        }

        public Task<Agent?> SingleOrDefaultAsync(System.Linq.Expressions.Expression<Func<Agent, bool>> predicate, CancellationToken token = default) => Task.FromResult(Records.Values.AsQueryable().SingleOrDefault(predicate));
        public Task<IReadOnlyList<Agent>> ListAsync(int skip = 0, int take = 50, CancellationToken token = default) => Task.FromResult<IReadOnlyList<Agent>>(Records.Values.Skip(skip).Take(take).ToList());
        public void Add(Agent entity) => Records.Add(entity.Id, entity);
        public void Update(Agent entity) => Records[entity.Id] = entity;
        public void Remove(Agent entity) => Records.Remove(entity.Id);
        public Task<bool> ArchiveActiveVersionAsync(AgentVersion? previous, CancellationToken token) => Task.FromResult(true);
        public Task<AgentSaveResult> TrySaveChangesAsync(CancellationToken token) => Task.FromResult(AgentSaveResult.Saved);
        public Task<AgentSaveResult> SaveActivationAsync(AgentVersion? previous, CancellationToken token) => TrySaveChangesAsync(token);
    }
}