using YuMes.Agentic.Providers.OpenAI;

namespace YuMes.Agentic.Tests.Providers;

public sealed class OpenAIChatClientFactoryTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void ResolveModel_UsesConfiguredDefaultForMissingRequest(string? model)
        => Assert.Equal("configured-model", OpenAIChatClientFactory.ResolveModel(model, "configured-model"));

    [Fact]
    public void ResolveModel_TrimsExplicitIdentifierAndPrefersItToDefault()
        => Assert.Equal("requested-model", OpenAIChatClientFactory.ResolveModel(" requested-model ", "default-model"));

    [Fact]
    public void ResolveModel_RejectsMissingDefaultWithoutExposingConfigurationValues()
    {
        const string credential = "sensitive-api-key";

        var error = Assert.Throws<InvalidOperationException>(
            () => new OpenAIChatClientFactory(credential, null).Create());

        Assert.Equal("OpenAI model is not configured.", error.Message);
        Assert.DoesNotContain(credential, error.ToString());
    }

    [Fact]
    public void ResolveModel_RejectsControlCharactersBeforeClientCreation()
    {
        var error = Assert.Throws<InvalidOperationException>(
            () => new OpenAIChatClientFactory("sensitive-api-key", "invalid\0model").Create());

        Assert.Equal("OpenAI model identifier is invalid.", error.Message);
        Assert.DoesNotContain("sensitive-api-key", error.ToString());
    }

    [Fact]
    public void Create_RejectsMissingCredentialsWithoutExposingModelOrCredentialValues()
    {
        const string model = "configured-model";

        var error = Assert.Throws<InvalidOperationException>(
            () => new OpenAIChatClientFactory(null, model).Create());

        Assert.Equal("OpenAI API key is not configured.", error.Message);
        Assert.DoesNotContain(model, error.ToString());
    }
}
