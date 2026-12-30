# ──────────────────────────────────────────────────────────────────────────────
# Build stage
# ──────────────────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /repo

# Restore dependencies first (leverages Docker layer cache)
COPY src/PrSentryAction/PrSentryAction.csproj ./src/PrSentryAction/
RUN dotnet restore src/PrSentryAction/PrSentryAction.csproj

# Copy source and publish.
# Do not trim: Octokit serializes through reflection, and trimming breaks PR comments.
COPY src/ ./src/
RUN dotnet publish src/PrSentryAction/PrSentryAction.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

# ──────────────────────────────────────────────────────────────────────────────
# Runtime stage
# ──────────────────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/runtime:10.0-alpine AS runtime
WORKDIR /action

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "/action/PrSentryAction.dll"]
