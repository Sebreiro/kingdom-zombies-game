# Prints the repository's shared node.exe for the Codex hook .codex/hooks/gsd-check-update.cmd, or nothing.
# The checkout is four folders above this script; the resolution is Get-KzSharedNode in shared-root.ps1, the rule the
# session hooks and the hook launcher hook.sh use. It never writes anything and always exits 0.
$ErrorActionPreference = 'SilentlyContinue'
try {
  . (Join-Path $PSScriptRoot 'shared-root.ps1')
  $top = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../../..')).ProviderPath
  $node = Get-KzSharedNode $top
  if ($node) { Write-Output $node }
} catch {}
exit 0
