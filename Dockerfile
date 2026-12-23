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

# Stamp the upstream version this fork is based on, the way upstream's own CI does (build.sh).
# The source default is 10.0.0.*, and a major version of 10 or more makes Radarr run as an
# unofficial development build: container logs are not cleansed of secrets, HTTP redirects
# are not followed by default, and error reporting is forced on. Release builds pass
# APP_VERSION from the git tag; the default covers branch and local builds and is bumped
# with every move to a newer upstream (docs/releasing.md).
ARG APP_VERSION=7.1.2.11103
RUN sed -i \
        -e "s|<AssemblyVersion>[0-9.*]*</AssemblyVersion>|<AssemblyVersion>${APP_VERSION}</AssemblyVersion>|" \
        -e "s|<AssemblyConfiguration>[^<]*</AssemblyConfiguration>|<AssemblyConfiguration>master</AssemblyConfiguration>|" \
        src/Directory.Build.props \
    && grep -q "<AssemblyVersion>${APP_VERSION}</AssemblyVersion>" src/Directory.Build.props \
    && grep -q "<AssemblyConfiguration>master</AssemblyConfiguration>" src/Directory.Build.props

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
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=false \
    RADARR__LOG__ANALYTICSENABLED=false

# RADARR__LOG__ANALYTICSENABLED=false: a fork build must not send analytics or error reports to
# the upstream project's servers. It overrides config.xml; set it to true in the container
# environment to hand control back to Settings > General > Analytics.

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

COPY --from=backend /src/_output/net10.0/linux-x64/publish/ /app/bin/
COPY --from=backend /src/_output/Radarr.Update/net10.0/linux-x64/publish/ /app/bin/Radarr.Update/
COPY --from=frontend /src/_output/UI/ /app/bin/UI/

RUN rm -f /app/bin/ServiceInstall.* /app/bin/ServiceUninstall.* /app/bin/Radarr.Windows.*

# Radarr 7 publishes its own static ffprobe next to the binary (Openur.FFprobeStatic), which is what
# FFMpegCore looks for first; the apt one is only a fallback if the publish output has none.
# ffmpeg (Audio Language Verification sampling, non-MKV remux) and mkvpropedit (Audio Track Retag)
# are resolved from /app/bin the same way; only that mkvtoolnix binary is kept.
RUN ([ -x /app/bin/ffprobe ] || ln -sf /usr/bin/ffprobe /app/bin/ffprobe) \
    && ln -sf /usr/bin/ffmpeg /app/bin/ffmpeg \
    && ln -sf /usr/bin/mkvpropedit /app/bin/mkvpropedit

# package_info sits one level above the binaries (/app/bin), the only place it is read from. It tells Radarr that updates come from the image
# (the built-in updater would otherwise be able to install an upstream build over the fork) and
# shows the fork version in System > Status.
ARG PACKAGE_VERSION=7.1.2.11103-dev
RUN printf 'PackageVersion=%s\nPackageAuthor=KrZ-W\nUpdateMethod=docker\nUpdateMethodMessage=Fork image: update by pulling a newer ghcr.io/krz-w/radarr tag\nBranch=master\n' "${PACKAGE_VERSION}" > /app/package_info

COPY docker/entrypoint.sh /entrypoint.sh
RUN chmod +x /entrypoint.sh /app/bin/Radarr && chmod a+rx /app/bin/ffprobe

VOLUME ["/config"]
EXPOSE 7878

HEALTHCHECK --interval=30s --timeout=10s --start-period=60s --retries=3 \
    CMD curl -fsS http://localhost:7878/ping || exit 1

ENTRYPOINT ["/entrypoint.sh"]
