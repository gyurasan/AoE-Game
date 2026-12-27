# syntax=docker/dockerfile:1
# Der Spielserver (Ziel „server“, Vorgabe), der Anmeldedienst (Ziel „gate“) und die Test-Clients (Ziel „netz-bot“).
#   docker compose up --build
# Für mehrere Architekturen (Swarm): docker buildx build --platform linux/amd64,linux/arm64 -t <registry>/aoe-server --push .

# Gebaut wird immer auf der Architektur des Rechners; das Ergebnis ist reiner .NET-Code und läuft auf beiden
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /quelle
COPY Directory.Build.props ./
COPY src/AoE.Core/AoE.Core.csproj src/AoE.Core/
COPY AgeOfEvolutions/AgeOfEvolutions.Core/AgeOfEvolutions.Core.csproj AgeOfEvolutions/AgeOfEvolutions.Core/
COPY AgeOfEvolutions/AgeOfEvolutions.Net/AgeOfEvolutions.Net.csproj AgeOfEvolutions/AgeOfEvolutions.Net/
COPY AgeOfEvolutions/AgeOfEvolutions.Server/AgeOfEvolutions.Server.csproj AgeOfEvolutions/AgeOfEvolutions.Server/
COPY AgeOfEvolutions/AgeOfEvolutions.Gate/AgeOfEvolutions.Gate.csproj AgeOfEvolutions/AgeOfEvolutions.Gate/
COPY tools/netz-bot/netz-bot.csproj tools/netz-bot/
RUN dotnet restore AgeOfEvolutions/AgeOfEvolutions.Server && dotnet restore AgeOfEvolutions/AgeOfEvolutions.Gate && dotnet restore tools/netz-bot
COPY . .
# Die Grafikbibliotheken von MonoGame (runtimes/) braucht der Server nicht
RUN dotnet publish AgeOfEvolutions/AgeOfEvolutions.Server -c Release --no-restore -o /fertig/server -p:UseAppHost=false \
 && dotnet publish AgeOfEvolutions/AgeOfEvolutions.Gate -c Release --no-restore -o /fertig/gate -p:UseAppHost=false \
 && dotnet publish tools/netz-bot -c Release --no-restore -o /fertig/netz-bot -p:UseAppHost=false \
 && rm -rf /fertig/*/runtimes

# Die Weboberfläche: nur Dateien für den Browser, also ebenfalls einmal für alle Architekturen
FROM --platform=$BUILDPLATFORM node:26-alpine AS web
WORKDIR /quelle/web
COPY AgeOfEvolutions/AgeOfEvolutions.Server/web/package.json AgeOfEvolutions/AgeOfEvolutions.Server/web/package-lock.json ./
RUN npm ci --no-fund --no-audit
COPY AgeOfEvolutions/AgeOfEvolutions.Server/web/ ./
RUN npm run build && npm test

FROM mcr.microsoft.com/dotnet/runtime:11.0 AS netz-bot
WORKDIR /app
COPY --from=build /fertig/netz-bot .
USER $APP_UID
ENTRYPOINT ["dotnet", "netz-bot.dll"]

# Verzögerung und Paketverlust für den Test (docker-compose.test.yml): stellt nur die Netzwerkkarte ein, zu der es gehört
FROM alpine:3 AS stoerung
RUN apk add --no-cache iproute2-tc
ENTRYPOINT ["/bin/sh", "-c", "tc qdisc replace dev eth0 root netem $NETEM && tc qdisc show dev eth0 && exec sleep infinity"]

# Der Anmeldedienst am Eingang aus dem Internet; /data gehört auf eine dauerhafte Platte
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS gate
WORKDIR /app
COPY --from=build /fertig/gate .
COPY --from=web /quelle/wwwroot-konten ./wwwroot
RUN mkdir /data && chown $APP_UID /data
USER $APP_UID
VOLUME /data
ENV ASPNETCORE_HTTP_PORTS=
HEALTHCHECK --interval=30s --timeout=5s --start-period=10s CMD ["dotnet", "AgeOfEvolutions.Gate.dll", "--health"]
ENTRYPOINT ["dotnet", "AgeOfEvolutions.Gate.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS server
WORKDIR /app
COPY --from=build /fertig/server .
COPY --from=web /quelle/wwwroot ./wwwroot
USER $APP_UID
# ASPNETCORE_HTTP_PORTS leer: den Port bestimmt allein HTTP_PORT
ENV HTTP_PORT=8090 ASPNETCORE_HTTP_PORTS=
EXPOSE 8090
HEALTHCHECK --interval=30s --timeout=5s --start-period=10s CMD ["dotnet", "AgeOfEvolutions.Server.dll", "--health"]
ENTRYPOINT ["dotnet", "AgeOfEvolutions.Server.dll"]
