#!/usr/bin/env bash
set -euo pipefail

skriptordner=$(cd "$(dirname "$0")" && pwd)
version=$(bash "$skriptordner/veroeffentlichen.sh" version "v$2")
cd "$1"
liste=$(mktemp .SHA256SUMS.XXXXXXXX)
trap 'rm -f -- "$liste"' EXIT
sha256sum -- "kanbanE-$version-linux-x64.tar.gz" "kanbanE-$version-win-x64.zip" > "$liste"
mv -- "$liste" SHA256SUMS.txt
