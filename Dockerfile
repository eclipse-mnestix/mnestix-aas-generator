FROM mcr.microsoft.com/dotnet/aspnet:10.0.15-alpine3.24 AS base
USER app
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0.404-alpine3.24 AS build
ARG TARGETARCH
ARG BUILD_CONFIGURATION=Release
ARG BUILD_DATE
ARG MNESTIX_AAS_GENERATOR_PACKAGE_VERSION=1.7.0-alpha.docker
WORKDIR /src
COPY ["MnestixCore/MnestixCore.csproj", "MnestixCore/"]
RUN dotnet restore "./MnestixCore/MnestixCore.csproj" -a $TARGETARCH
COPY . .
RUN dotnet pack "./MnestixCore/MnestixCore.csproj" \
    -c $BUILD_CONFIGURATION \
    --no-restore \
    -o "/src/artifacts/packages" \
    -p:PackageVersion=$MNESTIX_AAS_GENERATOR_PACKAGE_VERSION
RUN dotnet restore "./MnestixApi.Package.sln" \
    --configfile "./NuGet.Package.config" \
    -a $TARGETARCH \
    -p:UseMnestixAasGeneratorPackage=true \
    -p:MnestixAasGeneratorPackageVersion=$MNESTIX_AAS_GENERATOR_PACKAGE_VERSION

# tests
RUN dotnet test "./MnestixApi.Package.sln" \
    -c $BUILD_CONFIGURATION \
    --no-restore \
    -a $TARGETARCH \
    -p:UseMnestixAasGeneratorPackage=true \
    -p:MnestixAasGeneratorPackageVersion=$MNESTIX_AAS_GENERATOR_PACKAGE_VERSION \
    --logger "trx;LogFileName=TestResults.trx"

WORKDIR "/src/MnestixApi"
RUN dotnet publish "./MnestixApi.csproj" \
    -c $BUILD_CONFIGURATION \
    --no-restore \
    -o /app/publish \
    /p:UseAppHost=false \
    -a $TARGETARCH \
    -p:UseMnestixAasGeneratorPackage=true \
    -p:MnestixAasGeneratorPackageVersion=$MNESTIX_AAS_GENERATOR_PACKAGE_VERSION

FROM base AS final
ARG BUILD_DATE
ENV BuildDate=$BUILD_DATE
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "MnestixApi.dll"]
