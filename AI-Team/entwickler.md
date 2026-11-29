# entwickler — Projektschicht

Ergänzt die Rolle `entwickler` der Factory für dieses Projekt. Gilt für Projektgebundenes; Grenzen und Kernregeln der Rolle überschreibt sie nie (`gemeinsam/regeln.md`, „Vorrang“).

## Projektregeln

- Gate: siehe „Umgebung“ in `AI-Team/factory.md`; bis der architekt die Befehle festlegt: `dotnet build --warnaserror && dotnet test`.
- Akzeptanztest zuerst, im eigenen Akzeptanztest-Projekt der Solution (Leitplanke 10): vier Schichten, ein Treiber für die REST-API und einer für den Browser.
- **Formular in einem flüchtigen Behälter** (Popover, Menü, Dialog): die Browser-Probe ist ein Kreuzprodukt, keine Stichprobe — jede Ausgangsart (angelegt, Adresse vergeben, Titel ungültig, Netzabbruch, Fristablauf) × jeden Weg, der den Behälter schließt (Tab, Klick daneben, Kontoknopf, Escape) × jede sichtbare Rolle (`mi`, `superadmin`). Die Fälle aus der Aufzählung erzeugen (`[TestCaseSource]` über die Enums, Vorbild `Boardumschalter.SendeUndVerlasseDasPopoverAsync`, `BoardAnlegenImBrowserTests`), nicht als handgeschriebene `[TestCase]`-Zeilen; ein neuer Schließweg ist damit rot, bis er gedeckt ist. Je Fehlausgang prüft der Fall auch, dass das wiedergeöffnete Popover sein Fokusziel (den ersten Eintrag, seit #16 „Passwort ändern“) sichtbar und anklickbar lässt (`elementFromPoint` am Mittelpunkt); die 201 allein deckt den Wiederöffnungsweg nicht. Gilt auch für I0051, das dasselbe Popover erweitert. (factory-optimizer #49, 2026-11-28)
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
