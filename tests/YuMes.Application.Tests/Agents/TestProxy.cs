using System.Reflection;

namespace YuMes.Application.Tests.Agents;

public class TestProxy<T> : DispatchProxy where T : class
{
    private Func<MethodInfo, object?[]?, object?> invoke = null!;

    public static T Create(Func<MethodInfo, object?[]?, object?> handler)
    {
        var proxy = DispatchProxy.Create<T, TestProxy<T>>();
        ((TestProxy<T>)(object)proxy).invoke = handler;
        return proxy;
    }

    protected override object? Invoke(
        MethodInfo? targetMethod,
        object?[]? args) => invoke(targetMethod!, args);
}
