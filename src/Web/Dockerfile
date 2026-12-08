# Build context: ./src (FSNotes.Web references ../Core and ../UI)
ARG VERSION=0.0.0

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
ARG VERSION
WORKDIR /src

# Restore first so the layer is cached while only source files change
COPY Core/FSNotes.Core.csproj Core/
COPY UI/FSNotes.UI.csproj UI/
COPY Web/FSNotes.Web.csproj Web/
RUN dotnet restore Web/FSNotes.Web.csproj

COPY Core/ Core/
COPY UI/ UI/
COPY Web/ Web/
RUN dotnet publish Web/FSNotes.Web.csproj -c Release --no-restore -o /app/publish \
    -p:Version=${VERSION} -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
ARG VERSION
LABEL org.opencontainers.image.source="https://github.com/mprattinger/FSNotes" \
      org.opencontainers.image.version="${VERSION}" \
      org.opencontainers.image.description="FintSoft Note taking application"
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "FSNotes.Web.dll"]
