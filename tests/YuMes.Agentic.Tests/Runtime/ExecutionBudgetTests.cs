using YuMes.Agentic.Core;
using YuMes.Agentic.Middleware.ToolInvocationBudget;
using YuMes.Agentic.Middleware;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Tools;

namespace YuMes.Agentic.Tests.Runtime;

public sealed class ExecutionBudgetTests
{
    [Fact]
    public void Budget_IsOptIn()
    {
        var services = new ServiceCollection();
        services.AddAgenticAI(options => options.UseOpenAI(null));
        Assert.DoesNotContain(services, s => s.ServiceType == typeof(ToolInvocationBudgetOptions));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Budget_RejectsInvalidLimits(int limit)
    {
        var services = new ServiceCollection();
        Assert.Throws<ArgumentOutOfRangeException>(() => services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null);
            options.UseExecutionBudget(budget => budget.MaxToolInvocations = limit);
        }));
    }

    [Theory]
    [InlineData(10, false)]
    [InlineData(2, true)]
    public async Task Budget_EnforcesLimitAndIsScoped(int limit, bool configure)
    {
        var services = new ServiceCollection();
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null);
            if (configure)
                options.UseExecutionBudget(budget => budget.MaxToolInvocations = limit);
            else
                options.UseExecutionBudget();
        });
        using var provider = services.BuildServiceProvider();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();
        var middleware = first.ServiceProvider.GetRequiredService<IToolMiddleware>();
        var other = second.ServiceProvider.GetRequiredService<IToolMiddleware>();
        Assert.NotSame(middleware, other);
        var calls = 0;
        string? reason = null;
        var context = new ToolInvocationContext(new AgentRunRequest { Agent = new AgentDefinition("Atlas", "Test budget"), Input = "Test" }, "tool", new Dictionary<string, object?>(), value => reason = value);
        ValueTask<object?> Next(CancellationToken token)
        {
            calls++;
            return ValueTask.FromResult<object?>(42);
        }

        for (var i = 0; i < limit; i++)
            await middleware.InvokeAsync(context, Next, default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => middleware.InvokeAsync(context, Next, default).AsTask());
        Assert.Equal(limit, calls);
        Assert.NotNull(reason);
        await other.InvokeAsync(context, Next, default);
        Assert.Equal(limit + 1, calls);
    }

    [Fact]
    public void CustomMiddleware_CanBeRegisteredWithoutBuiltInBudget()
    {
        var services = new ServiceCollection();
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null);
            options.UseMiddleware<CustomMiddleware>();
        });
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.Single(scope.ServiceProvider.GetServices<IToolMiddleware>().OfType<CustomMiddleware>());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RequestOverride_IsIndependentOfGlobalBudget(bool configure)
    {
        var services = new ServiceCollection();
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null);
            if (configure)
                options.UseExecutionBudget(budget => budget.MaxToolInvocations = 3);
        });

        using var provider = services.BuildServiceProvider();
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        var request = new AgentRunRequest
        {
            Agent = new AgentDefinition("Atlas", "Test budget"),
            Input = "Test",
            MaxToolInvocations = 1
        };
        var middleware = Assert.Single(first.ServiceProvider.GetServices<IToolMiddleware>());
        var context = new ToolInvocationContext(request, "tool", new Dictionary<string, object?>(), _ => { });
        ValueTask<object?> Next(CancellationToken token) => ValueTask.FromResult<object?>(42);

        await middleware.InvokeAsync(context, Next, default);
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => middleware.InvokeAsync(context, Next, default).AsTask());

        var defaultContext = context with { Request = request with { MaxToolInvocations = null } };
        var defaults = second.ServiceProvider.GetServices<IToolMiddleware>().ToArray();
        if (configure)
        {
            var other = Assert.Single(defaults);
            for (var i = 0; i < 3; i++)
                await other.InvokeAsync(defaultContext, Next, default);
            await Assert.ThrowsAsync<InvalidOperationException>(
                () => other.InvokeAsync(defaultContext, Next, default).AsTask());
        }
        else
        {
            var other = Assert.Single(defaults);
            for (var i = 0; i < 12; i++)
                await other.InvokeAsync(defaultContext, Next, default);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    public async Task RequestOverride_CanLowerOrRaiseConfiguredDefault(int limit)
    {
        var services = new ServiceCollection();
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null);
            options.UseExecutionBudget(budget => budget.MaxToolInvocations = 3);
        });

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var middleware = scope.ServiceProvider.GetRequiredService<IToolMiddleware>();
        var request = new AgentRunRequest
        {
            Agent = new AgentDefinition("Atlas", "Test budget"),
            Input = "Test",
            MaxToolInvocations = limit
        };
        var calls = 0;
        var context = new ToolInvocationContext(request, "tool", new Dictionary<string, object?>(), _ => { });
        ValueTask<object?> Next(CancellationToken token)
        {
            calls++;
            return ValueTask.FromResult<object?>(42);
        }

        for (var i = 0; i < limit; i++)
        {
            await middleware.InvokeAsync(context, Next, default);
        }

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => middleware.InvokeAsync(context, Next, default).AsTask());
        Assert.Equal(limit, calls);
    }

    [Fact]
    public async Task ConcurrentAttempts_DoNotExceedBudget()
    {
        const int limit = 10;
        const int attempts = 40;
        var services = new ServiceCollection();
        services.AddAgenticAI(options =>
        {
            options.UseOpenAI(null);
            options.UseExecutionBudget(budget => budget.MaxToolInvocations = limit);
        });

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var middleware = scope.ServiceProvider.GetRequiredService<IToolMiddleware>();
        var request = new AgentRunRequest
        {
            Agent = new AgentDefinition("Atlas", "Test budget"),
            Input = "Test"
        };
        var calls = 0;
        var aborts = 0;
        var context = new ToolInvocationContext(
            request, "tool", new Dictionary<string, object?>(), _ => Interlocked.Increment(ref aborts));
        var start = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);

        ValueTask<object?> Next(CancellationToken token)
        {
            Interlocked.Increment(ref calls);
            return ValueTask.FromResult<object?>(42);
        }

        var tasks = Enumerable.Range(0, attempts).Select(_ => Task.Run(async () =>
        {
            await start.Task;
            try
            {
                await middleware.InvokeAsync(context, Next, default);
                return true;
            }
            catch (InvalidOperationException)
            {
                return false;
            }
        })).ToArray();

        start.SetResult(true);
        var results = await Task.WhenAll(tasks);

        Assert.Equal(limit, results.Count(result => result));
        Assert.Equal(limit, calls);
        Assert.Equal(attempts - limit, aborts);
    }

    public sealed class CustomMiddleware : IToolMiddleware
    {
        public ValueTask<object?> InvokeAsync(ToolInvocationContext context,
            Func<CancellationToken, ValueTask<object?>> next, CancellationToken cancellationToken)
            => next(cancellationToken);
    }
}
