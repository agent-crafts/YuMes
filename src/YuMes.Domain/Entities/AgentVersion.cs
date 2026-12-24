using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

public sealed class AgentVersion : Base
{
    public const int InstructionsLimit = 12000;
    public const int ModelLimit = 200;
    public const decimal DefaultTemperature = 0.20m;
    public const string UnconfiguredModel = "unconfigured";

    // EF binds this constructor when materializing existing versions, including migrated drafts.
    private AgentVersion(Guid agentId, int versionNumber, string instructions, string model, decimal temperature, AgentVersionStatus status)
    {
        AgentId = agentId;
        VersionNumber = versionNumber;
        Instructions = instructions;
        Model = model;
        Temperature = temperature;
        Status = status;
    }

    internal static AgentVersion Create(Guid agentId, int versionNumber, string instructions, string model, decimal temperature) =>
        new(agentId, versionNumber, Agent.ValidateText(instructions, InstructionsLimit, nameof(instructions)),
            ValidateModel(model), ValidateTemperature(temperature), AgentVersionStatus.Draft);

    public Guid AgentId { get; private set; }
    public Agent Agent { get; private set; } = null!;
    public int VersionNumber { get; private set; }
    public AgentVersionStatus Status { get; private set; }
    public string Instructions { get; private set; }
    public string Model { get; private set; }
    public decimal Temperature { get; private set; }
    public DateTimeOffset? ActivatedAtUtc { get; private set; }
    public bool HasConfiguredModel =>
        !string.IsNullOrWhiteSpace(Model) &&
        !string.Equals(Model, UnconfiguredModel, StringComparison.OrdinalIgnoreCase);

    internal void UpdateDraft(string instructions, string model, decimal temperature)
    {
        if (Status != AgentVersionStatus.Draft) throw new InvalidOperationException("Only drafts can be edited.");
        var newInstructions = Agent.ValidateText(instructions, InstructionsLimit, nameof(instructions));
        var newModel = ValidateModel(model);
        var newTemperature = ValidateTemperature(temperature);
        Instructions = newInstructions;
        Model = newModel;
        Temperature = newTemperature;
        MarkUpdated();
    }

    internal void Activate()
    {
        Status = AgentVersionStatus.Active;
        MarkUpdated();
        ActivatedAtUtc ??= UpdatedAtUtc;
    }

    internal void Archive()
    {
        Status = AgentVersionStatus.Archived;
        MarkUpdated();
    }

    private static string ValidateModel(string model)
    {
        var value = Agent.ValidateText(model, ModelLimit, nameof(model));

        if (value.Any(char.IsControl))
        {
            throw new ArgumentException("Model identifiers cannot contain control characters.", nameof(model));
        }

        return !string.Equals(value, UnconfiguredModel, StringComparison.OrdinalIgnoreCase) ? value
            : throw new ArgumentException("Enter a model identifier.", nameof(model));
    }

    private static decimal ValidateTemperature(decimal value) => value is >= 0 and <= 1 && decimal.Round(value, 2) == value
        ? value : throw new ArgumentOutOfRangeException(nameof(value), "Use 0 to 1 with at most two decimal places.");
}