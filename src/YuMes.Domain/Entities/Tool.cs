using System.Text.Json;
using YuMes.Domain.Enums;

namespace YuMes.Domain.Entities;

public sealed class Tool : Base
{
    public const int NameLimit = 64;
    public const int DisplayNameLimit = 100;
    public const int DescriptionLimit = 2000;

    private Tool(string name, string displayName, string description, ToolType type, string? inputSchema)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        if (name.Length > NameLimit || name.Any(c => !char.IsAsciiLetterOrDigit(c) && c != '_' && c != '-'))
            throw new ArgumentException("Invalid tool name.", nameof(name));
        Name = name;
        DisplayName = Agent.ValidateText(displayName, DisplayNameLimit, nameof(displayName));
        Description = Agent.ValidateText(description, DescriptionLimit, nameof(description));
        Type = Enum.IsDefined(type) ? type : throw new ArgumentOutOfRangeException(nameof(type));
        if (type == ToolType.Mcp || inputSchema is not null)
            InputSchema = ValidateInputSchema(inputSchema);
    }

    public string Name { get; private set; }
    public string DisplayName { get; private set; }
    public string Description { get; private set; }
    public string? InputSchema { get; private set; }
    public ToolType Type { get; private set; }
    public DateTimeOffset? DeletedAtUtc { get; private set; }

    public static Tool Create(string name, string displayName, string description, ToolType type, string? inputSchema = null)
        => new(name, displayName, description, type, inputSchema);

    public void Rename(string displayName)
    {
        if (DeletedAtUtc is not null) throw new InvalidOperationException("Tool is deleted.");
        var validated = Agent.ValidateText(displayName, DisplayNameLimit, nameof(displayName));
        if (DisplayName == validated) return;
        DisplayName = validated;
        MarkUpdated();
    }

    public void SetInputSchema(string inputSchema)
    {
        if (DeletedAtUtc is not null) throw new InvalidOperationException("Tool is deleted.");
        var schema = ValidateInputSchema(inputSchema);
        if (InputSchema == schema) return;
        InputSchema = schema;
        MarkUpdated();
    }

    private static string ValidateInputSchema(string? inputSchema)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(inputSchema);
        using var document = JsonDocument.Parse(inputSchema);
        if (document.RootElement.ValueKind != JsonValueKind.Object ||
            !document.RootElement.TryGetProperty("type", out var type) ||
            type.ValueKind != JsonValueKind.String || type.GetString() != "object")
            throw new ArgumentException("An object input schema is required.", nameof(inputSchema));
        return inputSchema;
    }

    private readonly List<AgentTool> _permissions = [];
    public IReadOnlyCollection<AgentTool> Permissions => _permissions.AsReadOnly();

    public bool IsAllowed(Guid agentId) => _permissions.Any(p => p.AgentId == agentId);

    public void GrantPermission(Guid agentId)
    {
        if (DeletedAtUtc is not null) throw new InvalidOperationException("Tool is deleted.");
        if (agentId == Guid.Empty) throw new ArgumentOutOfRangeException(nameof(agentId));
        if (IsAllowed(agentId)) return;
        _permissions.Add(AgentTool.Create(Id, agentId));
        MarkUpdated();
    }

    public void RevokePermission(Guid agentId)
    {
        if (DeletedAtUtc is not null) throw new InvalidOperationException("Tool is deleted.");
        var permission = _permissions.SingleOrDefault(p => p.AgentId == agentId);
        if (permission is null) return;
        _permissions.Remove(permission);
        MarkUpdated();
    }

    private readonly List<ToolPermission> _userPermissions = [];
    public IReadOnlyCollection<ToolPermission> UserPermissions => _userPermissions.AsReadOnly();

    public void SetUserPermissions(IEnumerable<UserRole> roles)
    {
        if (DeletedAtUtc is not null) throw new InvalidOperationException("Tool is deleted.");
        var desired = roles.ToHashSet();
        if (desired.Any(role => !Enum.IsDefined(role))) throw new ArgumentException("Invalid user role.");
        if (desired.SetEquals(_userPermissions.Select(p => p.Role))) return;
        _userPermissions.RemoveAll(p => !desired.Contains(p.Role));
        foreach (var role in desired.Except(_userPermissions.Select(p => p.Role)).ToArray())
            _userPermissions.Add(ToolPermission.Create(Id, role));
        MarkUpdated();
    }

    public void RestoreNativeRegistration(string displayName, string description, string inputSchema)
    {
        if (Type != ToolType.Native || DeletedAtUtc is null)
            throw new InvalidOperationException("Only deleted native tools can be registered again.");

        var validatedName = Agent.ValidateText(displayName, DisplayNameLimit, nameof(displayName));
        var validatedDescription = Agent.ValidateText(description, DescriptionLimit, nameof(description));
        var validatedSchema = ValidateInputSchema(inputSchema);

        DisplayName = validatedName;
        Description = validatedDescription;
        InputSchema = validatedSchema;
        _permissions.Clear();
        _userPermissions.Clear();
        DeletedAtUtc = null;
        MarkUpdated();
    }

    public void SoftDelete()
    {
        if (DeletedAtUtc is not null) return;
        MarkUpdated();
        DeletedAtUtc = UpdatedAtUtc;
    }
}
