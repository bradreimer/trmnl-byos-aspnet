# syntax=docker/dockerfile:1

# Build from the repository root:
#   docker build -f docker/Dockerfile -t trmnl-byos .

# Stage 1 builds a self-contained, single-file server with the .NET SDK.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /source

# Restore first, so a change to the code doesn't download the packages again.
COPY .editorconfig apps/server/global.json apps/server/Directory.Build.props apps/server/Directory.Packages.props ./
COPY apps/server/src/TrmnlByos/TrmnlByos.csproj src/TrmnlByos/
COPY apps/server/src/TrmnlByos.Dashboard/TrmnlByos.Dashboard.csproj src/TrmnlByos.Dashboard/
RUN RID="linux-$([ "$TARGETARCH" = "arm64" ] && echo arm64 || echo x64)" \
    && dotnet restore src/TrmnlByos -r "$RID"

COPY apps/server/src/ src/
RUN RID="linux-$([ "$TARGETARCH" = "arm64" ] && echo arm64 || echo x64)" \
    && dotnet publish src/TrmnlByos -c Release -r "$RID" --no-restore -o /app

# Stage 2 is the image that runs. The server carries its own runtime, so it needs only the
# runtime's native dependencies.
FROM mcr.microsoft.com/dotnet/runtime-deps:10.0

# The publish and release workflows pass the version, such as 0.2.0 or edge-1a2b3c4.
# /health reports it.
ARG VERSION=dev

# Inside the container, the server listens on port 3000. Compose maps port 2300 to it.
ENV ASPNETCORE_HTTP_PORTS=3000 \
    DOTNET_EnableDiagnostics=0 \
    TRMNL_BYOS_VERSION=$VERSION

# Images and metric history are saved in /data. Mount a volume there to keep them when the
# container is replaced. See ADR-007.
RUN mkdir /data && chown $APP_UID /data
VOLUME /data

WORKDIR /app
COPY --from=build /app ./

# The base image provides this non-root user.
USER $APP_UID
EXPOSE 3000

# The image has no curl or wget, so the server checks itself: it requests /health and exits 0
# when the answer is ok. "docker ps" shows the result as healthy or unhealthy.
HEALTHCHECK --interval=30s --timeout=10s --start-period=10s --retries=3 \
    CMD ["/app/TrmnlByos", "healthcheck"]

ENTRYPOINT ["/app/TrmnlByos"]
