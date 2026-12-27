#!/usr/bin/env bash
# Importa MP4s de uma pasta para o tenant autenticado via API Forja.
#
# Uso:
#   ./scripts/import-tenant-videos.sh \
#     --api http://localhost:5080 \
#     --email laelia@forja.app \
#     --password 'Forja@123' \
#     --dir ./videos-pilot \
#     [--approve]
#
# Arquivos esperados: <exercise-slug>.mp4
# Ex.: agachamento-livre.mp4, rosca-direta-com-barra.mp4, supino-reto-com-barra.mp4
# Aliases aceitos: rosca-direta-halteres.mp4 → rosca-direta-com-halteres
#                  supino-reto-halteres.mp4  → supino-reto-com-halteres
set -euo pipefail

API="http://localhost:5080"
EMAIL=""
PASSWORD=""
DIR=""
APPROVE="false"

usage() {
  cat <<'EOF'
Uso:
  ./scripts/import-tenant-videos.sh --email EMAIL --password SENHA --dir PASTA [--api URL] [--approve]
EOF
  exit 1
}

while [[ $# -gt 0 ]]; do
  case "$1" in
    --api) API="$2"; shift 2 ;;
    --email) EMAIL="$2"; shift 2 ;;
    --password) PASSWORD="$2"; shift 2 ;;
    --dir) DIR="$2"; shift 2 ;;
    --approve) APPROVE="true"; shift ;;
    -h|--help) usage ;;
    *) echo "Argumento desconhecido: $1"; usage ;;
  esac
done

if [[ -z "$EMAIL" || -z "$PASSWORD" || -z "$DIR" ]]; then
  echo "Informe --email, --password e --dir."
  usage
fi

if [[ ! -d "$DIR" ]]; then
  echo "Pasta não encontrada: $DIR"
  exit 1
fi

if ! command -v curl >/dev/null || ! command -v python3 >/dev/null; then
  echo "Precisa de curl e python3."
  exit 1
fi

TMP="$(mktemp -d)"
trap 'rm -rf "$TMP"' EXIT

echo "Autenticando em $API …"
curl -fsS -X POST "$API/api/auth/login" \
  -H 'Content-Type: application/json' \
  -d "{\"email\":\"$EMAIL\",\"password\":\"$PASSWORD\"}" \
  > "$TMP/login.json"

TOKEN=$(python3 -c 'import json; print(json.load(open("'"$TMP"'/login.json"))["token"])')

echo "Listando exercícios…"
curl -fsS "$API/api/exercises" -H "Authorization: Bearer $TOKEN" > "$TMP/exercises.json"

python3 <<PY
import json, re, subprocess, sys, unicodedata
from pathlib import Path

api = ${API@Q}
token = ${TOKEN@Q}
video_dir = Path(${DIR@Q})
approve = ${APPROVE@Q} == "true"
exercises = json.load(open("${TMP}/exercises.json"))

def slugify(value: str) -> str:
    value = unicodedata.normalize("NFD", value)
    value = "".join(ch for ch in value if unicodedata.category(ch) != "Mn")
    value = value.lower()
    value = re.sub(r"[^a-z0-9]+", "-", value).strip("-")
    return value or "item"

by_slug = {slugify(e["name"]): e for e in exercises}

# Aliases comuns dos arquivos piloto (Downloads/forja-videos) → slug canônico do catálogo.
SLUG_ALIASES = {
    "rosca-direta-halteres": "rosca-direta-com-halteres",
    "rosca-direta-haltere": "rosca-direta-com-halteres",
    "supino-reto-halteres": "supino-reto-com-halteres",
    "supino-reto-haltere": "supino-reto-com-halteres",
}

# Fallback genérico: ignora conectivos ("com", "de", "no") quando não há ambiguidade.
def loose(slug: str) -> str:
    return "-".join(p for p in slug.split("-") if p not in {"com", "de", "no", "na"})

by_loose = {}
for key, item in by_slug.items():
    by_loose.setdefault(loose(key), []).append(item)

def resolve(slug: str):
    canonical = SLUG_ALIASES.get(slug, slug)
    found = by_slug.get(slug) or by_slug.get(canonical)
    if found:
        return found
    candidates = by_loose.get(loose(slug), [])
    return candidates[0] if len(candidates) == 1 else None

files = []
seen = set()
for path in sorted(video_dir.glob("*.mp4")) + sorted(video_dir.glob("*.MP4")):
    key = str(path).lower()
    if key in seen:
        continue
    seen.add(key)
    files.append(path)

if not files:
    print(f"Nenhum .mp4 em {video_dir}")
    sys.exit(1)

ok = 0
for path in files:
    slug = slugify(path.stem)
    exercise = resolve(slug) or by_slug.get(path.stem.lower())
    if not exercise:
        print(f"SKIP  {path.name} — exercício não encontrado (slug={slug})")
        continue

    print(f"UPLOAD {path.name} → {exercise['name']} ({exercise['id']})")
    subprocess.check_call([
        "curl", "-fsS", "-X", "POST",
        f"{api}/api/exercises/{exercise['id']}/upload-video",
        "-H", f"Authorization: Bearer {token}",
        "-F", f"file=@{path};type=video/mp4",
    ])

    if approve:
        detail = subprocess.check_output([
            "curl", "-fsS", f"{api}/api/exercises/{exercise['id']}",
            "-H", f"Authorization: Bearer {token}",
        ], text=True)
        current = json.loads(detail)
        payload = json.dumps({
            "videoUrl": current.get("videoUrl"),
            "videoStatus": "Approved",
            "thumbnailUrl": current.get("thumbnailUrl"),
        })
        subprocess.check_call([
            "curl", "-fsS", "-X", "PUT",
            f"{api}/api/exercises/{exercise['id']}/video",
            "-H", f"Authorization: Bearer {token}",
            "-H", "Content-Type: application/json",
            "-d", payload,
        ])
        print("  ✓ aprovado")
    ok += 1

print(f"Concluído: {ok}/{len(files)} arquivos processados.")
PY
