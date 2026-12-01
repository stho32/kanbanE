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
rid=$1
case $rid in
    linux-x64) endung='' ;;
    win-x64) endung='.exe' ;;
    *) printf 'Nicht unterstützte Plattform [%s]\n' "$rid" >&2; exit 2 ;;
esac

repo=$(cd "$(dirname "$0")/.." && pwd)
mkdir -p -- "$3"
ziel=$(cd "$3" && pwd)
paket="kanbanE-$version-$rid"
if [[ -e $ziel/$paket || -e $ziel/$paket.tar.gz || -e $ziel/$paket.zip ]]; then
    printf 'Paket [%s] liegt bereits im Ziel. Bitte ein neues Ziel verwenden.\n' "$paket" >&2
    exit 2
fi
arbeit=$(mktemp -d "$ziel/.veroeffentlichen.XXXXXXXX")
trap 'rm -rf -- "$arbeit"' EXIT

dotnet publish "$repo/Source/KanbanE.Web" -c Release -r "$rid" --self-contained true \
    --artifacts-path "${KANBANE_BUILD_ZIEL:-$arbeit/build}" -m:"${KANBANE_MSBUILD_MAXCPU:-2}" \
    -o "$arbeit/publish" -p:Version="$version" -p:PublishSingleFile=true \
    -p:IncludeNativeLibrariesForSelfExtract=true -p:PublishTrimmed=false \
    -p:EnableCompressionInSingleFile=false -p:InvariantGlobalization=false

mkdir -- "$arbeit/$paket"
mv -- "$arbeit/publish/KanbanE.Web$endung" "$arbeit/$paket/kanbanE$endung"
cp -- "$repo/Auslieferung/kanbanE.beispiel.json" "$repo/Auslieferung/LIESMICH.md" "$repo/LICENSE" \
    "$repo/Source/KanbanE.Web/wwwroot/LIZENZEN.md" "$arbeit/$paket/"
if [[ $rid == linux-x64 ]]; then
    chmod +x "$arbeit/$paket/kanbanE"
    tar -czf "$arbeit/$paket.tar.gz" -C "$arbeit" "$paket"
    mv -- "$arbeit/$paket.tar.gz" "$ziel/"
fi
mv -- "$arbeit/$paket" "$ziel/"
