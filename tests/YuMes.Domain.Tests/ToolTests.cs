using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using Xunit;

namespace YuMes.Domain.Tests;

public class ToolTests
{
    [Theory]
    [InlineData(ToolType.Native)]
    [InlineData(ToolType.Mcp)]
    public void Rename_changes_only_display_name(ToolType type)
    {
        const string schema = """{"type":"object"}""";
        var tool = Tool.Create("read", "Read", "Reads data", type, schema);
        var id = tool.Id;
        var agentId = Guid.NewGuid();
        tool.GrantPermission(agentId);
        tool.SetUserPermissions([UserRole.Owner]);
        tool.Rename("Read repository");
        Assert.Equal("Read repository", tool.DisplayName);
        Assert.Equal(id, tool.Id);
        Assert.Equal("read", tool.Name);
        Assert.Equal("Reads data", tool.Description);
        Assert.Equal(schema, tool.InputSchema);
        Assert.Equal(type, tool.Type);
        Assert.True(tool.IsAllowed(agentId));
        Assert.Single(tool.UserPermissions);
        Assert.ThrowsAny<ArgumentException>(() => tool.Rename(" "));
        Assert.ThrowsAny<ArgumentException>(() => tool.Rename(new string('a', 101)));
        tool.SoftDelete();
        Assert.Throws<InvalidOperationException>(() => tool.Rename("Other"));
    }

    [Theory]
    [InlineData(ToolType.Native)]
    [InlineData(ToolType.Mcp)]
    public void Input_schema_is_common_to_both_tool_types(ToolType type)
    {
        const string schema = """{"type":"object"}""";
        var tool = Tool.Create("read", "Read", "Reads data", type, schema);
        Assert.Equal(schema, tool.InputSchema);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("{}")]
    [InlineData("{\"type\":\"string\"}")]
    public void Non_object_schemas_are_rejected(string schema) =>
        Assert.Throws<ArgumentException>(() => Tool.Create("read", "Read", "Reads data", ToolType.Mcp, schema));

    [Fact]
    public void Mcp_schema_is_required_and_native_snapshot_can_be_populated_later()
    {
        Assert.ThrowsAny<ArgumentException>(() => Tool.Create("read", "Read", "Reads data", ToolType.Mcp));
        var tool = Tool.Create("read", "Read", "Reads data", ToolType.Native);
        Assert.Null(tool.InputSchema);
        tool.SetInputSchema("""{"type":"object"}""");
        Assert.NotNull(tool.InputSchema);
        tool.SoftDelete();
        Assert.Throws<InvalidOperationException>(() => tool.SetInputSchema("""{"type":"object"}"""));
    }

    [Fact]
    public void User_permissions_are_explicit_and_revocable()
    {
        var tool = Tool.Create("test", "Test", "Description", ToolType.Native);
        Assert.Empty(tool.UserPermissions);
        tool.SetUserPermissions([UserRole.Owner, UserRole.Owner]);
        Assert.Single(tool.UserPermissions);
        tool.SetUserPermissions([]);
        Assert.Empty(tool.UserPermissions);
    }

    [Fact]
    public void Project_agent_tool_is_disabled_by_default_and_changes_are_isolated()
    {
        var tool = Tool.Create("list_agents", "List agents", "Lists agents", ToolType.Native);
        var first = ProjectAgentTool.Create(Guid.NewGuid(), tool.Id);
        var second = ProjectAgentTool.Create(Guid.NewGuid(), tool.Id);
        Assert.Equal(ToolStatus.Disabled, first.Status);
        first.Enable();
        Assert.Equal(ToolStatus.Active, first.Status);
        Assert.Equal(ToolStatus.Disabled, second.Status);
        first.Disable();
        Assert.Equal(ToolStatus.Disabled, first.Status);
        Assert.Throws<ArgumentException>(() => ProjectAgentTool.Create(Guid.Empty, tool.Id));
    }

    [Fact]
    public void Soft_delete_is_idempotent_and_prevents_metadata_changes()
    {
        var tool = Tool.Create("list_agents", "List agents", "Lists agents", ToolType.Native);
        tool.SoftDelete();
        var active = tool.IsActive;
        Assert.False(active);
        tool.SoftDelete();
        Assert.Equal(active, tool.IsActive);
        Assert.Throws<InvalidOperationException>(() => tool.Rename("Other"));
    }

    [Fact]
    public void Native_reregistration_restores_identity_but_not_permissions()
    {
        var tool = Tool.Create("read", "Old", "Old description", ToolType.Native);
        var id = tool.Id;
        tool.GrantPermission(Guid.NewGuid());
        tool.SetUserPermissions([UserRole.Owner]);
        tool.SoftDelete();

        tool.RestoreNativeRegistration("Read", "New description", """{"type":"object"}""");

        Assert.Equal(id, tool.Id);
        Assert.True(tool.IsActive);
        Assert.Empty(tool.Permissions);
        Assert.Empty(tool.UserPermissions);
        Assert.Equal("New description", tool.Description);
        Assert.NotNull(tool.InputSchema);
        Assert.Throws<InvalidOperationException>(() =>
            tool.RestoreNativeRegistration("Read", "Description", """{"type":"object"}"""));
    }

    [Theory]
    [InlineData("")]
    [InlineData("invalid name")]
    [InlineData("invalid.name")]
    public void Invalid_names_are_rejected(string name) =>
        Assert.ThrowsAny<ArgumentException>(() => Tool.Create(name, "Name", "Description", ToolType.Native));
    [Fact]
    public void Permissions_are_unique_revocable_and_blocked_after_deletion()
    {
        var tool = Tool.Create("test", "Test", "Description", ToolType.Native);
        var agentId = Guid.NewGuid();
        Assert.False(tool.IsAllowed(agentId));
        tool.GrantPermission(agentId);
        tool.GrantPermission(agentId);
        Assert.Single(tool.Permissions);
        tool.RevokePermission(agentId);
        Assert.Empty(tool.Permissions);
        tool.SoftDelete();
        Assert.Throws<InvalidOperationException>(() => tool.GrantPermission(agentId));
    }
}
