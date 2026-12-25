using YuMes.Agentic.Mcp.Authentication;
using YuMes.Agentic.Mcp.Authentication.Strategies;
using YuMes.Agentic.Mcp.Clients;
using YuMes.Agentic.Mcp.Transport;
using Microsoft.Extensions.DependencyInjection;
using YuMes.Agentic.Mcp;
using System.Net;

namespace YuMes.Agentic.Tests;

public sealed class McpAuthenticationHandlerTests : IDisposable
{
    private readonly ServiceProvider _services = CreateServices();

    private static ServiceProvider CreateServices()
    {
        var services = new ServiceCollection();
        services.AddMcp();
        return services.BuildServiceProvider();
    }

    public void Dispose() => _services.Dispose();

    private static readonly Uri Endpoint = new("https://example.com/mcp");

    [Theory]
    [InlineData(false, "Authorization", "Basic dXNlcjpwYXNz")]
    [InlineData(true, "X-API-Key", "test-key")]
    public async Task SendsAndRemovesCredentialHeader(bool apiKey, string header, string expected)
    {
        McpCredential credential = apiKey ? new ApiKeyCredential(header, "test-key") : new BasicCredential("user", "pass");
        var sink = new Sink(header);
        using var client = new HttpClient(new McpAuthenticationHandler(new McpConnectionOptions(Endpoint, "test"), new Provider(credential), _services.GetRequiredService<McpAuthenticationStrategyFactory>(), sink));
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);
        using var response = await client.SendAsync(request);
        Assert.Equal(expected, sink.Value);
        Assert.False(request.Headers.Contains(header));
    }

    [Theory]
    [InlineData("Host")]
    [InlineData("Authorization")]
    [InlineData("X-Forwarded-For")]
    public async Task RejectsUnsafeApiKeyHeader(string header)
    {
        var sink = new Sink(header);
        using var client = new HttpClient(new McpAuthenticationHandler(new McpConnectionOptions(Endpoint, "test"), new Provider(new ApiKeyCredential(header, "test-key")), _services.GetRequiredService<McpAuthenticationStrategyFactory>(), sink));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => client.GetAsync(Endpoint));
        Assert.Equal(0, sink.Calls);
    }

    [Theory]
    [InlineData("bearer")]
    [InlineData("basic")]
    [InlineData("api-key")]
    public async Task Rejects_control_characters_before_transport(string type)
    {
        const string invalidValue = "secret\r\nInjected: value";
        McpCredential credential = type switch
        {
            "bearer" => new BearerCredential(invalidValue),
            "basic" => new BasicCredential("user", invalidValue),
            _ => new ApiKeyCredential("X-API-Key", invalidValue)
        };
        var sink = new Sink("Authorization");
        using var client = new HttpClient(new McpAuthenticationHandler(
            new McpConnectionOptions(Endpoint, "test"), new Provider(credential),
            _services.GetRequiredService<McpAuthenticationStrategyFactory>(), sink));

        var error = await Assert.ThrowsAsync<UnauthorizedAccessException>(() => client.GetAsync(Endpoint));

        Assert.Equal(0, sink.Calls);
        Assert.DoesNotContain("secret", error.Message);
    }

    [Fact]
    public async Task Credential_header_is_removed_when_transport_fails()
    {
        using var client = new HttpClient(new McpAuthenticationHandler(
            new McpConnectionOptions(Endpoint, "test"), new Provider(new ApiKeyCredential("X-API-Key", "test-key")),
            _services.GetRequiredService<McpAuthenticationStrategyFactory>(), new FailingSink()));
        using var request = new HttpRequestMessage(HttpMethod.Post, Endpoint);

        await Assert.ThrowsAsync<HttpRequestException>(() => client.SendAsync(request));

        Assert.False(request.Headers.Contains("X-API-Key"));
    }

    private sealed class FailingSink : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromException<HttpResponseMessage>(new HttpRequestException("Transport failed."));
    }

    private sealed class Provider(McpCredential credential) : IMcpCredentialProvider
    {
        public Task<McpCredential> GetCredentialAsync(McpConnectionOptions connection, CancellationToken cancellationToken = default) => Task.FromResult(credential);
    }

    private sealed class Sink(string header) : HttpMessageHandler
    {
        public string? Value { get; private set; }
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            Value = request.Headers.TryGetValues(header, out var values) ? values.Single() : null;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }
}
