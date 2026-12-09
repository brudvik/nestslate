#!/bin/bash
# Local development only (docker-compose.yml). Creates the database and a developer account.
# On the server, migrations run with a separate DDL account and the app account gets DML only (see docs/beslutninger.md).
set -euo pipefail
mysql -uroot -p"${MYSQL_ROOT_PASSWORD}" <<SQL
CREATE DATABASE IF NOT EXISTS nestslate CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
CREATE USER IF NOT EXISTS 'nestslate_app'@'%' IDENTIFIED BY '${NS_DB_APP_PASSWORD}';
GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, ALTER, INDEX, DROP, REFERENCES, CREATE TEMPORARY TABLES, LOCK TABLES, CREATE VIEW, SHOW VIEW
  ON nestslate.* TO 'nestslate_app'@'%';
SQL
