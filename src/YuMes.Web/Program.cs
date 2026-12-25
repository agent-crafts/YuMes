using Mediator;
using YuMes.Agentic;
using YuMes.Application;
using YuMes.Application.McpServers.Queries;
using YuMes.Infrastructure;
using YuMes.Domain.Services;
using YuMes.Web.Authentication;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options =>
{
    options.Filters.Add(new Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute());
});
builder.Services.AddApplication();
builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.Assemblies = [typeof(ListMcpServersByStatusQuery)];
});
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<IApplicationContext, HttpApplicationContext>();
builder.Services.AddScoped<McpRegistrationTicketProtector>();
builder.Services.AddAgenticAI(options =>
{
    options.UseOpenAI(
        builder.Configuration["AgenticAI:OpenAI:ApiKey"],
        builder.Configuration["AgenticAI:OpenAI:DefaultModel"]);

    options.UseRunTimeout(TimeSpan.FromMinutes(2));

    options.UseExecutionBudget(budget => budget.MaxToolInvocations = 10);
});

builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddYuMesAuthentication(builder.Configuration);

var app = builder.Build();
app.UseHttpsRedirection();
app.UseStatusCodePagesWithReExecute("/account/http-status/{0}");
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<ProjectContextMiddleware>();
app.MapStaticAssets();
app.MapControllerRoute("hq", "hq", new { controller = "Home", action = "Index" });
app.MapControllerRoute("default", "{controller=Home}/{action=Index}/{id?}")
    .RequireAuthorization();
app.Run();

public partial class Program { }