using System.ComponentModel.DataAnnotations;
using YuMes.Domain.Entities;
using YuMes.Domain.Enums;

namespace YuMes.Web.ViewModels.Agents;

public sealed class AgentForm
{
    [Required, Display(Name = "Department")]
    public Guid? DepartmentId { get; set; }

    [Required, StringLength(Agent.NameLimit), RegularExpression(@"[^\x00]*")]
    public string Name { get; set; } = "";

    [Required, EnumDataType(typeof(AgentRole))]
    public AgentRole? Role { get; set; }

    [StringLength(Agent.DescriptionLimit), RegularExpression(@"[^\x00]*")]
    public string? Description { get; set; }

}

public sealed class DraftForm : IValidatableObject
{
    [Required, StringLength(AgentVersion.InstructionsLimit), RegularExpression(@"[^\x00]*")]
    public string Instructions { get; set; } = "";

    [Required, StringLength(AgentVersion.ModelLimit), RegularExpression(@"[^\x00]*")]
    public string Model { get; set; } = "";

    [Required, Range(typeof(decimal), "0", "1")]
    public decimal? Temperature { get; set; } = AgentVersion.DefaultTemperature;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.Equals(Model?.Trim(), AgentVersion.UnconfiguredModel, StringComparison.OrdinalIgnoreCase))
            yield return new("Enter a model identifier.", [nameof(Model)]);
        if (Temperature is decimal value && decimal.Round(value, 2) != value)
            yield return new("Use at most two decimal places.", [nameof(Temperature)]);
    }
}