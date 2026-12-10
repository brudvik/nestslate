# NestSlate on Linux

`install.sh` installs NestSlate under `/opt/nestslate` as three systemd units: `nestslate-api` (the API and both apps,
on `127.0.0.1:5180`), `nestslate-workers` and `nestslate-updater`. It needs the ASP.NET Core 10 runtime, `curl`, `unzip`
and, for database backups before updates, `mysqldump` (package `mysql-client`).

```
sudo ./install.sh --port 5180
```

Put a web server with TLS in front. Caddy:

```
nestslate.example.org {
    reverse_proxy 127.0.0.1:5180
}
```

nginx (SignalR needs the upgrade headers):

```
server {
    server_name nestslate.example.org;
    location / {
        proxy_pass http://127.0.0.1:5180;
        proxy_http_version 1.1;
        proxy_set_header Upgrade $http_upgrade;
        proxy_set_header Connection "upgrade";
        proxy_set_header Host $host;
        proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
        proxy_set_header X-Forwarded-Proto $scheme;
    }
}
```

Updates are then installed from Admin → Updates. The updater keeps the three latest backups in `/opt/nestslate/backups`;
each has the previous version (`app/`) and, when `mysqldump` is there, `database.sql`.
