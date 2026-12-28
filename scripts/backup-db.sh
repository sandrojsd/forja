#!/usr/bin/env bash
# Gera um backup compactado do PostgreSQL da Forja e remove backups antigos.
#
# Uso (produção, via Docker Compose):
#   ./scripts/backup-db.sh
#
# Uso (pg_dump local, sem Docker):
#   USE_DOCKER=0 POSTGRES_HOST=localhost POSTGRES_PASSWORD=senha ./scripts/backup-db.sh
#
# Saída: ./backups/<banco>_AAAAMMDD_HHMMSS.sql.gz (horário UTC)
#
# Variáveis de ambiente:
#   USE_DOCKER           1 = pg_dump dentro do serviço postgres (padrão); 0 = pg_dump local
#   BACKUP_COMPOSE_FILE  Arquivo compose usado com USE_DOCKER=1 (padrão: docker-compose.prod.yml)
#   BACKUP_DIR           Pasta de destino (padrão: ./backups na raiz do repositório)
#   RETENTION_DAYS       Dias de retenção, mínimo 1 (padrão: 14)
#
# Apenas com USE_DOCKER=0 (com Docker, usa as credenciais do próprio container):
#   POSTGRES_HOST        (padrão: localhost)
#   POSTGRES_PORT        (padrão: 5432)
#   POSTGRES_DB          (padrão: forja)
#   POSTGRES_USER        (padrão: forja)
#   POSTGRES_PASSWORD    Senha; se vazia, o pg_dump usa ~/.pgpass
#
# Cron diário às 3h:
#   0 3 * * * /opt/forja/scripts/backup-db.sh >> /var/log/forja-backup.log 2>&1
#
# Restauração (SUBSTITUI os dados atuais; pare a API antes):
#   gunzip -c backups/ARQUIVO.sql.gz | docker compose -f docker-compose.prod.yml exec -T postgres \
#     sh -c 'psql -v ON_ERROR_STOP=1 --single-transaction -U "$POSTGRES_USER" -d "$POSTGRES_DB"'
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"

USE_DOCKER="${USE_DOCKER:-1}"
BACKUP_COMPOSE_FILE="${BACKUP_COMPOSE_FILE:-$ROOT_DIR/docker-compose.prod.yml}"
BACKUP_DIR="${BACKUP_DIR:-$ROOT_DIR/backups}"
RETENTION_DAYS="${RETENTION_DAYS:-14}"

if [[ ! "$RETENTION_DAYS" =~ ^[1-9][0-9]*$ ]]; then
  echo "RETENTION_DAYS deve ser um inteiro maior que zero (recebido: $RETENTION_DAYS)." >&2
  exit 1
fi

DUMP_ARGS=(--clean --if-exists --no-owner --no-privileges)

if [[ "$USE_DOCKER" == "1" ]]; then
  COMPOSE=(docker compose -f "$BACKUP_COMPOSE_FILE")
  if [[ -z "$("${COMPOSE[@]}" ps --status running -q postgres)" ]]; then
    echo "O serviço postgres não está em execução ($BACKUP_COMPOSE_FILE)." >&2
    echo "Suba o compose ou use USE_DOCKER=0 com POSTGRES_HOST etc." >&2
    exit 1
  fi
  DB_NAME="$("${COMPOSE[@]}" exec -T postgres printenv POSTGRES_DB </dev/null)"
else
  if ! command -v pg_dump >/dev/null; then
    echo "pg_dump não encontrado. Instale o postgresql-client ou use USE_DOCKER=1." >&2
    exit 1
  fi
  DB_NAME="${POSTGRES_DB:-forja}"
fi

dump() {
  if [[ "$USE_DOCKER" == "1" ]]; then
    "${COMPOSE[@]}" exec -T postgres \
      sh -c 'exec pg_dump -U "$POSTGRES_USER" -d "$POSTGRES_DB" "$@"' sh "${DUMP_ARGS[@]}" </dev/null
  else
    if [[ -n "${POSTGRES_PASSWORD:-}" ]]; then
      export PGPASSWORD="$POSTGRES_PASSWORD"
    fi
    pg_dump -h "${POSTGRES_HOST:-localhost}" -p "${POSTGRES_PORT:-5432}" \
      -U "${POSTGRES_USER:-forja}" -d "$DB_NAME" --no-password "${DUMP_ARGS[@]}"
  fi
}

# Os dumps contêm dados pessoais dos alunos: acesso só para o dono do arquivo.
umask 077
mkdir -p "$BACKUP_DIR"

FILE="$BACKUP_DIR/${DB_NAME}_$(date -u +%Y%m%d_%H%M%S).sql.gz"
PARTIAL="$FILE.partial"
trap 'rm -f "$PARTIAL"' EXIT

# Só recebe o nome final se o dump terminar sem erro.
echo "Gerando backup de $DB_NAME…"
dump | gzip > "$PARTIAL"
mv "$PARTIAL" "$FILE"
echo "Backup salvo: $FILE ($(du -h "$FILE" | cut -f1))"

echo "Removendo backups com mais de $RETENTION_DAYS dias…"
find "$BACKUP_DIR" -maxdepth 1 -type f -name "${DB_NAME}_*.sql.gz" \
  -mmin "+$((RETENTION_DAYS * 1440))" -print -delete
