using System.Text.Json;
using YuMes.Agentic.Context;

namespace YuMes.Agentic.Tests.Context;

public sealed class ContextComposerTests
{
    [Fact]
    public void Compose_ReturnsEmptyStringForAbsentOrEmptyContext()
    {
        var options = new ContextOptions();

        Assert.Equal(string.Empty, ContextComposer.Compose(null, options));
        Assert.Equal(string.Empty, ContextComposer.Compose(new AgentContext(), options));
    }

    [Fact]
    public void Compose_SerializesItemsInOriginalOrder()
    {
        var context = new AgentContext
        {
            Items = [new("Project", "YuMes"), new("Stack", ".NET 10"), new("Project", "Customer")]
        };

        var result = ContextComposer.Compose(context, new ContextOptions());

        using var document = JsonDocument.Parse(result);
        var items = document.RootElement.EnumerateArray().ToArray();

        Assert.Equal(3, items.Length);

        for (var index = 0; index < items.Length; index++)
        {
            Assert.Equal(context.Items[index].Name, items[index].GetProperty("name").GetString());
            Assert.Equal(context.Items[index].Content, items[index].GetProperty("content").GetString());
        }
    }

    [Fact]
    public void Compose_EscapesSpecialCharactersWithoutChangingData()
    {
        var item = new ContextItem("Name \"quoted\"", "Line 1\nLine 2\\path <tag> العربية");
        var context = new AgentContext { Items = [item] };

        var result = ContextComposer.Compose(context, new ContextOptions());

        using var document = JsonDocument.Parse(result);
        var serialized = document.RootElement[0];

        Assert.Equal(item.Name, serialized.GetProperty("name").GetString());
        Assert.Equal(item.Content, serialized.GetProperty("content").GetString());
        Assert.DoesNotContain("\n", result);
    }

    [Fact]
    public void Compose_UsesConfiguredValidationLimits()
    {
        var context = new AgentContext { Items = [new("Project", "YuMes")] };
        var options = new ContextOptions { MaxContentLength = 4 };

        Assert.Throws<ArgumentException>(() => ContextComposer.Compose(context, options));

        options.MaxContentLength = 5;

        Assert.NotEmpty(ContextComposer.Compose(context, options));
    }

    [Theory]
    [InlineData(2, 3, 4, 14, true)]
    [InlineData(1, 3, 4, 14, false)]
    [InlineData(2, 2, 4, 14, false)]
    [InlineData(2, 3, 3, 14, false)]
    [InlineData(2, 3, 4, 13, false)]
    public void Compose_EnforcesEachContextLimit(
        int maxItems,
        int maxNameLength,
        int maxContentLength,
        int maxTotalLength,
        bool accepted)
    {
        var context = new AgentContext
        {
            Items = [new("One", "Data"), new("Two", "More")]
        };
        var options = new ContextOptions
        {
            MaxItems = maxItems,
            MaxNameLength = maxNameLength,
            MaxContentLength = maxContentLength,
            MaxTotalLength = maxTotalLength
        };

        if (accepted)
        {
            Assert.NotEmpty(ContextComposer.Compose(context, options));
        }
        else
        {
            Assert.Throws<ArgumentException>(() => ContextComposer.Compose(context, options));
        }
    }

    [Fact]
    public void Compose_RejectsInvalidItems()
    {
        var context = new AgentContext { Items = [new(" ", "Content")] };

        Assert.Throws<ArgumentException>(() => ContextComposer.Compose(context, new ContextOptions()));
    }

    [Fact]
    public void Compose_ValidatesOptionsEvenForEmptyContext()
    {
        var options = new ContextOptions { MaxItems = 0 };

        Assert.Throws<ArgumentOutOfRangeException>(() => ContextComposer.Compose(null, options));
    }
}
