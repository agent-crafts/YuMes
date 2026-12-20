using System.ComponentModel.DataAnnotations;
using YuMes.Domain.Entities;
using YuMes.Domain.Repositories;
using YuMes.Application.Users.Queries;

namespace YuMes.Web.ViewModels.Projects;

public sealed class ProjectForm
{
    [Required, StringLength(Project.NameLimit)]
    public string Name { get; set; } = "";
    [StringLength(Project.DescriptionLimit)]
    public string? Description { get; set; }
    [StringLength(Project.LogoUrlLimit)]
    public string? LogoUrl { get; set; }

    public static bool IsSafeLogo(string? value) => string.IsNullOrWhiteSpace(value) ||
        (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps);
}

public sealed record ProjectProfileViewModel(Project Project, IReadOnlyList<ProjectMemberSummary> Members,
    UserPage? Users, IReadOnlyList<ProjectMcpServerItem> Integrations);
