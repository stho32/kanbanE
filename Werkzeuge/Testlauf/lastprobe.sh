#!/usr/bin/env bash
set -eu

if [[ $# != 2 || ! $2 =~ ^[1-9][0-9]*$ ]]; then
    echo 'Aufruf: lastprobe.sh <datei> <pid>' >&2
    exit 2
fi

while kill -0 "$2" 2>/dev/null; do
    read -r last _ < /proc/loadavg
    read -r zeit _ < /proc/uptime
    read -r _ user nice system idle iowait irq softirq steal _ < /proc/stat
    aktiv=$((user + nice + system + irq + softirq + steal))
    gesamt=$((aktiv + idle + iowait))
    printf '%s %s %s %s\n' "$zeit" "$last" "$aktiv" "$gesamt"
    sleep 5
done > "$1"
