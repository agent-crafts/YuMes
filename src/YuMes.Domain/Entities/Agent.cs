using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

public sealed class Agent : Base
{
    public const int NameLimit = 100;
    public const int DescriptionLimit = 2000;
    private readonly List<AgentVersion> versions = [];

    private Agent(string name, string? description, Guid disciplineId)
    {
        DisciplineId = ValidateDisciplineId(disciplineId);
        Name = ValidateText(name, NameLimit, nameof(name));
        Description = CleanDescription(description);
    }

    public Guid DisciplineId { get; private set; }
    public string Name { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;
    public IReadOnlyCollection<AgentVersion> Versions => versions.AsReadOnly();

    public static Agent Create(string name, string? description, Guid disciplineId) => new(name, description, disciplineId);

    public void Update(string name, string? description, Guid disciplineId)
    {
        EnsureNotDeleted();
        var newDisciplineId = ValidateDisciplineId(disciplineId);
        var newName = ValidateText(name, NameLimit, nameof(name));
        var newDescription = CleanDescription(description);
        DisciplineId = newDisciplineId;
        Name = newName;
        Description = newDescription;
        MarkUpdated();
    }

    public AgentVersion AddDraft(string instructions, string model, decimal temperature)
    {
        EnsureNotDeleted();
        var number = versions.Count == 0 ? 1 : checked(versions.Max(v => v.VersionNumber) + 1);
        var version = AgentVersion.Create(Id, number, instructions, model, temperature);
        versions.Add(version);
        MarkUpdated();
        return version;
    }

    public void UpdateDraft(AgentVersion version, string instructions, string model, decimal temperature)
    {
        EnsureNotDeleted();
        EnsureVersion(version);
        version.UpdateDraft(instructions, model, temperature);
        MarkUpdated();
    }

    public bool CanActivate(AgentVersion version) => IsActive &&
        versions.Contains(version) && version.Status is (AgentVersionStatus.Draft or AgentVersionStatus.Archived) && version.HasConfiguredModel;

    public void Activate(AgentVersion version)
    {
        if (!CanActivate(version)) throw new InvalidOperationException("Only a configured draft or archived version on a live catalog agent can be activated.");
        versions.SingleOrDefault(v => v.Status == AgentVersionStatus.Active)?.Archive();
        version.Activate();
        MarkUpdated();
    }

    public void SoftDelete()
    {
        if (!IsActive) return;
        MarkUpdated();
        IsActive = false;
    }

    private void EnsureNotDeleted()
    {
        if (!IsActive) throw new InvalidOperationException("A deleted agent cannot be updated.");
    }

    private void EnsureVersion(AgentVersion version)
    {
        if (!versions.Contains(version)) throw new ArgumentException("The version does not belong to this agent.", nameof(version));
    }

    private static Guid ValidateDisciplineId(Guid disciplineId) => disciplineId != Guid.Empty
        ? disciplineId : throw new ArgumentException("A discipline is required.", nameof(disciplineId));

    private static string? CleanDescription(string? description) => string.IsNullOrWhiteSpace(description)
        ? null : ValidateText(description, DescriptionLimit, nameof(description));

    internal static string ValidateText(string value, int limit, string parameter)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameter);
        value = value.Trim();
        if (value.Length > limit || value.Contains('\0'))
            throw new ArgumentException($"Use at most {limit} characters and no null characters.", parameter);
        return value;
    }
}