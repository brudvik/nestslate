# NestSlate Admin

NestSlate Admin is for the person who runs the installation: the **site administrator**. It is created during
first-run setup, signs in with a passkey only, and is separate from the families: the site administrator cannot be a
family member and sees numbers, never what is in the families.

[← Back to the README](../README.md) · [Studio](studio.md) · [Display](display.md)

## First-run setup

The first person to open a new installation is taken through setup: the database (MySQL 8.4) if it is not configured,
then the site administrator with a passkey. From the server itself or the home network that is all, during the first
hour after start-up; from anywhere else NestSlate asks for the setup code in `App_Data/setup-code.txt`. Setup closes as
soon as the site administrator exists, and `scripts/reset.ps1` reopens it.

## Overview

<img src="screenshots/en/admin-overview.png" alt="Admin overview: accounts, families, screens online, boards, version, database, updates and services" width="720">

Accounts, families, screens online and boards; the running version and .NET runtime; the database server, connection
and whether the tables are up to date; updates; and the state of each service (e-mail, MET, Entur, calendars and
waste collection, last fetch). When a new version needs new tables, Overview lists them and applies them with a
MySQL account that may change tables – used once, never stored.

### Updates

An optional updater service (`NestSlate.Updater`, Windows service or systemd unit) checks GitHub Releases every six
hours. It installs only when the site administrator asks, only a package signed with the release key, after a backup of
files and database, and rolls back if the new version does not answer `/health` within two minutes.

## Family administrators

<img src="screenshots/en/admin-family-admins.png" alt="Family administrators with an invitation form" width="720">

Family administrators create families and invite their members. The site administrator invites them with a link or QR
code (and by e-mail when e-mail is set up) and can remove the role.

## E-mail

<img src="screenshots/en/admin-email.png" alt="E-mail settings" width="720">

E-mail is optional. Without it, every notification is in the app. With it, invitations can be e-mailed, members can
sign in with one-time codes, and administrators hear about new screens. The SMTP password is stored encrypted.

## Sources

<img src="screenshots/en/admin-sources.png" alt="Shared sources: MET contact, Entur client name, Min Renovasjon key and power support rates" width="720">

Settings shared by every family: the contact MET requires for weather, the client name Entur asks for, the key for
Min Renovasjon (stored encrypted, never shown again), and the rates for power support and Norgespris that power
widgets use.
