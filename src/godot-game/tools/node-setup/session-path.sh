#!/bin/sh
# SessionStart hook: put the repository's shared Node on PATH for this agent session.
# Claude Code: appends one export line to $CLAUDE_ENV_FILE. Codex (--codex): prints it as session context.
# Fail-open: any problem, including a KZ_SHARED_LOCAL that breaks the shared-root.sh rule, exits 0 and changes nothing.
mode=${1:-claude}
project=${CLAUDE_PROJECT_DIR:-.}
# Git for Windows is a native program: with MSYS_NO_PATHCONV set it cannot read an MSYS /c/... path.
if command -v cygpath >/dev/null 2>&1; then project=$(cygpath -m "$project"); fi
top=$(git -C "$project" rev-parse --show-toplevel 2>/dev/null) || exit 0
rule=$top/src/godot-game/tools/node-setup/shared-root.sh
[ -f "$rule" ] || exit 0
. "$rule"
# The shared resolution the hook launcher hook.sh also uses: the pinned version, KZ_SHARED_LOCAL or the main checkout.
kz_shared_node "$top" || exit 0
version=$kz_node_version
dir=$kz_node_dir
if command -v cygpath >/dev/null 2>&1; then dir=$(cygpath -u "$dir"); fi
quoted=$(printf '%s' "$dir" | sed "s/'/'\\\\''/g")
line="export PATH='$quoted':\"\$PATH\""
if [ "$mode" = --codex ]; then
  printf 'Shared Node %s for this repository. In each shell command run first: %s\n' "$version" "$line"
  exit 0
fi
[ -n "${CLAUDE_ENV_FILE:-}" ] || exit 0
grep -qxF "$line" "$CLAUDE_ENV_FILE" 2>/dev/null || printf '%s\n' "$line" >> "$CLAUDE_ENV_FILE"
exit 0
