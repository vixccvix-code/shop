# Multi-stage image for the API (T009). Build context is the repository root:
#   docker build -f backend/src/Shop.Api/Dockerfile -t shop-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY backend/Shop.sln backend/
COPY backend/src/Shop.Domain/Shop.Domain.csproj backend/src/Shop.Domain/
COPY backend/src/Shop.Application/Shop.Application.csproj backend/src/Shop.Application/
COPY backend/src/Shop.Infrastructure/Shop.Infrastructure.csproj backend/src/Shop.Infrastructure/
COPY backend/src/Shop.Api/Shop.Api.csproj backend/src/Shop.Api/
COPY backend/tests/Shop.Domain.Tests/Shop.Domain.Tests.csproj backend/tests/Shop.Domain.Tests/
COPY backend/tests/Shop.Application.Tests/Shop.Application.Tests.csproj backend/tests/Shop.Application.Tests/
COPY backend/tests/Shop.Api.IntegrationTests/Shop.Api.IntegrationTests.csproj backend/tests/Shop.Api.IntegrationTests/
RUN dotnet restore backend/src/Shop.Api/Shop.Api.csproj

COPY backend/ backend/
RUN dotnet publish backend/src/Shop.Api/Shop.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# SkiaSharp's native libSkiaSharp.so ships through SkiaSharp.NativeAssets.Linux.NoDependencies,
# so the runtime image needs no extra apt packages for image uploads (T103).

# Migrations are applied as a separate deploy step, not at startup (06 §5).
ENTRYPOINT ["dotnet", "Shop.Api.dll"]
