# syntax=docker/dockerfile:1
#
# One Dockerfile, three targets:
#   docker build --secret id=github_packages_token,env=GITHUB_PACKAGES_TOKEN -t boilerplate-api .
#   docker build --secret id=github_packages_token,env=GITHUB_PACKAGES_TOKEN --target test .
#
# The GitHub Packages token (read:packages) is a build secret: it never ends up in a layer.
# Base images are pinned by digest; update tag and digest together.
ARG SDK_IMAGE=mcr.microsoft.com/dotnet/sdk:10.0.402-noble@sha256:0d99ebf1ccad15037b5c98c9fe8979d6b8dbac23812feae2277a0b277b5c5ffa
ARG RUNTIME_IMAGE=mcr.microsoft.com/dotnet/aspnet:10.0.15-noble@sha256:bfd912c83295ce66d4b706ebb8541b9f14259b0e76fbb88b2751f58ce2399d2e

FROM ${SDK_IMAGE} AS restore
ARG GITHUB_PACKAGES_USER=simon-ai-labs
WORKDIR /src
COPY global.json .editorconfig nuget.config Directory.Build.props Directory.Packages.props Boilerplate.slnx ./
COPY src/Boilerplate.Api/Boilerplate.Api.csproj src/Boilerplate.Api/packages.lock.json src/Boilerplate.Api/
COPY tests/Directory.Build.props tests/
COPY tests/TestInfrastructure/TestInfrastructure.props tests/TestInfrastructure/
COPY tests/Boilerplate.Api.UnitTests/*.csproj tests/Boilerplate.Api.UnitTests/packages.lock.json tests/Boilerplate.Api.UnitTests/
COPY tests/Boilerplate.Api.IntegrationTests/*.csproj tests/Boilerplate.Api.IntegrationTests/packages.lock.json tests/Boilerplate.Api.IntegrationTests/
COPY tests/Boilerplate.Api.EndToEndTests/*.csproj tests/Boilerplate.Api.EndToEndTests/packages.lock.json tests/Boilerplate.Api.EndToEndTests/
COPY tests/Boilerplate.Api.ArchitectureTests/*.csproj tests/Boilerplate.Api.ArchitectureTests/packages.lock.json tests/Boilerplate.Api.ArchitectureTests/
RUN --mount=type=secret,id=github_packages_token,required=true \
    GITHUB_PACKAGES_USER="${GITHUB_PACKAGES_USER}" \
    GITHUB_PACKAGES_TOKEN="$(cat /run/secrets/github_packages_token)" \
    dotnet restore Boilerplate.slnx --locked-mode

# Every suite inside the image: the same SDK, the same restore, no machine-specific state.
FROM restore AS test
COPY . .
RUN dotnet build Boilerplate.slnx --configuration Release --no-restore \
 && dotnet test Boilerplate.slnx --configuration Release --no-build

FROM restore AS publish
COPY src/ src/
RUN dotnet publish src/Boilerplate.Api/Boilerplate.Api.csproj \
      --configuration Release \
      --no-restore \
      --output /publish \
 && test -f /publish/Boilerplate.Api.dll

FROM ${RUNTIME_IMAGE} AS final
WORKDIR /app
COPY --from=publish /publish .
ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_gcServer=0
# The non-root user of the official .NET images.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Boilerplate.Api.dll"]
