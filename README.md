# Forja

SaaS multi-tenant para personal trainers — Fase 4.

Gerencie alunos, mensalidades, aniversariantes, biblioteca de exercícios, vídeos por tenant e treinos interativos com isolamento multi-tenant, autenticação JWT e portal do aluno (mapa muscular, treino do dia com timer, histórico e progressão de cargas).

## Stack

- **Backend:** .NET 10 Web API · Clean Architecture (`Forja.Domain`, `Forja.Application`, `Forja.Infrastructure`, `Forja.Api`) · EF Core 10 + PostgreSQL · xUnit
- **Frontend:** React + TypeScript + Vite + Tailwind CSS (pt-BR)
- **Deploy:** Docker Compose (PostgreSQL + API + Nginx) · Caddy com HTTPS automático em produção
- **CI:** GitHub Actions (build, testes, auditoria de pacotes e Trivy)

## Arquitetura

```
src/
  Forja.Domain/          Entidades e enums
  Forja.Application/     Casos de uso, DTOs, helpers
  Forja.Infrastructure/  EF Core, JWT, seed, tenancy
  Forja.Api/             Controllers HTTP + static /media
frontend/                App React (personal + portal do aluno)
scripts/                 Importação de vídeos e backup do banco
tests/Forja.Tests/       Isolamento multi-tenant, treinos, timezone, pagamentos
```

Multi-tenancy: entidades com `TenantId` + Global Query Filters via `ITenantContext` (claims JWT).  
Exercícios globais (`TenantId == null`) + customizados por tenant.  
Vídeos/status do catálogo global ficam em `TenantExerciseOverride` (por tenant) — um studio não altera a mídia dos outros.  
Datas de aniversário/atraso usam `Tenant.TimeZoneId` (padrão `America/Sao_Paulo`).

## Funcionalidades

### Fase 1
1. **Dashboard da Personal** — KPIs e aniversariantes com WhatsApp 1-clique
2. **Gestão de Alunos** — CRUD, busca, ativar/desativar, portal
3. **Controle de Pagamentos** — geração idempotente, marcar pago, lembrete WhatsApp

### Fase 2
4. **Biblioteca de Exercícios** — catálogo global + custom
5. **Montagem de Treinos** — planos com dias e exercícios atribuídos a alunos
6. **Área do Aluno** — mapa muscular interativo (Frente/Costas com Ombros e Panturrilhas), treino de hoje, séries e histórico

### Fase 3
7. **Vídeos dos Exercícios** — painel da personal com filtro por grupo/status, preview, upload MP4 e aprovação **por tenant**
8. **Playback do aluno** — `autoPlay muted loop playsInline controls` + badge Em revisão + Anatomia 3D
9. **Import em lote** — script `scripts/import-tenant-videos.sh` + volume `./media`

### Fase 4
10. **Timer de descanso** — presets, pausa e início automático ao registrar série
11. **Progressão e PRs** — evolução de carga, volume e 1RM estimado por exercício; resumo do aluno para a personal
12. **Branding e configurações** — nome da marca, cor, logo, WhatsApp, mensalidade padrão e fuso horário por tenant
13. **Convite por WhatsApp** — mensagem de acesso ao portal pronta para copiar
14. **Docker de produção** — `docker-compose.prod.yml` com Caddy e HTTPS automático
15. **Backup do banco** — `scripts/backup-db.sh` com retenção configurável
16. **CI** — `.github/workflows/ci.yml` em push na `main` e pull requests

## Credenciais demo (seed)

Disponíveis apenas quando `SEED_DEMO_DATA=true` (padrão em `appsettings.Development.json`).

| Perfil   | E-mail                 | Senha     |
|----------|------------------------|-----------|
| Personal | `laelia@forja.app`     | `Forja@123` |
| Aluno    | `ana.souza@email.com`  | `Aluno@123` |

Tenant seed: **Laélia Trindade Personal** (`TimeZoneId = America/Porto_Velho`)

No frontend, as credenciais demo só aparecem / pré-preenchem em modo Development (`import.meta.env.DEV`).

## Desenvolvimento local

### Pré-requisitos

- .NET 10 SDK
- Node.js 20+
- PostgreSQL 16 (ou use só o Compose)

### API

```bash
# subir só o Postgres
docker compose up -d postgres

export ConnectionStrings__Default="Host=localhost;Port=5432;Database=forja;Username=forja;Password=forja"
export Seed__DemoData=true
cd src/Forja.Api
dotnet run
# http://localhost:5080
# mídia: http://localhost:5080/media/...
```

Migrations e (se `Seed:DemoData=true`) seed rodam no startup. O catálogo global de exercícios é seedado independentemente do demo. Itens retirados do catálogo built-in são apagados no startup quando nenhum treino ou histórico os referencia; se já estiverem em uso, a linha permanece para não quebrar planos existentes, mas some da biblioteca.

### Frontend

```bash
cd frontend
npm install
npm run dev
# http://localhost:5173 (proxy /api e /media → :5080)
```

### Testes

```bash
dotnet test
cd frontend && npm run build
```

### Docker Compose (local)

```bash
cp .env.example .env
# Ajuste JWT_SECRET e POSTGRES_PASSWORD; use SEED_DEMO_DATA=true para carregar os dados demo
docker compose up -d --build
# http://localhost:8080
```

O Compose monta `./media` em `/app/media` na API para persistir uploads entre restarts. Nginx aceita uploads de até **100 MB** em `/api/`.

### Importar vídeos em lote (piloto)

Coloque arquivos nomeados pelo slug do exercício (pt-BR sem acento), por exemplo:

```
videos-pilot/
  agachamento-livre.mp4
  rosca-direta-halteres.mp4   # alias de rosca-direta-com-halteres
  supino-reto-halteres.mp4    # alias de supino-reto-com-halteres
```

```bash
chmod +x scripts/import-tenant-videos.sh
./scripts/import-tenant-videos.sh \
  --api http://localhost:5080 \
  --email laelia@forja.app \
  --password 'Forja@123' \
  --dir ./videos-pilot \
  --approve
```

Os arquivos ficam em `/media/tenants/<tenantSlug>/exercises/<exerciseSlug>.mp4` (apenas para aquele tenant).

## Deploy em Produção (VPS + Docker + HTTPS)

O `docker-compose.prod.yml` publica apenas o Caddy (portas 80 e 443). API, frontend e PostgreSQL ficam na rede interna.

1. Aponte o DNS do domínio (registro A/AAAA) para a VPS e libere as portas 80 e 443 no firewall.
2. Configure o ambiente:

```bash
cp .env.example .env
```

```dotenv
DOMAIN=app.seudominio.com.br   # sem https://
POSTGRES_PASSWORD=...          # gere com: openssl rand -hex 24
JWT_SECRET=...                 # gere com: openssl rand -hex 32
SEED_DEMO_DATA=false
```

3. Suba os serviços:

```bash
docker compose -f docker-compose.prod.yml up -d --build
curl https://app.seudominio.com.br/health
```

4. Crie a conta da personal em `https://app.seudominio.com.br/cadastro`.

Com um domínio real, o Caddy emite e renova o certificado e redireciona HTTP para HTTPS. Com `DOMAIN=localhost` ou vazio, ele serve HTTP puro na porta 80, útil para testar a stack em `http://localhost`.

- **CORS:** a origem `https://DOMAIN` já é liberada. Use `CORS_ORIGIN` só para uma origem adicional.
- **Senha do banco:** `POSTGRES_PASSWORD` só vale na criação do volume. Para trocá-la depois, use também `ALTER USER` no PostgreSQL.
- **Dados demo:** não ative `SEED_DEMO_DATA` em produção; as senhas demo são públicas.
- **Dev e produção na mesma pasta:** os dois arquivos compose usam o mesmo projeto e o mesmo volume `postgres_data`. Não os rode ao mesmo tempo.

Para atualizar, faça um backup e depois:

```bash
git pull
docker compose -f docker-compose.prod.yml up -d --build
```

As migrations rodam no startup da API.

## Backup do Banco

```bash
./scripts/backup-db.sh                      # grava em ./backups/
RETENTION_DAYS=30 ./scripts/backup-db.sh    # retenção padrão: 14 dias
```

O script roda o `pg_dump` dentro do serviço `postgres` de produção. Para usar um `pg_dump` local:

```bash
USE_DOCKER=0 POSTGRES_HOST=localhost POSTGRES_PASSWORD=senha ./scripts/backup-db.sh
```

Agendamento diário às 3h (cron):

```cron
0 3 * * * /opt/forja/scripts/backup-db.sh >> /var/log/forja-backup.log 2>&1
```

Restauração (**substitui os dados atuais**):

```bash
docker compose -f docker-compose.prod.yml stop api
gunzip -c backups/ARQUIVO.sql.gz | docker compose -f docker-compose.prod.yml exec -T postgres \
  sh -c 'psql -v ON_ERROR_STOP=1 --single-transaction -U "$POSTGRES_USER" -d "$POSTGRES_DB"'
docker compose -f docker-compose.prod.yml start api
```

O backup cobre só o banco. Copie também a pasta `./media` (vídeos e logos) e mantenha uma cópia de ambos fora da VPS.

## Variáveis de ambiente

| Variável | Descrição | Padrão |
|----------|-----------|--------|
| `DOMAIN` | Domínio público, sem `https://` (só `docker-compose.prod.yml`) | `localhost` |
| `POSTGRES_*` | Banco PostgreSQL | `forja` |
| `JWT_SECRET` | Segredo HMAC (≥32 chars) | — |
| `CORS_ORIGIN` | Origem do frontend | `http://localhost:8080` |
| `SEED_DEMO_DATA` | Seed do tenant/alunos/treino demo | `false` |
| `SEED_PERSONAL_EMAIL` / `PASSWORD` | Credenciais da personal demo | ver tabela |
| `SEED_STUDENT_PASSWORD` | Senha do aluno demo | `Aluno@123` |
| `API_PORT` / `WEB_PORT` | Portas publicadas (só `docker-compose.yml`) | `5080` / `8080` |

Volumes: `postgres_data` + bind mount `./media` (vídeos em `/app/media`). Em produção, `caddy_data` guarda os certificados.
