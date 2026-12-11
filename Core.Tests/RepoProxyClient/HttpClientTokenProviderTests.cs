using System.Net;
using FluentAssertions;
using Microsoft.Extensions.Time.Testing;
using MnestixCore.RestClientProvider.Interfaces;
using MnestixCore.RestClientProvider.OpenIdClientProvider;
using RestSharp;

namespace Core.Tests.RepoProxyClient;

[TestFixture]
public class HttpClientTokenProviderTests
{
    private const string BaseUrl = "https://localhost/";
    private static readonly DateTimeOffset Now = new(2026, 12, 11, 8, 0, 0, TimeSpan.Zero);

    private FakeTimeProvider _clock = null!;
    private FakeTokenService _tokens = null!;

    [SetUp]
    public void SetUp()
    {
        _clock = new FakeTimeProvider(Now);
        _tokens = new FakeTokenService(_clock);
    }

    [Test]
    public async Task GetConfiguredClientAsync_CalledConcurrently_ReturnsOneSharedInstance()
    {
        var sut = new HttpClientTokenProvider(_tokens, _clock);

        var clients = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => sut.GetConfiguredClientAsync(BaseUrl)));

        clients.Should().OnlyContain(c => ReferenceEquals(c, clients[0]));
        _tokens.Calls.Should().Be(0, "a token is requested on the first repository call, not when the client is built");
    }

    [Test]
    public async Task ValidToken_IsReusedAcrossRequests()
    {
        var (client, repo) = await CreateClient();

        for (var i = 0; i < 5; i++)
        {
            (await client.ExecuteAsync(new RestRequest("shells"))).StatusCode.Should().Be(HttpStatusCode.OK);
        }

        _tokens.Calls.Should().Be(1);
        repo.ReceivedTokens.Should().AllBe("token-1");
    }

    [Test]
    public async Task TokenCloseToExpiry_IsRenewedBeforeTheRequest()
    {
        var (client, repo) = await CreateClient();
        await client.ExecuteAsync(new RestRequest("shells"));

        // Inside the 60 s renewal window of a 300 s token.
        _clock.Advance(TimeSpan.FromSeconds(241));
        var response = await client.ExecuteAsync(new RestRequest("shells"));

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        _tokens.Calls.Should().Be(2);
        repo.ReceivedTokens.Should().Equal("token-1", "token-2");
        repo.Rejected.Should().Be(0, "an expiring token must be replaced before it is sent");
    }

    [TestCase(60, 29, 1)]
    [TestCase(60, 31, 2)]
    [TestCase(10, 4, 1)]
    public async Task ShortLivedToken_IsReusedForHalfItsLifetime(int lifetimeSeconds, int elapsedSeconds, int expectedTokens)
    {
        // A 60 s margin on a 60 s token would make every token look expired on arrival.
        _tokens.Lifetime = TimeSpan.FromSeconds(lifetimeSeconds);
        var (client, _) = await CreateClient();
        await client.ExecuteAsync(new RestRequest("shells"));

        _clock.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        await client.ExecuteAsync(new RestRequest("shells"));

        _tokens.Calls.Should().Be(expectedTokens);
    }

    [Test]
    public async Task ConcurrentRequestsWithExpiredToken_ShareOneTokenRequest()
    {
        _tokens.Gate = new TaskCompletionSource();
        var (client, _) = await CreateClient();

        var requests = Enumerable.Range(0, 50)
            .Select(_ => client.ExecuteAsync(new RestRequest("shells")))
            .ToList();
        _tokens.Gate.SetResult();
        var responses = await Task.WhenAll(requests);

        responses.Should().OnlyContain(r => r.StatusCode == HttpStatusCode.OK);
        _tokens.Calls.Should().Be(1);
    }

    [Test]
    public async Task FailedTokenRequest_IsRetriedOnTheNextRequest()
    {
        _tokens.FailNext = 1;
        var (client, _) = await CreateClient();

        var first = await client.ExecuteAsync(new RestRequest("shells"));
        var second = await client.ExecuteAsync(new RestRequest("shells"));

        first.IsSuccessStatusCode.Should().BeFalse();
        first.ErrorException.Should().NotBeNull();
        second.StatusCode.Should().Be(HttpStatusCode.OK);
        _tokens.Calls.Should().Be(2);
    }

    [Test]
    public async Task TokenWithoutExpiry_IsRequestedForEveryRequest()
    {
        _tokens.Lifetime = null;
        var (client, _) = await CreateClient();

        await client.ExecuteAsync(new RestRequest("shells"));
        await client.ExecuteAsync(new RestRequest("shells"));

        _tokens.Calls.Should().Be(2);
    }

    [Test]
    public async Task Unauthorized_RenewsTokenAndRetriesOnce()
    {
        var (client, repo) = await CreateClient();
        await client.ExecuteAsync(new RestRequest("shells"));
        repo.RevokedTokens.Add("token-1");

        var request = new RestRequest("submodels", Method.Post).AddStringBody("""{"id":"sm-1"}""", ContentType.Json);
        var response = await client.ExecuteAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        repo.ReceivedTokens.Should().Equal("token-1", "token-1", "token-2");
        repo.ReceivedBodies.Last().Should().Be("""{"id":"sm-1"}""", "the retried request must carry the same body");
    }

    [Test]
    public async Task Unauthorized_RetriedFileUpload_SendsTheSameFile()
    {
        var (client, repo) = await CreateClient();
        repo.RevokedTokens.Add("token-1");
        var file = new byte[] { 1, 2, 3, 4, 5 };

        var request = new RestRequest("submodels/x/attachment", Method.Put).AddFile("file", file, "x.bin");
        var response = await client.ExecuteAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        repo.ReceivedBodies.Should().HaveCount(2);
        repo.ReceivedBodies[1].Should().Be(repo.ReceivedBodies[0]);
        repo.ReceivedBodies[1].Should().Contain("x.bin");
    }

    [Test]
    public async Task UnauthorizedTwice_ReturnsUnauthorizedWithoutFurtherRetries()
    {
        var (client, repo) = await CreateClient();
        repo.RejectAll = true;

        var response = await client.ExecuteAsync(new RestRequest("shells"));

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        repo.Rejected.Should().Be(2);
        _tokens.Calls.Should().Be(2);
    }

    [Test]
    public async Task OtherErrorStatus_IsNotRetried()
    {
        var (client, repo) = await CreateClient();
        repo.Status = HttpStatusCode.Forbidden;

        var response = await client.ExecuteAsync(new RestRequest("shells"));

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        repo.ReceivedTokens.Should().HaveCount(1);
    }

    private async Task<(IRestClient client, FakeRepository repo)> CreateClient()
    {
        var repo = new FakeRepository();
        var sut = new HttpClientTokenProvider(_tokens, _clock, () => repo);
        return (await sut.GetConfiguredClientAsync(BaseUrl), repo);
    }

    private sealed class FakeTokenService(TimeProvider clock) : IAccessTokenService
    {
        private int _calls;
        public int Calls => _calls;
        public int FailNext { get; set; }
        public TimeSpan? Lifetime { get; set; } = TimeSpan.FromSeconds(300);
        public TaskCompletionSource? Gate { get; set; }

        public async Task<AccessToken> GetTokenAsync()
        {
            var call = Interlocked.Increment(ref _calls);
            if (Gate != null)
            {
                await Gate.Task;
            }

            if (FailNext > 0)
            {
                FailNext--;
                throw new HttpRequestException("token endpoint unavailable");
            }

            return new AccessToken($"token-{call}", clock.GetUtcNow() + Lifetime);
        }
    }

    private sealed class FakeRepository : HttpMessageHandler
    {
        public List<string> ReceivedTokens { get; } = [];
        public List<string> ReceivedBodies { get; } = [];
        public HashSet<string> RevokedTokens { get; } = [];
        public bool RejectAll { get; set; }
        public HttpStatusCode Status { get; set; } = HttpStatusCode.OK;
        public int Rejected { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var token = request.Headers.Authorization?.Parameter ?? string.Empty;
            var body = request.Content == null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            lock (this)
            {
                ReceivedTokens.Add(token);
                ReceivedBodies.Add(body);
                if (RejectAll || RevokedTokens.Contains(token))
                {
                    Rejected++;
                    return new HttpResponseMessage(HttpStatusCode.Unauthorized);
                }
            }

            return new HttpResponseMessage(Status) { Content = new StringContent("{}") };
        }
    }
}
