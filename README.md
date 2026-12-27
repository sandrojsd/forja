# Forja

SaaS multi-tenant para personal trainers — Fase 1.

Gerencie alunos, mensalidades e aniversariantes com isolamento por tenant, autenticação JWT e portal do aluno preparado para a Fase 2.

## Stack

- **Backend:** .NET 8 Web API · Clean Architecture (`Forja.Domain`, `Forja.Application`, `Forja.Infrastructure`, `Forja.Api`) · EF Core + PostgreSQL · xUnit
- **Frontend:** React + TypeScript + Vite + Tailwind CSS (pt-BR)
- **Deploy:** Docker Compose (PostgreSQL + API + Nginx)

## Arquitetura

```
src/
  Forja.Domain/          Entidades e enums
  Forja.Application/     Casos de uso, DTOs, helpers
  Forja.Infrastructure/  EF Core, JWT, seed, tenancy
  Forja.Api/             Controllers HTTP
frontend/                App React (personal + portal do aluno)
tests/Forja.Tests/       Isolamento multi-tenant, CRUD, pagamentos, aniversários
```

Multi-tenancy: entidades com `TenantId` + Global Query Filters via `ITenantContext` (claims JWT).

## Funcionalidades (Fase 1)

1. **Dashboard da Personal** — KPIs (alunos ativos, recebido / a receber / atrasado) e widget de aniversariantes com WhatsApp 1-clique
2. **Gestão de Alunos** — CRUD, busca, ativar/desativar, provisionar login do portal
3. **Controle de Pagamentos** — geração idempotente de mensalidades, marcar como pago, lembrete WhatsApp
4. **Área do Aluno** — layout com marca do tenant e placeholders: Mapa muscular, Treino de hoje, Histórico

## Credenciais demo (seed)

| Perfil   | E-mail                 | Senha     |
|----------|------------------------|-----------|
| Personal | `laelia@forja.app`     | `Forja@123` |
| Aluno    | `ana.souza@email.com`  | `Aluno@123` |

Tenant seed: **Laélia Trindade Personal**

## Desenvolvimento local

### Pré-requisitos

- .NET 8 SDK
- Node.js 20+
- PostgreSQL 16 (ou use só o Compose)

### API

```bash
# subir só o Postgres
docker compose up -d postgres

export ConnectionStrings__Default="Host=localhost;Port=5432;Database=forja;Username=forja;Password=forja"
cd src/Forja.Api
dotnet run
# http://localhost:5080
```

Em Development, migrations e seed rodam no startup.

### Frontend

```bash
cd frontend
npm install
npm run dev
# http://localhost:5173 (proxy /api → :5080)
```

### Testes

```bash
dotnet test
cd frontend && npm run build
```

## Deploy na VPS (Docker Compose)

```bash
git clone https://github.com/sandrojsd/forja.git
cd forja
cp .env.example .env
# edite JWT_SECRET, POSTGRES_PASSWORD, CORS_ORIGIN, etc.

docker compose up -d --build
```

Serviços:

| Serviço  | Porta padrão | Descrição              |
|----------|--------------|------------------------|
| `web`    | 8080         | Frontend (Nginx)       |
| `api`    | 5080         | API .NET               |
| `postgres` | 5432       | Banco (volume persistente) |

Volumes:

- `postgres_data` — dados do PostgreSQL
- `media_data` — reservado para vídeos de exercícios (Fase 3)

Healthcheck da API: `GET /health`

Após o primeiro boot com seed, abra `http://SEU_IP:8080` e entre com as credenciais demo (ou cadastre um novo tenant em **Criar conta de personal**).

## API principal

| Método | Rota | Descrição |
|--------|------|-----------|
| POST | `/api/auth/register-tenant` | Cadastro de personal + tenant |
| POST | `/api/auth/login` | Login |
| GET | `/api/auth/me` | Usuário autenticado |
| GET | `/api/dashboard/summary` | KPIs |
| GET | `/api/dashboard/birthdays` | Aniversariantes |
| CRUD | `/api/students` | Alunos |
| POST | `/api/students/{id}/portal-login` | Credenciais do portal |
| GET/POST | `/api/payments` | Listagem / gerar / marcar pago |

## Próximas fases

- **Fase 2:** mapa muscular, treino do dia e histórico no portal do aluno
- **Fase 3:** mídia de exercícios (volume `media` já provisionado)

## Licença

Uso privado / projeto do repositório `sandrojsd/forja`.
