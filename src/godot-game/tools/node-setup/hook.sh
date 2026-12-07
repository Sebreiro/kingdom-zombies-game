#!/bin/sh
# Agent hook launcher: runs one hook script on the repository's shared Node. Hook processes do not get the session
# PATH that session-path.sh writes, so every tracked hook command goes through this file:
#   sh "$CLAUDE_PROJECT_DIR"/src/godot-game/tools/node-setup/hook.sh "$CLAUDE_PROJECT_DIR"/.claude/hooks/<file> [args...]
# Node: the shared Node (kz_shared_node in shared-root.sh, the rule session-path.sh uses), else an absolute node on
# PATH. Without one, or without a supported hook file, it prints one hint on stderr and exits 1: Claude Code shows
# that hint as a hook error and does not block the tool call (only exit 2 blocks). .js, .cjs and .mjs hooks run on that
# Node; .sh hooks run with bash (or sh) with the Node folder first on PATH. exec keeps stdin, stdout and the hook's exit
# status, so a blocking exit 2 still blocks. It never writes a file.
hook=${1:-}
[ $# -eq 0 ] || shift
name=${hook##*/}
name=${name##*\\}
if [ -z "$hook" ] || [ ! -f "$hook" ]; then
  echo "hook.sh: no hook file ${hook:-(none given)}" >&2
  exit 1
fi
case $name in
  *.js|*.cjs|*.mjs|*.sh) ;;
  *) echo "hook.sh: unsupported hook type $name" >&2; exit 1 ;;
esac

# The checkout is this file's path without its tracked suffix, found without git. kz_shared_node below still runs git
# (plus uname, sed and cygpath) on every call to find the shared root.
self=$0
cygpath=
if command -v cygpath >/dev/null 2>&1; then cygpath=1; self=$(cygpath -m "$self"); fi
case $self in
  */src/godot-game/tools/node-setup/hook.sh) top=${self%/src/godot-game/tools/node-setup/hook.sh} ;;
  src/godot-game/tools/node-setup/hook.sh) top=. ;;
  *) top=$(cd "$(dirname "$self")/../../../.." 2>/dev/null && pwd) || top=
     if [ -n "$cygpath" ] && [ -n "$top" ]; then top=$(cygpath -m "$top"); fi ;;
esac

node=
rule=$top/src/godot-game/tools/node-setup/shared-root.sh
if [ -n "$top" ] && [ -f "$rule" ] && . "$rule" && kz_shared_node "$top"; then
  dir=$kz_node_dir
  if [ -n "$cygpath" ]; then dir=$(cygpath -u "$dir"); fi
  PATH=$dir:$PATH
  export PATH
  node=$dir/$kz_node_exe
else
  found=$(command -v node 2>/dev/null)
  case $found in
    /*|[A-Za-z]:[\\/]*) node=$found ;;
  esac
fi
if [ -z "$node" ]; then
  echo "hook.sh: no Node for $name; install the shared Node: sh src/godot-game/tools/node-setup/setup.sh (docs/workflow/setup.md)" >&2
  exit 1
fi

case $name in
  *.sh)
    if command -v bash >/dev/null 2>&1; then exec bash "$hook" "$@"; fi
    exec sh "$hook" "$@" ;;
  *) exec "$node" "$hook" "$@" ;;
esac
