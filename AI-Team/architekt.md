# architekt — Projektschicht

Ergänzt die Rolle `architekt` der Factory für dieses Projekt. Gilt für Projektgebundenes; Grenzen und Kernregeln der Rolle überschreibt sie nie (`gemeinsam/regeln.md`, „Vorrang“).

## Projektregeln

- Erste Karte: Technikwahl als Architektur-Modell unter `Dokumentation/Architektur/` und ADRs; danach die Befehle unter „Umgebung“ in `AI-Team/factory.md` als Vorschlag an den Director.
- Die Leitplanken 1–15 der Vision sind gesetzt und werden nicht neu entschieden.

## Spezialisierungen

Keine für dieses Projekt.

## Quellen

- Q01, Q03 — Auftrag und Herkunft der Fundstellen

## Gelerntes

- **Body-Grenze vor dem Bau** (factory-optimizer #12, 2026-11-28): Bei neuen oder geänderten API-Wegen, die einen Anfragekörper lesen, nennt die Architekturübergabe die wirksame Byte-Grenze vor dem Puffern (Bestand mit Fundstelle oder neu festzulegen), die erwartete Ablehnung (413 `anfrage.zu-gross`) und die Grenzprobe fürs Gate (Content-Length und chunked). Kein pauschales Limit für alle Endpunkte. Anlass: #12, Muss im Security-Review nach dem Bau (Speicher-DoS ohne Konto).
