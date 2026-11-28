# entwickler — Projektschicht

Ergänzt die Rolle `entwickler` der Factory für dieses Projekt. Gilt für Projektgebundenes; Grenzen und Kernregeln der Rolle überschreibt sie nie (`gemeinsam/regeln.md`, „Vorrang“).

## Projektregeln

- Gate: siehe „Umgebung“ in `AI-Team/factory.md`; bis der architekt die Befehle festlegt: `dotnet build --warnaserror && dotnet test`.
- Akzeptanztest zuerst, im eigenen Akzeptanztest-Projekt der Solution (Leitplanke 10): vier Schichten, ein Treiber für die REST-API und einer für den Browser.
- Jeder Test legt seine eigene Test-Datenbank in `mssql-lokal` an und löscht sie wieder; den Zugang aus `~/.config/mssql-lokal/sa.env` lesen, nie in Code, Test oder Log schreiben.
- Die Oberfläche aus `~/Projekte/kanbanD/web/` übernehmen und umbauen (Q04), die Lizenzhinweise mitnehmen.

## Spezialisierungen

- csharp — Server, Migrationen, Tests
- javascript — Oberfläche aus kanbanD/web
- sql — Migrationen und Abfragen

## Quellen

- Q01, Q03 — Auftrag und Herkunft der Fundstellen

## Gelerntes

- (noch keine)
