#!/usr/bin/env bash
set -euo pipefail

if [[ $# -lt 2 || $# -gt 3 || $1 != linux-x64 ]]; then
    echo 'Aufruf: pruefen.sh linux-x64 <tag> [paketziel]' >&2
    exit 2
fi

repo=$(cd "$(dirname "$0")/.." && pwd)
arbeit=$(mktemp -d)
trap 'rm -rf -- "$arbeit"' EXIT
ziel=${3:-$arbeit/pakete}
export KANBANE_BUILD_ZIEL=${KANBANE_BUILD_ZIEL:-$arbeit/build}
bash "$repo/Auslieferung/veroeffentlichen.sh" "$1" "$2" "$ziel"

version=${2#v}
paket="kanbanE-$version-linux-x64"
archiv="$ziel/$paket.tar.gz"
python3 "$repo/Auslieferung/Tests/paket.py" "$archiv"
tar -xzf "$archiv" -C "$arbeit"

KANBANE_PROGRAMM="$arbeit/$paket/kanbanE" KANBANE_ERWARTETE_VERSION="$version" \
    dotnet test "$repo/Source/KanbanE.AcceptanceTests" --artifacts-path "$KANBANE_BUILD_ZIEL" \
    -m:"${KANBANE_MSBUILD_MAXCPU:-2}" --filter 'TestCategory=Auslieferung|TestCategory=AuslieferungStart'

code=0
docker run --rm --name "${KANBANE_PROBE_CONTAINER:-kanbane-auslieferung-$$}" --network none \
    --mount "type=bind,source=$arbeit/$paket/kanbanE,target=/kanbanE,readonly" \
    mcr.microsoft.com/dotnet/runtime-deps:10.0 sh -eu -c '
        ! command -v dotnet && test ! -e /usr/share/dotnet || exit 70
        echo "Kein dotnet im Abbild"
        cd /tmp
        printf "%s\n" "{\"datenbank\":\"Server=127.0.0.1,1;User ID=startprobe;Password=platzhalter;Connect Timeout=2;Connect Retry Count=0\",\"port\":51234}" > kanbanE.json
        code=0
        /kanbanE --konfiguration /tmp/kanbanE.json || code=$?
        test -s /tmp/zertifikate/ca.pem || exit 71
        echo "Stammzertifikat erzeugt; Programm-Exit: $code"
        exit "$code"
    ' || code=$?
if [[ $code != 5 ]]; then
    printf 'Start ohne .NET: Exit 5 erwartet, erhalten: %s\n' "$code" >&2
    if [[ $code == 0 ]]; then exit 1; fi
    exit "$code"
fi
