# NestSlate on Windows with IIS

`install.ps1` installs NestSlate under `C:\NestSlate`: one IIS site (the API, the portal at `/` and NestSlate Display at
`/display/`), and two Windows services, `nestslate-workers` and `nestslate-updater`. It needs IIS and the ASP.NET Core
10 Hosting Bundle; for database backups before updates, put `mysqldump.exe` on the PATH (it comes with MySQL).

```
.\install.ps1 -Port 80
```

Add a host name and an HTTPS certificate to the site's bindings in IIS Manager afterwards. Updates are then installed
from Admin → Updates: the updater takes the site offline with `app_offline.htm`, keeps a backup in `C:\NestSlate\backups`,
replaces the files and puts the previous version back if the site does not answer afterwards.
