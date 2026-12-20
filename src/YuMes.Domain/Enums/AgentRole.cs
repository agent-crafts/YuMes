using System.ComponentModel.DataAnnotations;

namespace YuMes.Domain.Enums;

public enum AgentRole
{
    [Display(Name = "Product Manager")]
    ProductManager = 8,

    [Display(Name = "UX/UI Designer")]
    Designer = 9,

    [Display(Name = "Software Engineer")]
    SoftwareEngineer = 10,

    [Display(Name = "QA Engineer")]
    QaEngineer = 11,

    [Display(Name = "DevOps Engineer")]
    DevOpsEngineer = 12,

    [Display(Name = "Security Analyst")]
    SecurityAnalyst = 13
}

public static class AgentRoleExtensions
{
    public static string GetDisplayName(this AgentRole role) => role switch
    {
        AgentRole.ProductManager => "Product Manager",
        AgentRole.Designer => "UX/UI Designer",
        AgentRole.SoftwareEngineer => "Software Engineer",
        AgentRole.QaEngineer => "QA Engineer",
        AgentRole.DevOpsEngineer => "DevOps Engineer",
        AgentRole.SecurityAnalyst => "Security Analyst",
        _ => role.ToString()
    };

    public static string GetIconName(this AgentRole role) => role switch
    {
        AgentRole.ProductManager => "clipboard-list",
        AgentRole.Designer => "pen-tool",
        AgentRole.SoftwareEngineer => "code-xml",
        AgentRole.QaEngineer => "bug",
        AgentRole.DevOpsEngineer => "server-cog",
        AgentRole.SecurityAnalyst => "shield-check",
        _ => "agents"
    };
}
