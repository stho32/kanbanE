# Angriffsmatrix I0109 Abhängigkeiten — Sichtbarkeit, Recht, Kreisfreiheit und Arbeitsgrenzen der Kanten zwischen Aufgaben

Karte #109 I0109 (K1 = F0154/R00166, Bubbles B1783–B1793; Oberfläche #314 = F0155/R00167, B1794–B1799; Weckruf #315 = F0156/R00168, B1800–B1802) · ADR-0120, A00179, Migration 0057 · Stand `karte/109` b6b10084 · Label `sicherheit`
Ziel im Projekt: `Dokumentation/Sicherheit/Angriffsmatrix-I0109.md` (legt der Director ab). Verfasst vom security-reviewer, Lauf 109-security-reviewer-1, 2026-12-16.

Schutzziele, gegen wen:
1. **Sichtbarkeit** — wer eine Aufgabe nicht sehen darf, erfährt weder Nummer, Titel, Zahl noch Marker von ihr aus Kanten (ADR-0089-Differenztest, „Welt ohne Kante“). Gegen A1/A2.
2. **Recht** — nur wer an der wartenden Aufgabe `bearbeiten` hat, setzt oder entfernt ihre Kante; Eingeladene nie; Agent nie mehr als sein Benutzer. Gegen A1.
3. **Kreisfreiheit** — im Graphen steht nie ein Kreis, auch nicht im Wettlauf und nie wegen eines Deckels. Gegen A3 (Wettläufer) und A4 (Agent).
4. **Arbeitsgrenzen / Verfügbarkeit** — Kreisprüfung, Obergrenzen 20/200/50 und das eine Schloss lassen einen Konto-Inhaber weder Arbeit noch Verbindungen in einer Größenordnung binden, die den Rest der Anwendung ausbremst.
5. **Ehrliche Weckrufe** — Meldungen nennen nur die Aufgabe, deren Board sie erreichen, nie das Gegenstück.

Akteure (Testwelt unten): **A0** ohne Konto · **A1** `jb` eingeladen auf „Entwicklung“ (nur lesen) · **A2** `pq` Eigner von „Personal“, kein Recht auf „Entwicklung“ (fremder Mandant: `pq` gegen `E…`, `mi`/`fm`/`jb` gegen `P…`) · **A3** `mi` bearbeiten auf „Entwicklung“ (Kontrolle) · **A3b** `fm` bearbeiten auf „Entwicklung“ (zweiter Setzer) · **AG** Agent: Key von `mi` mit `X-KanbanE-Wer: ag` · **SA** Superadmin (sieht und setzt über alle Boards).
Linien: **L1** Interactor (Integrationstest, Fake-Haken) · **L2** echtes Programm über den Einstieg (Kestrel mit eigener Zertifizierungsstelle, eigene Test-Datenbank, freier Port). **L3** (Proxy/Webserver) gibt es im Projekt nicht — Kestrel steht direkt vor der Anwendung (siehe „Nicht abgedeckt“).
Kontrollpaar (muss heute NICHT, danach UND immer gehen): K0 `PUT /api/aufgaben/<E1>/braucht/<E2>` als `mi` (Sitzung) → 200 mit Leseantwort von E1, E2 unter `braucht`; danach `DELETE` derselben Kante → 200. Eine Matrix, die auch K0 sperrt, misst nichts. **Heute: 404 `weg.unbekannt`** (Weg fehlt; geprobt). Zum Beleg, dass die Messmethode taugt, laufen die übertragbaren Zeilen unten gegen den Bestandsweg `PUT /api/aufgaben/{guid}/signale/{schluessel}` (gleicher Bauplan wie die neuen Wege, ADR-0048 3-A): dort ist K0 = 200.

## Testwelt (für Integrations- und Akzeptanztest, Marker in Titeln)

| Name | Inhalt |
|---|---|
| Boards | `entwicklung` (E): `mi` administrator, `fm` bearbeiten, `jb` eingeladen · `personal` (P): `pq` administrator, sonst niemand |
| Aufgaben | `E1…E6` auf E (Titel enthält `MARKE-E<n>`), `P1…P6` auf P (Titel `GEHEIM-P<n>`), `Z` ohne Board (nur SA sieht sie), `M1` auf E **und** P (Mehrboard) |
| Agent | `ag` (art agent) mit Key von `mi`; Keys für `mi`, `jb`, `fm`, `pq` |
| Kanten setzt | nur SA oder ein Konto mit Recht an beiden Seiten (Welt W1); Welt W0 = gleiche Welt ohne diese Kante |

Differenztest-Vorschrift: Antwort in W0 und W1 für denselben Leser **byte-gleich** (Status, Kopfzeilen außer `Date`, Körper, Länge), mit **Positivkontrolle**: SA (oder ein Leser mit Sicht auf beide Enden) sieht den Unterschied.

## Bits, die hingenommen sind — und genau so viel (Obergrenze des Lecks)

| Bit | Wer sie hinnimmt | Was verraten werden darf | Was nie |
|---|---|---|---|
| **Bit 1** Kreis über Unsichtbares | PO #109 (2) | „zwischen den zwei Aufgaben, die der Aufrufer nennt und sieht, gibt es einen Weg“ | Pfad, Länge, dritte Nummer, Titel, Zwischenaufgabe, Anzahl |
| **Bit 1b** Größenbit `zu-verzweigt` (neu, bitte bestätigen, E-C) | Vorschlag | „von B aus sind mehr als 2 000 Aufgaben oder 100 Ebenen erreichbar (auch unsichtbare), A nicht unter den zuerst besuchten“ | die Zahl, welche Aufgaben, ob sichtbar |
| **Bit 2** `ziel-voll` / `zu-viele` | PO #109 (8) (`ziel-voll`); `zu-viele` und `verwandt` entsprechend (E-C) | „B hat ≥ 200 Nachfolger (auch unsichtbare)“, „A hat ≥ 20 Vorgänger“, „≥ 50 verwandte“ | irgendeine Zahl kleiner als die Grenze, `gebrauchtVon`/`braucht` mit Gesamtzahl, Marker |
| **Bit 3** `wartet: true` wegen eines Platzes auf unsichtbarem Board | PO #109 (1) (fester Hilfesatz, kein Zusatz je Eintrag) | „B ist nicht erledigt“, obwohl auf allen sichtbaren Boards in der Erledigt-Spalte | Boardname, Anzahl der Boards, Grund |
| **Bit 4** Weckruf-Zeitbit (neu, E-D) | Vorschlag | „an dieser Aufgabe hat sich (für den Leser unsichtbar) ein Vorgänger geändert“ — Meldung `aufgabe.geaendert` an einem Board, auf dem der Vorgänger nicht liegt | GUID/Nummer/Titel des Vorgängers, Spalte, Richtung |

Alles andere ist ein Befund. Jede Zeile unten, die ein Bit berührt, nennt es.

## Matrix

Spalten: **Angriff** · **Erwartung (Zustand danach)** · **Abnahme-Probe** (Ebene; Zähler statt Wanduhr) · **heute** (geprobt gegen Instanz auf b6b10084, oder „Analog“ = Bestandsweg Signale, oder „Weg fehlt“ = 404 `weg.unbekannt`) · **Muss/Sollte** (Projektschwelle: Muss nur Sicherheit/Nutzerschaden) · **Bubble**.
Allgemein „Zustand unverändert“ heißt immer: Zähler Zeilen `AufgabeBraucht`/`AufgabeVerwandt`, Historienzeilen, gesendete Meldungen, `Version` und `GeaendertAm` beider Aufgaben — vorher = nachher.

### G1 Tür: Methode, Pfad, Form, Körper, Übertragung (vor jeder Datenbank)

| # | Angriff | Erwartung | Abnahme-Probe | heute | M/S | Bubble |
|---|---|---|---|---|---|---|
| Z01 | ohne Sitzung/Key, alle vier Wege + Lesen | 401 `anmeldung.erforderlich`, Zustand unverändert, nichts über Aufgaben | L2 je Weg: A0 | 401 auf allen Methoden des neuen Pfads (geprobt; catch-all fordert Login) | Muss | B1791 |
| Z02 | falsche Methode (`GET/POST/HEAD/OPTIONS`, `POST` + `X-HTTP-Method-Override: DELETE`) auf `/braucht/…` und `/verwandt/…` | 404 `weg.unbekannt` (oder 405), Kante unverändert, Override-Kopf ignoriert | L2: Kante vorher setzen, nach jeder Variante Kante noch da | `GET/POST` heute 404 `weg.unbekannt` (geprobt); Override: Weg fehlt | Muss | B1791 |
| Z03 | Pfad-GUID der wartenden Aufgabe und des Gegenstücks in Varianten: GROSS, `{…}`, `%7B…%7D`, ohne Bindestriche, doppelt kodiert (`%252D`), `%00`, Fullwidth-Ziffer, `/` am Ende, `/../` | genau **eine** Dekodierung (Kestrel): GROSS und `%2D` sind dieselbe Aufgabe (200 wie Klein), alle übrigen 400 `aufgabe.ungueltig` bzw. `pfad.ungueltig`/Kestrel-400, **beide** GUIDs geprüft (Gegenstück zuerst falsch + Pfad richtig → 400, nie 404, nie 500) | L1 Form-Test beide Parameter; L2 Tabelle der Varianten × zwei Positionen | Analog Signale (geprobt): GROSS 200, `%2D` 200, `{…}` 400, `%7B` 400, `%252D` 400, ohne `-` 400, `%00` 400 leer, Fullwidth 400, `/` am Ende 404 `weg.unbekannt`, `/../` 400 `pfad.ungueltig` | Muss | B1791 |
| Z04 | Selbst-Kante in Schreibweisen: `A braucht a` (GROSS), `%2D`, identisch | 400 `abhaengigkeit.selbst` **ohne Datenbankzugriff** (Rundreisen 0), verglichen als geparste GUID, nie als Text; `DELETE` ebenso 400 | L1 mit Zähler Rundreisen = 0; L2 | Weg fehlt | Sollte (der `CHECK` fängt es als 500, kein Schaden) | B1791 |
| Z05 | `verwandt` zu sich selbst (`PUT/DELETE …/verwandt/<A>` auf A) — **Lücke im Plan**: ADR/R00166 nennen „selbst“ nur für `braucht`; `CHECK (NiedrigId < HochId)` weist die Zeile ab → Datenbankfehler → 500 | 400 `abhaengigkeit.selbst` vor der Datenbank, Zustand unverändert (E-A) | L1 + L2, Rundreisen 0; Mutant: Prüfung nur für `braucht` → rot | Weg fehlt | Sollte | B1790, B1791 |
| Z06 | Körper: `Content-Length: 0` | 200 (Kontrolle) | L2 | Analog 200 | Muss | B1791 |
| Z07 | Körper `{}` (2 Byte), 16 384 Byte | 400 `anfrage.ungueltig`, Zustand unverändert | L2 je Weg | Analog: 400 | Muss | B1791 |
| Z08 | `Content-Length: 16385` | 413 `anfrage.zu-gross`, Verbindung `close`, vor jeder Datenbank | L2 je Weg (4 Wege), Zähler Rundreisen 0 | Analog: 413 | Muss | B1791 |
| Z09 | `Transfer-Encoding: chunked`, 1 MiB in 64-KiB-Stücken | 413, Server liest höchstens 16 KiB + ein Stück, bricht ab | L2 je Weg | Analog: 413 | Muss | B1791 |
| Z10 | langsames Tröpfeln: `Content-Length: 5000`, 1 Byte/s; chunked 1 Byte/s; Kopf, dann Schweigen | 408 `anfrage.zu-langsam` nach der Mindestrate-Frist, Verbindung frei, **kein Schloss genommen, keine Datenbankverbindung gehalten** (Zähler offene Verbindungen während des Tröpfelns = Ausgangswert) | L2 je Weg; währenddessen Zähler offene SQL-Sitzungen (`sys.dm_exec_sessions`) | Analog: 408 nach ≈ 6 s in allen drei Formen (geprobt) | Muss | B1791 |
| Z11 | Reihenfolge Tür: ungültige GUID **und** Körper 16 385 | 400 `aufgabe.ungueltig` zuerst (Form → selbst → Körper → Datenbank, ADR-0120 E4) | L2 | Analog: Form vor Körper (Code gelesen: `Aufgabensignalendpunkt`) | Sollte | B1791 |

### G2 Rechte, Sichtbarkeit, 404-Gleichheit (Reihenfolge 401 → 400 → 404(A) → 403 → 404(Gegenstück) → Schloss)

| # | Angriff | Erwartung | Abnahme-Probe | heute | M/S | Bubble |
|---|---|---|---|---|---|---|
| Z20 | **Eingeladener**, alle vier Wege × {Sitzung, Key} × Gegenstück {sichtbar `E2`, unsichtbar `P1`, unbekannte GUID, Aufgabe ohne Board `Z`} = 32 Zellen | 403 `recht.fehlt`, **byte-gleich in allen 32 Zellen**, Zustand unverändert; ein Eingeladener erfährt aus der Antwort nichts über das Gegenstück | L2 Raster; **Allquantor** (ADR-0088): Test über die Wegliste — jeder Weg mit Pfad `…/braucht/…` oder `…/verwandt/…` trägt Wirkung `aufgabe`/Stufe `bearbeiten`; Mutant „Recht an A weggelassen“ → rot | Analog Signale (geprobt): `jb` Sitzung 403, `jb` Key 403, `jb` Key + `Wer: mi` 403 `wer.keine-vertretung`, `jb` Key + `Wer: ag` 403 | **Muss** | B1789, B1790, B1792 |
| Z21 | Aufgabe im Pfad unsichtbar (`mi`/`jb` → `P1`) mit Gegenstück {`E2`, `P2`, unbekannt}; und Pfad-GUID unbekannt | 404 `aufgabe.nicht-gefunden`, **byte-gleich** zu „GUID gibt es nicht“, unabhängig vom Gegenstück und vom Recht (`jb` bekommt hier 404, nicht 403) | L2: Signaturen (Status, Kopfzeilen ohne `Date`, SHA des Körpers, Länge) aller Zellen gleich | Analog Signale (geprobt): 4 Signaturen identisch (404, 35 Byte) | **Muss** | B1789, B1792 |
| Z22 | Gegenstück unsichtbar (`mi` setzt `E1 braucht P2`) / unbekannte GUID / `Z` (ohne Board, für `mi` unsichtbar) | 404 `aufgabe.nicht-gefunden` byte-gleich in allen drei Fällen und gleich zu Z21; **nach** dem Rechtsprüfen (nur wer an A schreiben darf, bekommt überhaupt diese Antwort) | L2 Signaturvergleich; L1 Reihenfolge mit Haken | Weg fehlt (Muster Analog ✓) | **Muss** | B1789 |
| Z23 | Fremder ganz ohne Recht auf A (`pq` → `E1`) | 404 (nicht 403), byte-gleich zu Z21 | L2 | Analog: 404 ✓ | Muss | B1789 |
| Z24 | Zweiter Setzer `fm` (bearbeiten auf E) | 200 wie K0 (Kontrolle: Recht gilt für alle mit `bearbeiten`, nicht nur den Anleger) | L2 | Analog 200 ✓ | Muss | B1789 |
| Z25 | Recht nur am **Gegenstück**, nicht an A (`A` eingeladen, `B` bearbeiten) | 403 (Recht gilt an der wartenden Aufgabe); Gegenprobe: Recht an A, an B nur lesen/eingeladen → 200 (gewollt, ADR-0120 E4) | L1 je Richtung; Mutant „Recht an B statt A“ → rot | Weg fehlt | Muss | B1789 |
| Z26 | `verwandt`: Pfad-Aufgabe ist der Anker; `PUT …/verwandt/<A>` aus Sicht von B (vertauscht) | zweiter Aufruf mit vertauschten Enden = **eine** Zeile (Wiederholung 200, nichts neu geschrieben); Recht je Aufruf an der Pfad-Aufgabe | L1: Zeilenzahl 1 nach beiden Richtungen; Rücklese-Probe 100 zufällige GUID-Paare in beiden Richtungen (SQL ordnet `uniqueidentifier` nach der **letzten** Gruppe, .NET nach der ersten — geprobt: `…0002` vs `00000001-…0001` ergibt SQL a>b, .NET a<b) | Weg fehlt; Ordnungsunterschied **geprobt** | Muss (Zeile fehlt sonst ⇒ jede zweite Kante 500) | B1784, B1786, B1790 |
| Z27 | Superadmin, Mehrboard-Aufgabe `M1`, Aufgabe ohne Board `Z` | SA setzt `Z braucht E1` → 200; `mi` sieht `Z` nie (404); `M1` sichtbar über E für `mi`, Kante an M1 sichtbar, Kreis/Lage über beide Boards (S1–S6, Superadmin sieht beide) | L1 Sichtbarkeitstest erweitert | Weg fehlt | Muss | B1792 |
| Z28 | **Agent**: Key `mi` ohne Kopf; mit `Wer: mi`; mit `Wer: ag`; `Wer: jb` (keine Vertretung); `Wer: nobody`; `Wer: Mi`; leer; doppelt; Sitzung mit `Wer`-Kopf | ohne Kopf/`mi`/`ag`: 200, Historienzeile unter der **Person** (`mi`, `ag`), Benutzer `mi` vermerkt; `Wer: jb` 403 `wer.keine-vertretung`; `nobody` 403 `wer.unbekannt`; `Mi`, leer, doppelt 400 `wer.ungueltig`; Sitzung + `Wer`: Kopf ohne Wirkung (Historie unter dem Sitzungsbenutzer); **Agent nie mehr als sein Benutzer**: Key `jb` + `Wer: ag` → 403 `recht.fehlt`, Key `mi` + `Wer: ag` → `P1` 404 | L1 Historie lesen (Person und Benutzer); L2 Raster | Analog Signale (geprobt): alle Antworten wie erwartet; Sitzung + Kopf 200 (Kopf unbeachtet) | **Muss** (Leitplanke 6) | B1789, B1791 |
| Z29 | Key im Query (`?key=…`), Key in Cookie | 401, kein Fallback auf den Query | L2 | Analog: 401 ✓ | Muss | B1791 |
| Z30 | Wiederholung: dasselbe `PUT` zweimal, `DELETE` einer nicht vorhandenen Kante, `DELETE` zweimal | 200 mit **demselben** Stand (Leseantwort byte-gleich), Zähler Historie/Meldungen/Version unverändert; Positivkontrolle: erster Aufruf **hat** Historie und Meldungen erzeugt (Zähler > 0) | L1 aufzeichnender Verteiler + gestellte Uhr | Weg fehlt | Muss (falscher Stand) | B1789 |
| Z31 | Kein Versionssprung | `Version` und `GeaendertAm` beider Aufgaben nach `PUT`/`DELETE` unverändert; ein offenes Fenster mit Titelentwurf (`PATCH version=n`) bleibt gültig, kein 409 an Fremden | L1 + L2: nach Kante `PATCH` mit alter Version → 200 | Analog **rot**: Signale erhöhen die Version (`ErhoeheStandAsync`) — hier **nicht** nachbauen | Muss (Nutzerschaden: falsche 409) | B1789, B1790 |

### G3 Kreis, Orakel, Deckel (Schutzziele 1 und 3)

| # | Angriff | Erwartung | Abnahme-Probe | heute | M/S | Bubble |
|---|---|---|---|---|---|---|
| Z40 | **Kreis über sichtbare Zwischenaufgabe**: `E1 braucht E2`, `E2 braucht E3`; `mi`: `E3 braucht E1` | 409 `abhaengigkeit.kreis`, nichts geändert | L1 + L2 | Weg fehlt | Muss | B1789 |
| Z41 | **Kreis über unsichtbare Zwischenaufgabe** (Bit 1): SA setzt `E1 braucht P2`, `P2 braucht E3`; `mi`: `E3 braucht E1` | Antwort **byte-gleich** zu Z40 (Status, Kopfzeilen, Körper, Länge); Körper nennt genau `abhaengigkeit.kreis` und höchstens die zwei vom Aufrufer genannten Nummern (PO (11)), nie `P2`/dritte Nummer/Titel/Länge/Pfad; dasselbe bei 5 unsichtbaren Zwischenaufgaben und bei Zwischenaufgabe auf archiviertem/ohne Board | L2 Signaturvergleich Z40 ↔ Z41 ↔ Z41 mit Kette 5; Probe der Zahlen im Körper: nur Nummern von `E3` und `E1` | Weg fehlt | **Muss** | B1789, B1792 |
| Z42 | Reihenfolge der Abweisungen als zweites Merkmal: Aufruf, der zugleich `zu-viele` **und** Kreis wäre; Aufruf, der Kreis **und** `zu-verzweigt` wäre | festgelegte Reihenfolge Obergrenzen → Kreis → Deckel, **dokumentiert und getestet**; kein Zustand, in dem die Wahl der Meldung etwas anderes verrät als Bit 1, Bit 1b, Bit 2 | L1: je Kombination genau ein Code; Tabelle in der Testdatei | Weg fehlt | Muss (Leck) | B1789 |
| Z43 | **Größenbit** (Bit 1b): B hat 2 100 erreichbare Vorgänger, davon 2 000 unsichtbar; `mi` setzt `X braucht B` | 409 `abhaengigkeit.zu-verzweigt`, Text fest, **keine Zahl**; nichts geändert; gleicher Code, ob die 2 100 sichtbar oder unsichtbar sind (byte-gleich) | L1 mit Kantenholer-Fake, L2 mit gebautem Graphen (Aufbau per SA) | Weg fehlt | Muss | B1785, B1789 |
| Z44 | **Spanne des Deckels** (Gelerntes „Wert als Spanne“): genau 2 000 besuchte, A als 2 000. besuchte → `kreis`; A als 2 001. → `zu-verzweigt`; genau 100 Ebenen, A auf Ebene 100 → `kreis`; Ebene 101 → `zu-verzweigt`; 2 000 ohne A → frei (200) | kein stilles „frei“ nach dem Deckel; Mutanten „Deckel ignoriert“, „zu groß“ (3 000), „zu klein“ (1 000) rot | L1 reine Kreisprüfung (B1785), Zähler **geholte Kantenzeilen** je Prüfung ≤ 20 × 2 000 + 20 und **Abfragen ≤ 100 + 1** | Weg fehlt | **Muss** (Kreis durchgelassen = falscher Stand) | B1785 |
| Z45 | **Raute-Kette** 30 Stufen (61 Aufgaben, 2³⁰ Pfade) | richtiges Ergebnis, jede Aufgabe **genau einmal** geholt (Zähler), Arbeit ∝ Aufgaben, nicht Pfade | L1 Zähler | Weg fehlt | Muss (Verfügbarkeit) | B1785 |
| Z46 | `verwandt` zählt nie für den Kreis; `braucht` und `verwandt` auf demselben Paar nebeneinander | `E3 verwandt E1` trotz Kette 200; beides nebeneinander erlaubt | L1 | Weg fehlt | Muss | B1790 |
| Z47 | Entfernen: `DELETE` einer Kante schließt nie einen Kreis; trotzdem nimmt es das Schloss und zählt Meldungen/Historie wie Setzen | Kante weg, 1 Historienzeile `aufgabe.braucht-entfernt` mit `vorgaengerId` (Id, nie Nummer), Meldungen je Board einmal | L1 | Weg fehlt | Muss | B1789 |

### G4 Wettlauf (deterministisch, Haken — keine Thread-Zufallsprobe)

| # | Angriff | Erwartung | Abnahme-Probe | heute | M/S | Bubble |
|---|---|---|---|---|---|---|
| Z50 | **Zwei Kanten ohne gemeinsamen Endpunkt, die zusammen einen Kreis schließen** (ADR-0120 E3): Ketten `E5→E6` und `E7→E8` (jeweils „braucht“), gleichzeitig `E8 braucht E5` und `E6 braucht E7` | genau eine gesetzt, die andere 409 `kreis`; Volldurchlauf des Graphen findet keinen Kreis | **Haken zwischen Kreisprüfung und `INSERT`** (`Abhaengigkeitshaken.NachDerPruefung`): erster Aufruf wartet im Haken, in der Lücke läuft der zweite komplett durch; erwartet: der zweite **blockiert am Schloss** (Haken-Zähler: zweiter erreicht die Prüfung erst nach Commit des ersten); Mutanten: Schloss weglassen, Schloss **nach** der Prüfung nehmen, Schloss nur auf Aufgabenzeilen (UPDLOCK der Enden) → alle rot | Weg fehlt | **Muss** | B1789 |
| Z51 | 20 Threads, Kette aus 20 Aufgaben, Kanten zufällig in beide Richtungen, 100 Läufe | nach jedem Lauf Volldurchlauf: 0 Kreise; kein Lauf mit 500/Verklemmung (SQL-Fehler 1205 = Fehler) | L1 (Zufallsprobe **nur** als Ergänzung zu Z50, nie als einzige) | Weg fehlt | Muss | B1789 |
| Z52 | Wettlauf um die **Obergrenze**: 21. Kante an A (20 sind da) von zwei Threads; 201. Nachfolger an B; 51. verwandte | genau eine kommt durch (nach der 20./200./50.), keine 21./201./51.; Spanne: genau 20, 200, 50 erlaubt | Haken **nach dem Zählen, vor dem Einfügen** + zweiter Aufruf in der Lücke; Zähler Zeilen nach dem Lauf ≤ Grenze | Weg fehlt | Sollte bei Überschreitung durch Wettlauf (Obergrenzen schützen Arbeit, kein Datenverlust); die **sequentielle** Spanne ist Muss (Z60) | B1786, B1789 |
| Z53 | Wettlauf Setzen ↔ Löschen/Archivieren des Gegenstücks (**forward, I0112/I0111**): `PUT E1 braucht E9` gleichzeitig mit endgültigem Löschen von `E9` | kein verwaister Eintrag, kein 500 (Fremdschlüsselfehler 547 ist kein zulässiger Ausgang); der Löschweg nimmt **dasselbe Schloss** oder prüft nach | wird Pflichtzeile von I0112 (Architekturtest „Löschung von `dbo.Aufgabe` nennt beide Tabellen“ + Haken-Probe) | Weg fehlt; I0112 nicht auf dieser Karte | Sollte (latent) | I0112 |
| Z54 | Verklemmung mit den bestehenden Schreibern derselben Aufgaben (Signal, Zuständige, Bewegen, Kommentar) gleichzeitig mit Kanten an denselben Aufgaben | **kein** SQL-1205/Timeout; feste Sperrreihenfolge dokumentiert: erst Wächterzeile, dann nur Zeilen, die kein anderer Schreiber vor der Wächterzeile nimmt (der Weg nimmt **keine** `UPDLOCK` auf `dbo.Aufgabe`) | L1: 20 × (Kante ↔ Signal ↔ Bewegen) auf denselben zwei Aufgaben, 0 Fehler | Weg fehlt; Signalweg nimmt `UPDLOCK` auf die Aufgabenzeile zuerst (Code gelesen, `SperreStandAsync`) | Sollte | B1789 |

### G5 Obergrenzen und Verfügbarkeit (Schutzziel 4)

| # | Angriff | Erwartung | Abnahme-Probe | heute | M/S | Bubble |
|---|---|---|---|---|---|---|
| Z60 | Spanne 20/200/50 (sequentiell) | genau 20 `braucht` an A erlaubt, 21. → 409 `abhaengigkeit.zu-viele`; B mit 200 Nachfolgern, 201. → `ziel-voll`; verwandt 50 je Seite, 51. → `zu-viele` bzw. `ziel-voll`; Wiederholung der vorhandenen 20. Kante → 200 (nicht „zu-viele“); Mutanten „Grenze ignoriert“ / „zu groß“ / „zu klein“ rot | L1 Spanne; Wortlaute aus R00166 K9 wörtlich | Weg fehlt | **Muss** | B1789, B1790 |
| Z61 | **Bit 2**: wie viel verrät die Obergrenze? `ziel-voll`/`zu-viele` zählen unsichtbare Kanten mit | Meldung nur „voll“; **nirgends** eine Zahl unsichtbarer Kanten: `gebrauchtVon`/`braucht`/`verwandt` der Leseantwort enthalten nur sichtbare Gegenstücke, kein Feld „insgesamt“, keine Länge ≥ Grenze als Hinweis; Differenztest: 5 unsichtbare Nachfolger/Vorgänger → Leseantwort byte-gleich zu W0 | L1 + L2 Differenztest mit Positivkontrolle SA | Weg fehlt | **Muss** (nur das eine Bit) | B1787, B1792 |
| Z62 | **Kapazität einer fremden Aufgabe füllen** (Griefing): `jb` (nur eingeladen auf „Entwicklung“) hat auf einem eigenen Board `X` 200 Aufgaben `X1…X200` mit `bearbeiten` und setzt `X_i braucht E1` (E1 ist für ihn sichtbar, nicht bearbeitbar) | `E1` kann danach keinen weiteren Nachfolger mehr bekommen (`ziel-voll` für `mi`); `mi` kann die Kanten **nicht** entfernen (Recht gilt an der wartenden Aufgabe) — Dienstverweigerung an einer Aufgabe, an der der Angreifer kein Recht hat | Probe: 200 `PUT` mit `jb`, danach `mi`: `E4 braucht E1` → 409 `ziel-voll`; Ausweg prüfen (E-E) | Weg fehlt | Sollte (E-E) | B1789 |
| Z63 | **Schloss und Verbindungen** (die neue Klasse, geprobt): ein Konto schickt 150 gleichzeitige gültige Schreibaufrufe, die alle am einen Schloss warten (jeder hält dabei eine SQL-Verbindung, Pool 100) | **wartende Schreiber halten keine Datenbankverbindung**: höchstens K = 8 Verbindungen gleichzeitig in den vier Wegen, weitere warten **vor** dem Öffnen (async, begrenzte Warteschlange) und werden ab Länge L = 32 mit 429/503 `abhaengigkeit.beschaeftigt` (`Retry-After`) abgewiesen; Lesepfade (`GET /api/boards/{slug}`, `GET /api/aufgaben/{guid}`) bleiben unberührt: **Zähler** gleichzeitig offene SQL-Sitzungen der Instanz während der Last ≤ Ausgangswert + K + Reserve; **Schloss-Haltezeit = ein Stapel**: Prüfung als **ein** T-SQL-Stapel (Schleife je Ebene serverseitig) → Rundreisen unter dem Schloss ≤ 4 (nicht ≤ 100 + c) | L2: 150 Threads, parallel `GET board` je 0,5 s; Zähler per `sys.dm_exec_sessions`/Pool-Statistik; zusätzlich Haken, der das Schloss 2 s hält → Wartende ≤ K Verbindungen; `SET LOCK_TIMEOUT` ≤ 5 s → 409/503 `abhaengigkeit.beschaeftigt`, nie 500 | **Klasse heute geprobt am Bestandsweg** (wartende Schreiber an einer Aufgabenzeile, Zeile 22 s von außen gehalten): **60** gleichzeitige `PUT …/signale/…` → `GET /api/boards/entwicklung` **0,0 s**; **150** → `GET /api/boards/entwicklung` **14,1 s** (Pool erschöpft, danach 150 × 200 nach ≈ 20 s). Mit dem **globalen** Schloss trifft das jede Aufgabe, ein Konto reicht, und die Haltezeit wächst mit der Kettenlänge bis 100 Rundreisen | **Muss** (Programm für alle nicht mehr bedienbar, ein Konto, Weg mit Konto = `Wichtig`) | B1786, B1789 |
| Z64 | **Kosten je Aufruf als Zähler** (Schloss-Haltezeit): beste Fall (Kante ohne Vorgänger), schlechtester (Kette 100 Ebenen, 2 000 Aufgaben, Deckel genau getroffen) | Zähler besuchte Aufgaben ≤ 2 000, Ebenen ≤ 100, geholte Kantenzeilen ≤ 40 020, Rundreisen unter dem Schloss ≤ 4; Protokollzeile `aufgabe.abhaengigkeit` mit besuchter Zahl; Warnung ab Wartezeit am Schloss 250 ms (Zähler `schloss.wartezeit.ueberschritten` > 0 nur im Haken-Test) | L1 Zähler; **keine Wanduhr** als Gate (Last des Rechners) | Weg fehlt | Sollte | B1785, B1786 |
| Z65 | **Poison**: ein Konto mit `bearbeiten` an einer geteilten Aufgabe `B` baut dort eine Vorgängerkette > 100 Ebenen (oder > 2 000 erreichbar); ein anderer will `X braucht B` setzen | 409 `zu-verzweigt` für ihn (Bit 1b), aber **er behält seine anderen Kanten**; Ausweg: Eigner kann die Kette kürzen; **kein** Zustand, in dem `zu-verzweigt` das Entfernen blockiert (`DELETE` prüft keinen Kreis, kein Deckel) | L1: `DELETE` in überlasteter Welt → 200 | Weg fehlt | Sollte | B1789 |
| Z66 | Anfragenflut mit ungültigen Eingaben (400/404/403) | rechnet nicht mit dem Schloss: alle Abweisungen vor dem Schloss kosten **0** Zugriffe auf die Wächterzeile (Zähler) | L1 Zähler Schlossnahmen = 0 bei 400/401/403/404 | Weg fehlt | Muss | B1789 |

### G6 Lesen, Karte, Sichtbarkeit (Schutzziel 1) — Leseantwort und Board-Antwort

| # | Angriff | Erwartung | Abnahme-Probe | heute | M/S | Bubble |
|---|---|---|---|---|---|---|
| Z70 | **Differenztest Leseantwort**: W1 hat `E1 braucht P2` (Marker `GEHEIM-P2` im Titel), Leser `mi`/`jb`/`fm`/`pq(E1→404)` | `GET /api/aufgaben/<E1>` für `mi`/`jb`/`fm` byte-gleich zu W0 (auch `version`); `abhaengigkeiten.braucht` leer; kein Marker, keine GUID von `P2`, keine Zahl; SA und `pq` (Leser von P) sehen den Unterschied (Positivkontrolle) | L1 Sichtbarkeitstest S1–S6 um die Kante; Marker in allen Antworten des Lesers suchen (GUID, Nummer, Titel) | Weg fehlt (`abhaengigkeiten` fehlt in der Leseantwort heute — Schlüssel geprobt: 19 Felder) | **Muss** | B1787, B1792 |
| Z71 | **Differenztest Board-Antwort** (`wartet`): dieselbe Welt, `jb`/`mi` lesen `GET /api/boards/entwicklung` | byte-gleich zu W0; kein `wartet`, kein `+N`, keine Zahl unsichtbarer Vorgänger; **Positivkontrolle**: bei sichtbarem offenem Vorgänger `wartet: {anzahl: 1, erste: [n]}` | L1 + L2; Mutanten „Filter auf Sichtbarkeit weglassen“ (Zählung über alle) → rot | Weg fehlt | **Muss** | B1788, B1792 |
| Z72 | Gemischt: `E1 braucht E2` (sichtbar offen), `E1 braucht P2` (unsichtbar offen), 3 weitere unsichtbare | `wartet.anzahl = 1`, `erste = [2]`; **nicht** 5; ohne offenen sichtbaren Vorgänger kein Zeichen (nur-unsichtbar = Zustand 0) | L1 | Weg fehlt | Muss | B1788 |
| Z73 | **Bit 3**: `E2` liegt auf E in der Erledigt-Spalte und auf P (unsichtbar für `mi`) außerhalb; `E1 braucht E2` | `wartet: true` (PO #109 (1)); Hilfesatz **fest**, kein Boardname, keine Anzahl der Boards, **kein** zweites Feld, das den Grund nennt; für `pq` (sieht beide Boards) gleiche Antwort | L1 Differenz: W-a (E2 nur auf E, erledigt → wartet false) vs W-b (E2 zusätzlich auf P offen → wartet true) — der **einzige** Unterschied ist `wartet`-Zustand, nie ein weiteres Byte | Weg fehlt | Muss (nur das Bit) | B1787, B1788 |
| Z74 | Nummer in `erste`: `E2` ohne Nummer (Aufgabe ohne Board, nur SA sichtbar) und `E2` mit Nummer aus fremdem Kreis (`personal#5` über sichtbares Board) | keine Kreisnamen unsichtbarer Boards geleakt, die nicht ohnehin aus der Aufgabe selbst folgen; Aufgabe ohne Nummer nur im Fenster mit Titel | L1 | Weg fehlt | Sollte | B1788 |
| Z75 | **Zähler Board lesen**: Kartenseite 51 Karten × 20 Vorgänger, Erledigt-Spalte 1 000 vs 10 000 Karten (B1783, K10) | genau **eine** Anweisung je Seite, gelesene Zeilen **gleich** bei 1 000 und 10 000 (≤ 51 × 20 × Plätze der Vorgänger), unabhängig von der Spaltengröße; Sichtbarkeitsfilter **in** dieser Anweisung | L1 Zähler Serverrundreisen + gelesene Zeilen | Weg fehlt | Muss (Verfügbarkeit, Leitplanke 12) | B1783, B1788 |
| Z76 | Historie: die Zeilen `aufgabe.braucht`/`aufgabe.verwandt` an der Pfad-Aufgabe tragen `vorgaengerId`/`andereId` des Gegenstücks | **jede** Stelle, die diese Historie je liest, zeigt Kantenzeilen nur für sichtbare Gegenstücke (sonst steht die GUID eines für den Leser unsichtbaren `P2` im Verlauf von `E1`); Hinweis an die Karte des ersten Historienlesers (I0092): Differenztest mit Marker | latent: heute **kein** Lesepfad der Aufgabenhistorie (Leseantwort-Schlüssel der Aufgabe geprüft, kein `verlauf`) — Pflichtzeile für den ersten Leser | Weg fehlt; Leser fehlt | Sollte (latent) | B1792 (Notiz) |
| Z77 | Protokoll: nach jeder Zeile oben Logordner nach Markern (`MARKE-E2`, `GEHEIM-P2`, Titelteile) durchsuchen | 0 Treffer; Zeile `aufgabe.abhaengigkeit` mit Aufgabe-Id, Gegenstück-Id, Art, Richtung, Ergebnis, besuchter Zahl vorhanden (Positivkontrolle), nie Titel/Nummer | L2 Logdatei lesen | Weg fehlt | Muss (Leitplanke 11) | B1789, B1791 |
| Z78 | Endpunktbeschreibung | Kurzform ≤ 24 576 B, Vollform ≤ 49 152 B, keine Grenze angehoben; Fehlercodes `abhaengigkeit.*` je Weg; `BeschreibungspruefungTests` grün | Gate | Bestand 13 029 / 37 472 B (Bericht ADR-0120) | Sollte | B1791 |

### G7 Meldungen (Schutzziel 5; Zeile 8 der Kandidaten)

| # | Angriff | Erwartung | Abnahme-Probe | heute | M/S | Bubble |
|---|---|---|---|---|---|---|
| Z80 | Meldungen eines Setzens: je Board von A einmal und je Board von B einmal `aufgabe.geaendert` (doppelte Boards einmal), **nach** dem Commit; Inhalt nur Kennung der **eigenen** Aufgabe des Boards (Meldung auf B's Board nennt B, nie A; auf A's Board nennt A, nie B) | Abonnent von B's Board erfährt nur „B geändert“ | L1 aufzeichnender Verteiler: Meldungsliste = erwartete Menge, Positivkontrolle Menge > 0; kein Feld mit der Aufgabe des Gegenstücks | Weg fehlt | Muss | B1789 |
| Z81 | Wiederholung, Fehlschläge (409/403/404/400) senden **nichts** | Zähler 0 | L1 | Weg fehlt | Muss | B1789 |
| Z82 | **Meldungsflut an ein fremdes Board** durch einen, der dort nur **lesen** darf: `jb` (eingeladen auf E, bearbeiten auf eigenem Board X) setzt/entfernt in Schleife `X1 braucht E1` | jeder echte Wechsel ist eine Meldung an E (gewollt: Fenster von E1 zeigt „gebraucht von“); **Wiederholung 0**; Flut = Rate des Angreifers, kein Verstärker (≤ 1 Meldung je Board je Aufruf; Zähler) | L1 Verstärkungsfaktor: Meldungen je Aufruf ≤ Boards(A) + Boards(B) | Weg fehlt | Sollte (E-G) | B1789 |

### G8 Oberfläche #314 (R00167, B1794–B1799)

| # | Angriff | Erwartung | Abnahme-Probe | heute | M/S | Bubble |
|---|---|---|---|---|---|---|
| Z90 | **Titel als Markup**: Titel der Gegenstück-Aufgabe `<img src=x onerror=…>`, `<b>x</b>`, `"><script>`, Titel mit `role="alert"`-Text, lange Titel mit Zeilenumbruch | im Kopf (`wartet auf #3 <Titel>`), in den Gruppen, in der Trefferliste und in den Meldungen steht der Titel als **Text** (`textContent`), kein Element wird angelegt (Zähler `img`/`script`-Elemente im Fenster = Ausgangswert, Positivkontrolle: Text mit Spitzklammern sichtbar), `alert`-Dialoge 0, CSP greift (Antwortkopf geprüft) | Browser-Test Chromium **headless**; zählend, mit Positivkontrolle | Weg fehlt; CSP `default-src 'self'` am Server geprobt (Antwortkopf vorhanden) | **Muss** | B1795, B1796, B1797 |
| Z91 | Meldungen im Fenster kommen **nur aus festen Texten** (Code → Satz) und den **zwei Nummern**, die der Nutzer gewählt hat; nie aus dem Antwortkörper des Servers | Kreis-Meldung mit den Nummern der gewählten Aufgaben; byte-gleiche Anzeige für Z40 und Z41; 404 → „Aufgabe nicht gefunden.“; 403 → „Du darfst Aufgabe #n nicht bearbeiten.“ (#n = Pfad-Aufgabe, **sichtbar**, nie das Gegenstück) | Browser-Test mit Fake-Server, der absichtlich einen Titel/Pfad im Fehlerkörper schickt: Anzeige unverändert | Weg fehlt | Muss | B1797 |
| Z92 | Suche „Nummer oder Titel“ im Eingabefeld | bietet nur sichtbare Aufgaben, **nie die Aufgabe selbst**, nie unsichtbare (Marker `GEHEIM-P…` im Suchbegriff liefert nichts); Eingabe in das Feld wird als Text gesendet, nicht in die URL ohne Kodierung (`%`, `#`, `/`, `?`) | Browser-/API-Test: Suchbegriff = Markerteil, Trefferliste ohne Marker; Positivkontrolle sichtbarer Marker | Weg fehlt (Suche über bestehenden `GET /api/aufgaben` mit Filter; Sichtbarkeit dort geprobt in I0090) | Muss | B1797 |
| Z93 | Eingeladener öffnet den Abschnitt; direkter API-Aufruf desselben Pfads | Abschnitt **ohne** Suchfeld und ohne „Entfernen“; Direktaufruf 403 (Z20) — Oberfläche ist keine Kontrolle | Browser + API | Weg fehlt | Muss | B1796, B1797 |
| Z94 | Abschnitt/Zeichen zeigen Fremdes aus **Fremdsitzung**: zweite Sitzung ändert (Agent setzt), offenes Fenster | Stand wird durch Nachlesen aktualisiert, kein Zwischenspeicher fremder Sicht über Sitzungen (Leser A sieht nie Gegenstück von Leser B); Wechsel des Benutzers im selben Browser leert Fenster | Browser-Test, zwei Sitzungen | Weg fehlt | Sollte | B1798 |
| Z95 | Hilfesatz zu „erledigt“ | fester Satz, **kein** Boardname, keine Anzahl, am Abschnitt (nicht je Eintrag) | Browser-Test, Text exakt | Weg fehlt | Muss (Bit 3 nicht erweitern) | B1796 |

### G9 Weckruf #315 (R00168, B1800–B1802)

| # | Angriff | Erwartung | Abnahme-Probe | heute | M/S | Bubble |
|---|---|---|---|---|---|---|
| Z100 | **Fehlerisolierung**: Abonnent wirft / hängt (5 s) bei einer `aufgabe.bewegt`-Meldung | `POST …/bewegen` antwortet unverändert **200**, Karte bewegt, Zustellung an Sichten und andere Abonnenten unverändert; Protokollzeile **ohne Titel**; die Antwort wartet **nicht** auf den Abonnenten (Zähler: Verteiler ruft den Abonnenten außerhalb der Anfrage-Transaktion, keine Verbindung gehalten) | L1 werfender und hängender Abonnent (Haken), Bewegen-Antwort-Zähler | Weg fehlt (Abonnentenschnittstelle fehlt, A00080) | **Muss** (Karte nicht mehr bewegbar = Nutzerschaden) | B1800 |
| Z101 | **Deckel** der Nachfolger: B mit 200 Nachfolgern auf 3 Boards bewegt | genau **ein** Nachschlagen (IX_AufgabeBraucht_Vorgaenger), je (Aufgabe, Board) **eine** Meldung, ≤ 200 × Boards je Bewegung (Zähler); 201. Nachfolger gibt es nie (Obergrenze) | L1 Zähler Abfragen = 1, Meldungen ≤ N × Boards | Weg fehlt | Muss (Verfügbarkeit) | B1801 |
| Z102 | **Inhalt**: die Meldung für Nachfolger `E1` auf `P`-Board nennt `E1`, nie `E2`/B; keine Spalte, keine Richtung, kein „wartet“ | Feldliste der Meldung = Feldliste jeder `aufgabe.geaendert` (Aufgabe) | L1 Feldvergleich | Weg fehlt | Muss | B1801 |
| Z103 | **Bit 4**: `E1` liegt auf E und P; `E2` nur auf E; ein Abonnent des Boards P (Lesender ohne Sicht auf E) | bekommt `aufgabe.geaendert E1`, obwohl sein Bild von E1 sich **nicht** ändert (B unsichtbar) — das ist das Zeitbit; alles andere (GUID von E2, Spalte) fehlt | L1 Ereignisliste: genau eine Meldung `aufgabe.geaendert E1` auf P, keine mit B | Weg fehlt | Entscheidung E-D; ohne Zustimmung des PO **Muss** (Differenz zu „Welt ohne Kante“) | B1801 |
| Z104 | **Wechsel „Erledigt heißt“** und Archivieren/Löschen von B wecken Nachfolger beider Spalten | Meldungen wie Z101; kein Nachfolger-Nachschlagen **nach** dem Löschen von B (Löschen holt die Nachfolger **vor** `LoeseAlleAsync`, I0112) | L1 Reihenfolge | Weg fehlt | Sollte (I0111/I0112) | B1801, I0112 |

### G10 Folgeknoten (nicht Teil von K1, für später notieren)

| # | Angriff | Erwartung (für F0158/F0159, wenn gebaut) | Abnahme-Probe | heute | M/S | Knoten |
|---|---|---|---|---|---|---|
| Z110 | Filter `wartet=ja/nein` (F0159, I0035) | zählt nur, was die Karte dem Aufrufer zeigt (PO #109 (11)); **kein** zweites Bit | **Differenztest**: Liste `?wartet=ja` für `mi` in W0 und W1 (unsichtbarer offener Vorgänger) **byte-gleich**; Positivkontrolle SA | Weg fehlt | Muss (beim Bau) | F0159 |
| Z111 | Nächste Karte ziehen überspringt (F0158, I0038) | dieselbe Regel wie Z110; ein Agent, der „global warten“ sähe, wäre ein zweites Bit (Zug vs. Nicht-Zug); Bewegen von Hand und Reservieren nie gesperrt | Differenztest: Zugergebnis für `ag` in W0/W1 gleich | Weg fehlt | Muss (beim Bau) | F0158 |
| Z112 | Archiviert beendet Warten (F0157, I0111) | Zeile im Fragment `Wartesicht.Offen`; Architekturtest „genau ein Text für ‚Vorgänger offen‘“; Meldung/Weckruf, Schreibsperre `409 aufgabe.archiviert` auf **A** als Wartende | Test der Folgekarte | Weg fehlt | Sollte | F0157 |

## Mutanten je Wächter (jeder einzeln abschalten — die Suite muss rot werden)

| Wächter | Mutant | muss rot werden |
|---|---|---|
| W1 Form beider GUIDs | Gegenstück-GUID ungeprüft | Z03 |
| W2 Selbst als geparste GUID | Vergleich als Text / nur Kleinschreibung | Z04 |
| W3 Körper 16 KiB, vor DB | Grenze 1 MiB oder Prüfung nach DB | Z07–Z09, Z11 |
| W4 Mindestrate | Frist verlängert / fehlt | Z10 |
| W5 Sichtbarkeit A (404) | Reihenfolge Recht vor Sicht | Z21, Z23 |
| W6 Recht an A (403) | an B geprüft / nur Rolle | Z20, Z25 |
| W7 Sichtbarkeit Gegenstück (404 byte-gleich) | 403 statt 404 / eigener Text / Kopfzeile | Z22 |
| W8 Reihenfolge Recht vor Gegenstück | Gegenstück vor Recht | Z20 (Eingeladener bekommt 404 statt 403) |
| W9 Schloss | weggelassen / nach Prüfung / nur Aufgabenzeilen | Z50, Z51, Z52 |
| W10 Obergrenzen (Spanne) | ignoriert / 21 / 19 | Z60 |
| W11 Kreisfund | Suche startet bei A statt B / findet nicht | Z40, Z41 |
| W12 Deckel | stilles „frei“ / Deckel ignoriert / 3 000 / 1 000 | Z43, Z44 |
| W13 Besucht-Menge | Aufgabe mehrfach geholt (CTE-Pfadzählung) | Z45 |
| W14 Versionssprung | `ErhoeheStand` aufgerufen | Z31 |
| W15 Wiederholung | schreibt Historie/Meldung | Z30, Z81 |
| W16 Sicht-Filter Leseantwort | alle statt sichtbare | Z70, Z61 |
| W17 Sicht-Filter Board-Antwort | Zählung über alle | Z71, Z72 |
| W18 Handelnde Person | Historie unter Benutzer statt Person | Z28 |
| W19 SQL-Ordnung `verwandt` | .NET-Ordnung | Z26 |
| W20 Verbindungsbegrenzung vor dem Schloss | weggelassen | Z63 |
| W21 Weckruf-Abonnent | wirft in die Anfrage | Z100 |
| W22 Titel als Text (Oberfläche) | `innerHTML` | Z90 |

## Entscheidungen (offene Fachfragen mit Empfehlung; gilt ohne Antwort)

- **E-A `verwandt` zu sich selbst** (Z05): Empfehlung **400 `abhaengigkeit.selbst` für beide Arten**, vor der Datenbank. Grund: heute ginge die Abweisung nur über den `CHECK` als 500. R00166 K1 und ADR-0120 E4 nennen nur `braucht`; planer/architekt ergänzen.
- **E-B Schloss und Verbindungen** (Z63): Empfehlung wie in Z63 — begrenzte In-Process-Warteschlange **vor** dem Öffnen der Verbindung (nur diese Instanz schreibt; die Wächterzeile bleibt die Wahrheit), Prüfung als ein Stapel, `LOCK_TIMEOUT`, bei voller Schlange 429/503 `abhaengigkeit.beschaeftigt` mit `Retry-After`. Neuer Fehlercode, kein PO-Wortlaut nötig (technische Meldung im Fenster: „Gerade zu viel los, versuche es gleich noch einmal.“ Vorschlag).
- **E-C Bits 1b und 2 hinnehmen** (Z43, Z61): Empfehlung ja — nur diese Aussagen („zu verzweigt“, „voll“), nie eine Zahl. Zusätzlich in die Liste der hingenommenen Bits der Architektur (A00143/A00144-Umfeld) aufnehmen.
- **E-D Bit 4 (Weckruf-Zeitbit)** (Z103): Empfehlung **hinnehmen**: Gegenvariante „nur auf Boards wecken, auf denen B liegt“ verfehlt F0156 (Nachfolger auf P bleibt stale für `mi`, der beide Boards sieht). PO bestätigt, dass SSE nicht unter „byte-gleich zu W0“ von R00166 K8 fällt; in die Liste der Bits.
- **E-E Griefing mit der Kapazität einer fremden Aufgabe** (Z62): Empfehlung **in K1 hinnehmen (Sollte)**; Folgeknoten: „eingehende Kante entfernen“ für Bearbeiter von B (Recht an B) — damit das Opfer aufräumen kann. Bis dahin Abhilfe nur über Superadmin/Board-Admin des Setzers.
- **E-F `DELETE` bei unsichtbar gewordenem Gegenstück**: Empfehlung **wie ADR (404, nicht aufräumbar) bis I0092**; danach tolerant (200). Sollte, kein Leck, nur Aufräumbarkeit.
- **E-G Meldungsflut an fremdes Board** (Z82): Empfehlung hinnehmen (Rate = Rate des Angreifers, kein Verstärker; Projekt hat keine Anfragenbegrenzung, Leitplanke 12 „grobe Schranken“).

## Nicht abgedeckt (mit Grund)

- **L3 Proxy/Webserver**: das Projekt konfiguriert keinen vorgelagerten Server; Kestrel direkt, Pfad-/Kopf-Normalisierung nur durch Kestrel (geprobt in Z03).
- Doppelte Kopfzeilen außer `X-KanbanE-Wer`, `Host`/`X-Forwarded-*`-Fälschung: der Weg liest sie nicht (Bestandsweg gleich) — keine eigene Zeile.
- Token abgelaufen/widerrufen/fremd: Sache der Anmeldeschicht (I0014/I0031), von den neuen Wegen nicht berührt; eine Zeile genügt im Akzeptanztest: Key nach Widerruf → 401 auf einem der vier Wege.
- Zeitbit über Antwortzeit (404 vs 403): Sollte-Hinweis, kein Gate (Last des Rechners); nur mit Kontrollpaar und Wiederholung werten.
- Board duplizieren/löschen/archivieren und Kopie ohne Kanten: Zeilen von I0097/I0112 (ADR-0120 E8), hier nur vorgemerkt (Z53, Z104).
- Neue Abhängigkeiten: keine (nur SQL und bestehende Bibliotheken) — kein Abhängigkeits-Audit nötig.
