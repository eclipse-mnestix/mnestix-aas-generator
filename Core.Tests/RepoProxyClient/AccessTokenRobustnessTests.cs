using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using MnestixCore.DependencyInjection;
using MnestixCore.Dtos.AppSettingsOptions;
using MnestixCore.Errors;
using MnestixCore.RepoProxyClient.Interfaces;
using MnestixCore.RestClientProvider.Interfaces;
using MnestixCore.RestClientProvider.OpenIdClientProvider;
using MnestixCore.Shared;
using RestSharp;

namespace Core.Tests.RepoProxyClient;

/// <summary>
/// Regression tests for failure paths found by an adversarial review of the token renewal.
/// </summary>
[TestFixture]
public class AccessTokenRobustnessTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 8, 0, 0, TimeSpan.Zero);

    [Test]
    public async Task Parallel401sOnRevokedToken_FetchOnlyOneReplacement()
    {
        var clock = new FakeTimeProvider(Now);
        var tokens = new Tokens(clock);
        var repo = new Repo { Decide = token => token == "token-1" ? HttpStatusCode.Unauthorized : HttpStatusCode.OK };
        var client = await new HttpClientTokenProvider(tokens, clock, () => repo).GetConfiguredClientAsync("https://x/");

        var responses = await Task.WhenAll(Enumerable.Range(0, 200).Select(_ => client.ExecuteAsync(new RestRequest("a"))));

        responses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.OK);
        tokens.Calls.Should().Be(2, "one initial token and one replacement, not one per rejected request");
    }

    [Test]
    public async Task TokenRequestFailsDuringRetry_RejectedResponseIsDisposed()
    {
        var clock = new FakeTimeProvider(Now);
        var tokens = new Tokens(clock) { FailFrom = 2 };
        var repo = new Repo { Decide = _ => HttpStatusCode.Unauthorized };
        var client = await new HttpClientTokenProvider(tokens, clock, () => repo).GetConfiguredClientAsync("https://x/");

        var response = await client.ExecuteAsync(new RestRequest("a"));

        response.IsSuccessStatusCode.Should().BeFalse();
        repo.Responses.Should().ContainSingle()
            .Which.Content.Should().BeOfType<TrackedContent>()
            .Which.Disposed.Should().BeTrue("the rejected response must release its connection");
    }

    [Test]
    public async Task HangingTokenRequest_HonoursCancellation()
    {
        var clock = new FakeTimeProvider(Now);
        var tokens = new Tokens(clock) { Gate = new TaskCompletionSource() };
        var client = await new HttpClientTokenProvider(tokens, clock, () => new Repo()).GetConfiguredClientAsync("https://x/");

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        var request = client.ExecuteAsync(new RestRequest("a"), cts.Token);
        var winner = await Task.WhenAny(request, Task.Delay(TimeSpan.FromSeconds(3)));
        tokens.Gate.SetResult();

        winner.Should().BeSameAs(request, "a cancelled request must not wait for a hanging token endpoint");
        (await request).IsSuccessStatusCode.Should().BeFalse();
    }

    [Test]
    public async Task TokenFailure_IsVisibleInRepoProxyExceptionForGetAndPost()
    {
        var clock = new FakeTimeProvider(Now);
        var tokens = new Tokens(clock) { FailFrom = 1, FailureMessage = "invalid_client" };
        var sut = CreateRepoProxyClient(new HttpClientTokenProvider(tokens, clock, () => new Repo()));

        var get = await ((Func<Task>)(() => sut.GetAsync("shells"))).Should().ThrowAsync<RepoProxyException>();
        var post = await ((Func<Task>)(() => sut.PostAsync("shells", "{}"))).Should().ThrowAsync<RepoProxyException>();

        ExceptionChain(get.Which).Should().Contain(m => m.Contains("invalid_client"));
        ExceptionChain(post.Which).Should().Contain(m => m.Contains("invalid_client"));
    }

    [Test]
    public void HostRegisteredScopedHttpClient_IsNotCapturedByTheTokenService()
    {
        var services = new ServiceCollection();
        services.AddScoped(_ => new HttpClient { BaseAddress = new Uri("https://unrelated-host/") });
        services.AddMnestixAasGenerator(OpenIdConfiguration());

        using var provider = services.BuildServiceProvider(
            new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });

        provider.GetRequiredService<IRepoProxyClient>().Should().NotBeNull();
        provider.GetRequiredService<IAccessTokenService>().Should().BeOfType<AccessTokenService>();
    }

    [Test]
    public void CustomAccessTokenService_DoesNotRequireClientCredentialSettings()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RepositoryOpenIdConnect:EnableRepositoryOpenIdAuth"] = "true"
            })
            .Build();
        var custom = new Tokens(TimeProvider.System);
        var services = new ServiceCollection();
        services.AddSingleton<IAccessTokenService>(custom);

        services.AddMnestixAasGenerator(configuration);

        using var provider = services.BuildServiceProvider();
        provider.GetRequiredService<IAccessTokenService>().Should().BeSameAs(custom);
    }

    private static IConfiguration OpenIdConfiguration() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["RepositoryOpenIdConnect:EnableRepositoryOpenIdAuth"] = "true",
            ["RepositoryOpenIdConnect:ClientId"] = "client",
            ["RepositoryOpenIdConnect:TokenEndpoint"] = "https://keycloak.example/token"
        })
        .Build();

    private static MnestixCore.RepoProxyClient.RepoProxyClient CreateRepoProxyClient(IHttpClientProvider provider)
    {
        var baseUrlProvider = new BaseUrlProvider(NullLogger<BaseUrlProvider>.Instance);
        baseUrlProvider.SetBaseUrl("https://x/");
        return new MnestixCore.RepoProxyClient.RepoProxyClient(
            Options.Create(new RepoProxyOptions { AasPath = "shells", SubmodelPath = "submodels" }),
            Options.Create(new CustomerEndpointsSecurityOptions { ApiKey = "key" }),
            baseUrlProvider,
            provider);
    }

    private static List<string> ExceptionChain(Exception exception)
    {
        var messages = new List<string>();
        for (Exception? current = exception; current != null; current = current.InnerException)
        {
            messages.Add(current.Message);
        }

        return messages;
    }

    private sealed class Tokens(TimeProvider clock) : IAccessTokenService
    {
        private int _calls;
        public int Calls => _calls;
        public TaskCompletionSource? Gate { get; init; }
        public int FailFrom { get; init; } = int.MaxValue;
        public string FailureMessage { get; init; } = "token endpoint unavailable";

        public async Task<AccessToken> GetTokenAsync()
        {
            var call = Interlocked.Increment(ref _calls);
            if (Gate != null)
            {
                await Gate.Task;
            }

            await Task.Yield();
            if (call >= FailFrom)
            {
                throw new HttpRequestException(FailureMessage);
            }

            return new AccessToken($"token-{call}", clock.GetUtcNow().AddMinutes(5));
        }
    }

    private sealed class Repo : HttpMessageHandler
    {
        public Func<string, HttpStatusCode> Decide { get; init; } = _ => HttpStatusCode.OK;
        public List<HttpResponseMessage> Responses { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            await Task.Delay(5, cancellationToken);
            var response = new HttpResponseMessage(Decide(request.Headers.Authorization?.Parameter ?? string.Empty))
            {
                Content = new TrackedContent()
            };
            lock (Responses)
            {
                Responses.Add(response);
            }

            return response;
        }
    }

    private sealed class TrackedContent() : StringContent("{}")
    {
        public bool Disposed { get; private set; }

        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }
}
