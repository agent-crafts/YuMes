using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Context;

namespace YuMes.Agentic.Tests.Context;

public sealed class ContextOptionsTests
{
    [Fact]
    public void AddAgenticAI_UsesDefaultContextLimits()
    {
        var options = new ServiceCollection().AddAgenticAI();

        Assert.Equal(32, options.Context.MaxItems);
        Assert.Equal(128, options.Context.MaxNameLength);
        Assert.Equal(8000, options.Context.MaxContentLength);
        Assert.Equal(32000, options.Context.MaxTotalLength);
    }

    [Fact]
    public void UseContext_ReplacesLimitsAndReturnsOptions()
    {
        var options = new ServiceCollection().AddAgenticAI();
        options.UseContext(context => context.MaxItems = 64);

        Assert.Same(options, options.UseContext(context => context.MaxNameLength = 256));
        Assert.Equal(32, options.Context.MaxItems);
        Assert.Equal(256, options.Context.MaxNameLength);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void UseContext_RejectsNonpositiveLimits(int value)
    {
        var options = new ServiceCollection().AddAgenticAI();

        Assert.Throws<ArgumentOutOfRangeException>(() => options.UseContext(c => c.MaxItems = value));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.UseContext(c => c.MaxNameLength = value));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.UseContext(c => c.MaxContentLength = value));
        Assert.Throws<ArgumentOutOfRangeException>(() => options.UseContext(c => c.MaxTotalLength = value));
        Assert.Equal(32, options.Context.MaxItems);
    }

    [Fact]
    public void Validator_UsesConfiguredLimits()
    {
        var options = new ServiceCollection().AddAgenticAI().UseContext(context =>
        {
            context.MaxItems = 1;
            context.MaxNameLength = 2;
            context.MaxContentLength = 3;
            context.MaxTotalLength = 5;
        });

        ContextValidator.Validate(new AgentContext { Items = [new("AB", "123")] }, options.Context);

        Assert.Throws<ArgumentException>(() => ContextValidator.Validate(
            new AgentContext { Items = [new("ABC", "1")] }, options.Context));
        Assert.Throws<ArgumentException>(() => ContextValidator.Validate(
            new AgentContext { Items = [new("A", "1234")] }, options.Context));
        Assert.Throws<ArgumentException>(() => ContextValidator.Validate(
            new AgentContext { Items = [new("A", "1"), new("B", "2")] }, options.Context));

        options.UseContext(context => context.MaxTotalLength = 4);
        Assert.Throws<ArgumentException>(() => ContextValidator.Validate(
            new AgentContext { Items = [new("AB", "123")] }, options.Context));
    }
}
