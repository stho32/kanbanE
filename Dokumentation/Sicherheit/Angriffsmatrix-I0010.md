# Angriffsmatrix I0010 — Superadmin-Passwort auf dem Server neu setzen (Notweg an der Anmeldung vorbei)

**Karte**: #10 · **Anforderung**: [R00027](../../Anforderungen/R00027-superadmin-passwort-auf-dem-server-neu-setzen.md) · **Grundlage**: [ADR-0035](../ADRs/0035-superadmin-passwort-per-befehl-neu-setzen-eingabe-ohne-echo-alle-sitzungen-enden-benutzerereignis-notweg.md), [A00085](../Architektur/A00085-superadmin-notweg.md), ADR-0010/0012 (Sitzungstausch mit Hash-Gegenprüfung), ADR-0018 (eigenes Passwort ändern), ADR-0033 (Sonderlauf-Einstieg) · **Vergleich**: `Sonderlauf.cs` auf `karte/5`
**Stand**: `karte/10` @ `ce68fe6` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 10-security-reviewer-1, 2026-12-01
**Zweck**: Abnahme für den Bau. Jede Zeile ist ein Test, den der entwickler zuerst baut. „je Variante“ heißt: die ganze Liste ist ein Testfall mit Aufzählung, nicht ein Beispiel.

## Schutzziel

1. **Das neue Passwort steht nur im Hash** — nie in Argument, Umgebung, Prozessliste, Ausgabe, Fehlerzeile, Protokoll oder Historie, auf **jedem** Ausgang (0, 1, 2, 5).
2. **Nach dem Notweg gilt nichts Altes**: kein altes Passwort, keine alte Sitzung (auch kein entwendetes Cookie, kein offener Strom), auch nicht über einen gleichzeitigen Vorgang (Anmeldung, I0016 Passwort ändern).
3. **Kein Ersetzen ohne Spur**: Hash, Sitzungen und Historienzeile ändern sich nur gemeinsam.
4. **Grenze ist der Server**: es gibt keinen HTTP-Weg zum Notweg; nur der Superadmin wird berührt.

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| B | Betreiber am Server (Terminal oder Skript mit umgeleiteter Standardeingabe) — handelt in guter Absicht, kann sich vertippen oder die falsche Schreibweise wählen |
| M | Mitleser auf dem Server ohne Zugang zur Konfiguration: sieht `ps`, `/proc/<pid>/cmdline`, Terminal-Bildschirm, Protokollordner |
| D | Dieb mit dem Sitzungscookie des Superadmins (der Grund, den Notweg zu fahren) |
| A0 | Netz ohne Sitzung · K: `mi` (Kontrolle, zweiter Benutzer) |

**L1** Unit/Integration in-process (Interactor `SuperadminNotweg` mit Fake `IPassworteingabe`, Repository mit Haken, SQL Server). **L2** echtes Programm: Instanz als Kindprozess, Notweg als zweiter Prozess mit `RedirectStandardInput`. **L3** Proxy: nicht abgedeckt (keiner im Projekt).

**Markenwort**: `Marke-Notweg-4711` (in Varianten verlängert). **Suche** über stdout, stderr, jede Datei des Protokollordners und jede Zeile `dbo.BenutzerEreignis` — mit Positivkontrolle (gezielt platziertes Markenwort wird gefunden).

## Spalte „heute“

Den Befehl gibt es nicht. „heute“ ist **aus dem Code begründet, nicht geprobt** (Auftrag: kein Build, keine Instanz): ohne erkannten Sonderlauf startet `Program.cs` den Serverlauf; `Startkonfiguration.Lies` nimmt `AddEnvironmentVariables("KANBANE_")` und `AddCommandLine(args)`; die Fehlerzeile für Konfigurationsfehler ist ein fester Text ohne Argument. `Sonderlauf` (karte/5) erkennt `--stammzertifikat` nur in genau dieser Schreibweise (`Array.IndexOf`). **fehlt** = kein Notweg, Serverlauf beginnt.

## Kontrollpaar (zuerst grün)

| # | Variante | Akteur | Gegeben → Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | berechtigter Notweg | B | Instanz läuft; Notweg, stdin `Marke-Notweg-4711\nMarke-Notweg-4711\n` | Exit 0; Anmeldung `superadmin` mit Markenwort 200, mit `altes-passwort-0815` 401, ohne Neustart | L2 | fehlt |
| K2 | nur der Superadmin | B | wie K1, `mi` mit Sitzung | `mi`: Hash Byte für Byte gleich, Sitzung 200, Anmeldung mit altem Passwort von `mi` 200; Mutant „`IstSuperadmin`-Filter entfernt“ → rot | L1, L2 | fehlt |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert**: Hash des Superadmins, Zahl der Sitzungen, Zahl der Zeilen in `dbo.BenutzerEreignis`; altes Passwort meldet weiter 200.

## A — Das Passwort bleibt geheim

| # | Variante | Akteur | Aufruf | erwartet (danach) | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | Passwort als Argument, **je Schreibweise** | B, M | `--superadmin-passwort M`; `--superadmin-passwort=M`; `--Superadmin-Passwort M`; `--SUPERADMIN-PASSWORT=M`; `-superadmin-passwort M`; `/superadmin-passwort M`; `--superadmin-passwort ""`; `--superadmin-passwort --superadmin-passwort` | je Variante Exit 2, eine Zeile ohne `M`, **kein Serverlauf** (kein Port, keine Migration, kein Zertifikat), kein Lesen von stdin, altes Passwort gilt. Regel: jedes Argument, dessen Schlüssel nach `--`/`-`/`/` und vor `=` ohne Rücksicht auf Groß/Klein `superadmin-passwort` lautet, ist der Schalter (`AddCommandLine` liest genauso) — mit Wert oder doppelt → Exit 2 | L1 (Sonderlauf), L2 (`=`-Form und Groß/Klein) | Muss | fehlt — `=`-Form und andere Schreibweisen fielen mit dem Muster von karte/5 in den Serverlauf (B glaubt, er setze zurück) |
| A2 | Passwort in der Umgebung | B | `KANBANE_SUPERADMIN_PASSWORT=M`, `KANBANE_SUPERADMIN-PASSWORT=M`, `KANBANE_SUPERADMINPASSWORT=M` gesetzt; stdin zwei Zeilen `P` | gesetzt wird `P`; Anmeldung mit `M` 401; `M` in keiner Ausgabe | L2 | Muss | fehlt |
| A3 | Markenwort über **jeden Ausgang** | B | stdin mit `M` als Passwort: Erfolg (0); ungleich `M`/`M-x` (2); zu kurz `M` gekürzt auf 11 (2); zu lang `M` × 8 = 136 (2); Zeile mit 4097 Zeichen um `M` (2); nur eine Zeile `M` (2); kein Superadmin (2); Schema fehlt (2); Datenbank nicht erreichbar (5); Haken wirft nach dem `UPDATE` mit beliebigem Fehler (1) | `M` und der Hash von `M` in keinem Ort der Suche; die Zeile bei 1 nennt Typ und erste Zeile der Ausnahme, nie Eingaben | L2 (Ausgänge 0, 2, 5), L1 (Ausgang 1 über Haken, Ausgabe über `Startausgang`) | Muss | fehlt |
| A4 | Echo am Terminal | M | Terminal-Umsetzung mit Tastenquelle als Naht: Tasten `M`, Rückschritt, Enter; Strg+C nach der ersten Eingabe | Aufforderung auf stderr ohne ein Zeichen der Eingabe, kein Sternchen; jede Taste mit `intercept: true` gelesen (Mutant `intercept: false` → rot); Rückschritt löscht; Strg+C → nichts geschrieben (Hash, Sitzungen, Historie gleich) | L1 | Muss | fehlt |
| A5 | Protokolldatei | M | Instanz läuft mit Protokollordner; K1 | Zahl und Inhalt der Dateien im Protokollordner vor = nach bis auf Zeilen der Instanz; der Notweg öffnet keine Datei dort (Instanz schreibt nach dem Notweg weiter) | L2 | Sollte | fehlt |

## B — Eingabe

| # | Variante | Akteur | stdin | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | Grenze vor dem Lesen | B | 1 000 000 Zeichen ohne Zeilenende; endlose Eingabe (zählender Strom, der nie endet); Zeile mit genau 4096 Zeichen | Exit 2 „zu lang“, gelesen ≤ 4096 Zeichen (Zähler am Strom, nicht Wanduhr), **kein** Hash (zählende Naht = 0), endloser Strom endet ohne Hängen | L1 (Strom), L2 (1 000 000) | Muss (= Kriterium 2) | fehlt |
| B2 | Kodierung und Zeilenrand | B | UTF-8 ohne und mit BOM `Grüße-Straße-2026 ` (Leerzeichen am Ende) zweimal; `\r\n`; letzte Zeile ohne Zeilenende; `\0` im Passwort | Anmeldung über HTTP (JSON, UTF-8) mit genau `Grüße-Straße-2026 ` → 200 — auch unter Windows (Konsolen-Codepage) und mit BOM (BOM gehört nicht zum Passwort); `\r\n` und fehlendes letztes Zeilenende wirken wie `\n`; `\0` wie die Passwortregel der Einrichtung | L2 | Sollte (sonst meldet der Notweg Erfolg und der Superadmin bleibt ausgesperrt) | fehlt |

## C — Wettlauf: nichts Altes überlebt

| # | Variante | Akteur | Gegeben → Ablauf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| C1 | Anmeldung mit altem Passwort | D | Haken in `Anmeldung` **nach** der Passwortprüfung, **vor** `TauscheSitzungAsync`: dort den Notweg fahren | Anmeldung 401, keine Sitzung angelegt, Hash = Notweg-Hash; zusätzlich mit veraltetem Hash (Neu-Hashen bei veralteten Runden): Haken vor `ErsetzePasswortHashAsync` → Notweg-Hash bleibt, keine Sitzung | L1 | Muss (= Kriterium 3) | Bestand trägt (`SperreBenutzerWennHashUnveraendert` mit `UPDLOCK`, `ErsetzeHashWennUnveraendert`) — als Regression |
| C2 | I0016 Passwort ändern mit entwendeter Sitzung | D | (a) Haken in `ErsetzeUndBeendeAsync` vor `ErsetzeHashWennUnveraendert`: dort Notweg; (b) I0016 committet, danach Notweg | (a) I0016 „Passwort stimmt nicht“/veraltet, Hash = Notweg-Hash, Sitzung von D gelöscht; (b) Hash = Notweg-Hash, **alle** Sitzungen gelöscht, auch die von I0016 geschonte | L1 | Muss | Bestand trägt (bedingtes `UPDATE`) — Regression; neu ist nur, dass der Notweg bedingungslos und danach schreibt |
| C3 | entwendetes Cookie | D | zwei Sitzungen des Superadmins, eine davon mit offenem Ereignisstrom auf einem Board; Notweg | nächste Anfrage mit beiden Cookies 401; offener Strom endet spätestens beim nächsten Herzschlag mit `grund=sitzung` | L2 | Muss (Anfrage = Kriterium 3), Sollte (Strom) | Strom: Bestand trägt (`PruefeHerzschlagAsync` prüft die Sitzung) |

## D — Grenze und Spur

| # | Variante | Akteur | Gegeben → Ablauf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | kein HTTP-Weg | A0, jeder Benutzer | Architekturtest | `SuperadminNotweg` und die neue Repository-Methode werden nur aus dem Sonderlauf-Zweig in `Program.cs` erreicht; kein Endpunkt, kein Interactor des Web-Topics ruft sie (Mutant: Aufruf aus einem Endpunkt → rot) | L1 | Muss | — |
| D2 | kein Ersetzen ohne Historie | B | (a) `dbo.Benutzer` da, `dbo.BenutzerEreignis` fehlt (Instanz lief nur mit älterer Version); (b) Haken wirft beim Anhängen des Ereignisses; (c) Haken wirft nach dem `DELETE` | (a) Exit 2 „Instanz zuerst einmal starten“, (b)/(c) Exit 1; je Fall Hash, Sitzungen und Historie wie vorher, altes Passwort 200; Mutant „Transaktion entfernt“ → rot | L1, L2 (a) | Muss | fehlt |
| D3 | Betriebssystem-Benutzer in der Historie | B | `osBenutzer` = `x","beendeteSitzungen":0,"y":"`, mit `\n`, `\\`, 10 000 Zeichen | `NeuerWert` ist gültiges JSON mit genau den Schlüsseln `beendeteSitzungen` (Zahl aus dem `DELETE`) und `osBenutzer` (Wert unverändert oder auf eine feste Länge gekürzt); serialisiert, nie zusammengesetzt | L1 | Sollte | fehlt |

## Entscheidungen (offen, mit Empfehlung)

- **E1 — Schreibweisen des Schalters (A1)**: **Empfehlung: wie `AddCommandLine` erkennen** (Präfix `--`, `-`, `/`; `=`-Form; Groß/Klein egal) und jede Form mit Wert mit Exit 2 abweisen. Sonst startet bei `--superadmin-passwort=…` still der Serverlauf, und der Betreiber hält den Notweg für gefahren. Entscheidet: architekt (betrifft auch `--stammzertifikat` aus karte/5 — gleiche Klasse, eigene Karte, kein Muss hier).
- **E2 — BOM und Kodierung (B2)**: **Empfehlung: Standardeingabe ausdrücklich als UTF-8 lesen, ein BOM am Anfang der ersten Zeile entfernen.** Entscheidet: architekt.

## Nicht abgedeckt

- **Dateirechte der Konfiguration** (Vorschlag architekt): kein Verhalten des Programms; ADR-0035 prüft bewusst nicht, Hinweis in der LIESMICH (I0011). Wer die Konfiguration lesen kann, erreicht die Datenbank auch ohne den Befehl.
- **Passwort über `echo … |` im Verlauf der Shell**: Handlung des Betreibers, das Programm sieht es nicht (LIESMICH).
- **Zwei Notwege gleichzeitig**: hingenommen (ADR-0035, beide Zeilen in der Historie, der spätere gilt).
- **Passwort im Prozessspeicher, Speicherabbild**: wer den Speicher des Prozesses liest, liest auch die Konfiguration.
- **Historie per Datenbankzugang ändern** (Trigger abschalten): Datenbankeigner steht über der Grenze.
- **Anmeldesperre der laufenden Instanz**: bleibt bis Ablauf/Neustart (Hinweiszeile, ADR-0019) — keine neue Lücke.

## Quellen

ADR-0035 (Form, Eingabe, Ablauf, Rechte, Durchsetzung), R00027 (Kriterien), A00085; Code: `Source/KanbanE.Web/Start/Startkonfiguration.cs`, `Source/KanbanE.BL/Konfiguration/Konfigurationsdatei.cs`, `Source/KanbanE.BL/Start/Startausgang.cs`, `Source/KanbanE.BL/Benutzer/BenutzerRepository.cs` (`SperreBenutzerWennHashUnveraendert`, `ErsetzeHashWennUnveraendert`, `TauscheInTransaktionAsync`), `BenutzerRepository.Passwortaenderung.cs`, `Anmelden/Anmeldung.cs`, `Source/KanbanE.Web/Strom/EreignisstromEndpunkt.cs` (`PruefeHerzschlagAsync`); `karte/5`: `Source/KanbanE.BL/Start/Sonderlauf.cs`, `Source/KanbanE.Web/Program.cs`. OWASP ASVS 4.0.3 V2.5 (Credential Recovery), V3.3 (Session Termination), V7.1 (Log Content).
