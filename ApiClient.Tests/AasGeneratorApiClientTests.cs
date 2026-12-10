using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Mnestix.AasGenerator.ApiClient;
using Mnestix.AasGenerator.Interface;
using MnestixCore.Dtos;
using MnestixCore.Dtos.AddDataToAas;
using MnestixCore.Dtos.InplaceGeneration;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace ApiClient.Tests;

public class AasGeneratorApiClientTests
{
    [Test]
    public async Task CreateAasAsync_SendsV2RequestAndReturnsCreatedResponse()
    {
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.Created,
            new
            {
                assetId = "asset-id",
                base64EncodedAssetId = "YXNzZXQtaWQ",
                aasId = "aas-id",
                base64EncodedAasId = "YWFzLWlk",
                aasRepoUrl = "https://repo",
                submodelResults = Array.Empty<object>()
            }));
        var client = CreateClient(handler);

        var response = await client.CreateAasAsync(
            "motor 4711",
            new CreateAasRequest { Language = "en", Data = new JObject() },
            overwrite: true);

        handler.Request!.Method.Should().Be(HttpMethod.Post);
        handler.Request.RequestUri!.PathAndQuery.Should()
            .Be("/api/v2/AasCreator/motor%204711?overwrite=true");
        handler.Request.Headers.GetValues("X-API-KEY").Should().ContainSingle("test-key");
        handler.Body.Should().Contain("\"language\":\"en\"");
        response.Outcome.Should().Be(AasCreationOutcome.Created);
        response.AasId.Should().Be("aas-id");
    }

    [Test]
    public async Task GetAllBlueprintsAsync_SendsGetAndDeserializesArray()
    {
        var handler = new RecordingHandler(_ =>
            JsonResponse(HttpStatusCode.OK, new[] { new { id = "blueprint-id" } }));
        var client = CreateClient(handler);

        var result = await client.GetAllBlueprintsAsync();

        handler.Request!.Method.Should().Be(HttpMethod.Get);
        handler.Request.RequestUri!.PathAndQuery.Should().Be("/api/v2/Blueprints");
        result.Single()!["id"]!.Value<string>().Should().Be("blueprint-id");
    }

    [Test]
    public async Task AddDataToAasAsync_SendsRequestAndDeserializesResults()
    {
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.OK,
            new
            {
                results = new[]
                {
                    new
                    {
                        blueprintId = "blueprint-id",
                        success = true,
                        generatedSubmodelId = "submodel-id"
                    }
                }
            }));
        var client = CreateClient(handler);

        var response = await client.AddDataToAasAsync(
            "encoded/aas",
            new AddDataToAasRequest
            {
                BlueprintsIds = ["blueprint-id"],
                Data = new JObject(),
                Language = "en"
            });

        handler.Request!.Method.Should().Be(HttpMethod.Post);
        handler.Request.RequestUri!.PathAndQuery.Should()
            .Be("/api/v2/DataIngest/encoded%2Faas");
        handler.Body.Should().Contain("\"blueprintsIds\":[\"blueprint-id\"]");
        response.Results.Should().ContainSingle(result => result.GeneratedSubmodelId == "submodel-id");
    }

    [Test]
    public async Task GenerateSubmodelAsync_SendsRequestAndReturnsEnvironment()
    {
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.OK,
            new
            {
                assetAdministrationShells = Array.Empty<object>(),
                submodels = new[] { new { id = "submodel-id" } },
                conceptDescriptions = Array.Empty<object>()
            }));
        var client = CreateClient(handler);

        var response = await client.GenerateSubmodelAsync(new InplaceGenerationRequest
        {
            BlueprintId = "blueprint-id",
            Data = new JObject()
        });

        handler.Request!.RequestUri!.PathAndQuery.Should().Be("/api/v2/InplaceGeneration");
        response.Submodels.Should().ContainSingle();
    }

    [Test]
    public async Task BlueprintOperations_UseExpectedV2Routes()
    {
        var handler = new RecordingHandler(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (request.Method == HttpMethod.Get && path.EndsWith("/Blueprints/encoded%2Fid"))
            {
                return JsonResponse(HttpStatusCode.OK, new { id = "blueprint-id" });
            }

            if (request.Method == HttpMethod.Post && path.EndsWith("/Blueprints"))
            {
                return JsonResponse(HttpStatusCode.OK, "created-id");
            }

            return new HttpResponseMessage(HttpStatusCode.NoContent);
        });
        var client = CreateClient(handler);

        var blueprint = await client.GetBlueprintAsync("encoded/id");
        var createdId = await client.CreateBlueprintAsync(new JObject { ["id"] = "blueprint-id" });
        await client.UpdateBlueprintAsync("plain/id", new JObject { ["id"] = "blueprint-id" });
        await client.DeleteBlueprintAsync("encoded/id");

        blueprint["id"]!.Value<string>().Should().Be("blueprint-id");
        createdId.Should().Be("created-id");
        handler.Requests.Select(request => $"{request.Method} {request.RequestUri!.PathAndQuery}")
            .Should()
            .Equal(
                "GET /api/v2/Blueprints/encoded%2Fid",
                "POST /api/v2/Blueprints",
                "POST /api/v2/Blueprints/plain%2Fid",
                "DELETE /api/v2/Blueprints/encoded%2Fid");
    }

    [Test]
    public async Task TemplateOperations_UseExpectedV2Routes()
    {
        var handler = new RecordingHandler(request =>
            request.Method == HttpMethod.Get
                ? JsonResponse(HttpStatusCode.OK, new[] { new { id = "template-id" } })
                : new HttpResponseMessage(HttpStatusCode.NoContent));
        var client = CreateClient(handler);

        var templates = await client.GetAllTemplatesAsync();
        await client.CreateTemplateAsync(new JObject { ["id"] = "template-id" });

        templates.Should().ContainSingle();
        handler.Requests.Select(request => $"{request.Method} {request.RequestUri!.PathAndQuery}")
            .Should()
            .Equal(
                "GET /api/v2/Templates",
                "POST /api/v2/Templates");
    }

    [Test]
    public async Task IdentifierAndConfigurationReads_UseExpectedV2Routes()
    {
        var handler = new RecordingHandler(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            if (path.Contains("/aasIds/", StringComparison.Ordinal))
            {
                return JsonResponse(
                    HttpStatusCode.OK,
                    new
                    {
                        assetId = "asset-id",
                        assetIdShort = "asset-short",
                        aasId = "aas-id",
                        aasIdShort = "aas-short"
                    });
            }

            if (path.Contains("/submodelIds/", StringComparison.Ordinal))
            {
                return JsonResponse(HttpStatusCode.OK, new[] { "submodel-id-1", "submodel-id-2" });
            }

            return JsonResponse(HttpStatusCode.OK, new { idShort = "IdGenerationSettings" });
        });
        var client = CreateClient(handler);

        var aasIds = await client.GenerateAasIdsAsync("motor 4711");
        var submodelIds = await client.GenerateSubmodelIdsAsync(2);
        var settings = await client.GetIdGenerationSettingsAsync();

        aasIds.aasId.Should().Be("aas-id");
        submodelIds.Should().HaveCount(2);
        settings["idShort"]!.Value<string>().Should().Be("IdGenerationSettings");
        handler.Requests.Select(request => request.RequestUri!.PathAndQuery)
            .Should()
            .Equal(
                "/api/v2/IdGenerator/aasIds/motor%204711",
                "/api/v2/IdGenerator/submodelIds/2",
                "/api/v2/Configuration");
    }

    [Test]
    public async Task PatchIdGenerationSettingAsync_SendsValuesAsQueryParameters()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.NoContent));
        var client = CreateClient(handler);

        await client.PatchIdGenerationSettingAsync("asset/id", "new value");

        handler.Request!.Method.Should().Be(HttpMethod.Patch);
        handler.Request.RequestUri!.PathAndQuery.Should()
            .Be("/api/v2/Configuration?idShortPath=asset%2Fid&value=new%20value");
        handler.Body.Should().BeNull();
    }

    [Test]
    public async Task CreateAasAsync_WhenApiReturnsConflict_ThrowsSharedConflict()
    {
        var handler = new RecordingHandler(_ => JsonResponse(
            HttpStatusCode.Conflict,
            new { error = "AAS already exists.", orphanedSubmodelIds = new[] { "submodel-id" } }));
        var client = CreateClient(handler);

        var action = () => client.CreateAasAsync("motor");

        var exception = await action.Should().ThrowAsync<AasGeneratorClientException>();
        exception.Which.ErrorCode.Should().Be(AasGeneratorClientErrorCode.Conflict);
        exception.Which.TransportStatusCode.Should().Be(409);
        exception.Which.Details!["orphanedSubmodelIds"]!
            .ToObject<string[]>()
            .Should()
            .Contain("submodel-id");
    }

    [Test]
    public async Task GetIdGenerationSettingsAsync_WhenSuccessBodyIsMalformed_ThrowsInternalFailure()
    {
        var handler = new RecordingHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("not-json")
        });
        var client = CreateClient(handler);

        var action = () => client.GetIdGenerationSettingsAsync();

        var exception = await action.Should().ThrowAsync<AasGeneratorClientException>();
        exception.Which.ErrorCode.Should().Be(AasGeneratorClientErrorCode.InternalFailure);
    }

    [TestCase(HttpStatusCode.BadRequest, AasGeneratorClientErrorCode.InvalidInput)]
    [TestCase(HttpStatusCode.Unauthorized, AasGeneratorClientErrorCode.Unauthorized)]
    [TestCase(HttpStatusCode.Forbidden, AasGeneratorClientErrorCode.Forbidden)]
    [TestCase(HttpStatusCode.NotFound, AasGeneratorClientErrorCode.NotFound)]
    [TestCase(HttpStatusCode.UnprocessableEntity, AasGeneratorClientErrorCode.ValidationFailed)]
    [TestCase(HttpStatusCode.InternalServerError, AasGeneratorClientErrorCode.InternalFailure)]
    [TestCase(HttpStatusCode.ServiceUnavailable, AasGeneratorClientErrorCode.DependencyFailure)]
    public async Task GetAllBlueprintsAsync_WhenApiReturnsError_MapsSharedErrorCode(
        HttpStatusCode statusCode,
        AasGeneratorClientErrorCode expectedErrorCode)
    {
        var handler = new RecordingHandler(_ =>
            JsonResponse(statusCode, new { detail = "Request failed." }));
        var client = CreateClient(handler);

        var action = () => client.GetAllBlueprintsAsync();

        var exception = await action.Should().ThrowAsync<AasGeneratorClientException>();
        exception.Which.ErrorCode.Should().Be(expectedErrorCode);
        exception.Which.Message.Should().Be("Request failed.");
        exception.Which.TransportStatusCode.Should().Be((int)statusCode);
    }

    private static IAasGeneratorClient CreateClient(RecordingHandler handler)
    {
        var services = new ServiceCollection();
        services
            .AddMnestixAasGeneratorApiClient(options =>
            {
                options.BaseAddress = new Uri("https://generator.example.test");
                options.ApiKey = "test-key";
            })
            .ConfigurePrimaryHttpMessageHandler(() => handler);
        return services.BuildServiceProvider().GetRequiredService<IAasGeneratorClient>();
    }

    private static HttpResponseMessage JsonResponse(HttpStatusCode statusCode, object body) =>
        new(statusCode)
        {
            Content = new StringContent(
                JsonConvert.SerializeObject(body),
                System.Text.Encoding.UTF8,
                "application/json")
        };

    private sealed class RecordingHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }
        public string? Body { get; private set; }
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Request = request;
            Requests.Add(request);
            Body = request.Content == null
                ? null
                : await request.Content.ReadAsStringAsync(cancellationToken);
            return responseFactory(request);
        }
    }
}
