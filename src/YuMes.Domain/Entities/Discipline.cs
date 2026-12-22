namespace YuMes.Domain.Entities;

public sealed class Discipline : Base
{
    public const int NameLimit = 100;
    public const int DescriptionLimit = 1000;

    private Discipline(string name, string? description)
    {
        Name = Agent.ValidateText(name, NameLimit, nameof(name));
        Description = CleanDescription(description);
    }

    public string Name { get; private set; }
    public string? Description { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Discipline Create(string name, string? description = null) => new(name, description);

    public void Update(string name, string? description)
    {
        if (!IsActive) throw new InvalidOperationException("An inactive discipline cannot be updated.");
        var newName = Agent.ValidateText(name, NameLimit, nameof(name));
        var newDescription = CleanDescription(description);
        Name = newName;
        Description = newDescription;
        MarkUpdated();
    }

    private static string? CleanDescription(string? description) => string.IsNullOrWhiteSpace(description)
        ? null : Agent.ValidateText(description, DescriptionLimit, nameof(description));

    public void Rename(string name)
    {
        if (!IsActive) throw new InvalidOperationException("An inactive discipline cannot be renamed.");
        Name = Agent.ValidateText(name, NameLimit, nameof(name));
        MarkUpdated();
    }

    public void SoftDelete()
    {
        if (!IsActive) return;
        IsActive = false;
        MarkUpdated();
    }
}
