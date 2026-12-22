# syntax=docker/dockerfile:1.7
#
# Custom Radarr image built from this fork's source.
# Conventions match lscr.io/linuxserver/radarr so it's a drop-in
# image swap in existing docker-compose stacks:
#   - /config volume for app data
#   - PUID/PGID/TZ/UMASK env vars
#   - port 7878
#
# Build:
#   docker build -t krz-w/radarr:dev .
# Run:
#   docker run -d --name radarr -p 7878:7878 \
#       -e PUID=1000 -e PGID=1000 -e TZ=Europe/Paris \
#       -v /opt/stacks/radarr/config:/config \
#       -v /mnt/media:/movies krz-w/radarr:dev

# ----- frontend stage -----
FROM node:24-bookworm-slim AS frontend
WORKDIR /src

COPY package.json yarn.lock .yarnrc tsconfig.json ./
RUN yarn install --frozen-lockfile --network-timeout 600000

COPY frontend ./frontend
RUN yarn build --env production

# ----- backend stage -----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /src

# Override the strict SDK pin in global.json so the build uses whatever
# 10.x SDK ships in the base image. The pin in source targets the dev
# machine's exact SDK and is not load-bearing for a container build.
RUN printf '{"sdk":{"version":"10.0.100","rollForward":"latestMajor"}}\n' > global.json
COPY src ./src
COPY Logo ./Logo

RUN dotnet msbuild -restore src/Radarr.sln \
        -p:SelfContained=true \
        -p:Configuration=Release \
        -p:Platform=Posix \
        -p:RuntimeIdentifiers=linux-x64 \
        -p:NuGetAudit=false \
        -p:RunAnalyzersDuringBuild=false \
        -p:TreatWarningsAsErrors=false \
        -t:PublishAllRids

# ----- runtime stage -----
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0-noble AS runtime

ENV PUID=1000 \
    PGID=1000 \
    TZ=Etc/UTC \
    UMASK=002 \
    XDG_CONFIG_HOME=/config \
    DOTNET_RUNNING_IN_CONTAINER=true \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false

RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        gosu \
        tzdata \
        curl \
        ca-certificates \
        sqlite3 \
        libsqlite3-0 \
        ffmpeg \
        mkvtoolnix \
        jq \
    && rm -f /usr/bin/mkvmerge /usr/bin/mkvextract /usr/bin/mkvinfo \
    && rm -rf /var/lib/apt/lists/*

COPY --from=backend /src/_output/net10.0/linux-x64/publish/ /app/
COPY --from=backend /src/_output/Radarr.Update/net10.0/linux-x64/publish/ /app/Radarr.Update/
COPY --from=frontend /src/_output/UI/ /app/UI/

RUN rm -f /app/ServiceInstall.* /app/ServiceUninstall.* /app/Radarr.Windows.*

# Radarr 7 publishes its own static ffprobe next to the binary (Openur.FFprobeStatic), which is what
# FFMpegCore looks for first; the apt one is only a fallback if the publish output has none.
# ffmpeg (Audio Language Verification sampling, non-MKV remux) and mkvpropedit (Audio Track Retag)
# are resolved from /app the same way; only that mkvtoolnix binary is kept.
RUN ([ -x /app/ffprobe ] || ln -sf /usr/bin/ffprobe /app/ffprobe) \
    && ln -sf /usr/bin/ffmpeg /app/ffmpeg \
    && ln -sf /usr/bin/mkvpropedit /app/mkvpropedit

COPY docker/entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh /app/Radarr && chmod a+rx /app/ffprobe

VOLUME ["/config"]
EXPOSE 7878

HEALTHCHECK --interval=30s --timeout=10s --start-period=60s --retries=3 \
    CMD curl -fsS http://localhost:7878/ping || exit 1

ENTRYPOINT ["/entrypoint.sh"]
