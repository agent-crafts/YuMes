using YuMes.Agentic.Context;
using YuMes.Agentic.Core;

namespace YuMes.Agentic.Tests.Context;

public sealed class AgentContextTests
{
    [Fact]
    public void AgentContext_DefaultsToEmptyItems()
    {
        var context = new AgentContext();

        Assert.Empty(context.Items);
    }

    [Fact]
    public void AgentRunRequest_ContextIsOptional()
    {
        var request = new AgentRunRequest
        {
            Agent = new AgentDefinition("Architect", "Review architecture."),
            Input = "Review the design"
        };

        Assert.Null(request.Context);
    }

    [Fact]
    public void AgentRunRequest_PreservesContextAndHistory()
    {
        var first = new ContextItem("Project", "Customer Platform");
        var second = new ContextItem("Stack", ".NET 10");
        var turn = new AgentConversationTurn("Earlier question", "Earlier answer");

        var request = new AgentRunRequest
        {
            Agent = new AgentDefinition("Architect", "Review architecture."),
            Input = "Review the design",
            Context = new AgentContext { Items = [first, second] },
            History = [turn]
        };

        Assert.NotNull(request.Context);
        Assert.Collection(
            request.Context.Items,
            item => Assert.Equal(first, item),
            item => Assert.Equal(second, item));
        Assert.Equal(turn, Assert.Single(request.History!));
    }
}
