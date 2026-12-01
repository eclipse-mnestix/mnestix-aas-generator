using System.Net;
using System.Text;
using Mnestix.AasGenerator.Interface;
using MnestixCore.Dtos;
using MnestixCore.Dtos.AddDataToAas;
using MnestixCore.Dtos.InplaceGeneration;
using MnestixCore.Errors;
using MnestixCore.TemplateBuilder;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Mnestix.AasGenerator.ApiClient;

/// <summary>
/// Calls the Mnestix AAS Generator REST API v2.
/// </summary>
public sealed class AasGeneratorApiClient(HttpClient httpClient) : IAasGeneratorClient
{
    private static readonly JsonSerializerSettings SerializerSettings = new()
    {
        ContractResolver = new CamelCasePropertyNamesContractResolver(),
        DateParseHandling = DateParseHandling.None,
        Converters = { new AasGeneratorErrorContextConverter() }
    };

    /// <inheritdoc />
    public async Task<CreateAasResponse> CreateAasAsync(
        string assetIdShort,
        CreateAasRequest? request = null,
        bool overwrite = false)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/v2/AasCreator/{Encode(assetIdShort)}?overwrite={overwrite.ToString().ToLowerInvariant()}")
        {
            Content = request == null ? null : JsonContent(request)
        };
        var result = await SendAsync<CreateAasResponse>(message);
        result.Value.Outcome = result.StatusCode == HttpStatusCode.OK
            ? AasCreationOutcome.Overwritten
            : AasCreationOutcome.Created;
        return result.Value;
    }

    /// <inheritdoc />
    public async Task<AddDataToAasResponse> AddDataToAasAsync(
        string base64EncodedAasId,
        AddDataToAasRequest request)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/v2/DataIngest/{Encode(base64EncodedAasId)}")
        {
            Content = JsonContent(request)
        };
        return (await SendAsync<AddDataToAasResponse>(message)).Value;
    }

    /// <inheritdoc />
    public async Task<InplaceGenerationResponse> GenerateSubmodelAsync(InplaceGenerationRequest request)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "api/v2/InplaceGeneration")
        {
            Content = JsonContent(request)
        };
        return (await SendAsync<InplaceGenerationResponse>(message)).Value;
    }

    /// <inheritdoc />
    public async Task<JArray> GetAllBlueprintsAsync()
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, "api/v2/Blueprints");
        return (await SendAsync<JArray>(message)).Value;
    }

    /// <inheritdoc />
    public async Task<JObject> GetBlueprintAsync(string base64EncodedBlueprintId)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/v2/Blueprints/{Encode(base64EncodedBlueprintId)}");
        return (await SendAsync<JObject>(message)).Value;
    }

    /// <inheritdoc />
    public async Task<string> CreateBlueprintAsync(JObject blueprint)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "api/v2/Blueprints")
        {
            Content = JsonContent(blueprint)
        };
        return (await SendAsync<string>(message)).Value;
    }

    /// <inheritdoc />
    public async Task UpdateBlueprintAsync(string submodelId, JObject blueprint)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Post,
            $"api/v2/Blueprints/{Encode(submodelId)}")
        {
            Content = JsonContent(blueprint)
        };
        await SendAsync(message);
    }

    /// <inheritdoc />
    public async Task DeleteBlueprintAsync(string base64EncodedBlueprintId)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Delete,
            $"api/v2/Blueprints/{Encode(base64EncodedBlueprintId)}");
        await SendAsync(message);
    }

    /// <inheritdoc />
    public async Task<JArray> GetAllTemplatesAsync()
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, "api/v2/Templates");
        return (await SendAsync<JArray>(message)).Value;
    }

    /// <inheritdoc />
    public async Task CreateTemplateAsync(JObject template)
    {
        using var message = new HttpRequestMessage(HttpMethod.Post, "api/v2/Templates")
        {
            Content = JsonContent(template)
        };
        await SendAsync(message);
    }

    /// <inheritdoc />
    public async Task<AasIds> GenerateAasIdsAsync(string? assetIdShort = null)
    {
        var route = assetIdShort == null
            ? "api/v2/IdGenerator/aasIds/"
            : $"api/v2/IdGenerator/aasIds/{Encode(assetIdShort)}";
        using var message = new HttpRequestMessage(HttpMethod.Get, route);
        return (await SendAsync<AasIds>(message)).Value;
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<string>> GenerateSubmodelIdsAsync(uint count = 1)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Get,
            $"api/v2/IdGenerator/submodelIds/{count}");
        return (await SendAsync<List<string>>(message)).Value;
    }

    /// <inheritdoc />
    public async Task<JObject> GetIdGenerationSettingsAsync()
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Get,
            "api/v2/Configuration");
        return (await SendAsync<JObject>(message)).Value;
    }

    /// <inheritdoc />
    public async Task PatchIdGenerationSettingAsync(string path, string value)
    {
        using var message = new HttpRequestMessage(
            HttpMethod.Patch,
            $"api/v2/Configuration?idShortPath={Encode(path)}&value={Encode(value)}");
        await SendAsync(message);
    }

    private async Task<Response<T>> SendAsync<T>(HttpRequestMessage request)
    {
        using var response = await SendRequestAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        if (!response.IsSuccessStatusCode)
        {
            throw CreateException(response.StatusCode, body);
        }

        if (string.IsNullOrWhiteSpace(body))
        {
            throw InvalidSuccessResponse(response.StatusCode, "The response body was empty.");
        }

        try
        {
            return new Response<T>(
                JsonConvert.DeserializeObject<T>(body, SerializerSettings)
                ?? throw new JsonSerializationException("The response body was JSON null."),
                response.StatusCode);
        }
        catch (JsonException exception)
        {
            throw InvalidSuccessResponse(
                response.StatusCode,
                "The response body did not match the shared generator contract.",
                body,
                exception);
        }
    }

    private async Task SendAsync(HttpRequestMessage request)
    {
        using var response = await SendRequestAsync(request);
        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var body = await response.Content.ReadAsStringAsync();
        throw CreateException(response.StatusCode, body);
    }

    private async Task<HttpResponseMessage> SendRequestAsync(HttpRequestMessage request)
    {
        try
        {
            return await httpClient.SendAsync(request);
        }
        catch (HttpRequestException exception)
        {
            throw new AasGeneratorClientException(
                AasGeneratorClientErrorCode.DependencyFailure,
                "The Mnestix AAS Generator API could not be reached.",
                innerException: exception);
        }
        catch (TaskCanceledException exception)
        {
            throw new AasGeneratorClientException(
                AasGeneratorClientErrorCode.DependencyFailure,
                "The Mnestix AAS Generator API request timed out.",
                innerException: exception);
        }
    }

    private static AasGeneratorClientException CreateException(
        HttpStatusCode statusCode,
        string body)
    {
        var details = ParseDetails(body);
        var numericStatus = (int)statusCode;
        return new AasGeneratorClientException(
            ErrorCodeFromStatus(numericStatus),
            ErrorMessage(details, numericStatus),
            details,
            numericStatus);
    }

    private static AasGeneratorClientException InvalidSuccessResponse(
        HttpStatusCode statusCode,
        string message,
        string? body = null,
        Exception? innerException = null) =>
        new(
            AasGeneratorClientErrorCode.InternalFailure,
            message,
            string.IsNullOrWhiteSpace(body) ? null : JValue.CreateString(body),
            (int)statusCode,
            innerException);

    private static AasGeneratorClientErrorCode ErrorCodeFromStatus(int statusCode) =>
        statusCode switch
        {
            400 => AasGeneratorClientErrorCode.InvalidInput,
            401 => AasGeneratorClientErrorCode.Unauthorized,
            403 => AasGeneratorClientErrorCode.Forbidden,
            404 => AasGeneratorClientErrorCode.NotFound,
            409 => AasGeneratorClientErrorCode.Conflict,
            422 => AasGeneratorClientErrorCode.ValidationFailed,
            502 or 503 or 504 => AasGeneratorClientErrorCode.DependencyFailure,
            >= 500 => AasGeneratorClientErrorCode.InternalFailure,
            _ => AasGeneratorClientErrorCode.DependencyFailure
        };

    private static JToken? ParseDetails(string body)
    {
        if (string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        try
        {
            return JToken.Parse(body);
        }
        catch (JsonReaderException)
        {
            return JValue.CreateString(body);
        }
    }

    private static string ErrorMessage(JToken? details, int statusCode)
    {
        if (details is JObject error)
        {
            foreach (var propertyName in new[] { "detail", "error", "message", "title" })
            {
                if (error[propertyName]?.Type == JTokenType.String)
                {
                    return error[propertyName]!.Value<string>()!;
                }
            }
        }

        if (details?.Type == JTokenType.String)
        {
            return details.Value<string>()!;
        }

        return $"The Mnestix AAS Generator API returned HTTP {statusCode}.";
    }

    private static StringContent JsonContent(object value) =>
        new(
            JsonConvert.SerializeObject(value, SerializerSettings),
            Encoding.UTF8,
            "application/json");

    private static string Encode(string value) => Uri.EscapeDataString(value);

    private sealed record Response<T>(T Value, HttpStatusCode StatusCode);

    private sealed class AasGeneratorErrorContextConverter : JsonConverter<AasGeneratorErrorContext>
    {
        public override bool CanWrite => false;

        public override AasGeneratorErrorContext? ReadJson(
            JsonReader reader,
            Type objectType,
            AasGeneratorErrorContext? existingValue,
            bool hasExistingValue,
            JsonSerializer serializer)
        {
            if (reader.TokenType == JsonToken.Null)
            {
                return null;
            }

            var value = JObject.Load(reader);
            if (value["errors"] != null)
            {
                return value.ToObject<ValidationErrorContext>(serializer);
            }

            if (value["qualifier"] != null || value["qualifierPath"] != null)
            {
                return value.ToObject<MappingErrorContext>(serializer);
            }

            throw new JsonSerializationException(
                "The generator error context has an unsupported shape.");
        }

        public override void WriteJson(
            JsonWriter writer,
            AasGeneratorErrorContext? value,
            JsonSerializer serializer) =>
            throw new NotSupportedException();
    }
}
