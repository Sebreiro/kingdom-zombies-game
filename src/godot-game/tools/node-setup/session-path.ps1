# Codex SessionStart hook on Windows: prints the shared Node folder as session context.
# Fail-open: any problem, including a KZ_SHARED_LOCAL that breaks the shared-root.ps1 rule, exits 0 and prints nothing.
$ErrorActionPreference = 'SilentlyContinue'
try {
  $top = git rev-parse --show-toplevel 2>$null
  if (-not $top) { exit 0 }
  . (Join-Path $PSScriptRoot 'shared-root.ps1')
  # The shared resolution node-path.ps1 also uses: the pinned version, KZ_SHARED_LOCAL or the main checkout.
  $node = Get-KzSharedNode $top
  if (-not $node) { exit 0 }
  $dir = Split-Path -Parent $node
  $version = (Split-Path -Leaf $dir) -replace '^node-v(.*)-win-x64$', '$1'
  Write-Output "Shared Node $version for this repository. In each PowerShell command run first: `$env:Path = '$($dir.Replace("'", "''"))' + [IO.Path]::PathSeparator + `$env:Path"
} catch { exit 0 }
exit 0
