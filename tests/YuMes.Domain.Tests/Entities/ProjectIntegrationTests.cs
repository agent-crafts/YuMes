using YuMes.Domain.Entities;

namespace YuMes.Domain.Tests.Entities;

public sealed class ProjectIntegrationTests
{
    [Fact]
    public void Configuration_is_scoped_to_project_and_server()
    {
        var project = Guid.NewGuid();
        var server = Guid.NewGuid();
        var integration = ProjectIntegration.Create(project, server, true, """{"repository":"org/api"}""");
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
        var integration = ProjectIntegration.Create(Guid.NewGuid(), Guid.NewGuid(), true, "{}");
        Assert.Throws<ArgumentException>(() => integration.Update(false, settings));
        Assert.True(integration.IsEnabled);
        Assert.Equal("{}", integration.Settings);
    }

    [Fact]
    public void Empty_identifiers_are_rejected()
    {
        Assert.Throws<ArgumentException>(() => ProjectIntegration.Create(Guid.Empty, Guid.NewGuid(), false, "{}"));
        Assert.Throws<ArgumentException>(() => ProjectIntegration.Create(Guid.NewGuid(), Guid.Empty, false, "{}"));
    }
}
