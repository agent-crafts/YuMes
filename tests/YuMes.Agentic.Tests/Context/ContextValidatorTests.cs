using YuMes.Agentic.Context;

namespace YuMes.Agentic.Tests.Context;

public sealed class ContextValidatorTests
{
    [Fact]
    public void Validate_AllowsAbsentAndEmptyContext()
    {
        ContextValidator.Validate(null, new ContextOptions());
        ContextValidator.Validate(new AgentContext(), new ContextOptions());
    }

    [Fact]
    public void Validate_AllowsMaximumItemCount()
    {
        ContextValidator.Validate(new AgentContext
        {
            Items = Enumerable.Repeat(new ContextItem("Name", "Content"), 32).ToArray()
        }, new ContextOptions());
    }

    [Fact]
    public void Validate_RejectsExcessiveItemCount()
    {
        var context = new AgentContext
        {
            Items = Enumerable.Repeat(new ContextItem("Name", "Content"), 33).ToArray()
        };

        Assert.Throws<ArgumentException>(() => ContextValidator.Validate(context, new ContextOptions()));
    }

    [Theory]
    [InlineData(null, "Content")]
    [InlineData("", "Content")]
    [InlineData(" ", "Content")]
    [InlineData("Name", null)]
    [InlineData("Name", "")]
    [InlineData("Name", " ")]
    public void Validate_RejectsBlankFields(string? name, string? content)
    {
        var context = new AgentContext { Items = [new ContextItem(name!, content!)] };

        Assert.Throws<ArgumentException>(() => ContextValidator.Validate(context, new ContextOptions()));
    }

    [Fact]
    public void Validate_RejectsNullCollection()
    {
        var context = new AgentContext { Items = null! };

        Assert.Throws<ArgumentNullException>(() => ContextValidator.Validate(context, new ContextOptions()));
    }

    [Fact]
    public void Validate_RejectsNullItem()
    {
        var context = new AgentContext { Items = [null!] };

        Assert.Throws<ArgumentException>(() => ContextValidator.Validate(context, new ContextOptions()));
    }

    [Theory]
    [InlineData(128, 8000)]
    [InlineData(1, 1)]
    public void Validate_AllowsValidFieldLengths(int nameLength, int contentLength)
    {
        ContextValidator.Validate(CreateContext(nameLength, contentLength), new ContextOptions());
    }

    [Theory]
    [InlineData(129, 1)]
    [InlineData(1, 8001)]
    public void Validate_RejectsExcessiveFieldLengths(int nameLength, int contentLength)
    {
        var context = CreateContext(nameLength, contentLength);

        Assert.Throws<ArgumentException>(() => ContextValidator.Validate(context, new ContextOptions()));
    }

    [Theory]
    [InlineData(7999, false)]
    [InlineData(8000, true)]
    public void Validate_EnforcesTotalLengthIncludingNames(int lastContentLength, bool exceedsLimit)
    {
        var context = new AgentContext
        {
            Items =
            [
                new ContextItem("A", new string('x', 7999)),
                new ContextItem("B", new string('x', 7999)),
                new ContextItem("C", new string('x', 7999)),
                new ContextItem("D", new string('x', lastContentLength))
            ]
        };

        if (exceedsLimit)
        {
            Assert.Throws<ArgumentException>(() => ContextValidator.Validate(context, new ContextOptions()));
        }
        else
        {
            ContextValidator.Validate(context, new ContextOptions());
        }
    }

    private static AgentContext CreateContext(int nameLength, int contentLength) => new()
    {
        Items = [new ContextItem(new string('n', nameLength), new string('c', contentLength))]
    };
}
