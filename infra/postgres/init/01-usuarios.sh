#!/bin/sh
# Cria os três usuários do banco na primeira subida do volume.
# - owner:  dono das tabelas, usado só pelas migrations.
# - app:    API e worker; não é dono de nada e não tem BYPASSRLS, então o RLS vale para ele.
# - outbox: publicador do outbox.
# Nada mora em public: as migrations criam um schema por contexto e dão os GRANTs.
set -eu

psql -v ON_ERROR_STOP=1 \
  --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
  -v owner="$POSTGRES_OWNER_USER" -v owner_senha="$POSTGRES_OWNER_PASSWORD" \
  -v app="$POSTGRES_APP_USER" -v app_senha="$POSTGRES_APP_PASSWORD" \
  -v outbox="$POSTGRES_OUTBOX_USER" -v outbox_senha="$POSTGRES_OUTBOX_PASSWORD" \
  -v banco="$POSTGRES_DB" <<'SQL'
CREATE ROLE :"owner" LOGIN PASSWORD :'owner_senha' NOSUPERUSER NOCREATEDB NOCREATEROLE;
CREATE ROLE :"app" LOGIN PASSWORD :'app_senha' NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
CREATE ROLE :"outbox" LOGIN PASSWORD :'outbox_senha' NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;

ALTER DATABASE :"banco" OWNER TO :"owner";

-- O dono do banco herdaria o public. Com o schema no nome do superusuário e sem permissão para
-- ninguém, qualquer tentativa de criar algo ali falha na hora, inclusive numa migration.
ALTER SCHEMA public OWNER TO CURRENT_USER;
REVOKE ALL ON SCHEMA public FROM PUBLIC;
SQL
