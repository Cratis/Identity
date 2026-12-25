# syntax=docker/dockerfile:1

####################################
# Cratis Identity
# Build: docker build -f Docker/Dockerfile -t cratis/identity .
####################################

# The access control shell the reference host serves at /access/.
FROM node:22-alpine AS shell
WORKDIR /src/Source/JavaScript
COPY Source/JavaScript/ ./
RUN corepack enable && yarn install --immutable && \
    yarn workspace @cratis/identity.access-control build && \
    yarn workspace @cratis/identity.access-control.react compile && \
    yarn workspace @cratis/identity.access-control.shell compile

FROM mcr.microsoft.com/dotnet/sdk:11.0-resolute AS build
WORKDIR /src

# Keep the reference host as the default for local compose users.
ARG HOST=Identity.Host

COPY global.json Directory.Build.props Directory.Packages.props .editorconfig .globalconfig ./
COPY Source/Identity/Identity.csproj Source/Identity/
COPY Source/Identity.Contracts/Identity.Contracts.csproj Source/Identity.Contracts/
COPY Source/Identity.AccessControl/Identity.AccessControl.csproj Source/Identity.AccessControl/
COPY Source/Identity.AccessControl.Ante/Identity.AccessControl.Ante.csproj Source/Identity.AccessControl.Ante/
COPY Source/Identity.AccessControl.Authoring/Identity.AccessControl.Authoring.csproj Source/Identity.AccessControl.Authoring/
COPY Source/Identity.AccessControl.Contracts/Identity.AccessControl.Contracts.csproj Source/Identity.AccessControl.Contracts/
COPY Source/Identity.FenceLog/Identity.FenceLog.csproj Source/Identity.FenceLog/
COPY Source/Identity.FenceLog.Mongo/Identity.FenceLog.Mongo.csproj Source/Identity.FenceLog.Mongo/
COPY Source/Identity.Application/Identity.Application.csproj Source/Identity.Application/
COPY Source/Identity.Host/Identity.Host.csproj Source/Identity.Host/
COPY Source/Identity.Server/Identity.Server.csproj Source/Identity.Server/
RUN dotnet restore Source/${HOST}/${HOST}.csproj

COPY Source/Identity/ Source/Identity/
COPY Source/Identity.Contracts/ Source/Identity.Contracts/
COPY Source/Identity.AccessControl/ Source/Identity.AccessControl/
COPY Source/Identity.AccessControl.Ante/ Source/Identity.AccessControl.Ante/
COPY Source/Identity.AccessControl.Authoring/ Source/Identity.AccessControl.Authoring/
COPY Source/Identity.AccessControl.Contracts/ Source/Identity.AccessControl.Contracts/
COPY Source/Identity.FenceLog/ Source/Identity.FenceLog/
COPY Source/Identity.FenceLog.Mongo/ Source/Identity.FenceLog.Mongo/
COPY Source/Identity.Application/ Source/Identity.Application/
COPY Source/Identity.Host/ Source/Identity.Host/
COPY Source/Identity.Server/ Source/Identity.Server/
COPY --from=shell /src/Source/Identity.Host/wwwroot/access/ Source/Identity.Host/wwwroot/access/
# The per-application host serves the same shell.
COPY --from=shell /src/Source/Identity.Host/wwwroot/access/ Source/Identity.Application/wwwroot/access/
RUN dotnet publish Source/${HOST}/${HOST}.csproj -c Release -f net11.0 -o /app --no-restore -p:CratisProxiesOutputPath=

# Chiseled: no shell or package manager, runs as a non-root user by default.
FROM mcr.microsoft.com/dotnet/aspnet:11.0-resolute-chiseled AS runtime
WORKDIR /app
COPY --from=build /app ./

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# The hosted-shared Cratis Identity server: --target cratis-identity --build-arg HOST=Identity.Server.
# This target was named cratis-id before; see Documentation/deployment/cratis-identity-image-contract.md.
FROM runtime AS cratis-identity
ENTRYPOINT ["dotnet", "/app/Cratis.Identity.Server.dll"]

# The per-application Cratis Identity, access control for the products of one application:
# --target cratis-identity-application --build-arg HOST=Identity.Application.
# See Documentation/deployment/cratis-identity-application-image-contract.md.
FROM runtime AS cratis-identity-application
ENTRYPOINT ["dotnet", "/app/Cratis.Identity.Application.dll"]

# Last target remains the reference host so docker-compose.yml is unchanged.
FROM runtime AS reference
ENTRYPOINT ["dotnet", "/app/Cratis.Identity.Host.dll"]
