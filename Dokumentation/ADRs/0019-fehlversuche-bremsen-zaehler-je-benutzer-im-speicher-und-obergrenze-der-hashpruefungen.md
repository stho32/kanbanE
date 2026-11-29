# ADR-0019: Fehlversuche bremsen — Zähler je Benutzer im Prozessspeicher, vor dem Hash gebucht, Obergrenze gleichzeitiger Passwortprüfungen

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber, Karte #15)
**Kontext-Anforderung**: — (WBS I0015; Vision Leitplanken 6, 7, 11, 12, 13, Nicht-Ziel „keine zweite Instanz auf derselben Datenbank“; Betreiber-Entscheidung 2026-11-28 zu Schwelle und Wartezeit, WBS „Offene Fragen“)
**Erprobt durch**: Probe 2026-11-28 gegen die lokale SQL-Server-Instanz, Wegwerf-Datenbank `kanbanE_Test_arch15_a` mit der Kollation der Testdatenbanken (`Latin1_General_100_CI_AS_SC_UTF8`, gelöscht): `mi` wird von `MI`, `Mi` und `mi␣␣` (Leerzeichen am Ende) gefunden, nicht von `mi` + U+00A0 (Skript und Ausgabe unter `gemeinsam/scratchpad/arch-15/` der Factory-Ablage). Das Verhalten der Bremse selbst belegen die Tests von I0015.

## Kontext

I0015 verlangt: nach 5 Fehlversuchen in Folge für `mi` weist kanbanE jeden weiteren Versuch ab, auch mit richtigem Passwort, **ohne das Passwort zu prüfen**, nennt die Wartezeit, die mit jedem weiteren Fehlversuch wächst; andere Benutzer bleiben unberührt. Schwelle und Wartezeiten hat der Betreiber entschieden: ab dem 5. Fehlversuch 30 s, je weiterem verdoppelt, höchstens 15 min, zurückgesetzt durch eine erfolgreiche Anmeldung.

Was die Entscheidung tragen muss (Belege):

1. **Keine Aufzählung.** [ADR-0012](0012-anmelden-und-abmelden.md) verlangt, dass unbekannte Namen mitgezählt werden und die Wartezeit-Meldung für bekannte wie unbekannte Namen gleich erscheint; sonst wird die Bremse zur Namensprüfung.
2. **Eine Hash-Prüfung kostet rund 166 ms** (ADR-0010) und der Scheinhash verlangt sie auch für Namen, die es nicht gibt. Eine Flut falscher Versuche verbraucht Rechenzeit; die Schranke ist API p95 < 300 ms (Vision Leitplanke 12). ADR-0012 hat die Obergrenze gleichzeitiger Prüfungen hierher verwiesen („Größenordnung halbe Kernzahl“, sonst 503 mit `Retry-After`).
3. **Der Zähler wird geteilt.** [ADR-0018](0018-eigenes-passwort-aendern.md) (I0016) zählt `passwort.bisheriges-falsch` im selben Zähler je Anmeldename, weist bei Sperre ohne Hash mit 429 `passwort.warten` ab und nutzt dieselbe Obergrenze.
4. **Der Anmeldename ist nicht Zeichen für Zeichen die Identität.** Die Datenbank findet `mi` auch über `MI`, `Mi` und `mi␣` (Probe oben; `UQ_Benutzer_Anmeldename`, `Source/KanbanE.BL/Migrationen/0002_benutzer_und_sitzung.sql:12`). Ein Zähler, der nach der getippten Zeichenfolge schlüsselt, lässt sich durch Schreibvarianten umgehen: je Variante weitere 5 Versuche.
5. **Eine Instanz, ein Prozess** (Vision: keine zweite Instanz auf derselben Datenbank; Leitplanke 13: CLI-Programm von Hand gestartet).
6. Heutiger Stand: `Anmeldung.AnmeldenAsync` liest den Kandidaten, prüft genau einen Hash (Scheinhash bei unbekanntem Namen) und tauscht die Sitzung (`Source/KanbanE.BL/Benutzer/Anmelden/Anmeldung.cs`); `POST /api/sitzung` liest den Körper über `Jsonanfrage.LiesBegrenztAsync` (16 KiB, `Source/KanbanE.Web/Jsonanfrage.cs:11`).

## Optionen

### Schlüssel des Zählers

**A: der getippte Anmeldename, wie er kommt.** Vorteil: einfach, braucht keinen Datenbankzugriff vor der Sperre. Nachteil: umgehbar durch Schreibweise (Befund 4); der Zähler von ADR-0018 hätte einen anderen Schlüssel (dort ist der Benutzer schon bekannt).
**B: aufgelöste Benutzer-Id; bei unbekanntem Namen der normalisierte Name (am Ende ohne Leerzeichen, in Großbuchstaben).** Vorteil: jede Schreibweise, die die Datenbank als `mi` erkennt, trifft denselben Zähler; ADR-0018 hat die Id schon. Für unbekannte Namen schadet eine Variante nicht: sie haben nichts zu schützen, und die Antwort ist je Schlüssel dieselbe. Nachteil: die Sperre braucht zuvor die Leseabfrage des Kandidaten (eine Zeile, kein Hash — die Abfrage läuft ohnehin vor dem Hash).
**C: je Adresse des Anrufers.** Vorteil: bremst jeden Angreifer unabhängig vom Namen. Nachteil: verfehlt das Kriterium („für `mi`“, „andere Benutzer unberührt“); ein Büro-NAT oder ein Agentenrechner mit 30 Agenten teilt eine Adresse, ein Angreifer mit eigenem Konto setzt den Zähler mit einer erfolgreichen Anmeldung zurück.
**D: Name und Adresse zusammen.** Vorteil: sperrt nur den Angreifer, nicht `mi`. Nachteil: wer die Adresse wechselt (LAN, viele Adressen, IPv6) bekommt neue 5 Versuche; verfehlt „auch mit dem richtigen Passwort, bis zum Ablauf“.

Gegenprobe zu B: Test mit `mi` (angelegt), je einem Fehlversuch als `mi`, `MI`, `Mi`, `mi␣`, `MI␣`, danach der 6. Versuch als `mi` mit richtigem Passwort → 429 (heute rot, wäre mit A grün durchgekommen). Gegenstück: ein Name, den es nicht gibt, verhält sich gleich (5× falsch, 6. → 429 mit gleichem Rumpf).

### Speicher des Zählers

**A: Prozessspeicher (ein Verzeichnis mit Sperre).** Vorteile: keine Migration, kein Datenbankzugriff im Fehlpfad, unbekannte Namen kosten keine Zeile; Tests mit fester Uhr ohne Datenbank; der Zustand ist so kurzlebig wie die Sperre. Nachteil: ein Neustart hebt alle Sperren auf (ein Angreifer im Netz kann den Prozess nicht neu starten, der Betreiber kann es).
**B: Tabelle `dbo.Anmeldeversuch` (Schlüssel, Anzahl, letzter Versuch).** Vorteil: überlebt den Neustart. Nachteile: eine Schreibtransaktion je Fehlversuch (auch für Namen, die es nicht gibt), atomares Hochzählen und Aufräumen als eigener Code und eigene Tests (Prüfen-dann-Handeln in SQL), Datenbank im Pfad einer Flut.
**C: Spalten in `dbo.Benutzer` (`Fehlversuche`, `GesperrtBis`).** Vorteil: überlebt den Neustart, kein neuer Baustein. Nachteil: kann unbekannte Namen nicht zählen — verletzt ADR-0012 (Bremse als Aufzählung); `dbo.Benutzer` würde zudem von der Anmeldung als Hot Row beschrieben.

Gegenprobe zu A: Test „100 000 verschiedene unbekannte Namen, danach Stille von 31 Minuten“ → Verzeichnis leer; und ein Neustart-Test ist bewusst keiner (Neustart hebt auf: Festlegung, siehe Konsequenzen).

### Bremsen: Sperre, Verzögerung, Buchungszeitpunkt

**A: wachsende Sperre (Betreiber-Entscheidung), der Versuch wird vor dem Hash gebucht.** Der Zähler erhöht sich beim Eintritt, bei richtigem Passwort wird der Eintrag gelöscht, bei Fehlschlag bleibt die Buchung. Vorteil: Parallele Versuche können die Schwelle nicht überrennen: höchstens 5 Hashes je Fenster, egal wie viele Anfragen gleichzeitig eintreffen.
**B: wachsende Sperre, der Fehlschlag wird nach dem Hash gebucht.** Nachteil: Prüfen-dann-Handeln — 50 parallele Anfragen sehen alle „noch nicht gesperrt“ und hashen alle; die Sperre kommt nach dem Schaden.
**C: Verzögerung statt Sperre** (Antwort um die Wartezeit zurückhalten, dann prüfen). Nachteil: hält Verbindungen und Pool offen, nennt keine Wartezeit, verfehlt „weist ab, ohne zu prüfen“.

Gegenprobe zu A: deterministisch, nicht mit Zufall: die Naht „Hash prüfen“ blockiert bis zur Freigabe, 10 gleichzeitige falsche Versuche für `mi` starten, **bevor** die Naht freigegeben wird gilt: genau 5 Aufrufe der Naht, die anderen 5 sind 429 (heute rot, mit B 10).

### Obergrenze gleichzeitiger Passwortprüfungen

**A: ein Baustein `Pruefplatz` in der Fachlogik: `SemaphoreSlim` mit `max(1, Kernzahl / 2)` Plätzen; wer nicht binnen 1 s einen Platz bekommt, erhält 503 mit `Retry-After: 1`.** Vorteil: gilt für alle Aufrufer (Anmelden, Passwort ändern, Neu-Hash), kennt kein ASP.NET Core (ADR-0009), asynchron wartend (hält keinen Pool-Faden), die andere Hälfte der Kerne bleibt für die übrigen Anfragen.
**B: Begrenzer der Plattform (`ConcurrencyLimiter`) als Middleware auf `/api/sitzung`.** Vorteil: fertig. Nachteil: sitzt im Host und deckt `PUT /api/wer/passwort` nur, wenn jemand daran denkt (der vergessene Weg); begrenzt auch die Abweisungen der Sperre, die keinen Hash kosten, und reiht sie hinter echte Prüfungen.
**C: keine Obergrenze, nur die Sperre.** Nachteil: die Sperre schützt `mi`, nicht den Rechner — eine Flut mit je einem Versuch für verschiedene (unbekannte) Namen belegt alle Kerne (je Hash 166 ms); die Antwortzeit der Angemeldeten reißt 300 ms.
**D: Rate je Adresse.** Nachteil: gleicher Befund wie bei Schlüssel C; Last über viele Adressen bleibt.

Gegenprobe zu A: Naht blockiert, `N + 3` gleichzeitige Prüfungen starten: genau `N` laufen, die übrigen 3 erhalten nach 1 s (feste Uhr) 503 `Retry-After: 1`, ihr Zähler ist danach unverändert (Zurücknehmen).

## Entscheidung

**Gewählt: Schlüssel B, Speicher A, Sperre mit Buchung vor dem Hash (A), Pruefplatz A.**

Der Schlüssel B ist die einzige Form, die ADR-0012 (unbekannte Namen zählen) und die Datenbank-Identität (Schreibvarianten, Probe) zugleich trägt und ADR-0018 ohne zweiten Schlüssel bedient. Der Prozessspeicher ist für einen kurzlebigen Zustand einer einzigen Instanz das Schlankste und lässt die Datenbank aus dem Pfad einer Flut. Buchen vor Hashen ist die einzige Reihenfolge, in der die Schwelle gegen gleichzeitige Versuche hält. Der Pruefplatz schützt die Antwortzeit der Angemeldeten, nicht nur ein Konto.

Bewusst in Kauf genommen:
- **Aussperren durch Dritte.** Wer den Anmeldenamen kennt, sperrt dieses Konto für bis zu 15 min — auch `sa`. Das folgt aus dem Kriterium („auch mit dem richtigen Passwort“) und der Betreiber-Entscheidung; die Obergrenze 15 min und das Zählen nur geprüfter Versuche begrenzen es (siehe unten). Ein Fehlversuch von ADR-0018 (Cookie-Inhaber rät das bisherige Passwort) sperrt ebenso die Anmeldung desselben Kontos.
- **Neustart hebt Sperren auf** (Betreiber am Rechner, nicht der Angreifer). Zugleich der Notweg, wenn sich jemand aussperrt; kein Entsperrbefehl.
- **Ein Datenbankzugriff vor der Sperre** (Kandidat lesen), auch für Abgewiesene; das ist eine Zeile, keine Hash-Rechnung.

## Konsequenzen

**Festlegungen:**

*Ablauf in `Anmeldung.AnmeldenAsync`* (Reihenfolge verbindlich; ADR-0012 bleibt, was nicht genannt ist): 415/413/400 wie heute (kein Versuch gebucht) → Kandidat lesen → Schlüssel bilden (Id des Kandidaten, sonst normalisierter Name) → `Fehlversuchsbremse.Buche(schluessel)`: ist gesperrt, **Ergebnis „gesperrt“ mit Wartezeit, kein Hash, kein Platz belegt** → `Pruefplatz.Belege()` (bis 1 s warten), ohne Platz `Buchung.Zuruecknehmen()` und Ergebnis „überlastet“ → genau **ein** Hash (`Stimmt`, bei unbekanntem Namen Scheinhash, bei veralteten Runden zusätzlich `Hashe`, beides unter demselben Platz) → Platz freigeben → stimmt und ist die neue Sitzung angelegt: `Buchung.Erfolg()` (Eintrag gelöscht) und weiter wie ADR-0012; scheitert das Anlegen trotz richtigem Passwort, weil der Hash im selben Augenblick ersetzt wurde (Wettlauf mit einer Passwortänderung desselben Benutzers, die den Zähler selbst zurücksetzt), bleibt die Buchung und die Antwort ist 401 wie bei „stimmt nicht“; stimmt nicht: die Buchung bleibt, 401 `anmeldung.fehlgeschlagen` wie bisher. Für unbekannte Namen gilt derselbe Pfad; nichts außer dem Hash-Ergebnis unterscheidet sie.

*Zähler und Wartezeit* (Baustein [A00046](../Architektur/A00046-fehlversuchsbremse.md)). Eintrag je Schlüssel: Anzahl `n` und Zeit der letzten Buchung. Buchung: `n` + 1, Zeit = jetzt. Ist `n` ≥ 5, gilt die Sperre bis letzte Buchung + `Wartezeit(n)` mit `Wartezeit(n) = min(900 s, 30 s · 2^(n−5))`: 30, 60, 120, 240, 480, dann 900 s. Wird während der Sperre angefragt, antwortet die Bremse ohne zu buchen — nur geprüfte Versuche zählen, sonst hielte eine Flut ein Konto dauerhaft unter der Sperre. Die Antwort nennt `ceil(Rest)` Sekunden, mindestens 1. Konstanten im Code (Betreiber-Entscheidung), keine Einstellung der Konfiguration (Schlank; eine Einstellung wäre eine spätere Karte). Ein Eintrag wird vergessen, wenn seit der letzten Buchung `Wartezeit(n)` + 15 min vergangen sind (bei `n` < 5: 15 min nach dem letzten Versuch); das begrenzt den Speicher — Einträge entstehen nur durch geprüfte Versuche, deren Rate der Pruefplatz auf etwa `Plätze / 0,166 s` (bei 8 Kernen rund 24 je Sekunde) deckelt, bei 30 min Lebensdauer höchstens rund 43 000 Einträge, einige MB. Kein Verdrängen nach Größe (ein Angreifer könnte sonst den Eintrag von `mi` hinausspülen). Aufräumen geschieht beim Buchen, höchstens einmal je Minute. Zugriff unter einer Sperre (`lock`) mit O(1)-Arbeit je Aufruf.

*Antworten.* `POST /api/sitzung` gesperrt: **429** `{fehler: "anmeldung.warten", wartezeitSekunden: <ganze Zahl>}` mit Kopf `Retry-After: <dieselbe Zahl>`, ohne `Set-Cookie`, `Cache-Control: no-store`; für bekannte und unbekannte Namen gleich. Kein Platz: **503** `{fehler: "anmeldung.ueberlastet"}` mit `Retry-After: 1`. Für `PUT /api/wer/passwort` (ADR-0018): 429 `{fehler: "passwort.warten", wartezeitSekunden}` und 503 `{fehler: "passwort.ueberlastet"}`; Schlüssel ist dort die Id des Sitzungsbenutzers, Zähler und Pruefplatz sind dieselben; `Buchung.Erfolg()` bei richtigem bisherigem Passwort (ADR-0018: ein erfolgreicher Wechsel setzt zurück). Die Oberfläche zeigt aus `wartezeitSekunden` „Nächster Versuch in 30 s.“ (Wortlaut der Vorlage, `Dokumentation/Wireframes/D0003.dc.html`); Gestaltung gehört zum Artboard.

*Protokoll* ([ADR-0017](0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md)). Abweisungsgrund `anmeldung.warten` bzw. `anmeldung.ueberlastet` über `Abweisung.Merke`; beim Beginn und Verlängern einer Sperre eine Zeile `anmeldung.gesperrt fehlversuche={n} wartezeitSekunden={s}` — **nie** der Anmeldename und nie ein Hinweis, ob es ihn gibt (ADR-0012, Leitplanke 11).

*Körper-Grenze (Lehre „Body-Grenze vor dem Bau“).* Es entsteht kein neuer Weg, der einen Körper liest; `POST /api/sitzung` bleibt bei 16 KiB über `Jsonanfrage.LiesBegrenztAsync` (Bestand, `Source/KanbanE.Web/Jsonanfrage.cs:11`, Ablehnung 413 `anfrage.zu-gross`). Weil die Sperre den Namen braucht, ist der Körper vor ihr gelesen: auch Abgewiesene tragen höchstens 16 KiB. Die Grenzprobe des Bestands (Content-Length und chunked) bleibt Teil des Gates und wird nicht neu entschieden.

*Nicht entschieden und nicht nötig:* Entsperren durch Superadmin (Neustart genügt, Sperre höchstens 15 min); Einstellung der Zahlen; Schutz vor reiner Lesefluten des Kandidaten (das Flutlimit je Key gehört I0047 und kennt anonyme Anfragen nicht — hier nur festgehalten).

**Positiv:**
- Höchstens 5 Hash-Prüfungen je Konto und Fenster, auch bei gleichzeitigen Anfragen; die Wartezeit wächst bis 15 min.
- Schreibvarianten des Namens umgehen die Bremse nicht; bekannte und unbekannte Namen sind nicht zu unterscheiden.
- Eine Flut unbekannter Namen belegt höchstens die Hälfte der Kerne; Angemeldete bleiben unter der Schranke.
- Kein neues Schema, keine Migration, keine Datenbank im Fehlpfad.

**Negativ / Inkauf zu nehmen:** siehe „Bewusst in Kauf genommen“; zusätzlich: bei einer Flut warten Anmeldungen bis 1 s auf einen Platz, danach 503 — für die Angemeldeten gilt p95 < 300 ms im Normalbetrieb (höchstens ein paar gleichzeitige Anmeldungen bei 20 Menschen), nicht unter Angriff.

**Pre-Mortem (führende Variante):** (1) *Ein Mitarbeiter sperrt `sa` aus Scherz oder Versehen* — Früh-Indikator: Zeilen `anmeldung.gesperrt` ohne Bezug zu einem Menschen; Gegenmaßnahme im Entwurf: höchstens 15 min, Neustart als Notweg, Zeile im Protokoll. (2) *Eine Schreibvariante oder ein weiterer Weg umgeht den Zähler* — Gegenmaßnahme: Schlüssel nach Id, ein Zähler für Anmeldung und Passwortänderung, Abtasttest siehe unten. (3) *Der Speicher wächst durch eine Flut* — Gegenmaßnahme: Verfall nach Zeit, nur geprüfte Versuche zählen, Rate durch den Pruefplatz gedeckelt, Test mit 100 000 Namen.

**Durchsetzung / Tests (erste Proben, Vorschläge für die Kriterien):**
- Bremse (Unit, feste Uhr): 4× `Buche` frei, 5. frei mit Sperre 30 s, Anfrage innerhalb → gesperrt ohne Buchung; Uhr + 30 s: 6. Buchung → 60 s; Folge 30/60/120/240/480/900/900; `Erfolg` löscht; `Zuruecknehmen` stellt `n` zurück; Verfall nach `Wartezeit` + 15 min.
- Pruefplatz (Unit, feste Uhr über `Task.WaitAsync(TimeSpan, TimeProvider)`): `N` Plätze belegt, der `N+1`. erhält nach 1 s `null`; Freigabe gibt den Platz wieder.
- Anmeldung (Integration gegen echte Datenbank, Naht „Hash prüfen“ zählt): wie die Gegenproben oben; gesperrt → 0 Hash-Aufrufe; unbekannter und bekannter Name → gleiche 429 (Rumpf, Köpfe); `ab` meldet an, während `mi` gesperrt ist; Erfolg setzt zurück (4 falsch, 1 richtig, 4 falsch → keine Sperre); kein Anmeldename und kein Passwort in der Zeile `anmeldung.gesperrt`.
- Mutanten für die Gate-Abnahme: Buchung nach dem Hash; Schlüssel nach getippter Schreibweise; Sperre zählt eigene Abweisungen mit; Zurücknehmen fehlt; Aufräumen fehlt (Test mit 100 000 Namen rot).

## Quellen / Bezuege

- Vision Leitplanken 6, 7, 11, 12, 13; WBS I0015, I0016, I0047; Betreiber-Entscheidung zu Schwelle und Wartezeit (`Dokumentation/Planung/kanbane.md`, „Offene Fragen“)
- Verwandt: [ADR-0009](0009-solution-nach-hausvorlage-bl-nach-topics.md), [ADR-0010](0010-superadmin-einrichtung-passwort-und-sitzung.md), [ADR-0012](0012-anmelden-und-abmelden.md), [ADR-0017](0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md), [ADR-0018](0018-eigenes-passwort-aendern.md); Aspekte [X00003](../Architektur/Aspekte/X00003-authentifizierung-und-sitzung.md), [X00007](../Architektur/Aspekte/X00007-transaktionen-und-nebenlaeufigkeit.md); Bausteine [A00046](../Architektur/A00046-fehlversuchsbremse.md), [A00047](../Architektur/A00047-pruefplatz.md), [A00021](../Architektur/A00021-benutzer.md)
