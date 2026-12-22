using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

public sealed class Agent : Base
{
    public const int NameLimit = 100;
    public const int DescriptionLimit = 2000;
    private readonly List<AgentVersion> versions = [];

    private Agent(string name, AgentRole role, string? description, Guid departmentId)
    {
        DepartmentId = ValidateDepartmentId(departmentId);
        Name = ValidateText(name, NameLimit, nameof(name));
        Role = ValidateEnum(role);
        Description = CleanDescription(description);
    }

    public Guid DepartmentId { get; private set; }
    public string Name { get; private set; }
    public AgentRole Role { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;
    public IReadOnlyCollection<AgentVersion> Versions => versions.AsReadOnly();

    public static Agent Create(string name, AgentRole role, string? description, Guid departmentId) => new(name, role, description, departmentId);

    public void Update(string name, AgentRole role, string? description, Guid departmentId)
    {
        EnsureNotDeleted();
        var newDepartmentId = ValidateDepartmentId(departmentId);
        var newName = ValidateText(name, NameLimit, nameof(name));
        var newRole = ValidateEnum(role);
        var newDescription = CleanDescription(description);
        DepartmentId = newDepartmentId;
        Name = newName;
        Role = newRole;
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

    private static Guid ValidateDepartmentId(Guid departmentId) => departmentId != Guid.Empty
        ? departmentId : throw new ArgumentException("A department is required.", nameof(departmentId));

    private static T ValidateEnum<T>(T value) where T : struct, Enum => Enum.IsDefined(value)
        ? value : throw new ArgumentOutOfRangeException(nameof(value));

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