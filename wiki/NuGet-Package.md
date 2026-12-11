# NuGet Package (for maintainers)

The core library in `MnestixCore/` is published as the NuGet package
`Mnestix.AasGenerator`. Usage for package consumers is documented in the
[package README](https://github.com/eclipse-mnestix/mnestix-aas-generator/blob/main/MnestixCore/README.md).
This page covers how the package is built, tested and released.

## Solutions

| Solution | Contains | Use it for |
|---|---|---|
| `MnestixApi.sln` | API, core, all tests, project references | Day-to-day development |
| `MnestixLibrary.sln` | Core and `Core.Tests` only | Proving the library builds without the API |
| `MnestixApi.Package.sln` | API and tests, without the core project | Building the API against a built `.nupkg` |

## Package mode

`MnestixApi`, `Core.Tests` and `Web.Tests` reference the core project by
default. With `-p:UseMnestixAasGeneratorPackage=true` they reference the
`Mnestix.AasGenerator` package instead, in the version given by
`-p:MnestixAasGeneratorPackageVersion=<version>`.

Run the API tests against a locally built package:

```bash
dotnet pack MnestixCore/MnestixCore.csproj -c Release \
  -o artifacts/packages -p:PackageVersion=1.7.0-alpha.local
dotnet restore MnestixApi.Package.sln --configfile NuGet.Package.config \
  -p:UseMnestixAasGeneratorPackage=true -p:MnestixAasGeneratorPackageVersion=1.7.0-alpha.local
dotnet test MnestixApi.Package.sln --no-restore \
  -p:UseMnestixAasGeneratorPackage=true -p:MnestixAasGeneratorPackageVersion=1.7.0-alpha.local
```

`NuGet.Package.config` uses `artifacts/packages` as the first source.
`Package.Consumer.Tests` does the same from a clean project that references only
the package.

NuGet caches packages by version. After re-packing with the same version,
clear the cache (`dotnet nuget locals global-packages --clear`) or use a new
version, otherwise the old package is used.

## Versions

- `VersionPrefix` in `MnestixCore/MnestixCore.csproj` is the base version
  (currently `1.7.0`). `Core.Tests` asserts this value.
- During incubation only alpha versions are published: `<VersionPrefix>-alpha.<suffix>`.
  The publish workflow rejects anything else.
- CI builds use `1.7.0-alpha.<run number>`; Docker builds without an explicit
  version use `1.7.0-alpha.docker`.

## Workflows

| Workflow | Trigger | What it does |
|---|---|---|
| `package-validation.yml` | Push to `main` or `dev`, pull request to `dev`, manual | Tests the library, packs it, tests a clean consumer, uploads the `.nupkg` as an artifact (14 days), then tests the API and builds the Docker image from that exact package |
| `publish-nuget.yml` | Tag `aas-generator-v<version>`, or manual with a version | Tests, packs, tests a clean consumer, and pushes to GitHub Packages of the repository owner |
| `docker-build.yml` | Unchanged | Builds and pushes the API image; the Dockerfile packs the core inside the image |

## Releasing a prerelease

1. Make sure `package-validation.yml` is green on the commit.
2. Either push a tag, for example `git tag aas-generator-v1.7.0-alpha.1 && git push origin aas-generator-v1.7.0-alpha.1`,
   or run `publish-nuget.yml` manually with the version.
3. The package appears under the owner's GitHub Packages
   (`https://nuget.pkg.github.com/<owner>/index.json`).

Publishing uses `--skip-duplicate`: re-running with an existing version
publishes nothing and still succeeds. Use a new version for every release.
