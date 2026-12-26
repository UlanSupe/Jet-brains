FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Updraft.Relay.csproj ./
RUN dotnet restore "Updraft.Relay.csproj"

COPY . .
RUN dotnet publish "Updraft.Relay.csproj" --configuration Release --no-restore --output /app/publish /p:UseAppHost=false

FROM build AS webgl
RUN apt-get update \
    && apt-get install --yes --no-install-recommends ca-certificates curl unzip \
    && rm -rf /var/lib/apt/lists/*
COPY webgl-release-url.txt /tmp/webgl-release-url.txt
# The release tag goes into the build's file URLs, so a browser never mixes files of two releases.
# unzip exit 1 is only a warning: a ZIP from Windows PowerShell 5.1 stores "Build\x" paths, which unzip still extracts right.
RUN set -eu; \
    release_url="$(tr -d '\r\n' < /tmp/webgl-release-url.txt)"; \
    case "$release_url" in \
        https://github.com/*/releases/download/*) ;; \
        *) echo "Set relay/webgl-release-url.txt to a versioned GitHub Release ZIP URL." >&2; exit 1 ;; \
    esac; \
    curl --fail --location --retry 3 --silent --show-error "$release_url" --output /tmp/updraft-webgl.zip; \
    mkdir -p /app/publish/wwwroot/play; \
    unzip -q /tmp/updraft-webgl.zip -d /app/publish/wwwroot/play || [ "$?" -eq 1 ]; \
    test -f /app/publish/wwwroot/play/index.html; \
    test -f /app/publish/wwwroot/play/Build/play.loader.js; \
    version="$(basename "$(dirname "$release_url")")"; \
    sed -i -E "s#\"(Build/play\.[a-z.]+)\"#\"\1?v=$version\"#" /app/publish/wwwroot/play/index.html; \
    test "$(grep -c "?v=$version" /app/publish/wwwroot/play/index.html)" -eq 4

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish ./
COPY --from=webgl /app/publish/wwwroot/play ./wwwroot/play

EXPOSE 5080
ENTRYPOINT ["dotnet", "Updraft.Relay.dll"]