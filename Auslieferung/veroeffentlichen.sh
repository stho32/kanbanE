#!/usr/bin/env bash
set -euo pipefail
export LC_ALL=C

version_aus_tag() {
    local tag=$1
    local muster='^v(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)\.(0|[1-9][0-9]*)$'
    if [[ ! $tag =~ $muster ]]; then
        printf 'Ungültiger Tag [%s]; erwartet: v<major>.<minor>.<patch>\n' "$tag" >&2
        return 2
    fi
    printf '%s\n' "${tag#v}"
}

if [[ $# == 2 && $1 == version ]]; then
    version_aus_tag "$2"
    exit
fi

if [[ $# != 3 ]]; then
    echo 'Aufruf: veroeffentlichen.sh <linux-x64|win-x64> <tag> <ziel>' >&2
    exit 2
fi

version=$(version_aus_tag "$2")
echo 'Paketbau noch nicht eingerichtet.' >&2
exit 2
