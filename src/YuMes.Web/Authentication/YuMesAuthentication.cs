using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.Google;
using YuMes.Application.Users.Commands;
using YuMes.Domain.Enums;
using YuMes.Domain.Repositories;

namespace YuMes.Web.Authentication;

public static class YuMesAuthentication
{
    public const string OwnerPolicy = "WorkspaceOwner";
    public const string ProjectManagementPolicy = "ProjectManagementAccess";
    public const string TeamDirectoryPolicy = "TeamDirectoryAccess";
    public const string PictureClaim = "yumes:google-picture";

    public static IServiceCollection AddYuMesAuthentication(this IServiceCollection services, IConfiguration configuration)
    {
        var auth = services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme).AddCookie(options =>
        {
            options.LoginPath = "/account/login";
            options.Cookie.Name = "YuMes.Session";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.ExpireTimeSpan = TimeSpan.FromHours(8);
            options.Events.OnRedirectToAccessDenied = context =>
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return Task.CompletedTask;
            };
            options.Events.OnValidatePrincipal = async context =>
            {
                var principal = context.Principal;
                if (Guid.TryParse(principal?.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
                {
                    var users = context.HttpContext.RequestServices.GetRequiredService<IUserRepository>();
                    var user = await users.GetByIdAsync(id, context.HttpContext.RequestAborted);
                    if (user is { IsActive: true } && principal!.IsInRole(user.Role.ToString())) return;
                }
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            };
        });
        var clientId = configuration["Authentication:Google:ClientId"];
        var secret = configuration["Authentication:Google:ClientSecret"];
        if (!string.IsNullOrWhiteSpace(clientId) && !string.IsNullOrWhiteSpace(secret))
            auth.AddGoogle(options =>
            {
                options.ClientId = clientId;
                options.ClientSecret = secret;
                options.Events.OnCreatingTicket = async ticket =>
                {
                    // Google's userinfo response uses verified_email (v2) or email_verified (OIDC).
                    var json = ticket.User;
                    var verified = json.TryGetProperty("verified_email", out var flag) || json.TryGetProperty("email_verified", out flag);
                    var subject = ticket.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                    var email = ticket.Principal?.FindFirstValue(ClaimTypes.Email);
                    if (!verified || flag.ValueKind != JsonValueKind.True || string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(email))
                        throw new AuthenticationFailureException("Missing verified Google identity.");
                    var handler = ticket.HttpContext.RequestServices.GetRequiredService<ResolveGoogleUserHandler>();
                    string? pictureUrl = null;
                    if (json.TryGetProperty("picture", out var picture) && picture.ValueKind == JsonValueKind.String &&
                        picture.GetString() is { Length: <= 1024 } value && Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
                        uri.Scheme == Uri.UriSchemeHttps && uri.IsDefaultPort && uri.UserInfo.Length == 0 &&
                        uri.IdnHost.EndsWith(".googleusercontent.com", StringComparison.OrdinalIgnoreCase))
                        pictureUrl = uri.AbsoluteUri;
                    var result = await handler.HandleAsync(new(subject, email, ticket.Principal?.FindFirstValue(ClaimTypes.Name), pictureUrl), ticket.HttpContext.RequestAborted);
                    if (result is not ResolveGoogleUserResult.Resolved user)
                        throw new AuthenticationFailureException("Account unavailable.");
                    var identity = new ClaimsIdentity(new[] {
                        new Claim(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                        new Claim(ClaimTypes.Name, user.DisplayName), new Claim(ClaimTypes.Role, user.Role.ToString())
                    }, CookieAuthenticationDefaults.AuthenticationScheme);
                    if (pictureUrl is not null) identity.AddClaim(new Claim(PictureClaim, pictureUrl));
                    ticket.Principal = new ClaimsPrincipal(identity);
                };
                options.Events.OnRemoteFailure = context =>
                {
                    context.HandleResponse();
                    context.Response.Redirect(context.Request.PathBase + "/account/login?failed=true");
                    return Task.CompletedTask;
                };
            });
        services.AddAuthorization(options =>
        {
            options.AddPolicy(OwnerPolicy, policy => policy.RequireAuthenticatedUser().RequireRole(nameof(UserRole.Owner)));
            options.AddPolicy(ProjectManagementPolicy, policy => policy.RequireAuthenticatedUser().RequireAssertion(async context =>
            {
                if (context.User.IsInRole(nameof(UserRole.Owner)) || context.User.IsInRole(nameof(UserRole.ProjectManager))) return true;
                if (context.Resource is not HttpContext http ||
                    !Guid.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId)) return false;
                return await http.RequestServices.GetRequiredService<YuMes.Domain.Repositories.IProjectRepository>()
                    .IsAnyManagerAsync(userId, http.RequestAborted);
            }));
            options.AddPolicy(TeamDirectoryPolicy, policy => policy.RequireAuthenticatedUser().RequireRole(nameof(UserRole.Owner), nameof(UserRole.ProjectManager)));
        });
        return services;
    }
}