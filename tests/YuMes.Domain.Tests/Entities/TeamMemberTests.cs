using YuMes.Domain.Entities;
using YuMes.Domain.Enums;
using Xunit;

namespace YuMes.Domain.Tests.Entities;

public sealed class TeamMemberTests
{
    private static TeamMember Create() => TeamMember.Create("Developer", "avatar-01", Guid.NewGuid(), Guid.NewGuid(), additionalInstructions: "Focus on backend.");

    [Fact]
    public void Create_AcceptsAvatarOutsidePickerCatalog()
    {
        var member = TeamMember.Create("Developer", "agent-coder", Guid.NewGuid(), Guid.NewGuid());
        Assert.Equal("agent-coder", member.Icon);
        member.Update("Developer", "custom-avatar", member.AgentId, member.DisciplineId, null, null);
        Assert.Equal("custom-avatar", member.Icon);
    }

    [Fact]
    public void Create_PreservesMemberInstructions()
    {
        var member = Create();
        Assert.Equal("Focus on backend.", member.AdditionalInstructions);
        Assert.Equal(TeamMemberStatus.Offline, member.Status);
        Assert.True(member.IsActive);
        Assert.Null(member.ReportsToId);
    }

    [Fact]
    public void SoftDelete_SetsInactiveAndOffline()
    {
        var member = Create();
        member.SetStatus(TeamMemberStatus.Working);
        member.SoftDelete();
        Assert.False(member.IsActive);
        Assert.Equal(TeamMemberStatus.Offline, member.Status);
        Assert.Throws<InvalidOperationException>(() => member.SetStatus(TeamMemberStatus.Idle));
    }

    [Fact]
    public void ReportingLine_RejectsSelfAndIndirectCycles()
    {
        var member = Create();
        var manager = Create();
        Assert.Throws<InvalidOperationException>(() => member.SetReportingLine(member.Id, new Dictionary<Guid, Guid?>()));
        Assert.Throws<InvalidOperationException>(() => member.SetReportingLine(manager.Id, new Dictionary<Guid, Guid?> { [manager.Id] = member.Id }));
        Assert.Null(member.ReportsToId);
    }

    [Fact]
    public void ReportingLine_AcceptsExistingManagerAndRoot()
    {
        var member = Create();
        var manager = Create();
        member.SetReportingLine(manager.Id, new Dictionary<Guid, Guid?> { [manager.Id] = null });
        Assert.Equal(manager.Id, member.ReportsToId);
        member.SetReportingLine(null, new Dictionary<Guid, Guid?>());
        Assert.Null(member.ReportsToId);
    }
}
