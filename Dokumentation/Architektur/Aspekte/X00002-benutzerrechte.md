---
id: X00002
name: Benutzerrechte
art: Aspekt
geltung: Makro
befund: Einheitlich
hausantwort: "Berechtigungskontext hinter einem Interface, geprüft in der Integration an der Systemgrenze (Muster aus `_aspekte.md`; ADR-0007)"
betrifft:
  - A00003
  - A00004
  - A00006
  - A00015
  - A00051
  - A00079
  - A00143
  - A00144
  - A00146
  - A00156
  - A00151
  - A00167
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Boards/Rechte/
  - Dokumentation/ADRs/0007-rechtepruefung-und-ereignisstrom.md
---

# Benutzerrechte

## Hausantwort

Ein benannter Berechtigungskontext, kein verstreutes `if (benutzer.IstAdmin)`; geprüft wird an der Systemgrenze in der Integration ([ADR-0007](../../ADRs/0007-rechtepruefung-und-ereignisstrom.md), `_aspekte.md` Grenzregel).

## Systemantwort

- Genau eine Komponente entscheidet: [A00015 Rechte](../A00015-rechte.md) mit `Darf`, `SichtbareBoards`, `Zusatzregeln(agent)`.
- Jede Integration der Fachlogik fragt sie innerhalb ihrer Transaktion; Endpunkte prüfen nicht selbst, sie lösen nur den Aufrufer auf.
- Sichtbarkeit von Abfragen kommt aus demselben Helfer; der Ereignisstrom filtert beim Senden damit.
- Die Oberfläche bietet nur an, was `GET /api/wer` und die Board-Rechte erlauben („nicht Erlaubtes wird nicht angeboten").
- Navigation und Kürzel ([A00148](../A00148-hauptnavigation-der-oberflaeche.md), [ADR-0093](../../ADRs/0093-hauptnavigation-und-seitenkuerzel-seiten-melden-ihr-ziel-selbst-an-nur-gebautes-und-erlaubtes-wird-angeboten-menue-mehr-und-g-folgen-aus-einer-liste-folgezustand-und-seitenweiter-ort-im-tastenregister-rechte-nur-als-anzeige.md)) zeigen nur an, was `board.recht` und `GET /api/wer` erlauben; das ist Anzeige, kein Schutz — der Server antwortet 403/404.
- Instanzweite Rechte (Benutzer verwalten) entscheidet die reine Regel `Instanzrecht` im Topic `Benutzer` ([A00051](../A00051-benutzer-anlegen.md), [ADR-0020](../../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md)); sie wird vor dem Lesen des Körpers gefragt (403 ohne Puffer, ohne Hash).
- Agentenregeln (WIP, Menschen-Spalten, gesperrte Einstellungen) liegen neben den Benutzerrechten an derselben Stelle; Reihenfolge 401 vor 403 vor 409.
- Verfeinerung durch [ADR-0101](../../ADRs/0101-board-einstellungen-fuer-agenten-gesperrt-sperre-folgt-der-wirkung-in-der-anmeldepflicht-key-als-eigene-person-richtet-spalten-klassen-termine-und-rechte-ein-ein-praedikat-zweites-schloss.md): die Agentenregeln lesen die Art der handelnden Person nur über `AngemeldeterBenutzer.HandeltAlsAgent` (Rechte, Sichtbarkeit und `Instanzrecht` nie); die zustandslose Regel „Einstellungen nie“ sitzt in der Anmeldepflicht und folgt der Wirkung des Wegs ([A00156](../A00156-agentensperre-der-board-einstellungen.md)), die zustandsbehafteten (WIP-Grenze, Menschen-Spalten) im Baustein; Durchsetzung: Allquantor-Test `Agentensperre` und Architekturtest zum Prädikat.
- Durchsetzung „Test je Route“ ([ADR-0088](../../ADRs/0088-eingeladen-heisst-nur-sehen-jeder-schreibweg-nennt-seine-wirkung-als-pflichtangabe-der-start-verweigert-wege-ohne-sie-ein-allquantor-test-faehrt-jeden-board-und-aufgabenweg-als-eingeladener-mit-sitzung-und-key.md), I0089): jeder Schreibweg nennt seine Wirkung als Pflichtangabe ([A00143](../A00143-wirkung-der-schreibwege.md)), der Start verweigert Wege ohne sie, und ein Allquantor-Test fährt alle Board- und Aufgabenwege als Eingeladener mit Sitzung und Key (403, Zustand unverändert).
- Sichtbarkeit des Lesens ([ADR-0089](../../ADRs/0089-nur-sichtbares-ueberall-jeder-weg-auch-jeder-lesende-nennt-seine-wirkung-nicht-sichtbar-heisst-404-wie-nicht-vorhanden-ein-sichtbarkeitstest-liest-jede-ausgabe-mit-marker-und-differenz.md), [A00144](../A00144-sichtbarkeit-der-lesewege.md)): jeder Weg, auch jeder lesende, nennt seine Wirkung; nicht sichtbar heißt 404 wie nicht vorhanden, 403 nur für das, was der Benutzer sieht; ein Sichtbarkeitstest liest jede Ausgabe mit Marker und Differenz (Durchsetzung „Test je Route“ für das Lesen).
- Listen über alle Boards ([A00151](../A00151-aufgabenliste-lesen.md), Soll ADR-0097): die Sichtbarkeit einer Aufgabe hat genau eine Regel, einmal als `SiehtDieAufgabe` für Einzelwege und einmal als SQL-Prädikat `Aufgabensichtbarkeit` für Mengen; ein Äquivalenztest hält beide gleich, wer die Regel erweitert, ändert beide an ihrer Stelle.
- Verlauf eines Boards ([A00167](../A00167-spaltenwechsel-lesen.md), Soll ADR-0111): das Board wird einmal entschieden (404 byte-gleich); Titel und Nummer einer Aufgabe der Zeilen nennt der Weg nur, wenn der Aufrufer die Aufgabe nach `Aufgabensichtbarkeit` heute sieht — eine Aufgabe, die das Board verlassen hat, erscheint nur mit ihrer Id.
- Verfeinerung durch [ADR-0030](../../ADRs/0030-info-bereich-am-board-text-je-board-eigener-markdown-renderer-live-ueber-den-gemeinsamen-ereignisstrom-und-lage-je-betrachter.md): der Ereignisstrom prüft die Sichtbarkeit beim Verbinden und bei jedem Herzschlag (20 s), nicht je Ereignis, weil ein Ereignis keinen Inhalt trägt und das Lesen frisch prüft; der Info-Text eines Boards ist keine Board-Einstellung — Lesen ab `eingeladen`, Setzen ab `bearbeiten`, auch für Agenten ([A00079](../A00079-board-info.md)).

- Ergänzung durch [ADR-0091](../../ADRs/0091-durchgriff-des-superadmin-ein-konto-merkmal-ohne-rechtezeilen-gilt-fuer-sitzung-und-key-auf-boards-nie-auf-der-instanzverwaltung-der-bestand-erfuellt-das-kriterium-eine-geschlossene-abtastung-und-ein-waechter-halten-es.md): die Ausnahme „Superadmin“ ist ein Konto-Merkmal ohne Rechtezeilen und steht nur an den benannten Stellen von A00015; ein Wächter (Architekturtest mit fester Dateimenge) und eine Abtastung über alle Wege halten sie ([A00146](../A00146-durchgriff-des-superadmin.md)).

## Abweichungen

Keine — geplant.

## Offene Fragen

- Keine.

## Notizen / Quellen

Durchsetzung (Makro): Architekturtest, dass `KanbanE.Web` kein SQL und keine Rechteabfrage enthält (R2, R4 in A00008); Test je Route mit Board-Bezug, dass der Sichtbarkeitshelfer benutzt wird; Review-Punkt bei jeder neuen Route. Eine zweite Linie in der Datenbank (Row-Level Security) ist in ADR-0007 als Rückfallebene genannt, nicht gebaut.
