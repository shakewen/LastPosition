$ErrorActionPreference = 'Stop'

$skillPath = Join-Path $PSScriptRoot '..\SKILL.md'
$content = Get-Content -LiteralPath $skillPath -Raw -Encoding UTF8
$required = @(
    'name: lastposition-architecture-gate',
    'Use when',
    'LastPosition.Domain',
    'LastPosition.Application',
    'LastPosition.Runtime',
    'LastPosition.Presentation',
    'LastPosition.Bootstrap',
    'FindObjectOfType',
    'Resources.Load',
    'AddComponent',
    'TDD',
    'MCP',
    'D-031'
)

$missing = $required | Where-Object { $content -notmatch [regex]::Escape($_) }
if ($content -match 'TODO' -or $missing.Count -gt 0) {
    throw "Invalid skill. Missing: $($missing -join ', ')"
}

Write-Output 'lastposition-architecture-gate validation passed'
