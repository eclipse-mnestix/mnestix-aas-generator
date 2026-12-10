# Mnestix.AasGenerator.ApiClient

`Mnestix.AasGenerator.ApiClient` implements the shared
`IAasGeneratorClient` contract through the non-deprecated Mnestix AAS Generator
REST API v2.

Register the client with a base address and optional API key:

```csharp
services.AddMnestixAasGeneratorApiClient(options =>
{
    options.BaseAddress = new Uri("https://generator.example.test");
    options.ApiKey = configuration["MnestixGenerator:ApiKey"];
});
```

The registration returns an `IHttpClientBuilder`, so bearer-token handlers,
timeouts, and resilience policies can be configured by the consuming
application.
