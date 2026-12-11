# Angriffsmatrix I0041 — Mit früherem Zeitpunkt nachtragen (Feld `zeitpunkt` an Anlegen und Bewegen, nur Administrator, Server setzt Schreibzeit, Kennzeichen und Handelnde, monoton je Aufgabe und Board)

**Karte**: #41 · **Anforderung**: [R00113](../../Anforderungen/R00113-mit-frueherem-zeitpunkt-nachtragen.md) (US-1–US-4) · **WBS**: I0041 F0070 B1140–B1144, F0071 B1145–B1148, F0072 B1149–B1151 · **Grundlage**: ADR-0074 (Festlegungen 1–14), A00122, ADR-0014 (Historie anhängend, Berichte lesen `(BoardId, Zeitpunkt)`, Cache an `Nr`), ADR-0072 (`karte/32`: handelnde Person, Wer-Kopf nur mit Key, Rechte nie aus der Person), ADR-0073 (`karte/34`: eine Fehlerform, Formfehler hängt nie an Existenz oder Recht), ADR-0052 (JSON-Tür)
**Stand**: `karte/41` @ `a32b353e` (vor dem Bau; Entscheidungen E1–E5 vom PO am 2026-12-11 entschieden, Protokoll `AI-Team/po-entscheidungen.md`, Einträge #41 I0041 (4)–(8)) · **Verfasst**: security-reviewer, Lauf 41-security-reviewer-1; nach PO abgeschlossen: Lauf 41-security-reviewer-2, 2026-12-11
**Zweck**: Abnahme für den Bau. Jede Zeile ist ein Test, den der entwickler zuerst baut. **Muss** = Sicherheitsverletzung oder Nutzerschaden (falsche Historie, die niemand als falsch erkennt; Rechteausweitung; Orakel über Existenz) oder wörtlich verletztes Kriterium; **Sollte** hält nichts auf.

## Schutzziel

1. **Nur wer das Board administriert, ergänzt seine Vergangenheit** — Board-Administrator oder Superadmin, mit Sitzung oder mit Key des Eigentümers; die Wer-Person gibt nie Recht. Ein gesetztes `zeitpunkt` ohne dieses Recht ist **immer** 403 und erzeugt nie eine Zeile (auch nicht „jetzt“).
2. **Ein Nachtrag ist immer als Nachtrag erkennbar** — `GeschriebenAm` (Uhr des Servers), `Nachgetragen`, `BenutzerId`, `PersonId` setzt allein der Server; kein Körperfeld, kein Kopf, keine Abfrage kann sie beeinflussen; keine bestehende Zeile ändert sich.
3. **Kein stilles „jetzt“** — wer `zeitpunkt` schickt (in jeder Schreibweise, an jedem Weg), bekommt entweder einen Nachtrag oder eine Abweisung, nie einen Eintrag mit der Schreibzeit und der Antwort „angelegt“.
4. **Eine Lesart** — derselbe Körper wird von Recht, Entscheidung und Schreiber gleich verstanden (kein Doppelschlüssel, kein zweites Lesen, keine Kultur, kein Ortszeit-Fallback).
5. **Die Kette Von → Nach bleibt in der Zeit wahr** — kein Spaltenwechsel vor dem letzten derselben Aufgabe auf diesem Board, auch nicht im Wettlauf.
6. **Kein neues Orakel** — wer das Board nicht sieht, erfährt nichts über seine Existenz; ein Nichtadministrator erfährt nichts über Uhr-Grenzen oder Verlauf, das er nicht ohnehin sieht.

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| MI | `mi` Mira Imhof, Administratorin von „Entwicklung“, nur **bearbeiten** auf „Personal“ — Sitzung |
| MK | Key „factory“ von `mi` (Agent) |
| MKW | Key von `mi` mit `X-KanbanE-Wer: <agent>` (Agent-Person, ADR-0072) |
| TK | `tk` Tom Kraus, bearbeiten auf „Entwicklung“ — Sitzung |
| TKK | Key von `tk`; **TKW** derselbe Key mit Wer-Kopf auf eine Agent-Person, die sonst für `mi` handelt |
| JB | `jb` Jonas Bauer, eingeladen (sehen) |
| AB | `ab` Anna Berg, kein Recht auf „Entwicklung“ |
| SA | Superadmin ohne eigenes Recht auf „Entwicklung“ (Sitzung und Key) |
| A0 | ohne Ausweis |
| X | fremde Seite im Browser von `mi` (Cookie vorhanden) |

Fixture wie R00113: Board `entwicklung` (Spalten „Zu erledigen“, „In Arbeit“, „Erledigt“), Board `personal`; 19 vergebene Nummern; Uhr gestellt auf **T = `2026-12-11T10:00:00Z`**; `entwicklung#20` = mit `2026-03-01T08:00:00Z` angelegt (wo nötig).

**L1** Anwendung: Einheit (`Nachtragswunsch.Lies`, `Nachtragsentscheidung.Treffe`) und Integration gegen SQL Server (`EreignisRepository`, `Verlaufsgrenze` mit Haken, Interactors mit gestellter Uhr). **L2** echtes Programm über den API-Treiber mit **rohem** Körper (Bytes frei wählbar: Doppelschlüssel, Escapes, Kodierung). **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt).
**Zustand unverändert** (bei jeder Abweisung mitprüfen): Zahl der Zeilen in `dbo.Aufgabe`, `dbo.AufgabeEreignis`, `dbo.Spaltenwechsel`, Stand des Nummernkreises von „Entwicklung“, Platz und Spalte der Karte, kein Weckruf im Strom, keine Protokollzeile `aufgabe.nachgetragen`.
**Serverwerte** (bei jedem Erfolg mitprüfen): `GeschriebenAm` = T, `BenutzerId` = Eigentümer des Ausweises, `PersonId` = handelnde Person nach ADR-0072, `Nachgetragen` nach Festlegung 6, `Zeitpunkt` mit Versatz `+00:00` gespeichert.
**Marke**: der Text `markenwort-41` als Teil eines ungültigen `zeitpunkt`-Werts; gesucht in Antwortkörper, Protokolldatei und Konsole (Debug), mit Positivkontrolle.

## Spalte „heute“

Aus dem Code begründet, **nicht geprobt** (Auftrag: kein großer Build; der Ausgang ist eindeutig lesbar). Maßgeblich: `Aufgabenendpunkt.LiesAnfrage` (`Aufgabenendpunkt.cs:57–80`) liest `titel`, `board`, `zustaendige`, `spalte` über `TryGetProperty` und ignoriert jedes andere Feld; `Bewegungsform.Pruefe` (`Bewegungsform.cs:7–41`) ebenso mit `aufgabe`, `spalte`, `index`; `Jsonkoerper.LiesObjekt` lehnt **keine** doppelten Schlüssel ab (`JsonDocumentOptions` Standard; `TryGetProperty` nimmt den **letzten** Treffer); `KarteBewegen.cs:104` und `EreignisRepository` schreiben `uhr.GetUtcNow()` in `Zeitpunkt` und `GeschriebenAm` und `Nachgetragen = 0`; die Spalten sind `DATETIMEOFFSET` (Genauigkeit 7, `Migrationen/0006_aufgabe.sql:60–90`) mit `CHECK (Zeitpunkt <= GeschriebenAm)` und `INSTEAD OF UPDATE, DELETE`-Triggern. In beiden Adaptern kommt ein Formfehler (400) **vor** der Sicht (404): `Bewegungsergebnis.UngueltigeForm` wird vor `board is null` geprüft (`KarteBewegen.cs:31–40`), beim Anlegen liest der Adapter vor dem Interactor.
**Kurz: heute wird `zeitpunkt` an Anlegen und Bewegen von jedem, der schreiben darf, still angenommen und ignoriert (201/200 mit Schreibzeit) — jede Zeile mit 403/400/409 ist heute rot; die Zeilen „Serverfelder ohne Wirkung“ tragen heute und bleiben Regression.**

## Kontrollpaar (zuerst grün — beweist, dass die Abweisungen den Berechtigten nicht aussperren)

| # | Variante | Akteur | Aufruf | danach | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | Nachtrag Anlegen | MI, MK | `POST /api/aufgaben` `{"board":"entwicklung","titel":"Altlast übernehmen","zeitpunkt":"2026-03-01T09:00:00+01:00"}` | 201 `entwicklung#20`, oberster Platz in „Zu erledigen“; `aufgabe.angelegt` und Zugang je `Zeitpunkt 2026-03-01T08:00:00+00:00`, Serverwerte, `Nachgetragen 1`; `Aufgabe.AngelegtAm` = T | L2 + DB | 201, aber `Zeitpunkt` = T, `Nachgetragen 0` (rot) |
| K2 | ohne Feld unverändert | MI, TK | derselbe Aufruf ohne `zeitpunkt` **und** mit `"zeitpunkt":null` | 201 wie heute, `Zeitpunkt` = `GeschriebenAm` = T, `Nachgetragen 0`; TK braucht kein Administratorrecht | L2 | trägt |
| K3 | Nachtrag Bewegen | MI | `POST /api/boards/entwicklung/bewegen` `{"aufgabe":"<#20>","spalte":<In Arbeit>,"zeitpunkt":"2026-03-02T10:00:00+01:00"}` | 200, Karte jetzt in „In Arbeit“ (Platz wie heutiges Bewegen); ein Spaltenwechsel `Zeitpunkt 2026-03-02T09:00:00+00:00`, Serverwerte, `Nachgetragen 1` | L2 + DB | 200 mit Zeitpunkt T (rot) |
| K4 | Superadmin | SA | K1 und K3 mit Sitzung und Key von SA | wie K1/K3, `BenutzerId` = SA | L2 | rot |

## A — Recht: wer darf nachtragen (Rechte-Matrix je Weg; Anlegen **und** Bewegen, je Zeile beide)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | Bearbeiter mit früherem Wert | TK, TKK | K1/K3 mit `2026-03-01T09:00:00+01:00` | 403 `zeitpunkt.recht-fehlt`; Zustand unverändert (keine Aufgabe, kein Wechsel, Nummernkreis bleibt) | L2 | Muss (Rechteausweitung: Berichte verschieben) | 201/200 still mit T (rot) |
| A2 | Bearbeiter mit „jetzt“ | TK, TKK | Wert `T`, `T+30 s`, `T+60 s`, `T−1 ns` (`…09:59:59.9999999Z`) | je 403 `zeitpunkt.recht-fehlt` — **das Recht hängt am Vorhandensein**, nie am Wert; Mutant „Entscheidung vor Rechtprüfung, Toleranzfall braucht kein Recht“ ⇒ rot | L1 Tabelle + L2 | Muss (US-3 wörtlich; stilles „jetzt“) | rot |
| A3 | Key mit Wer-Person | TKW | Key von `tk` + `X-KanbanE-Wer: <agent>`, K1/K3 mit früherem Wert | 403 `zeitpunkt.recht-fehlt`; Gegenprobe MKW (Key von `mi` mit demselben Wer-Kopf) ⇒ 201/200, `BenutzerId` = mi, `PersonId` = Agent | L2 | Muss (Person gibt kein Recht) | rot |
| A4 | Wer-Kopf mit Sitzung | TK | Sitzung `tk` + `X-KanbanE-Wer: mi` bzw. eines Agenten von `mi` | 403 `zeitpunkt.recht-fehlt` (der Kopf wird bei Sitzung nicht gelesen, ADR-0072 Frage 5) | L2 | Muss | rot |
| A5 | Admin auf anderem Board | MI, MK | Anlegen `{"board":"personal",…,"zeitpunkt":…}`; Bewegen `POST /api/boards/personal/bewegen` mit Karte von „Personal“ | 403 `zeitpunkt.recht-fehlt` — Recht am **Board der Aktion**, nie „ist irgendwo Administrator“ | L2 | Muss | rot |
| A6 | fremde Karte über eigenes Board | MI | `POST /api/boards/entwicklung/bewegen` mit `aufgabe` = Id einer Karte von „Personal“ und früherem Wert | 404 `aufgabe.nicht-gefunden` wie ohne Feld (Ort je Board gelesen); kein Wechsel auf „Personal“ | L2 | Muss (Boardgrenze) | 404 (trägt) |
| A7 | Eingeladen | JB | K1/K3 mit früherem Wert | dieselbe Antwort wie ohne Feld (heute 403 Bearbeitungsrecht), byte-gleich; **nicht** `zeitpunkt.recht-fehlt` | L2 | Sollte (Reihenfolge) | trägt |
| A8 | Board unsichtbar, gültiger Wert | AB | K1/K3 mit gültigem früherem Wert **und** dasselbe auf `gibt-es-nicht` | je dieselbe Antwort wie ohne Feld (404), byte-gleich zwischen „unsichtbar“ und „gibt es nicht“; nie 403 `zeitpunkt.recht-fehlt` (Orakel: Board existiert); gilt **nur für gültige Werte** — ein ungültiger Wert ist für jeden 400 (E1 entschieden, Zeile E1) | L2 | Muss (Existenz-Orakel) | trägt (Feld ignoriert) |
| A9 | Ohne Ausweis, fremde Herkunft | A0, X | K1/K3 ohne Ausweis; mit Cookie `mi` und `Origin: https://boese.example` | 401 bzw. 403 `herkunft.unzulaessig` wie ohne Feld; kein Nachtrag über CSRF | L2 | Muss | trägt |
| A10 | Rechtsentzug im Lauf | MI, `st` | Haken nach `Darf(…, Administrator)` und vor dem Schreiben; `st` entzieht `mi` das Administratorrecht dort | Verhalten wie beim Bearbeitungsrecht im Bestand (gleiche Prüfstelle, gleiche Transaktionsgrenze) — kein neuer, längerer Spalt; dokumentiert, nicht verschärft | L1 Haken | Sollte (gleiche Klasse wie Bestand, ADR-0046) | — |

## B — Integrität: Felder, die nur der Server setzt

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | Serverfelder im Körper | MI | K1 und K3 mit zusätzlich `geschriebenAm:"2020-01-01T00:00:00Z"`, `nachgetragen:false`, `nachgetragen:0`, `benutzerId:<tk>`, `personId:<tk>`, `benutzer:"tk"`, `person:"tk"`, `nr:1`, `angelegtAm:…`, `GeschriebenAm`, `Nachgetragen` (Großschreibung) | Zeilen tragen die Serverwerte wie K1/K3 (ADR-0074 F10: unbekannte Felder bleiben an diesen zwei Wegen ohne Wirkung); kein Feld landet in SQL-Parametern | L2 + DB | Muss (Nachtrag als echter Eintrag ausgegeben, fremder Benutzer) | trägt (ignoriert) |
| B2 | Serverfelder ohne Recht | TK | wie B1, aber **ohne** `zeitpunkt` | 201/200 wie heute, `Nachgetragen 0`, `BenutzerId` tk — ein Bearbeiter kann über diese Felder weder nachtragen noch sich verstecken | L2 | Muss | trägt |
| B3 | Abfrage und Kopf | MI, TK | `?zeitpunkt=2026-03-01T08:00:00Z`, Kopf `X-KanbanE-Zeitpunkt: …`, `Date: …` am Anlegen/Bewegen | ohne Wirkung (Schreibzeit T, `Nachgetragen 0`, kein Recht nötig); Option B ist verworfen | L2 | Muss für „Wirkung“ · Sollte für „400 statt ignorieren“ | trägt |
| B4 | Unveränderlichkeit | MI | nach K1: zweites Anlegen/Bewegen mit früherem Wert | alle vorher vorhandenen Zeilen der drei Historientabellen byte-gleich (Spalten vor/nach vergleichen), neue Zeilen nur angehängt (`Nr` größer); `UPDATE`/`DELETE` auf die Tabellen wirft weiter (Trigger-Regression) | L1 Integration | Muss | trägt |
| B5 | `Nachgetragen` nicht abschaltbar | MI | Wert `T−1 s`, `T−100 ns`, `2000-01-01T00:00:00Z` | je `Nachgetragen 1`; Mutante „`Nachgetragen` aus Körper“ / „nur bei > 1 min Abstand“ ⇒ rot | L1 Tabelle | Muss | — |
| B6 | Toleranzfall ist kein verdeckter Nachtrag | MI | `T+1 s` … `T+60 s` | `Zeitpunkt` = `GeschriebenAm` = T, `Nachgetragen 0` — nie ein `Zeitpunkt` > T, nie ein `Zeitpunkt` < T ohne Kennzeichen; `CHECK` nie verletzt (kein 500) | L1 + L2 | Muss | — |
| B7 | Speicherform | MI | `2026-03-01T09:00:00+01:00`, `…-05:00`, `…+14:00` | gespeichert mit Versatz `+00:00` und gleichem Augenblick; SQL-Parameter vom Typ `DateTimeOffset` (Mutant: `DateTime` mit Ortszeit des Servers ⇒ rot bei Serverzeitzone ≠ UTC) | L1 Integration | Sollte | — |

## C — Form des Werts (eine Lesart; Tabelle ohne Datenbank, je Zeile ein Akzeptanztest über den API-Treiber)

| # | Variante | Akteur | Wert von `zeitpunkt` | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| C1 | gültige Formen | MI | `2026-03-01T09:00:00+01:00`, `2026-03-01T08:00:00Z`, `…08:00:00.1Z` … `.1234567Z` (1–7 Stellen), `+00:00`, `-00:00`, `+14:00`, `-14:00`, `+05:30`, `2024-02-29T…Z` | angenommen, UTC-Augenblick exakt (Tick-genau) | L1 + L2 | Muss (falscher Tag) | ignoriert |
| C2 | ungültige Formen (Kriterium) | MI | ohne Versatz `2026-03-01T09:00:00`; nur Datum; Leerraum am Rand (Leerzeichen, Tab, ` `); `08:59:60Z`; `+14:01`, `-14:01`; 8 Nachkommastellen; `5`; `true`; `false`; `{}`; `[]`; `""` | je 400 `zeitpunkt.ungueltig`, Zustand unverändert | L1 + L2 | Muss (Kriterium; Ortszeit-Fallback = falscher Tag) | ignoriert (rot) |
| C3 | Klasse statt Beispiel | MI | `2026-03-01 08:00:00Z` (Leerzeichen statt `T`); `2026-03-01t08:00:00z` (klein); `+0100`, `+01`, `+1:00`; `T24:00:00Z`; `2026-02-29…Z`, `2026-02-30…Z`, `2026-13-01…Z`; einstellige Felder `2026-3-1T8:0:0Z`; `+02026-…`; Komma `08:00:00,5Z`; `Z+01:00`; Wochen-/Ordinaldatum `2026-W09-7…`, `2026-060…`; Nicht-ASCII-Ziffern (`٢٠٢٦-…`, Vollbreite `２０２６…`); Nullbyte innerhalb; Text mit 41+ Zeichen; 16 KiB Wert | je 400 `zeitpunkt.ungueltig` (Entscheidung E3; feste Formatliste mit `TryParseExact`, `InvariantCulture`, `DateTimeStyles.None` — kein `AllowWhiteSpaces`, kein `AssumeLocal`/`AssumeUniversal`); übergroßer Körper 413 wie bisher | L1 Tabelle | Muss für jede Form, die als **anderer** Augenblick angenommen würde (Ortszeit, Kalender); Muss auch für `t`/`z` klein und Leerzeichen statt `T`: **Entscheidung E3 = abweisen**, das berichtigte Kriterium R00113 nennt sie (planer), damit wörtlich verletztes Kriterium | ignoriert |
| C4 | Kultur und Kalender | MI | C1–C3 unter `CurrentCulture` = `de-DE`, `en-US`, `th-TH` (buddhistischer Kalender), `ar-SA`, `fa-IR` | Ergebnis Tabelle für Tabelle gleich; Mutant „`CultureInfo.CurrentCulture`“ ⇒ rot unter `th-TH` (Jahr um 543 verschoben) | L1 | Sollte (nur bei fremd eingestelltem Server; dann aber still falscher Tag) | — |
| C5 | Randwerte des Typs | MI | `9999-12-31T23:59:59-14:00`, `0001-01-01T00:00:00+14:00` (UTC außerhalb von `DateTimeOffset`), `9999-12-31T23:59:59.9999999Z` | 400 `zeitpunkt.ungueltig` bzw. `zeitpunkt.zukunft`; **nie 500**, nie Ausnahme bei `+60 s`-Rechnung | L1 + L2 | Sollte (ADR-0073: 0 Antworten 5xx) | — |
| C6 | doppelter Schlüssel | MI, TK | roh: `{"zeitpunkt":"2026-03-01T08:00:00Z","zeitpunkt":null,…}`, umgekehrt, zweimal verschiedene Werte, zweimal gleicher Wert | je 400 `zeitpunkt.ungueltig` (Entscheidung E2, auch bei `null` im zweiten oder ersten Vorkommen; ein Code für alle vier Fälle); **nie** „letzter gewinnt“: sonst schreibt TK mit `…,null` still „jetzt“ (A2-Klasse) oder ein zweiter Leser (Rechtprüfung, Protokoll) sieht einen anderen Wert als der Schreiber | L2 roh + L1 | Muss (zwei Lesarten = Rechtprüfung umgehbar; stilles „jetzt“) | **„letzter gewinnt“** (`TryGetProperty`) — ADR-0074 F3 (nach Angleichung durch den architekt um E2 ergänzt) nimmt eine Abweisung des Lesers an, die es an diesen zwei Wegen **nicht gibt** (rot) |
| C7 | Escapes im Namen und Wert | MI, TK | `"zeitpunkt"` als Name; `"2026-03-01T08:00:00Z"` als Wert; Name mit ungültigem Surrogat | Name mit Escape **ist** `zeitpunkt` (Recht nötig, TK ⇒ 403); Wert mit Escape gleich behandelt wie unescaped; ungültiges Unicode ⇒ 400 `anfrage.ungueltig` (JSON-Tür) | L2 roh | Muss (Prüfung am Rohtext und Lesen am dekodierten Namen = Umgehung) | ignoriert |
| C8 | Schreibweise des Namens | MI, TK | `Zeitpunkt`, `ZEITPUNKT`, `zeitPunkt`, `zeitpunkt ` (Leerzeichen im Namen), `zeitpunkt​` | **Entscheidung E4**: Namen, die ordinal ohne Groß/Klein gleich `zeitpunkt` sind (`Zeitpunkt`, `ZEITPUNKT`, `zeitPunkt`) ⇒ 400 `zeitpunkt.ungueltig`, nie still „jetzt“ (der Agent glaubt sonst, nachgetragen zu haben); Vergleich `OrdinalIgnoreCase`, auch unter `CurrentCulture` = `tr-TR` (Mutant: kulturabhängiger Vergleich übersieht `ZEITPUNKT`/`zeitpunkt`). **Nicht entschieden, nicht verlangt**: Namen mit Leerzeichen oder unsichtbarem Zeichen sind schlicht ein unbekanntes Feld und werden wie jedes andere ignoriert (Zustand wie ohne Feld; Sollte, Probe nur zur Dokumentation) | L2 | Muss für die Groß-/Kleinvarianten (berichtigtes Kriterium R00113, planer); Sollte für die Leerraum-Namen | ignoriert |
| C9 | Fehlerkörper ohne Wert | MI | C2/C3 mit `markenwort-41` im Wert | Körper `{"fehler":"zeitpunkt.ungueltig"}` ohne eingesandten Wert (ADR-0073 Szenario 2); Marke weder in Antwort noch Protokoll (Positivkontrolle: Marke im Titel eines gültigen Anlegens erscheint dort, wo der Titel hingehört) | L2 | Muss (Protokolleinspeisung, Benutzereingabe im Log) | — |

## D — Inhalt des Zeitpunkts (Uhr T; Tabelle über `Nachtragsentscheidung`)

| # | Variante | Akteur | Wert | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | Zukunft | MI | `T+61 s`, `T+60 s + 100 ns`, `T+1 h`, `9999-…Z` | 400 `zeitpunkt.zukunft`, Zustand unverändert | L1 + L2 | Muss (Kriterium; Zeile in der Zukunft verfälscht Berichte) | ignoriert |
| D2 | Toleranz | MI | `T+60 s`, `T+30 s`, `T` | `Zeitpunkt` = T, `Nachgetragen 0` | L1 | Muss | — |
| D3 | Untergrenze | MI | `1999-12-31T23:59:59Z`, `1999-12-31T23:59:59.9999999Z` ⇒ `zeitpunkt.zu-frueh`; `2000-01-01T00:00:00Z` ⇒ nachgetragen | wie links | L1 | Muss (Kriterium) | — |
| D4 | Vergleich nach UTC, nicht nach Wanduhr | MI | `2000-01-01T00:30:00+01:00` (= 1999-12-31T23:30Z) ⇒ zu früh; `1999-12-31T23:30:00-01:00` (= 2000-01-01T00:30Z) ⇒ angenommen; `2026-12-11T11:01:01+01:00` und `2026-12-11T09:01:01-01:00` (= T+61 s) ⇒ zukunft; `2026-12-11T11:00:30+01:00` ⇒ Toleranz | Mutant „Vergleich auf `DateTime` ohne Versatz / `.DateTime`“ ⇒ rot | L1 | Muss (Grenzen umgehbar, falscher Tag) | — |
| D5 | eine Uhr je Aktion | MI | Uhr-Fake, das bei jedem Aufruf 1 s weiterzählt | genau **ein** `GetUtcNow()` je Aktion: `GeschriebenAm` von Ereignis, Zugang und Entscheidung identisch; Zähler des Fakes = 1 | L1 | Sollte (sonst `CHECK`-Verletzung möglich ⇒ 500) | — |

## E — Reihenfolge der Prüfungen (kein Orakel)

Bestand **und** ADR-0073 Szenario 5: ein Formfehler hängt nur am Wert, nie an Existenz oder Recht — er darf deshalb **vor** der Sicht stehen, wie heute in beiden Adaptern. Danach: Sicht (404) → Bearbeitungsrecht (403) → Nachtragsrecht (403) → Zeitinhalt (400) → Zustand und Verlaufsgrenze (404/409).

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| E1 | Formfehler ohne Existenz-Orakel | AB | ungültiger Wert (`2026-03-01T09:00:00`) auf `entwicklung` (unsichtbar) **und** auf `gibt-es-nicht` | beide byte-gleich **400 `zeitpunkt.ungueltig`** (Entscheidung E1: Form vor Sicht, Bestand und ADR-0073 Szenario 5; ADR-0074 F5 und R00113 werden angeglichen); Gegenstück: gültiger Wert auf beiden ⇒ je 404 byte-gleich (A8); nie verschieden. Mutant: Sicht vor Form nur für `zeitpunkt` ⇒ E1 rot | L2 | Muss (Existenz-Orakel) | — |
| E2 | Zeitinhalt erst nach Nachtragsrecht | TK, JB | `T+1 h`, `1999-12-31T23:59:59Z`, Wert vor dem Verlauf von `#20` | TK: 403 `zeitpunkt.recht-fehlt`, nie `zukunft`/`zu-frueh`/`vor-verlauf`; JB: 403 Bearbeitungsrecht; AB: 404 | L1 + L2 | Sollte (Uhr und Verlauf sieht TK ohnehin; Kriterium nennt es — wird es verletzt, ist es Muss als wörtlich verletztes Kriterium) | — |
| E3 | Zeitinhalt vor Zustand | MI | `T+1 h` an Karte mit unbekannter Spalte bzw. unbekannter Aufgabe | 400 `zeitpunkt.zukunft` vor 404/409 (für denselben Wunsch immer dieselbe Antwort) | L1 | Sollte | — |
| E4 | `null` verlangt nichts | TK, JB, AB | `"zeitpunkt":null` **an Anlegen und Bewegen** | byte-gleich zu „ohne Feld“ (201/403/404) — nur hier heißt `null` „kein Nachtrag“ (Entscheidung E5); an allen anderen Wegen 400 `anfrage.ungueltig` (G2) | L2 | Muss (Bestand bleibt; K2) | trägt |

## F — Verlaufsgrenze und Wettlauf (Bewegen)

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| F1 | vor dem Verlauf | MI | `#20` (Zugang `2026-03-01T08:00:00Z`) bewegen mit `07:59:59Z` und `07:59:59.9999999Z` | 409 `zeitpunkt.vor-verlauf`, Karte bleibt, kein Wechsel, kein Weckruf | L1 + L2 | Muss (Kette Von → Nach unwahr, unumkehrbar in anhängender Historie) | ignoriert |
| F2 | Gleichheit | MI | genau `2026-03-01T08:00:00Z`, auch als `09:00:00+01:00` | angenommen, im Verlauf nach dem Zugang (`(Zeitpunkt, Nr)`) | L1 | Muss (Kriterium) | — |
| F3 | nach einem heutigen Wechsel | MI, TK | TK bewegt `#20` heute (ohne Feld); danach MI mit `2026-03-02…` | 409 `zeitpunkt.vor-verlauf` (der heutige Wechsel ist der letzte) | L1 | Muss | — |
| F4 | Grenze je Board | MI | `#20` hat einen späteren Wechsel auf einem **anderen** Board (Ausgliedern/Übertrag, falls vorhanden; sonst per Testdaten) | zählt nicht (Kriterium); **und** Mutant „ohne `BoardId`-Filter“ ⇒ rot; Mutant „ohne Zugang (`VonSpalteId NULL`)“ ⇒ rot | L1 Integration | Muss (Mutanten) | — |
| F5 | Wettlauf zweier Nachträge | MI ×2 | zwei Verbindungen; Haken **zwischen `SperreBoardAsync` und `Verlaufsgrenze`**: A (`2026-03-05`) hält die Sperre, B (`2026-03-04`) wartet | B prüft gegen den Stand nach A ⇒ 409; umgekehrte Reihenfolge ⇒ beide angenommen; deterministisch über den Haken, nicht über Threads mit Barrier; Mutant „Grenze vor der Sperre gelesen“ ⇒ rot | L1 Haken | Muss | — |
| F6 | Nachtrag gegen heutiges Bewegen | MI, TK | Haken wie F5; A = TK ohne Feld (jetzt), B = MI mit `2026-03-02` | B ⇒ 409 nach A; in umgekehrter Reihenfolge beide angenommen | L1 Haken | Muss | — |
| F7 | Grenze nur für Administratoren sichtbar | MI | Binärsuche über `409`/`200` | gewollt (Administrator sieht den Verlauf); E2 schließt Nichtadministratoren aus | — | — (Bewertung) | — |
| F8 | Rollback | MI | Ausnahme nach der Entscheidung und vor dem Commit (Naht im Repository) bei Anlegen und Bewegen | keine Zeile in Historie und `Aufgabe`, Nummernkreis unverändert, keine Protokollzeile `aufgabe.nachgetragen`, kein Weckruf | L1 Integration | Muss (Kriterium; halber Nachtrag) | — |

## G — Allquantor: kein dritter Weg liest `zeitpunkt`

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| G1 | alle anderen schreibenden Wege | MI (Administrator, damit nur das Feld abweist) | jeder Weg der Wegliste mit Methode `POST/PUT/PATCH/DELETE` und Körper (Beschreibung `BeschreibeKoerper`, heute 43 Nennungen) **außer** Anlegen und Bewegen, mit sonst gültigem Körper + `"zeitpunkt":"2026-03-01T08:00:00Z"` | je 400 `anfrage.ungueltig`, Zustand unverändert (Titel, Kommentar, Teilaufgaben …); Zahl der geprüften Wege = Zahl der Wege mit Körper − 2, aus der Wegliste abgeleitet; Positivkontrolle: derselbe Körper ohne Feld ⇒ 2xx | L2 | Muss (Kriterium; stilles „jetzt“ an tolerant lesenden Wegen) | strenge Leser 400 (`Aenderungsanfrageleser`, `Teilaufgabenanfrageleser`, Kommentar), tolerante ignorieren (z. B. Info-Text `BoardInfoEndpunkt.cs:87–96`, nur `text`/`version` über `TryGetProperty`) — gemischt (rot) |
| G2 | `null` und Schreibvarianten an anderen Wegen | MI | wie G1 mit `"zeitpunkt":null`; wie G1 mit `"Zeitpunkt":"2026-03-01T08:00:00Z"` und `"ZEITPUNKT":null` | je 400 `anfrage.ungueltig` (Entscheidung E5: Vorhandensein zählt, `null` heißt nur an Anlegen und Bewegen „kein Nachtrag“; Namensvarianten wie `zeitpunkt` selbst); Zustand unverändert; Positivkontrolle ohne Feld ⇒ 2xx | L2 | Muss (Kriterium Wegeliste, berichtigt durch planer: wörtlich verletzt, wenn ein Weg `null` still schluckt) | gemischt (rot) |
| G3 | Mutant dritter Weg | — | ein Weg liest `zeitpunkt` still (auch `null` oder eine Schreibvariante, Entscheidungen E4/E5) bzw. ruft `Nachtragswunsch.Lies` ohne Rechtprüfung | G1 und G2 rot; Architekturtest: `Nachtragswunsch.Lies` nur aus den zwei Adaptern, `Nachtragsentscheidung` nur aus den zwei Interactors, `GeschriebenAm` nur aus dem `TimeProvider` | L1 Architektur | Muss | — |
| G4 | Wege ohne Körper | MI | `DELETE`/`POST` ohne Körper mit `?zeitpunkt=…` | ohne Wirkung (Schreibzeit) | L2 | Sollte | trägt |

## H — Protokoll, Strom, Nummer

| # | Variante | Akteur | Aufruf | danach | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| H1 | Protokoll ohne Zeitwert | MI, TK | K1, K3; A1; D1 | genau eine Zeile `aufgabe.nachgetragen benutzerId boardId aufgabeId art` je Nachtrag (keine ohne Feld); Abweisungen mit `grund=zeitpunkt.…`; **kein** gesendeter Wert, auch nicht der gültige (Suche nach `2026-03-01`, `+01:00`, Marke) | L1 Protokolldatei | Muss für ungültige Werte (Benutzereingabe, Einspeisung `\n` im Wert); Sollte für den gültigen Wert | — |
| H2 | Strom meldet Schreibzeit | MI | offener Strom auf „Entwicklung“ (Sitzung TK), K1 und K3 | Rahmen mit `zeit` = T, `id` = `Nr`, Felderliste wie ohne Nachtrag (kein `zeitpunkt`, kein `nachgetragen`); kein Rahmen bei Abweisung; Mutant „`zeit` aus fachlichem Zeitpunkt“ ⇒ rot | L1 + L2 | Sollte (Leser im Strom ordnen nach Schreibfolge) | — |
| H3 | `Nr` und Nummer folgen der Schreibfolge | MI | K1 nach einer heute angelegten Aufgabe | `Nr` der neuen Zeilen > alle bisherigen; Aufgabennummer = nächste; ein Bericht-Cache an `Nr` (ADR-0014 F10) wird entwertet — Prüfung im ersten Berichtsslice (I0141) | L1 | Sollte (Invariante für I0141) | — |
| H4 | Körpergrenze | MI | Körper mit `zeitpunkt` knapp über 16 KiB, `chunked`, langsames Tröpfeln | 413 bzw. 408 wie bisher, keine Zeile | L2 | Sollte (Regression, keine neue Grenze) | trägt |

## Nicht abgedeckt (bewusst)

- **Leser von „nachgetragen“** (Spaltenwechsel-API I0043, Verlauf I0113, Berichte ab I0141): bauen dort; Zeile H3 und das Pre-Mortem von ADR-0074 („davon nachgetragen“ in Berichten) sind die Übergabe.
- **Missbrauch durch den Administrator selbst** (Berichte rückwirkend schönen): gewollte Befugnis (D00017); Gegenmittel ist Erkennbarkeit (B1–B6), nicht Verbot.
- **Kommentar nachtragen**: I0241 (PO 2026-12-11), eigene Matrix-Zeilen dort; bis dahin G1 (Kommentarweg weist das Feld ab).
- **Zeitmessung als Orakel**: nur mit Kontrollpaar und zufälliger Reihenfolge wertbar; die Rechtprüfung liegt vor jeder Datenbanklesung der Grenze.
- **L3** (Proxy/Webserver): keiner im Projekt. **Oberfläche**: sendet das Feld nie, kein Artboard.
- **Massennachtrag / Flut**: kein neuer Weg, gleiche Last wie Anlegen und Bewegen (I0047).

## Entscheidungen — entschieden (PO, 2026-12-11)

Alle fünf wie die Empfehlung dieser Matrix; Protokoll `AI-Team/po-entscheidungen.md`, Einträge #41 I0041 (4)–(8); Bericht `41-product-owner-2`. Die Kennungen E1–E5 hier sind **Entscheidungen**, nicht die Zeilen E1–E4 des Abschnitts „E — Reihenfolge“ (dort heißt die Zeile „Zeile E1“).

| # | Frage | Entscheidung | Wirkt auf Zeilen | Folge je Rolle |
|---|---|---|---|---|
| E1 | Reihenfolge Sicht ↔ Form (ADR-0074 F5 und R00113 gegen Bestand und ADR-0073 Szenario 5) | **Bestand: Form vor Sicht.** Ungültiger Wert ⇒ 400 `zeitpunkt.ungueltig` für jeden, auch `ab`; gültiger Wert ⇒ `ab` 404. Weicht von ADR-0074 F5 und R00113 ab | A8, Zeile E1, Abschnitt-E-Kopf | planer: R00113; architekt: ADR-0074 F5 |
| E2 | Code für doppelten Schlüssel | **400 `zeitpunkt.ungueltig`** (Leser zählt die Eigenschaften selbst, kein `TryGetProperty`) | C6, G3 | entwickler: Leser; Mutant M-E2 |
| E3 | `t`/`z` klein, Leerzeichen statt `T` | **abweisen**, 400 `zeitpunkt.ungueltig` | C3 | planer: Formtabelle; architekt: F3; Mutant M-E3 |
| E4 | Schreibvarianten des Namens (`Zeitpunkt` …) | **400 `zeitpunkt.ungueltig`** bei Namen ordinal ohne Groß/Klein gleich `zeitpunkt` | C8, G2, G3 | entwickler: eine Zeile im Leser; Mutant M-E4 |
| E5 | `zeitpunkt: null` an anderen Wegen | **400 `anfrage.ungueltig`**; nur an Anlegen und Bewegen heißt `null` „kein Nachtrag“ | G2, G3, Zeile E4 | planer: Wegeliste-Kriterium; Mutant M-E5 |

Offen bleibt nichts. Nicht entschieden und deshalb nicht verlangt: Namen mit Leerraum oder unsichtbarem Zeichen (C8, Sollte).

## Mutanten, die rot werden müssen (Zusammenfassung für den Bau)

- Recht hängt am Wert statt am Vorhandensein (A2) · Wer-Person statt Eigentümer für das Recht (A3) · Recht „irgendwo Administrator“ statt am Board der Aktion (A5) · Nachtragsrecht vor Sicht (A8) · `Nachgetragen`/`GeschriebenAm`/`BenutzerId`/`PersonId` aus dem Körper (B1) · Toleranzfall setzt `Zeitpunkt` > T oder `Nachgetragen 1` (B6) · `Parse` statt `TryParseExact` / `AllowWhiteSpaces` / `AssumeLocal` (C2, C3) · `CurrentCulture` (C4) · `TryGetProperty` „letzter gewinnt“ (C6) · Vergleich auf Wanduhr statt UTC (D4) · zwei Uhraufrufe je Aktion (D5) · Zeitinhalt vor Nachtragsrecht (E2) · Verlaufsgrenze ohne `BoardId` / ohne Zugang / vor der Sperre (F4, F5) · dritter Weg liest das Feld (G3) · Zeitwert im Protokoll (H1) · `zeit` aus fachlichem Zeitpunkt (H2).

### Mutanten je Entscheidung E1–E5 (Zeile im Leser, je Fall ein roter Test)

| Mutant | Eingriff im Leser | muss rot werden |
|---|---|---|
| M-E1 | Sicht (404) vor Form für `zeitpunkt` (Formfehler hängt am Board) | Zeile E1 (400 byte-gleich auf unsichtbar und unbekannt), A8 bleibt grün |
| M-E2 | `TryGetProperty` statt Aufzählung der Eigenschaften (letzter gewinnt) oder erster gewinnt, oder Doppelte mit `anfrage.ungueltig` statt `zeitpunkt.ungueltig` | C6 (alle vier Fälle, Code wörtlich) |
| M-E3 | `DateTimeOffset.TryParse` / `ToUpperInvariant()` vor dem Parsen / Format mit Leerzeichen in der Formatliste / `AllowWhiteSpaces` | C3 (`t`/`z`, Leerzeichen statt `T`) |
| M-E4 | exakter Namensvergleich (`Ordinal`) statt `OrdinalIgnoreCase`; oder kulturabhängiger Vergleich | C8 (`Zeitpunkt`, `ZEITPUNKT`, `zeitPunkt`; unter `tr-TR`) |
| M-E5 | `null` als „nicht vorhanden“ an anderen Wegen (Filter `ValueKind != Null`); Gegenmutant: `null` an Anlegen oder Bewegen als 400 | G2 bzw. Zeile E4 |
