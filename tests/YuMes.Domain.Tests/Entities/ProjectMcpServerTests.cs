using YuMes.Domain.Entities;

namespace YuMes.Domain.Tests.Entities;

public sealed class ProjectMcpServerTests
{
    [Fact]
    public void Configuration_is_scoped_to_project_and_server()
    {
        var project = Guid.NewGuid();
        var server = Guid.NewGuid();
        var integration = ProjectMcpServer.Create(project, server, true, """{"repository":"org/api"}""");
        Assert.Equal(project, integration.ProjectId);
        Assert.Equal(server, integration.McpServerId);
        Assert.True(integration.IsEnabled);
        integration.Update(false, """{"repository":"org/web"}""");
        Assert.False(integration.IsEnabled);
        Assert.Contains("org/web", integration.Settings);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("null")]
    [InlineData("{")]
    [InlineData("{\"branch\":42}")]
    [InlineData("{\"branch\":\"main\",\"branch\":\"dev\"}")]
    public void Invalid_settings_are_rejected_without_changing_existing_configuration(string settings)
    {
        var integration = ProjectMcpServer.Create(Guid.NewGuid(), Guid.NewGuid(), true, "{}");
        Assert.Throws<ArgumentException>(() => integration.Update(false, settings));
        Assert.True(integration.IsEnabled);
        Assert.Equal("{}", integration.Settings);
    }

    [Fact]
    public void Empty_identifiers_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => ProjectMcpServer.Create(Guid.Empty, Guid.NewGuid(), false, "{}"));
        Assert.Throws<ArgumentException>(() => ProjectMcpServer.Create(Guid.NewGuid(), Guid.Empty, false, "{}"));
    }
    [Fact]
    public void Credentials_belong_to_the_project_configuration_and_can_be_removed()
    {
        var config = ProjectMcpServer.Create(Guid.NewGuid(), Guid.NewGuid(), true, "{}");
        var expiry = DateTimeOffset.UtcNow.AddDays(1);
        config.ConfigureCredential("protected", expiry);
        Assert.Equal("protected", config.ProtectedCredential);
        Assert.Equal(expiry, config.ExpiresAtUtc);
        Assert.Throws<ArgumentException>(() => config.ConfigureCredential("expired", DateTimeOffset.UtcNow.AddDays(-1)));
        Assert.Equal("protected", config.ProtectedCredential);
        config.RemoveCredential();
        Assert.Null(config.ProtectedCredential);
        Assert.Null(config.ExpiresAtUtc);
    }

}
