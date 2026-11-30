---
id: X00008
name: Gate-Zeit und Testauswahl
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: ""
betrifft:
  - A00007
  - A00008
  - A00009
  - A00010
  - A00067
  - A00070
  - A00072
herkunft: dialog
quellen:
  - Werkzeuge/Testauswahl/
  - Dokumentation/ADRs/0026-gate-hoechstens-30-minuten-testauswahl-nach-diff-themenzuordnung-fester-kern-zeitbudget-und-python-werkzeug.md
---

# Gate-Zeit und Testauswahl

## Hausantwort

Keine — der Katalog lässt das je System entscheiden; entschieden ist es in [ADR-0026](../../ADRs/0026-gate-hoechstens-30-minuten-testauswahl-nach-diff-themenzuordnung-fester-kern-zeitbudget-und-python-werkzeug.md).

## Systemantwort

- Das Gate läuft höchstens 30 Minuten Wanduhr einschließlich Bau (Betreiber 2026-11-30) und fährt eine nach dem Diff gewählte Menge; der volle Lauf ohne Filter ist ein eigener Lauf am Ende der Gesamtentwicklung (Karte #174).
- Ein Test gehört zum Thema seines Ordners; der Ordnername der Fachlogik, des Hosts und der Testprojekte ist die Zuordnung. Ausnahmen (Alias, `wwwroot/`, Infrastruktur, Leitklassen, Kanten) stehen in `zuordnung.toml` ([A00068](../A00068-zuordnung.md)).
- Der Kern läuft immer: Bau mit `--warnaserror`, alle Einheits- und Architekturtests, ein Rauchtest, die Selbsttests des Werkzeugs. Infrastruktur zieht `stichprobe` oder `breit`, nie den vollen Lauf.
- Was nicht läuft, steht mit Dauer und Grund in der Ausgabe; der Kartenkommentar trägt die Zeile `Gate: … Soll … Ist … zurückgestellt …`. Ein Filter ohne Treffer gilt nicht als grün (`abgleichen`).
- Jede neue Klasse, jeder neue Ordner und jede neue Datei in `wwwroot/` ist zugeordnet, bevor das Gate grün wird.

## Abweichungen

Keine — geplant.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): `pruefen` ([A00067](../A00067-testauswahl.md)) im Kern des Gates und als `unittest` gegen den echten Baum — ein neuer Ordner oder eine neue `wwwroot`-Datei ohne Zuordnung macht es rot; `abgleichen` nach jedem Lauf — eine gewählte Klasse ohne Ergebnis oder Ist über 30 Minuten ohne gemeldete Kappung macht es rot; Review-Punkt für den code-reviewer: die Zeile `Gate: …` steht im Kartenkommentar. Mutanten: ADR-0026, Abschnitt „Konsequenzen“.

Parallelität: Die Schätzung der Wanduhr bei mehreren Workern und die Messung stehen in ADR-0027 und [X00009](X00009-parallele-testausfuehrung.md).
Zeit je Test: die Anlage und das Löschen der Test-Datenbank (rund 3 s je Test mit gepoolter Verbindung) sind in [ADR-0028](../../ADRs/0028-testdatenbank-pool-vor-dem-loeschen-leeren-vorlage-per-restore-erst-ab-schwelle-echter-weg-fuer-migrationen-und-start-aufraeumen-je-lauf.md) entschieden; die Klassendauern in `laufzeiten.json` sinken danach und werden mit `lernen` neu geschrieben.
