namespace YuMes.Domain.Entities;

public sealed class Project : Base
{
    public const int NameLimit = 100;
    public const int DescriptionLimit = 2000;
    public const int LogoUrlLimit = 2048;

    private Project(string name, string? description, string? logoUrl)
    {
        Name = Agent.ValidateText(name, NameLimit, nameof(name));
        Description = CleanOptional(description, DescriptionLimit, nameof(description));
        LogoUrl = CleanOptional(logoUrl, LogoUrlLimit, nameof(logoUrl));
    }

    public string Name { get; private set; }
    public string? Description { get; private set; }
    public string? LogoUrl { get; private set; }
    public Guid? ProjectManagerId { get; private set; }
    public bool IsActive { get; private set; } = true;

    public static Project Create(string name, string? description = null, string? logoUrl = null)
        => new(name, description, logoUrl);

    public void Rename(string name) => Update(name, Description, LogoUrl);

    public void Update(string name, string? description, string? logoUrl)
    {
        if (!IsActive) throw new InvalidOperationException("An inactive project cannot be updated.");

        var newName = Agent.ValidateText(name, NameLimit, nameof(name));
        var newDescription = CleanOptional(description, DescriptionLimit, nameof(description));
        var newLogoUrl = CleanOptional(logoUrl, LogoUrlLimit, nameof(logoUrl));

        Name = newName;
        Description = newDescription;
        LogoUrl = newLogoUrl;
        MarkUpdated();
    }

    public void AssignProjectManager(Guid userId)
    {
        if (!IsActive) throw new InvalidOperationException("An inactive project cannot be updated.");
        if (userId == Guid.Empty) throw new ArgumentException("A user identifier is required.", nameof(userId));
        if (ProjectManagerId == userId) return;
        ProjectManagerId = userId;
        MarkUpdated();
    }

    public void SoftDelete()
    {
        if (!IsActive) return;
        IsActive = false;
        MarkUpdated();
    }

    private static string? CleanOptional(string? value, int limit, string parameter)
        => string.IsNullOrWhiteSpace(value) ? null : Agent.ValidateText(value, limit, parameter);
}
