using System.Linq.Expressions;
using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using YuMes.Domain.Queries;
using YuMes.Domain.Repositories;
using YuMes.Web.Authentication;

namespace YuMes.IntegrationTests.Web;

public class UserAccessTests
{
    [Theory]
    [InlineData("Guest", "/settings/users", HttpStatusCode.Redirect)]
    [InlineData("User", "/settings/users", HttpStatusCode.Forbidden)]
    [InlineData("User", "/Projects", HttpStatusCode.Forbidden)]
    [InlineData("ProjectManager", "/Projects", HttpStatusCode.Forbidden)]
    [InlineData("ProjectManager", "/Projects/Profile/22222222-2222-2222-2222-222222222222", HttpStatusCode.NotFound)]
    [InlineData("ProjectManager", "/settings/users", HttpStatusCode.Forbidden)]
    [InlineData("ProjectManager", "/studio/agents", HttpStatusCode.OK)]
    [InlineData("Owner", "/settings/users", HttpStatusCode.OK)]
    [InlineData("Inactive", "/settings/users", HttpStatusCode.Redirect)]
    [InlineData("Guest", "/", HttpStatusCode.Redirect)]
    [InlineData("Guest", "/Home/Index", HttpStatusCode.Redirect)]
    [InlineData("Guest", "/studio/agents", HttpStatusCode.Redirect)]
    [InlineData("User", "/studio/agents", HttpStatusCode.Forbidden)]
    [InlineData("Guest", "/studio/integration", HttpStatusCode.Redirect)]
    [InlineData("User", "/studio/integration", HttpStatusCode.Forbidden)]
    [InlineData("ProjectManager", "/studio/integration/connect", HttpStatusCode.Forbidden)]
    [InlineData("Inactive", "/studio/agents", HttpStatusCode.Redirect)]
    [InlineData("User", "/", HttpStatusCode.OK)]
    [InlineData("User", "/TeamDirectory", HttpStatusCode.Forbidden)]
    [InlineData("Guest", "/account/login", HttpStatusCode.OK)]
    [InlineData("Guest", "/css/sign-in.css", HttpStatusCode.OK)]
    public async Task Workspace_enforces_local_account_and_role(string scenario, string path, HttpStatusCode expected)
    {
        var account = scenario == "Owner" ? User.CreateOwner("owner", "owner@example.org", "riley deVries") : User.CreateMember("member", "member@example.org");
        if (scenario == "ProjectManager") typeof(User).GetField("<Role>k__BackingField", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)!.SetValue(account, UserRole.ProjectManager);
        if (scenario == "Inactive") account.Deactivate();
        if (scenario == "Owner") account.SyncGoogleProfile(account.GoogleSubject, account.Email, account.DisplayName, "https://lh3.googleusercontent.com/directory-avatar");
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => { services.AddScoped<IProjectRepository, TestProjects>(); services.AddScoped<ITeamDirectoryRepository, TestTeamDirectory>(); services.AddSingleton<IAgentRepository>(new AgentManagementTests.AgentsStub()); services.AddScoped<IUserRepository>(_ => new DirectoryStub(account)); }));
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        if (scenario != "Guest")
        {
            const string scheme = CookieAuthenticationDefaults.AuthenticationScheme;
            var options = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme);
            var identity = new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, account.Id.ToString()), new Claim(ClaimTypes.Role, account.Role.ToString()) }, scheme);
            identity.AddClaim(new Claim(ClaimTypes.Name, "YuMes tester"));
            if (scenario == "Owner") identity.AddClaim(new Claim(YuMesAuthentication.PictureClaim, "https://lh3.googleusercontent.com/test-avatar"));
            var cookie = options.TicketDataFormat.Protect(new AuthenticationTicket(new ClaimsPrincipal(identity), scheme));
            client.DefaultRequestHeaders.Add("Cookie", $"{options.Cookie.Name}={cookie}");
        }
        var response = await client.GetAsync(path);
        Assert.Equal(expected, response.StatusCode);
        if (expected == HttpStatusCode.Forbidden)
        {
            Assert.Null(response.Headers.Location);
            var denied = await response.Content.ReadAsStringAsync();
            Assert.Contains("<h1 id=\"denial-heading\">Access denied</h1>", denied);
            Assert.Contains("Back to company office", denied);
            using var rejectedPost = await client.PostAsync("/settings/users", new FormUrlEncodedContent([]));
            Assert.Equal(HttpStatusCode.Forbidden, rejectedPost.StatusCode);
            Assert.Contains("Access denied", await rejectedPost.Content.ReadAsStringAsync());
        }
        if (scenario == "ProjectManager" && expected == HttpStatusCode.OK)
        {
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains("Test project", html);
            Assert.Contains("<span>Integrations</span>", html);
            Assert.Contains("project-management-heading", html);
            Assert.Contains("<span>Teams</span>", html);
            Assert.DoesNotContain("id=\"administration-heading\"", html);
            Assert.DoesNotContain("id=\"settings-heading\"", html);
            Assert.DoesNotContain("id=\"project-create\"", html);
            Assert.DoesNotContain("id=\"agent-studio-heading\"", html);
        }
        if (expected == HttpStatusCode.OK && (scenario == "User" || scenario == "Owner"))
        {
            var html = await response.Content.ReadAsStringAsync();
            var sidebar = html.Split("</aside>", 2);
            Assert.Equal(2, sidebar.Length);
            Assert.Contains("id=\"workspace-heading\"", sidebar[0]);
            Assert.Equal(scenario == "Owner", sidebar[0].Contains("id=\"agent-studio-heading\""));
            Assert.Equal(scenario == "Owner", sidebar[0].Contains("<span>Agents</span>"));
            Assert.Equal(scenario == "Owner", sidebar[0].Contains("<span>Tools</span>"));
            Assert.Equal(scenario == "Owner", sidebar[0].Contains("<span>Integrations</span>"));
            Assert.Equal(scenario == "Owner", sidebar[0].Contains("href=\"/studio/integration\""));
            Assert.Equal(scenario == "Owner", sidebar[0].Contains("id=\"settings-heading\""));
            Assert.Equal(scenario == "Owner", sidebar[0].Contains("id=\"administration-heading\""));
            var navigation = sidebar[0].Split("<div class=\"sidebar-navigation\">", 2)[1].Split("<div class=\"sidefoot\">", 2)[0];
            var labels = System.Text.RegularExpressions.Regex.Matches(navigation, @"<span>([^<]+)</span>")
                .Select(match => match.Groups[1].Value).ToArray();
            var expectedLabels = scenario == "Owner"
                ? new[] { "FDE", "My agent", "Work Queue", "Approvals", "Conversations", "Projects", "Teams",
                    "Agents", "Skills", "Tools", "Integrations", "Workflows", "Knowledge", "Users", "Departments",
                    "Roles &amp; Permissions", "Audit Logs", "Models" }
                : new[] { "FDE", "My agent", "Work Queue", "Approvals", "Conversations", "Project Details" };
            Assert.Equal(expectedLabels, labels);
            var headings = System.Text.RegularExpressions.Regex.Matches(navigation, @"class=""navlabel"">([^<]+)</div>")
                .Select(match => match.Groups[1].Value).ToArray();
            Assert.Equal(scenario == "Owner"
                ? new[] { "WORKSPACE", "PROJECT MANAGEMENT", "AGENT STUDIO", "ADMINISTRATION", "SETTINGS" }
                : new[] { "WORKSPACE", "PROJECT MANAGEMENT" }, headings);
            var unavailable = System.Text.RegularExpressions.Regex.Matches(navigation, "aria-disabled=\"true\"").Count;
            Assert.Equal(scenario == "Owner" ? 10 : 4, unavailable);
            Assert.Equal(scenario == "Owner", sidebar[0].Contains("href=\"/settings/users\""));
            Assert.Contains("class=\"avatar user-avatar\"", sidebar[0]);
            Assert.Contains("<strong>YuMes tester</strong>", sidebar[0]);
            Assert.Contains($"<small>{account.Role}</small>", sidebar[0]);
            Assert.DoesNotContain("class=\"avatar user-avatar\"", sidebar[1].Split("</header>", 2)[0]);
        }
        if (scenario == "Owner" && expected == HttpStatusCode.OK)
            Assert.Contains("src=\"https://lh3.googleusercontent.com/test-avatar\"", await response.Content.ReadAsStringAsync());
        if (scenario == "User" && expected == HttpStatusCode.OK)
        {
            var html = await response.Content.ReadAsStringAsync();
            Assert.Matches(@"class=""avatar user-avatar""[^>]*>\s*YT\s*</span>", html);
            Assert.Contains("aria-controls=\"signout-dialog\"", html);
            var dialog = Assert.Single(System.Text.RegularExpressions.Regex.Matches(html, @"(?s)<dialog id=""signout-dialog"".*?</dialog>"));
            Assert.Contains("method=\"dialog\"", dialog.Value);
            Assert.Contains("action=\"/account/logout\"", dialog.Value);
            Assert.Contains("__RequestVerificationToken", dialog.Value);
        }
        if (expected == HttpStatusCode.OK && path == "/settings/users")
        {
            var html = await response.Content.ReadAsStringAsync();
            Assert.Contains(">Riley deVries</strong>", html);
            var table = html.Split("<tbody>", 2)[1].Split("</tbody>", 2)[0];
            Assert.Contains("src=\"https://lh3.googleusercontent.com/test-avatar\"", table);
            Assert.DoesNotContain("/directory-avatar", table);
            Assert.Contains(account.Email, html);
            Assert.Contains("action=\"/settings/users\" method=\"post\" role=\"search\"", html);
            Assert.Contains("aria-label=\"Search\" title=\"Search\"", html);
            Assert.DoesNotContain("aria-label=\"Clear search\"", html);
            var token = System.Text.RegularExpressions.Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
            Assert.NotEmpty(token);
            var post = await client.PostAsync("/settings/users?sort=ignored&page=0", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["search"] = "Riley", ["sort"] = "email", ["direction"] = "desc", ["page"] = "2", ["__RequestVerificationToken"] = token
            }));
            Assert.Equal(HttpStatusCode.OK, post.StatusCode);
            var result = await post.Content.ReadAsStringAsync();
            Assert.Contains("Showing 11–20 of 21 · Page 2 of 3", result);
            Assert.Contains("name=\"search\" value=\"Riley\"", result);
            Assert.Contains("name=\"clear\" value=\"true\" aria-label=\"Clear search\"", result);
            Assert.Contains("aria-sort=\"descending\"", result);
            Assert.Contains("name=\"page\" value=\"3\"", result);
            Assert.Contains("aria-current=\"page\" aria-label=\"Page 2\">2</span>", result);
            Assert.Contains("name=\"page\" value=\"1\" aria-label=\"Go to page 1\"", result);
            Assert.Contains("name=\"page\" value=\"3\" aria-label=\"Go to page 3\"", result);
            Assert.Equal(HttpStatusCode.BadRequest, (await client.PostAsync("/settings/users", new FormUrlEncodedContent([]))).StatusCode);
        }
        if (expected == HttpStatusCode.Redirect) Assert.Contains("/account/login", response.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("User", "status", "Account access saved.")]
    [InlineData("Owner", "alert", "Owners must be active.")]
    public async Task Saving_access_renders_a_one_time_toast(string requestedRole, string toastRole, string message)
    {
        var owner = User.CreateOwner("owner", "owner@example.org");
        var member = User.CreateMember("member", "member@example.org", "Demo Member");
        await using var factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
            builder.ConfigureServices(services => { services.AddScoped<IProjectRepository, TestProjects>(); services.AddScoped<IUnitOfWork, TestUnitOfWork>(); services.AddScoped<IUserRepository>(_ => new DirectoryStub(owner, member)); }));
        using var client = factory.CreateClient(new() { BaseAddress = new Uri("https://localhost"), AllowAutoRedirect = false });
        const string scheme = CookieAuthenticationDefaults.AuthenticationScheme;
        var options = factory.Services.GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>().Get(scheme);
        var principal = new ClaimsPrincipal(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, owner.Id.ToString()), new Claim(ClaimTypes.Role, "Owner") }, scheme));
        var cookie = options.TicketDataFormat.Protect(new AuthenticationTicket(principal, scheme));
        client.DefaultRequestHeaders.Add("Cookie", $"{options.Cookie.Name}={cookie}");

        var html = await client.GetStringAsync("/settings/users");
        Assert.Contains("class=\"btn primary\" aria-label=\"Save access for Demo Member\"", html);
        Assert.Matches("<select class=\"access-select\"[^>]*name=\"role\"", html);
        Assert.Matches("<select class=\"access-select\"[^>]*name=\"active\"", html);
        Assert.Contains("class=\"save-spinner\" aria-hidden=\"true\" hidden", html);
        var token = System.Text.RegularExpressions.Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.NotEmpty(token);
        using var response = await client.PostAsync($"/settings/users/{member.Id}/access", new FormUrlEncodedContent(new Dictionary<string,string>
        { ["role"] = requestedRole, ["active"] = "false", ["__RequestVerificationToken"] = token }));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        var result = await client.GetStringAsync(response.Headers.Location);
        Assert.Contains($"role=\"{toastRole}\" data-toast", result);
        Assert.Contains(message, result);
        Assert.DoesNotContain("data-toast", await client.GetStringAsync("/settings/users"));
    }

    internal sealed class DirectoryStub(User user, User? member = null) : IUserRepository
    {
        public Task<bool> SetAccessAsync(Guid ownerId, Guid userId, UserRole role, bool active, CancellationToken token = default) =>
            Task.FromResult(ownerId == user.Id && userId == member?.Id && role == UserRole.User && !active);
        public Task<PagedResult<User>> SearchAsync(UserDirectoryQuery query, CancellationToken token = default)
        {
            Assert.Equal(10, query.PageSize);
            if (member is not null) return Task.FromResult(new PagedResult<User>([user, member], new(1, query.PageSize, 2)));
            return Task.FromResult(query.Search == "Riley" && query.Sort == UserSort.Email && query.Descending
                ? new PagedResult<User>([user], new(query.Page, query.PageSize, 21)) : new PagedResult<User>([user], new(1, query.PageSize, 1)));
        }
        public Task<User?> GetByIdAsync(Guid id, CancellationToken token = default) => Task.FromResult(id == user.Id ? user : null);
        public Task<IReadOnlyList<User>> ListAsync(int skip = 0, int take = 50, CancellationToken token = default) => Task.FromResult<IReadOnlyList<User>>([user]);
        public Task<User?> GetByGoogleSubjectAsync(string subject, CancellationToken token = default) => throw new NotSupportedException();
        public Task<User?> SingleOrDefaultAsync(Expression<Func<User, bool>> predicate, CancellationToken token = default) => throw new NotSupportedException();
        public void Add(User entity) => throw new NotSupportedException();
        public void Update(User entity) => throw new NotSupportedException();
        public void Remove(User entity) => throw new NotSupportedException();
        public Task<int> SaveChangesAsync(CancellationToken token = default) => throw new NotSupportedException();
    }
}