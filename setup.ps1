$ErrorActionPreference = 'Stop'

git config core.hooksPath .githooks

Write-Host "Git hooks configured via core.hooksPath=.githooks"
Write-Host "Run 'dotnet restore' to restore packages."
