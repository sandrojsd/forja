# Forja

SaaS multi-tenant para personal trainers — Fase 3.

Gerencie alunos, mensalidades, aniversariantes, biblioteca de exercícios, vídeos por tenant e treinos interativos com isolamento multi-tenant, autenticação JWT e portal do aluno (mapa muscular, treino do dia e histórico).

## Stack

- **Backend:** .NET 10 Web API · Clean Architecture (`Forja.Domain`, `Forja.Application`, `Forja.Infrastructure`, `Forja.Api`) · EF Core 10 + PostgreSQL · xUnit
- **Frontend:** React + TypeScript + Vite + Tailwind CSS (pt-BR)
- **Deploy:** Docker Compose (PostgreSQL + API + Nginx)

## Arquitetura

```
src/
  Forja.Domain/          Entidades e enums
  Forja.Application/     Casos de uso, DTOs, helpers
  Forja.Infrastructure/  EF Core, JWT, seed, tenancy
  Forja.Api/             Controllers HTTP + static /media
frontend/                App React (personal + portal do aluno)
scripts/                 Helpers de importação (vídeos)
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

Migrations e (se `Seed:DemoData=true`) seed rodam no startup. O catálogo global de exercícios é seedado independentemente do demo.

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

### Docker Compose (VPS / self-host)

```bash
cp .env.example .env
# Ajuste JWT_SECRET, POSTGRES_PASSWORD e SEED_DEMO_DATA=true só no primeiro boot
docker compose up -d --build
# http://localhost:8080
```

O Compose monta `./media` em `/app/media` na API para persistir uploads entre restarts. Nginx aceita uploads de até **100 MB** em `/api/`.

### Importar vídeos em lote (piloto)

Coloque arquivos nomeados pelo slug do exercício (pt-BR sem acento), por exemplo:

```
videos-pilot/
  agachamento-livre.mp4
  rosca-direta-com-barra.mp4
  supino-reto-com-barra.mp4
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

## Variáveis de ambiente

| Variável | Descrição | Padrão |
|----------|-----------|--------|
| `POSTGRES_*` | Banco PostgreSQL | `forja` |
| `JWT_SECRET` | Segredo HMAC (≥32 chars) | — |
| `CORS_ORIGIN` | Origem do frontend | `http://localhost:8080` |
| `SEED_DEMO_DATA` | Seed do tenant/alunos/treino demo | `false` |
| `SEED_PERSONAL_EMAIL` / `PASSWORD` | Credenciais da personal demo | ver tabela |
| `SEED_STUDENT_PASSWORD` | Senha do aluno demo | `Aluno@123` |
| `API_PORT` / `WEB_PORT` | Portas publicadas | `5080` / `8080` |

Volumes: `postgres_data` + bind mount `./media` (vídeos em `/app/media`).
