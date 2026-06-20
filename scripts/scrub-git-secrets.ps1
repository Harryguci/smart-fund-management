# Scrub known secrets from git history (run on a BACKUP clone).
# Requires: pip install git-filter-repo
#
#   cd path\to\backup-clone
#   git filter-repo --replace-text scripts/git-filter-replacements.txt --force

Write-Host "WARNING: Rewrites git history. Use on a backup clone only." -ForegroundColor Yellow
$repoRoot = Split-Path -Parent $PSScriptRoot
$replacements = Join-Path $repoRoot "scripts\git-filter-replacements.txt"
if (-not (Test-Path $replacements)) {
    throw "Missing $replacements"
}
git filter-repo --replace-text $replacements --force
Write-Host "Done. Verify: git log -p -S 'sk-' --oneline | Select-Object -First 5"
