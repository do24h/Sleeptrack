FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Sleeptrack/Sleeptrack_SaaS/Sleeptrack_SaaS.csproj .
RUN dotnet restore Sleeptrack_SaaS.csproj
COPY Sleeptrack/Sleeptrack_SaaS/ .
RUN dotnet publish Sleeptrack_SaaS.csproj -c Release --no-restore -p:UseAppHost=false -o /out

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends fontconfig fonts-dejavu-core \
    && rm -rf /var/lib/apt/lists/* \
    && install -d -o app -g app /app/data/keys /app/data/photos /app/data/article-photos
COPY --from=build /out/ .
ENV PORT=8080 \
    ASPNETCORE_HTTP_PORTS=8080 \
    DataProtection__KeysPath=/app/data/keys \
    EquipmentPhotos__Directory=/app/data/photos \
    ArticlePhotos__Directory=/app/data/article-photos
EXPOSE 8080
USER app
ENTRYPOINT ["dotnet", "Sleeptrack_SaaS.dll"]
