#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
TEMPLATE_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"

if [ $# -lt 1 ] || [ "$1" = "-h" ] || [ "$1" = "--help" ]; then
  echo "Usage: ./scripts/new-project.sh <target-dir> [--packs pack1,pack2,...] [--no-git]"
  echo ""
  echo "Example (Vue.js + ASP.NET Core + PostgreSQL + Production Deploy):"
  echo "  ./scripts/new-project.sh ../todo-app --packs dotnet-aspnet,vue-frontend,db-postgres,deploy-prod"
  echo ""
  echo "Example (Using Firebase instead of PostgreSQL):"
  echo "  ./scripts/new-project.sh ../todo-app --packs dotnet-aspnet,vue-frontend,db-firebase,deploy-prod"
  exit 0
fi

TARGET_DIR="$1"
shift
PACKS=""
INIT_GIT=1

while [ $# -gt 0 ]; do
  case "$1" in
    --packs)
      PACKS="${2:-}"
      shift 2
      ;;
    --no-git)
      INIT_GIT=0
      shift
      ;;
    *)
      echo "ERROR: Unknown option '$1'" >&2
      exit 1
      ;;
  esac
done

if [ -e "$TARGET_DIR" ] && [ "$(ls -A "$TARGET_DIR" 2>/dev/null || true)" != "" ]; then
  echo "ERROR: Target directory '$TARGET_DIR' already exists and is not empty." >&2
  exit 1
fi

mkdir -p "$TARGET_DIR"
cp -r "$TEMPLATE_ROOT/.agents" "$TARGET_DIR/.agents"
cp -r "$TEMPLATE_ROOT/docs" "$TARGET_DIR/docs"
cp -r "$TEMPLATE_ROOT/skill-packs" "$TARGET_DIR/skill-packs"
cp -r "$TEMPLATE_ROOT/scripts" "$TARGET_DIR/scripts"
cp "$TEMPLATE_ROOT/AGENTS.md" "$TARGET_DIR/AGENTS.md"
cp "$TEMPLATE_ROOT/.gitignore" "$TARGET_DIR/.gitignore"
cp "$TEMPLATE_ROOT/README.md" "$TARGET_DIR/README.md"

chmod +x "$TARGET_DIR/scripts/"*.sh

if [ -n "$PACKS" ]; then
  IFS=',' read -r -a PACK_ARRAY <<< "$PACKS"
  "$TARGET_DIR/scripts/enable-pack.sh" "${PACK_ARRAY[@]}"
fi

if [ "$INIT_GIT" -eq 1 ]; then
  git -C "$TARGET_DIR" init -b main >/dev/null
  echo "Initialized git repository in $TARGET_DIR"
fi

echo ""
echo "Done! New project bootstrapped at: $TARGET_DIR"
echo "Active skills in .agents/skills/: $(ls -1 "$TARGET_DIR/.agents/skills" | wc -l)"
echo "Next: open $TARGET_DIR in your editor and update AGENTS.md with your project details."
