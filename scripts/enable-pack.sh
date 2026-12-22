#!/usr/bin/env bash
set -euo pipefail

SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
PROJECT_ROOT="$(cd "$SCRIPT_DIR/.." && pwd)"
PACKS_DIR="$PROJECT_ROOT/skill-packs"
TARGET_DIR="$PROJECT_ROOT/.agents/skills"

usage() {
  echo "Usage: ./scripts/enable-pack.sh [--list | --disable] <pack-name> [pack-name...]"
  echo ""
  echo "Available packs:"
  for d in "$PACKS_DIR"/*; do
    [ -d "$d" ] || continue
    name="$(basename "$d")"
    skills="$(ls -1 "$d" | tr '\n' ' ')"
    echo "  - $name: $skills"
  done
}

if [ $# -eq 0 ] || [ "$1" = "--list" ] || [ "$1" = "-h" ] || [ "$1" = "--help" ]; then
  usage
  exit 0
fi

MODE="enable"
if [ "$1" = "--disable" ]; then
  MODE="disable"
  shift
fi

mkdir -p "$TARGET_DIR"

for pack in "$@"; do
  pack_path="$PACKS_DIR/$pack"
  if [ ! -d "$pack_path" ]; then
    echo "ERROR: Pack '$pack' not found in $PACKS_DIR" >&2
    exit 1
  fi
  for skill_dir in "$pack_path"/*; do
    [ -d "$skill_dir" ] || continue
    skill_name="$(basename "$skill_dir")"
    if [ "$MODE" = "enable" ]; then
      rm -rf "$TARGET_DIR/$skill_name"
      cp -r "$skill_dir" "$TARGET_DIR/$skill_name"
      echo "ENABLED:  $pack/$skill_name -> .agents/skills/$skill_name"
    else
      rm -rf "$TARGET_DIR/$skill_name"
      echo "DISABLED: .agents/skills/$skill_name"
    fi
  done
done
