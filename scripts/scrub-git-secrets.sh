#!/usr/bin/env bash
# Scrub secrets from git history before open-sourcing.
# Run on a BACKUP clone only. Requires: pip install git-filter-repo
#
# 1. Create scripts/git-filter-replacements.txt with literal:old==>REDACTED lines
# 2. git filter-repo --replace-text scripts/git-filter-replacements.txt --force
# 3. Re-add origin and force-push after team approval

set -euo pipefail

if ! command -v git-filter-repo &>/dev/null; then
  echo "Install git-filter-repo: pip install git-filter-repo"
  exit 1
fi

REPLACEMENTS="${1:-scripts/git-filter-replacements.txt}"
if [[ ! -s "$REPLACEMENTS" ]]; then
  echo "Create $REPLACEMENTS with literal:old==>new lines first."
  exit 1
fi

echo "WARNING: This rewrites git history."
read -r -p "Continue? [y/N] " confirm
[[ "$confirm" == [yY] ]] || exit 1

git filter-repo --replace-text "$REPLACEMENTS" --force
echo "Done. Re-add remote: git remote add origin <url>"
