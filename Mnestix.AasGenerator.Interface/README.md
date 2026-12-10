# Mnestix.AasGenerator.Interface

`Mnestix.AasGenerator.Interface` contains the public
`IAasGeneratorClient` abstraction, request and response models, and typed
failure contract shared by the in-process and HTTP implementations.

Reference this package from application code, then select exactly one
implementation:

- `Mnestix.AasGenerator` for in-process execution.
- `Mnestix.AasGenerator.ApiClient` for calls to the REST API.

The package targets .NET 10 and is currently distributed only as a prerelease
artifact or through the private GitHub Packages feed.
