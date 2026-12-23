using YuMes.Domain.Entities;

namespace YuMes.Application.ProjectAgents.Helpers;

internal static class ProjectVersionValidation
{
    internal static bool IsValid(string? instructions, string? model, decimal temperature) =>
        ValidText(instructions, AgentVersion.InstructionsLimit) &&
        ValidText(model, AgentVersion.ModelLimit) &&
        !string.Equals(model!.Trim(), AgentVersion.UnconfiguredModel, StringComparison.OrdinalIgnoreCase) &&
        temperature is >= 0 and <= 1 && decimal.Round(temperature, 2) == temperature;

    private static bool ValidText(string? value, int limit) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= limit && !value.Contains('\0');
}
