#!/usr/bin/env sh
set -eu

git config core.hooksPath .githooks
chmod +x .githooks/commit-msg .githooks/pre-commit

echo "Git hooks configured via core.hooksPath=.githooks"
echo "Run 'dotnet restore' to restore packages."
