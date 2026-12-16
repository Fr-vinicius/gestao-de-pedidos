#!/bin/sh
# Cria os três usuários do banco na primeira subida do volume.
# - pedidos_owner:  dono das tabelas, usado só pelas migrations.
# - pedidos_app:    API e worker; não é dono de nada e não tem BYPASSRLS, então o RLS vale para ele.
# - pedidos_outbox: publicador do outbox.
# Os nomes são fixos porque os GRANTs ficam nas migrations e precisam conhecê-los. Só as senhas vêm do ambiente.
# Nada mora em public: as migrations criam um schema por contexto e dão os GRANTs.
set -eu

psql -v ON_ERROR_STOP=1 \
  --username "$POSTGRES_USER" --dbname "$POSTGRES_DB" \
  -v owner_senha="$POSTGRES_OWNER_PASSWORD" \
  -v app_senha="$POSTGRES_APP_PASSWORD" \
  -v outbox_senha="$POSTGRES_OUTBOX_PASSWORD" \
  -v banco="$POSTGRES_DB" <<'SQL'
CREATE ROLE pedidos_owner LOGIN PASSWORD :'owner_senha' NOSUPERUSER NOCREATEDB NOCREATEROLE;
CREATE ROLE pedidos_app LOGIN PASSWORD :'app_senha' NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;
CREATE ROLE pedidos_outbox LOGIN PASSWORD :'outbox_senha' NOSUPERUSER NOCREATEDB NOCREATEROLE NOBYPASSRLS;

ALTER DATABASE :"banco" OWNER TO pedidos_owner;

-- O dono do banco herdaria o public. Com o schema no nome do superusuário e sem permissão para
-- ninguém, qualquer tentativa de criar algo ali falha na hora, inclusive numa migration.
ALTER SCHEMA public OWNER TO CURRENT_USER;
REVOKE ALL ON SCHEMA public FROM PUBLIC;
SQL
