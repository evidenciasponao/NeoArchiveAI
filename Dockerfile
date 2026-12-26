# Build the API and AdminCli image from the solution root.
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/backend/NeoArchiveAI.Api/NeoArchiveAI.Api.csproj src/backend/NeoArchiveAI.Api/
COPY src/backend/NeoArchiveAI.Application/NeoArchiveAI.Application.csproj src/backend/NeoArchiveAI.Application/
COPY src/backend/NeoArchiveAI.Domain/NeoArchiveAI.Domain.csproj src/backend/NeoArchiveAI.Domain/
COPY src/backend/NeoArchiveAI.Infrastructure/NeoArchiveAI.Infrastructure.csproj src/backend/NeoArchiveAI.Infrastructure/
COPY src/backend/NeoArchiveAI.AdminCli/NeoArchiveAI.AdminCli.csproj src/backend/NeoArchiveAI.AdminCli/
RUN dotnet restore src/backend/NeoArchiveAI.Api/NeoArchiveAI.Api.csproj
RUN dotnet restore src/backend/NeoArchiveAI.AdminCli/NeoArchiveAI.AdminCli.csproj

COPY src/backend/NeoArchiveAI.Api/ src/backend/NeoArchiveAI.Api/
COPY src/backend/NeoArchiveAI.Application/ src/backend/NeoArchiveAI.Application/
COPY src/backend/NeoArchiveAI.Domain/ src/backend/NeoArchiveAI.Domain/
COPY src/backend/NeoArchiveAI.Infrastructure/ src/backend/NeoArchiveAI.Infrastructure/
COPY src/backend/NeoArchiveAI.AdminCli/ src/backend/NeoArchiveAI.AdminCli/
RUN dotnet publish src/backend/NeoArchiveAI.Api/NeoArchiveAI.Api.csproj \
    --configuration Release \
    --output /app/publish
RUN dotnet publish src/backend/NeoArchiveAI.AdminCli/NeoArchiveAI.AdminCli.csproj \
    --configuration Release \
    --output /app/admin-publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
RUN apt-get update \
    && apt-get install --no-install-recommends --yes \
        tesseract-ocr \
        tesseract-ocr-eng \
        tesseract-ocr-spa \
    && rm -rf /var/lib/apt/lists/* \
    && mkdir -p /app/Storage \
    && chown -R app:app /app/Storage

WORKDIR /app
COPY --from=build --chown=app:app /app/publish/ ./
COPY --from=build --chown=app:app /app/admin-publish/ /app/admin/

ENV ASPNETCORE_HTTP_PORTS=8080 \
    Storage__UploadPath=/app/Storage \
    Ocr__ExecutablePath=/usr/bin/tesseract \
    Ocr__Languages=spa+eng \
    TESSDATA_PREFIX=/usr/share/tesseract-ocr/5/tessdata

EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "NeoArchiveAI.Api.dll"]
