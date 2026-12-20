using System.ComponentModel.DataAnnotations;
using YuMes.Domain.Entities;

namespace YuMes.Web.ViewModels.Teams;

public sealed class TeamMemberForm
{
    [Required, StringLength(TeamMember.NameLimit)]
    public string Name { get; set; } = "";
    [Required, StringLength(TeamMember.IconLimit)]
    public string Icon { get; set; } = "";
    public Guid AgentId { get; set; }
    public Guid DepartmentId { get; set; }
    public Guid? ReportsToId { get; set; }
    [StringLength(TeamMember.DescriptionLimit)]
    public string? Description { get; set; }
    [StringLength(TeamMember.AdditionalInstructionsLimit)]
    public string? AdditionalInstructions { get; set; }
}
