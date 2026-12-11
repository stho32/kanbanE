# ADR-0080: Kommentar nachtragen — das Feld `zeitpunkt` am Kommentarweg als dritter Weg, Recht an jedem sichtbaren Board der Aufgabe, nicht vor der Anlage der Aufgabe, Eingangsreihenfolge bleibt, Migration mit zurückgelegtem Trigger

**Status**: Akzeptiert — Fragen 1–3 an den PO unten gelten nach Empfehlung bis zur Antwort
**Datum**: 2026-12-11
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #269 I0241, Lauf 269-architekt-1)
**Kontext-Anforderung**: — (WBS I0241 „Kommentar mit früherem Zeitpunkt nachtragen“, D0006; Vision Leitplanke 4 „Nachtragen mit früherem Zeitpunkt für Übernahmen“; D00017; PO #41 I0041 (1): Kommentieren nachtragbar, eigene Interaction)
**Erprobt durch**: Probe des architekt gegen eine eigene Wegwerf-Datenbank auf der lokalen SQL-Server-Instanz (2026-12-11, Datenbank danach entfernt): Tabelle und Trigger wie `0022_aufgabe_kommentar.sql`, zwei Altzeilen, Migrationsentwurf (Festlegung 2) in einer Transaktion → Altzeilen tragen `GeschriebenAm = Zeitpunkt` und `Nachgetragen 0`, `CHECK (Zeitpunkt <= GeschriebenAm)` weist einen Zukunftswert ab, `UPDATE` scheitert danach wieder am Trigger (`is_disabled = 0`). Ohne `EXEC` für die Anweisungen, die die neue Spalte nennen, scheitert die Migration schon beim Übersetzen (Msg 207) — das ist Teil der Festlegung.
**Ergänzt**: ADR-0074 (Festlegung 2 „genau zwei Wege“ wird „genau drei Wege“; Festlegung 4 „Board der Aktion“ bekommt für den board-losen Kommentarweg eine Auslegung; Offene Frage 1 ist hier beantwortet und gebaut), ADR-0072 (Person neben dem Benutzer), ADR-0073 (Fehlerform), ADR-0048/0049 (Kommentare, Verweise per Primärschlüssel)

## Kontext

**Bestand** (Code gelesen auf `main` 5c17af60):

- Ein Kommentar ist eine Zeile `dbo.AufgabeKommentar` (`Id`, `AufgabeId`, `Text`, `Zeitpunkt`, `BenutzerId`, `PersonId`; Migration `0022`), unveränderlich per `INSTEAD OF UPDATE`-Trigger. Der Weg `POST /api/aufgaben/{guid}/kommentare` (`Kommentarendpunkt`) liest den Körper mit `Kommentaranfrageleser` (nur das Feld `text`, jedes andere Feld ist `anfrage.ungueltig`; die JSON-Tür `Jsonanfrage.LiesObjekt` weist `zeitpunkt` in jeder Schreibweise schon ab, `Jsonkoerper.cs:27–28`). `Kommentieren` prüft erst die Textregel, dann in einer Transaktion Sperre der Aufgabe, sichtbare Plätze, `Aenderungsentscheidung` (404 vor 403) und schreibt mit `@Jetzt` (`KommentarRepository.HaengeAn`). Es entsteht keine Ereigniszeile, nur eine Meldung `aufgabe.kommentiert` je nicht gelöschtem Board der Aufgabe (`KommentarTransaktion.cs:44–45`).
- Die Reihenfolge der Kommentare ist die Eingangsreihenfolge (`Id`), auch beim Blättern (`ORDER BY k.Id DESC`, Schranke `Id < frueher`; `KommentarleseRepository`); die Oberfläche ordnet nach `Id` (`aufgabe-kommentare.js:205`) und zeigt `kommentar.zeitpunkt` als Text in `<time>`.
- Die Regelklasse aus #41 steht auf `main`: `Nachtragswunsch.Lies(JsonElement)` (ein Name, höchstens einmal, feste Formen), `Nachtragsentscheidung.Treffe(wunsch, geschriebenAm, darfAdministrieren)` (rein), `Zeitangabe`, `Nachtragscodes`, `VerlaufsgrenzeRepository`; Anlegen und Bewegen rufen sie, ihre Abweisungsabbildung steht je einmal in `AufgabeAnlegen.WeiseNachtragAb` und `KarteBewegen.WeiseNachtragAb`. Der Allquantor über die übrigen Wege (`Beschreibungspruefung.TasteDenNachtragAb`) nimmt **zwei** Wege aus (`Count() - 2`, feste Prüfung auf `Aufgabenweg` und `Bewegungsroute`); `JsonleserTests` kennt zwei Türen.
- Eine Aufgabe kann auf mehreren Boards liegen (`dbo.Platz`); ein Kommentar gehört der **Aufgabe**, nicht einem Board. Das Bearbeitungsrecht gilt, wenn **irgendein sichtbarer Platz** bearbeitbar ist oder der Benutzer Superadmin ist (`Bearbeitungsrecht.Gilt`); `SichtbarerPlatz` trägt `Bearbeitbar`, nicht die Stufe Administrator.
- Alle bestehenden Historientabellen tragen `Zeitpunkt` (fachlich), `GeschriebenAm`, `Nachgetragen BIT` und `CHECK (Zeitpunkt <= GeschriebenAm)`; `AufgabeKommentar` trägt nur `Zeitpunkt` — dort war er bisher die Schreibzeit (`@Jetzt`, Kopfzeile von `0022`: Eingangsreihenfolge „auch bei gleichem Zeitpunkt“).

Qualitätsszenarien:

1. **Integrität der Historie** — wie ADR-0074 Szenario 1: `GeschriebenAm`, `Nachgetragen`, `BenutzerId`, `PersonId` setzt allein der Server; ein Nachtrag ändert keine Zeile; die Tabelle bleibt unveränderlich, auch nach der Migration.
2. **Übernahme** — ein Agent im Auftrag eines Board-Administrators überträgt Kommentare einer kanbanD-Aufgabe mit ihren alten Zeiten; jeder Kommentar nennt daneben seine wahre Schreibzeit und ist als nachgetragen erkennbar (auch in der Oberfläche).
3. **Ehrliche Ablehnung** — wer ohne Recht `zeitpunkt` mitschickt, bekommt 403, nie einen Kommentar mit der Schreibzeit.
4. **Lesereihenfolge stabil** — der Nachtrag ändert nie die Reihenfolge, in der Seiten und Oberfläche Kommentare liefern (Eingangsreihenfolge, PO #41).
5. **Altbestand unversehrt** — nach der Migration trägt jeder vorhandene Kommentar `GeschriebenAm = Zeitpunkt` und `Nachgetragen 0`; bricht die Migration ab, steht der Ausgangsstand.

## Optionen

Frage der **Berechtigung** (die Aktion hat kein Board):

**A: Administrator auf mindestens einem für den Benutzer sichtbaren Board der Aufgabe, oder Superadmin** — parallel zum Bearbeitungsrecht. Stärke: dieselbe Auslegung wie `Bearbeitungsrecht.Gilt`, keine neue Eingabe, kein neues Orakel (nur Sichtbares zählt). Schwäche: ein Administrator des einen Boards setzt die Anzeigezeit eines Kommentars, der auch auf einem zweiten Board erscheint, auf dem er nur bearbeitet.
**B: Administrator auf allen Boards der Aufgabe.** Stärke: strengste Lesart. Schwäche: unsichtbare Boards zählen mit (Orakel) oder zählen nicht (dann ist „alle“ eine Täuschung); in der Übernahme-Welt mit mehreren Boards könnte praktisch nur der Superadmin nachtragen.
**C: Nur Superadmin.** Stärke: eine Zeile Regel. Schwäche: das Fertig-Kriterium (`mi`, Administratorin von „Entwicklung“) wäre verletzt; PO #41 sagt „wie Anlegen und Bewegen“ (Administrator des Boards).
**D: Das Board mitschicken (`board`-Feld am Kommentarweg), Recht am genannten Board.** Stärke: wörtlich ADR-0074 Festlegung 4. Schwäche: neues Pflichtfeld an einem Weg, dessen Ressource das Board nicht kennt; Fehlerbilder „Board nicht auf der Aufgabe“; Agenten kennen das Board oft nicht.

Frage der **Zeitgrenze** nach unten:

**E1: nur die Untergrenze 2000-01-01Z** (wie bisher). Stärke: einfach, kein Lesen. Schwäche: ein Kommentar kann vor der Aufgabe stehen, auf die er sich bezieht (der Berichts- und Verlaufsleser zeigt ihn dort).
**E2: nicht vor dem Zeitpunkt von `aufgabe.angelegt` der Aufgabe** (Gleichheit erlaubt), sonst 409 `zeitpunkt.vor-verlauf`. Stärke: Folgerichtigkeit wie ADR-0074 Szenario 3 („keine Bewegung vor dem Anlegen“); der Fehlercode besteht. Schwäche: ein Lesen mehr unter der Sperre der Aufgabe; eine Übernahme muss die Aufgabe zuerst mit ihrem Zeitpunkt anlegen (das verlangt ADR-0074 ohnehin für ihre Bewegungen).

Frage der **Altbestand-Füllung** (Trigger `INSTEAD OF UPDATE` blockiert jeden `UPDATE`):

**M1: Trigger in der Migration ausschalten, füllen, einschalten** (alles in der einen Transaktion des Läufers). Stärke: eine Migration, Schemaform wie die anderen Historientabellen. Schwäche: der Schutz ist während der Migration kurz aus (Tabelle ist durch die Schema-Sperre ohnehin nicht benutzbar); vergisst jemand das Einschalten, ist die Unveränderlichkeit weg — Probe verlangt.
**M2: Tabelle neu bauen (Kopie, Umbenennen).** Stärke: kein Ausschalten. Schwäche: Fremdschlüssel, Index, Trigger neu; `Id` (IDENTITY) muss erhalten bleiben (`IDENTITY_INSERT`); größeres Risiko für gleiche Wirkung.
**M3: `GeschriebenAm` bleibt für Altzeilen `NULL`.** Stärke: kein `UPDATE`. Schwäche: bricht die Regel „jede Historienzeile nennt ihre Schreibzeit“ und `CHECK`; jeder Leser muss `NULL` kennen.

## Entscheidung

**Gewählt: A, E2, M1.** Der Kommentarweg wird der **dritte Weg**, der `zeitpunkt` annimmt; die Regelklasse aus #41 bleibt unverändert und wird nicht kopiert. Bewusst in Kauf genommen: **(1)** die Berechtigung gilt „irgendwo sichtbar Administrator“ (Schwäche von A) — der Schaden ist begrenzt, weil die Anzeigezeit die Reihenfolge nicht ändert und der Schreiber den Kommentar ohnehin anhängen darf; **(2)** E2 macht einige Nachträge zu 409, die E1 zuließe — strenger zu beginnen ist umkehrbar (lockern bricht keinen Agenten, verschärfen schon); **(3)** M1 verlangt eine Probe, dass der Schutz danach wieder steht.

### Festlegungen

1. **Eine Regelklasse, drei Aufrufer.** `Kommentieren` ruft `Nachtragswunsch.Lies` (im Leser des Weges) und `Nachtragsentscheidung.Treffe(wunsch, Uhr, darfAdministrieren)` (im Interactor, nach dem Bearbeitungsrecht); beide bleiben unverändert. Die **Abbildung** `Nachtragsergebnis` → Abweisung (`OhneRecht` → 403 `zeitpunkt.recht-fehlt`, `Zukunft`/`ZuFrueh` → 400, `VorVerlauf` → 409) steht heute je Interactor; mit dem dritten Aufrufer wandert sie an **eine** Stelle (`Nachtragscodes` bzw. eine Abbildung neben `Nachtragsergebnis`), und `AufgabeAnlegen` und `KarteBewegen` rufen sie — nach Regel „bei Berührung umziehen“.
2. **Migration** `0038_kommentar_nachtragen.sql` (höchste Nummer über `main` und alle `karte/*` ist 0037; am Bauzeitpunkt erneut prüfen). In der einen Transaktion des Läufers, ohne eigene Transaktionssteuerung: `ADD GeschriebenAm DATETIMEOFFSET(7) NULL, Nachgetragen BIT NOT NULL DEFAULT 0` → Trigger ausschalten → `UPDATE … SET GeschriebenAm = Zeitpunkt` → Trigger **einschalten** → `GeschriebenAm NOT NULL` → `CHECK (Zeitpunkt <= GeschriebenAm)`. Anweisungen, die die neue Spalte nennen, laufen über `EXEC (N'…')` (Namensauflösung beim Übersetzen, Probe). Altzeilen: `GeschriebenAm = Zeitpunkt`, `Nachgetragen 0` — belegt, weil `Zeitpunkt` dort bisher `@Jetzt` war. Der Name `Nachgetragen` und die Spaltenreihenfolge folgen den anderen Historientabellen; der Trigger `TR_AufgabeKommentar_Unveraenderlich` bleibt unverändert.
3. **Form.** `Kommentaranfrageleser` liest das Feld `zeitpunkt` mit `Nachtragswunsch.Lies` hinter der Tür `Jsonanfrage.LiesObjektMitNachtrag` (eine Lesart für alle Wege: doppelter Schlüssel, `Zeitpunkt`/`ZEITPUNKT`, kleines `t`/`z`, Leerzeichen, `null` = kein Nachtrag — ADR-0074 Festlegung 3 E2–E5, hier unverändert); erlaubt sind nur noch die Felder `text` und `zeitpunkt`, jedes andere (auch `geschriebenAm`, `nachgetragen`, `person`) bleibt `anfrage.ungueltig`. Ein ungültiger Wert ist `zeitpunkt.ungueltig` (400) für jeden, vor jeder Sicht.
4. **Recht.** Gesetzt (nicht `null`) verlangt `zeitpunkt` die Stufe Administrator auf **mindestens einem sichtbaren Board der Aufgabe** oder Superadmin (Option A), unabhängig vom Wert; 403 `zeitpunkt.recht-fehlt`. `SichtbarerPlatz` bekommt neben `Bearbeitbar` ein `Administrierbar` (dieselbe Abfrage, dieselbe Stufenvergleichsstelle wie `Bearbeitbar`); die Regel „irgendein Platz“ steht neben `Bearbeitungsrecht.Gilt`. Archivierte und gelöschte Boards zählen nicht (wie beim Bearbeiten). Key erbt die Rechte des Eigentümers; die Wer-Person gibt kein Recht (ADR-0072, ADR-0074 Festlegung 4).
5. **Reihenfolge der Prüfungen** am Kommentarweg: Kennungsform (400) → Inhaltstyp (415) → Größe (413) → Form des Körpers inklusive `zeitpunkt` (400) → Textregel (`kommentar.*`, 400) → [Transaktion unter der Sperre der Aufgabe] Sicht (404) → Bearbeitungsrecht (403 `recht.fehlt`) → **Nachtragsrecht (403 `zeitpunkt.recht-fehlt`)** → Zeitinhalt (400 `zeitpunkt.zukunft`/`zu-frueh`) → **Zeitgrenze der Aufgabe** (409). Ein Nichtadministrator erfährt nichts über Uhr oder Verlauf; ein Formfehler ist für jeden gleich.
6. **Zeitgrenze der Aufgabe (E2).** Der Zeitpunkt darf nicht vor dem Zeitpunkt der Zeile `aufgabe.angelegt` der Aufgabe liegen (kleinster `Zeitpunkt` dieser Art je `AufgabeId`; Gleichheit erlaubt); sonst 409 `zeitpunkt.vor-verlauf`, nichts geschrieben. Hat die Aufgabe keine solche Zeile, entfällt die Grenze. Kein Wettlauf: die Zeile ist unveränderlich und bei der Anlage geschrieben, die Sperre der Aufgabe (`SperreStandAsync`) genügt; keine Boardsperre. Die Kette Von → Nach (ADR-0074 Festlegung 8) gibt es bei Kommentaren nicht, deshalb **keine** Monotonie gegen frühere Kommentare — mehrere Kommentare in beliebiger Zeitfolge sind erlaubt.
7. **Schreiben.** `KommentarRepository.HaengeAn` schreibt `Zeitpunkt`, `GeschriebenAm`, `Nachgetragen` aus der `Zeitangabe` (statt `@Jetzt` für alles); `GeschriebenAm` ist der eine Aufruf von `TimeProvider` im Interactor, nie ein Wert der Anfrage. Es gibt weiterhin keine Ereigniszeile und keine Änderung an Stand oder „zuletzt geändert“ der Aufgabe (ADR-0048 Festlegung 4).
8. **Eingangsreihenfolge.** Lesen, Blättern und Oberfläche ordnen unverändert nach `Id`, nie nach `Zeitpunkt` (PO #41). Der Nachtrag bekommt die nächste `Id`.
9. **Lesen und Anzeige.** `Kommentar`, `Kommentarantwort` (API) und die Leseseiten tragen zusätzlich `geschriebenAm` und `nachgetragen` (Festlegung 12 von ADR-0074: jeder Leser nennt beides). Die Oberfläche kennzeichnet einen nachgetragenen Kommentar im Kommentarabschnitt **heute** mit der Marke „nachgetragen“ neben dem Zeitpunkt und der Schreibzeit als Hinweistext; die Marke ist statischer Text, der Zeitwert bleibt `<time>` aus dem ISO-Wert. Die Oberfläche **sendet** `zeitpunkt` nie (D00017). Für die Marke ist der Abschnitt „Kommentare“ des Artboards D0011 nachzuzeichnen (Freigabe durch den PO, eigenes Feature, siehe Frage 3).
10. **Strom.** `aufgabe.kommentiert` bleibt ein Weckruf: `zeit` ist die Schreibzeit, `id` die Kommentar-`Id`, kein neues Feld. `GeschriebenesEreignis` wird mit der **Schreibzeit** als `Zeitpunkt` gebaut (wie heute), nie mit dem nachgetragenen Zeitpunkt.
11. **Protokoll.** Die Zeile `kommentar.angehaengt …` bekommt `nachgetragen={0|1}`; den Zeitwert nennt sie nie. Abweisungen stehen mit ihrem Code in `kommentar.abgewiesen grund=…` (Kennung der Aufgabe nur, wenn sichtbar).
12. **Fehlercodes** keine neuen; `zeitpunkt.*` aus ADR-0074 gelten, und die Beschreibung des Weges (`.Fehler(…)`) nennt 400 `zeitpunkt.*`, 403 `zeitpunkt.recht-fehlt`, 409 `zeitpunkt.vor-verlauf`.

### Durchsetzung (Makro, X00007, X00004)

- **Allquantor über alle Wege mit Zeitpunkt, erweitert.** Die Ausnahmeliste der Wege, die `zeitpunkt` lesen, wird **eine Konstante** (drei Wege: Anlegen, Bewegen, Kommentieren), gelesen von der Abtastung `TasteDenNachtragAb` (heute `Count() - 2` und zwei feste Vergleiche), von der Türregel in `JsonleserTests` und vom Beschreibungstest; je Weg der Liste ein positives Gegenstück (Administrator nimmt an, Nichtadministrator 403). Mutant: ein vierter Weg liest `zeitpunkt` still → rot; Mutant: Kommentarweg bleibt hinter `LiesObjekt` → rot (Positivprobe) .
- **Allquantor über alle Schreibstellen.** Architekturtest: jedes `INSERT`, das `GeschriebenAm` in eine Tabelle der Historie schreibt (`AufgabeEreignis`, `Spaltenwechsel`, `BoardEreignis`, `BenutzerEreignis`, `AufgabeKommentar`), steht in einem der zwei Repositories (`EreignisRepository`, `KommentarRepository`) und bindet `Nachgetragen` aus einer `Zeitangabe` — nie ein Literal `0`/`1`. Mutant: Literal → rot. (Ergänzt ADR-0074 Architekturtest R4.)
- Rechte-Matrix für **mehrere Boards**: Aufgabe auf „Entwicklung“ und „Personal“; Administratorin nur auf einem, Bearbeiter auf dem anderen, Superadmin, Key; Administrator eines nicht sichtbaren, archivierten Boards zählt nicht.
- Reihenfolge der Prüfungen (Festlegung 5) je Position ein Test; Gleichheit der Antwort für Sichtbare und Unsichtbare.
- Migration: Integrationstest gegen SQL Server mit **Vorbestand** (zwei Zeilen vor der Migration): danach `GeschriebenAm = Zeitpunkt`, `Nachgetragen 0`; `UPDATE` scheitert weiter (Positivkontrolle `INSERT` gelingt, `CHECK` weist `Zeitpunkt > GeschriebenAm` ab); Abbruch mitten in der Migration → Ausgangsstand und Trigger eingeschaltet. Mutanten: Trigger nicht eingeschaltet → rot; Füllung fehlt → Migration bricht oder `GeschriebenAm` leer → rot; `Nachgetragen` ohne Vorgabe → rot.
- Lesereihenfolge: Nachtrag mit dem **frühesten** Zeitpunkt entsteht zuletzt; Seite mit `limit` 2 und `frueher` liefert ihn als neuesten (Eingangsreihenfolge); Mutant: Sortierung nach `Zeitpunkt` → rot.
- Strom-Rahmen: `zeit = GeschriebenAm`, `id = Id`, kein `zeitpunkt`; Mutant: `zeit` aus dem Nachtrag → rot.

## Konsequenzen

- Eine Migration (0038), ein Leser (`Kommentaranfrageleser`), ein Interactor-Parameter, ein Repository-INSERT, drei Leseantworten, eine Marke in der Oberfläche; die Regelklasse bleibt eine Zeile länger im Aufrufer, nicht länger in sich.
- Bestehende Tests, die „`zeitpunkt` am Kommentarweg ist `anfrage.ungueltig`“ behaupten (`KommentareUeberDieApiTests` Zeile 76, Angriffsmatrix I0105 B8/C6 „zeitpunkt bis I0041“, `Kommentaranfrageleser`-Kommentar), werden mit dem Bau umgestellt; ADR-0074 Festlegung 2 gilt ab jetzt mit drei Wegen — ihr Text bleibt, diese ADR ergänzt.
- Die Berichte (D0016) lesen Kommentare nicht; der erste Leser nach Zeit ist der Verlauf der Karte (I0113) und zeigt „nachgetragen“ aus denselben Feldern.

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| die Migration den Trigger ausgeschaltet lässt | `UPDATE` auf einen Kommentar gelingt in der Testdatenbank | Test „UPDATE scheitert“ nach der Migration, Mutant ohne Einschalten |
| ein Agent Kommentare in Zeitfolge der kanbanD-Kommentare, aber vor der Aufgabe übernimmt und 409 bekommt | Übernahmeläufe brechen mit `zeitpunkt.vor-verlauf` ab | Code nennt den Grund; Beschreibung des Weges sagt „Aufgabe zuerst mit ihrem Zeitpunkt anlegen“; Frage 1 lockert bei Bedarf |
| die Anzeigezeit eines Kommentars als Reihenfolge missverstanden wird (alter Zeitpunkt, aber unten) | Rückfragen an die Oberfläche | Marke „nachgetragen“ mit Schreibzeit; Reihenfolge bleibt Eingang (PO) |
| der Administrator eines von mehreren Boards „fremde“ Zeiten setzt | Nachträge auf Aufgaben, deren Hauptboard andere verwalten | Anzeigezeit ändert keine Reihenfolge, keinen Bericht; jeder Nachtrag trägt Benutzer und Person; Frage 2 verschärft bei Bedarf |
| ein späterer Weg `Nachgetragen` als Literal schreibt | Zeile mit altem Zeitpunkt und `Nachgetragen 0` | Architekturtest über alle INSERT-Stellen |

## Offene Fragen

An den product-owner (Empfehlung = Festlegung; jede Antwort ändert keine Daten, nur Regel und Test):

1. **Kommentar nicht vor der Anlage der Aufgabe** (E2) — ja oder darf er davor stehen (E1)? Empfehlung: **ja** (409 `zeitpunkt.vor-verlauf`); lockern ist später möglich, ohne Agenten zu brechen.
2. **Recht an „irgendeinem sichtbaren Board der Aufgabe“** (Option A) — oder strenger (Superadmin)? Empfehlung: **A**; ein Kommentar gehört der Aufgabe, nicht einem Board.
3. **Anzeige „nachgetragen“ in der Oberfläche heute** (Marke im Kommentarabschnitt, Artboard-Nachzeichnung) oder als Folgekarte? Empfehlung: **heute, als eigenes Feature derselben Interaction** — sonst zeigt die Oberfläche einen Nachtrag ununterscheidbar von einem echten Eintrag (ADR-0074 Schutzziel 2); die API trägt die Felder in jedem Fall heute.

## Quellen / Bezüge

- Vision Leitplanken 4, 7, 12; D00017 Nachtragen; WBS I0241, I0041 (F0070–F0072), I0105, B0570, B0572, I0113; PO #41 I0041 (1) in `AI-Team/po-entscheidungen.md`
- Code (gelesen): `Kommentarendpunkt.cs`, `Kommentaranfrageleser.cs`, `Kommentieren.cs`, `KommentarTransaktion.cs`, `KommentarRepository.cs`, `KommentarleseRepository.cs`, `Migrationen/0022_aufgabe_kommentar.sql`, `Ereignisse/Nachtragen/*`, `Jsonkoerper.cs`, `Bearbeitungsrecht.cs`, `PlatzRepository.cs` (sichtbare Plätze), `Beschreibungspruefung.Pflichtfelder.cs`, `JsonleserTests.cs`, `aufgabe-kommentare.js`
- Angriffsmatrix: [I0041](../Sicherheit/Angriffsmatrix-I0041.md) (E2–E5, Reihenfolge), I0105 (Eingabe des Kommentarwegs)
- Modell: [A00122 Nachtragen](../Architektur/A00122-nachtragen.md), [A00026 Ereignisse](../Architektur/A00026-ereignisse.md)
- ADR-0074, ADR-0014, ADR-0048, ADR-0049, ADR-0072, ADR-0073
