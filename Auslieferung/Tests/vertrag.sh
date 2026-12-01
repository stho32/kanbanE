#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/../.."
ziel=$(mktemp -d)
trap 'rm -rf -- "$ziel"' EXIT

fehler() { printf '%s\n' "$1" >&2; exit 1; }

pruefe_tags() {
    local tag meldung erwartet
    for tag in v1.2 1.2.3 v1.2.3-rc1 v1.2.3.4 v01.2.3 'v1.2.3 ' ''; do
        if meldung=$(bash Auslieferung/veroeffentlichen.sh linux-x64 "$tag" "$ziel" 2>&1); then
            fehler "Ungültiger Tag [$tag] angenommen"
        fi
        [[ $meldung == *"[$tag]"*'v<major>.<minor>.<patch>'* ]] || fehler "Falsche Meldung für [$tag]: $meldung"
        [[ -z $(ls -A "$ziel") ]] || fehler "[$tag] hat Ausgaben erzeugt"
    done
    for erwartet in 1.2.3 0.0.0 10.0.27; do
        [[ $(bash Auslieferung/veroeffentlichen.sh version "v$erwartet") == "$erwartet" ]] || fehler "Falsche Version für v$erwartet"
    done
    echo 'Tag-Vertrag: 7 ungültige, 3 gültige Tags geprüft'
}

pruefe_summen() {
    local linux=kanbanE-1.2.3-linux-x64.tar.gz windows=kanbanE-1.2.3-win-x64.zip meldung
    printf 'Linux' > "$ziel/$linux"
    printf 'Windows' > "$ziel/$windows"
    bash Auslieferung/pruefsummen.sh "$ziel" 1.2.3
    (
        cd "$ziel"
        [[ $(wc -l < SHA256SUMS.txt) -eq 2 ]] || fehler 'Keine zwei Prüfsummen'
        meldung=$(sha256sum -c SHA256SUMS.txt)
        [[ $meldung == *"$linux: OK"* && $meldung == *"$windows: OK"* ]] || fehler "$meldung"
        printf 'linux' > "$linux"
        if meldung=$(sha256sum -c SHA256SUMS.txt 2>&1); then
            fehler 'Geändertes Byte blieb unentdeckt'
        fi
        [[ $meldung == *"$linux: FAILED"* && $meldung == *"$windows: OK"* ]] || fehler "$meldung"
    )
    echo 'Prüfsummen-Vertrag: beide OK, geändertes Byte erkannt'
}

export LC_ALL=C
case ${1:-alle} in
    tags) pruefe_tags ;;
    summen) pruefe_summen ;;
    alle) pruefe_tags; pruefe_summen; python3 Auslieferung/Tests/workflow.py; python3 Auslieferung/Tests/paket.py --selbst ;;
    *) fehler 'Unbekannte Probe' ;;
esac
