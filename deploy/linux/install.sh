#!/usr/bin/env bash
# Installs NestSlate on Linux (a VPS or a home server) with systemd, behind nginx or Caddy.
#
# Run once as root on a machine with the ASP.NET Core 10 runtime (dotnet), unzip and curl. Later releases are installed
# from Admin → Updates by the updater; run this again only to repair an installation or to replace the updater itself.
#
# Layout under $ROOT (default /opt/nestslate):
#   app/api      the API, the portal at / and NestSlate Display at /display/ (unit nestslate-api, on 127.0.0.1:$PORT)
#   app/workers  background jobs (unit nestslate-workers)
#   updater      installs new releases (unit nestslate-updater, root: it replaces files and restarts the units)
#   data         settings, keys and the update hand-over, owned by the nestslate user
#   backups      the previous version and a database dump, taken before every update
#
# Usage: sudo ./install.sh [--root /opt/nestslate] [--port 5180] [--package NestSlate.X.DATE.zip --updater NestSlate.Updater.X.DATE.zip]
set -euo pipefail

ROOT=/opt/nestslate
PORT=5180
PACKAGE=""
UPDATER=""
REPOSITORY=brudvik/nestslate
while [[ $# -gt 0 ]]; do
  case "$1" in
    --root) ROOT="$2"; shift 2 ;;
    --port) PORT="$2"; shift 2 ;;
    --package) PACKAGE="$2"; shift 2 ;;
    --updater) UPDATER="$2"; shift 2 ;;
    --repository) REPOSITORY="$2"; shift 2 ;;
    *) echo "Unknown option $1" >&2; exit 1 ;;
  esac
done

[[ $EUID -eq 0 ]] || { echo "Run as root (sudo)." >&2; exit 1; }
DOTNET=$(command -v dotnet) || { echo "dotnet (ASP.NET Core 10 runtime) is not installed." >&2; exit 1; }
"$DOTNET" --list-runtimes | grep -q "Microsoft.AspNetCore.App 10\." || { echo "The ASP.NET Core 10 runtime is missing." >&2; exit 1; }
command -v unzip >/dev/null || { echo "unzip is not installed." >&2; exit 1; }

STAGING="${ROOT:?}/staging/install"
mkdir -p "$STAGING" "$ROOT/app" "$ROOT/data" "$ROOT/backups" "$ROOT/updater"
if [[ -z "$PACKAGE" || -z "$UPDATER" ]]; then
  RELEASE=$(curl -fsSL -H "User-Agent: NestSlate-Install" "https://api.github.com/repos/$REPOSITORY/releases/latest")
  VERSION=$(printf '%s' "$RELEASE" | grep -o '"tag_name": *"[^"]*"' | head -1 | sed 's/.*"v\{0,1\}\([^"]*\)"$/\1/')
  # NestSlate.{version}.{date}.zip and NestSlate.Updater.{version}.{date}.zip, as build/package.ps1 names them.
  ESCAPED=$(printf '%s' "$VERSION" | sed 's/\./\\./g')
  for PREFIX in NestSlate NestSlate\\.Updater; do
    URL=$(printf '%s' "$RELEASE" | grep -oE "\"browser_download_url\": *\"[^\"]*/$PREFIX\\.$ESCAPED\\.[0-9]{4}-[0-9]{2}-[0-9]{2}\\.zip\"" \
      | head -1 | sed 's/.*"\(http[^"]*\)"$/\1/')
    [[ -n "$URL" ]] || { echo "The release $VERSION has no ${PREFIX//\\/}.$VERSION.{date}.zip." >&2; exit 1; }
    FILE="$STAGING/${URL##*/}"
    curl -fsSL -o "$FILE" "$URL"
    if [[ "$PREFIX" == NestSlate ]]; then PACKAGE="$FILE"; else UPDATER="$FILE"; fi
  done
fi

id nestslate >/dev/null 2>&1 || useradd --system --home-dir "$ROOT" --shell /usr/sbin/nologin nestslate

# Stop what runs, so the files can be replaced (a repair).
systemctl stop nestslate-updater nestslate-workers nestslate-api 2>/dev/null || true

rm -rf "${STAGING:?}/package"
unzip -q "$PACKAGE" -d "$STAGING/package"
# Copy the release over app/, keeping each part's own appsettings.Production.json.
(cd "$STAGING/package" && find . -type f ! -name appsettings.Production.json -exec install -D -m 644 {} "$ROOT/app/{}" \;)
find "$ROOT/updater" -mindepth 1 ! -name appsettings.Production.json -delete
unzip -q -o "$UPDATER" -d "$ROOT/updater"

# Every part finds the shared data folder through its own appsettings.Production.json, which updates never replace.
for PART in app/api app/workers; do
  SETTINGS="$ROOT/$PART/appsettings.Production.json"
  [[ -f "$SETTINGS" ]] || printf '{ "NestSlate": { "DataPath": "%s" }, "Setup": { "CodeFile": "%s" } }\n' \
    "$ROOT/data" "$ROOT/data/setup-code.txt" > "$SETTINGS"
done
[[ -f "$ROOT/updater/appsettings.Production.json" ]] || printf '{ "Updater": { "Root": "%s", "HealthUrl": "http://127.0.0.1:%s/health" } }\n' \
  "$ROOT" "$PORT" > "$ROOT/updater/appsettings.Production.json"

# The app reads its files; only data is writable for it. Keys in data must stay private (no DPAPI on Linux).
chown -R root:root "$ROOT/app" "$ROOT/updater"
chown -R nestslate:nestslate "$ROOT/data"
chmod 750 "$ROOT/data"

unit() { # name, description, working directory, command, user
  cat > "/etc/systemd/system/$1.service" <<UNIT
[Unit]
Description=$2
After=network-online.target mysql.service
Wants=network-online.target

[Service]
Type=simple
WorkingDirectory=$3
ExecStart=$4
User=$5
Restart=always
RestartSec=10
Environment=DOTNET_ENVIRONMENT=Production
Environment=ASPNETCORE_ENVIRONMENT=Production
Environment=DOTNET_NOLOGO=1

[Install]
WantedBy=multi-user.target
UNIT
}
unit nestslate-api "NestSlate API and apps" "$ROOT/app/api" "$DOTNET $ROOT/app/api/NestSlate.Api.dll --urls http://127.0.0.1:$PORT" nestslate
unit nestslate-workers "NestSlate background jobs" "$ROOT/app/workers" "$DOTNET $ROOT/app/workers/NestSlate.Workers.dll" nestslate
unit nestslate-updater "Installs NestSlate releases when a site administrator asks" "$ROOT/updater" "$DOTNET $ROOT/updater/NestSlate.Updater.dll" root
systemctl daemon-reload
systemctl enable --now nestslate-api nestslate-workers nestslate-updater

rm -rf "${ROOT:?}/staging"
echo "NestSlate runs on http://127.0.0.1:$PORT/. Put nginx or Caddy in front (see deploy/linux/README.md),"
echo "add the proxy to ReverseProxy:KnownProxies if it is not on this machine, and open the site to finish setup."
echo "From outside the local network, or after the first hour, setup asks for the code in $ROOT/data/setup-code.txt."
