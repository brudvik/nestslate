#!/bin/bash
# Kun lokal utvikling (docker-compose.yml). Oppretter databasen og en utviklerbruker.
# På serveren kjøres migreringer med en egen DDL-bruker, og appbrukeren får bare DML (se docs/beslutninger.md).
set -euo pipefail
mysql -uroot -p"${MYSQL_ROOT_PASSWORD}" <<SQL
CREATE DATABASE IF NOT EXISTS nestslate CHARACTER SET utf8mb4 COLLATE utf8mb4_0900_ai_ci;
CREATE USER IF NOT EXISTS 'nestslate_app'@'%' IDENTIFIED BY '${NS_DB_APP_PASSWORD}';
GRANT SELECT, INSERT, UPDATE, DELETE, CREATE, ALTER, INDEX, DROP, REFERENCES, CREATE TEMPORARY TABLES, LOCK TABLES, CREATE VIEW, SHOW VIEW
  ON nestslate.* TO 'nestslate_app'@'%';
SQL
