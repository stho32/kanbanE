# Angriffsmatrix I0035 — Aufgaben seitenweise lesen und filtern (Liste über alle Boards `GET /api/aufgaben`, Direktweg `GET /api/aufgaben/{kreis}/{nummer}`)

**Karte**: #35 · **Grundlage**: ADR-0097, A00151, A00144 (Sichtbarkeit der Lesewege), A00098, ADR-0089/0090/0091/0064, R00143 (F0112, B1457–B1469) · **Kandidaten**: E1–E13 (Architekt), E14–E16 (Planer)
**Stand**: `karte/35` @ `d32e06cf` = Code von `main` @ `336405e0` plus Planung (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 35-security-reviewer-1, 2026-12-14
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile ist ein Test, den der entwickler zuerst baut (einmal rot gesehen); „je Variante“ heißt: die ganze Aufzählung ist **ein** Testfall aus einer Tabelle. **Sollte** hält nichts auf (eine Zeile im Bericht, keine Karte). Muss nur: Zugriffsgrenze umgangen, Eingabe von außen richtet Schaden an, Geheimnis offen, Datenverlust/falscher Stand/Absturz.

## Schutzziel

1. **Nur Sichtbares**: die Menge der Liste ist genau `{a | SiehtDieAufgabe(a)}`; ohne Recht ist jede Antwort Byte für Byte gleich der Antwort ohne die verborgenen Aufgaben (ADR-0089). Das gilt für Elemente, `boards`, `weiter`, Filterwerte, Fehler und Protokoll.
2. **Kein Orakel**: „gibt es nicht“ und „sehe ich nicht“ antworten gleich — Board, Spalte, Kreis, Nummer, Filterwert (Label, Zuständige, Signal, Klasse).
3. **Der Cursor trägt nichts Fremdes** (nur den `Eingang` der letzten **gelieferten** Zeile) und kann nichts freischalten: jede Seite wird neu gegen die Sichtbarkeit des Aufrufers gelesen.
4. **Nie ungefilterte Liste durch Tippfehler oder Kodierungstrick**: Positivliste, Namen genau (Ordinal), jeder Wert einmal.
5. **Rechteentzug wirkt beim nächsten Aufruf**; kein Zwischenspeicher.
6. **Wertarbeit begrenzt**: `limit` ≤ 200, feste Zahl Zusatzabfragen, kein SQL aus Eingabetext.

## Akteure, Linien, Marke

| Kürzel | Wer |
|---|---|
| A0 | ohne Ausweis |
| SA | Superadmin (Sitzung) |
| AD | Administrator von „Entwicklung“ (E), ohne Recht auf „Personal“ (P) |
| BE | Bearbeiter von E |
| EI | Eingeladener von E |
| KE | angemeldet, ohne jedes Boardrecht |
| FR | Benutzer mit Recht nur auf P (zweiter „Mandant“; sieht E nicht) |
| K(x) | Key des Benutzers x (Rechte des Eigentümers, ADR-0064) |
| PW | Benutzer mit gesetzter Passwortpflicht |

**Fixture „Welt“** (Marke `MARKE-<n>-…` in **jedem** Textfeld jedes Boards und jeder Aufgabe, ≥ 12 Zeichen, nur Zeichen, die unkodiert in Pfad und Abfrage stehen können):
- Boards: **E** Entwicklung (Spalten E1, E2), **P** Personal (Spalte P1), **G** gemeinsam (nur FR und SA), **AR** archiviert, **GL** gelöscht, **gibt-es-nicht** nie angelegt. Je Board eigener Nummernkreis; dazu ein **globaler** Kreis `GLB`, der E und P bedient.
- Aufgaben: `aE` nur E · `aP` nur P · `aEP` auf E und P · `aG` nur G · `aAR` nur AR · `aGL` nur GL · `aEAR` auf E und AR · `aV` verwaist (keine Platzzeile) · `aGLB-E` und `aGLB-P` im globalen Kreis (auf E bzw. P) · mindestens 250 Aufgaben auf E für Seitenläufe, in gemischter Reihenfolge mit verborgenen dazwischen (Verborgene an jeder Seitenkante).
- Nur-verborgen-Werte: Label `nur-p`, Zuständige-Kürzel `zp` (nur auf P-Aufgaben zuständig), Signal `sig-p` und Klasse `kl-p` (Klasse als **eigene Boardklasse nur auf P** eingeführt, daher in `dbo.Klasse`, nicht in der Vorgabe); Label `nur-e` als Kontrolle.
- Abgelöstes Kürzel `alt` (D00056), stillgelegte Person `still`, Kürzel `nie` (nie vergeben).

**Linien**: **L1** Interactor/Repository/Prädikat gegen echte Test-Datenbank (Äquivalenz, Zähler). **L2** das echte Programm über den API-Treiber mit **rohen** Anfragen (unkodierte Bytes, doppelte Namen, doppelte Köpfe, Rohsocket). **L3** Proxy/Webserver: nicht abgedeckt (keiner im Projekt).
**Referenzantwort** = Antwort derselben Anfrage in einer Welt **ohne** die verborgenen Aufgaben/Boards (Differenztest) bzw. auf den Wert „gibt es nirgends“. „Byte-gleich“ = Status, Körper, alle Köpfe außer `Date` (und Anfragekennung, falls vorhanden).
**Markerscan**: Marke in Antwortkörper **und** -köpfen **und** (Zeile P) Protokolldatei **und** Konsole; **Positivkontrolle**: die Marke wird gefunden, wenn der Test sie gezielt in einen sichtbaren Titel schreibt.

**„heute“** = aus dem Code von `main` gelesen, **nicht geprobt** (Auftrag: kein Bau vor der Matrix; Aufwand einer eingerichteten Instanz mit Welt übersteigt den Nutzen, weil beide Wege fehlen). Belege: `Aufgabenendpunkt.cs:18` (`/api/aufgaben` nur `MapPost`), `Aufgabenleseendpunkt.cs:15` (`/api/aufgaben/{guid}` mit `GUID` oder `slug#nr`), `PlatzRepository.cs:148–238` (`SiehtDieAufgabe`, verwaist), `Sichtbarkeitsfilter.cs`, `Pfadfeld.cs:20–115`, `Uebersichtsendpunkt.cs:43–52`, `KlassenRepository.cs:24–35`, `FalscheMethode.Keys.cs:26–70`. Heute: `GET /api/aufgaben` → 405 `methode.nicht-erlaubt` (Allow: POST); `GET /api/aufgaben/<kreis>/<nummer>` → Fangweg 404 `weg.unbekannt`.

## Kontrollpaar (zuerst grün — beweist, dass die Proben nicht alles abweisen)

| # | Variante | Akteur | Aufruf | danach (L1+L2) | heute |
|---|---|---|---|---|---|
| K1 | Liste sichtbar | EI | `GET /api/aufgaben?limit=200` | 200, enthält genau die E-Aufgaben (`aE`, `aEP`, `aEAR`, `aGLB-E`, …), jede einmal; `weiter` null oder Cursor | 405 |
| K2 | Liste mit Filter | EI | `GET /api/aufgaben?label=nur-e` | 200, nur Aufgaben mit Label | 405 |
| K3 | Direktweg sichtbar | EI | `GET /api/aufgaben/entwicklung/<nr von aE>` | 200 = Aufgabenbild, **byte-gleich** `GET /api/aufgaben/<guid von aE>` und `GET /api/aufgaben/entwicklung%23<nr>` | Fangweg 404 (rot); die zwei Vergleichswege 200 |
| K4 | Key liest wie Eigentümer | K(EI) | K1 mit `Authorization: Bearer <key>` | 200, Menge gleich K1 | 405 |
| K5 | Superadmin sieht alle aktiven | SA | K1 | alle Aufgaben auf E, P, G (nicht AR, GL), dazu `aV` mit `boards: []` | 405 |

## A — Zugang und Reihenfolge der Abweisungen

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| A1 | Kein/kaputter Ausweis | A0 | Liste und Direktweg (je gültig, je mit Formfehler, je mit Marke im Wert): kein Kopf · leer · `Bearer` ohne Wert · erfundener Key · widerrufener Key · `Basic` · doppelter `Authorization` · abgelaufene/gefälschte Sitzung | je 401 `anmeldung.erforderlich`, byte-gleich der Referenz `GET /api/boards`; **kein** Unterschied zwischen Formfehler und gültiger Form | Muss | trägt (Anmeldepflicht vor Routing); Wege fehlen (Fangweg unter Anmeldepflicht → 401) |
| A2 | Passwortpflicht | PW | Liste und Direktweg gültig und mit Formfehler | 403 `passwort.wechsel-erforderlich`, byte-gleich über alle Varianten | Muss | trägt |
| A3 | Nicht eingerichtete Instanz | A0 | beide Wege, gültig und fehlerhaft | 409 `einrichtung.offen`, byte-gleich | Sollte | trägt |
| A4 | Methoden | EI, K(EI) | `POST/PUT/PATCH/DELETE/OPTIONS` auf Liste und Direktweg; `HEAD` | Liste: `POST` bleibt die Anlage (201/Bestand), alle anderen 405 `methode.nicht-erlaubt` mit **Allow: GET, POST** (Liste) bzw. **GET** (Direktweg); `HEAD` wie `GET` ohne Körper; `X-HTTP-Method-Override: DELETE` wirkt nicht | Muss (K5 der Fehlerform: kein stiller Schreibweg) | Liste: 405 mit Allow: POST |
| A5 | Fremde Herkunft | EI | beide Wege mit `Origin: https://boese.example`, `Sec-Fetch-Site: cross-site` | Bestandsverhalten der Lesewege unverändert (kein neues Verhalten) | Sollte | trägt |
| A6 | Rangfolge | EI | `GET /api/aufgaben?board=<unsichtbar>&limit=0`, `…&klasse=%00`, `…&unbekannt=1` | **400** (Form aller Parameter vor jeder Existenz; ADR-0097 Nr. 6) — gleich für `board=personal` und `board=gibt-es-nicht` | Muss (Format vor Sichtbarkeit) | — |

## B — Sichtbarkeit der Liste (E1, E2, E7, E12): Rechte-Matrix

Je Zelle: Menge der Liste bei `limit` ∈ {1, 50, 200}, alle Seiten vereinigt. **Erwartung = `SiehtDieAufgabe` je Aufgabe** (Äquivalenztest B1) und **Differenz** zur Welt ohne Verborgenes = leer.

| Aufgabe → | aE | aP | aEP | aG | aAR | aGL | aEAR | aV | aGLB-E | aGLB-P |
|---|---|---|---|---|---|---|---|---|---|---|
| SA | ja | ja | ja | ja | nein | nein | ja (nur E) | **ja** (`boards: []`) | ja | ja |
| AD (E) | ja | nein | ja (nur E) | nein | nein | nein | ja (nur E) | **nein** | ja | nein |
| BE (E) | ja | nein | ja (nur E) | nein | nein | nein | ja (nur E) | nein | ja | nein |
| EI (E) | ja | nein | ja (nur E) | nein | nein | nein | ja (nur E) | nein | ja | nein |
| KE | nein | nein | nein | nein | nein | nein | nein | nein | nein | nein |
| FR (P, G) | nein | ja | ja (nur P) | ja | nein | nein | nein | nein | nein | ja |
| K(x) | wie x | | | | | | | | | |
| K(KE) | leere Seite (200), nie Fehler | | | | | | | | | |

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| B1 | Äquivalenz über die Welt (E1) | alle Zeilen oben | Liste, `limit` 1/50/200, Cursor folgen | Vereinigung = `{a \| LiesSichtbareDerAufgabeAsync(a).SiehtDieAufgabe}`; keine Aufgabe doppelt; keine fehlt; Test deckt **jede** Zelle (Allquantor), kein Beispiel | Muss | — |
| B2 | Verborgene Aufgabe verändert die Antwort nicht | EI, KE, FR | Welt mit und ohne `aP`, `aG`, `aAR`, `aGL`, `aV` (je einzeln) | Seiten und `weiter` **byte-gleich**; auch an jeder Seitenkante (Verborgene vor, in, nach der Seite) | Muss | — |
| B3 | Aufgabe auf zwei Boards (E2) | EI | `aEP` mit Marke in jedem Textfeld beider Boards | `boards` nennt nur E (Slug, Titel, Spalte E1/E2); Markerscan der Antwort findet **keine** P-Marke (Boardtitel, Slug, Spaltenname, Klassenbezeichnung/-farbe von P: nur Klassenschlüssel, R00136) | Muss | — |
| B4 | Archiviertes/gelöschtes Board auch für Superadmin | SA, AD | Liste mit `aAR`, `aGL`, `aEAR` | `aAR`, `aGL` fehlen; `aEAR` mit `boards` nur E; Menge = Direktweg-Antwort 404 für `aAR` (A00098: Superadmin bekommt dort 404) | Muss (E12) | — |
| B5 | Verwaist nur Superadmin (E12) | SA, AD, EI, KE, K(SA), K(AD) | Liste und Direktweg zu `aV` | SA und K(SA): ja, `boards: []`; alle anderen: Liste ohne `aV`, Direktweg 404 byte-gleich unbekannt | Muss | Einzelweg 404 für Nicht-SA (trägt) |
| B6 | Rechteentzug mitten im Lauf (E7) | EI | Seite 1 holen, Recht auf E entziehen (auch: Key löschen, Benutzer sperren), Seite 2 mit dem Cursor von Seite 1 | 200 mit leerer Seite bzw. 401 bei gesperrtem Benutzer; **keine** E-Aufgabe; `Cache-Control: no-store` an Liste und Direktweg; Gegenprobe: Recht **hinzu** wirkt sofort | Muss | — |
| B7 | Board-/Aufgabenzustand wechselt zwischen Seiten | EI | Board E archivieren/löschen zwischen Seite 1 und 2; Aufgabe von E nach P bewegen | Seite 2 ohne die Aufgaben; nie 500; Aufgabe auf dem Weg: höchstens einmal | Sollte | — |
| B8 | Zwei Mandanten | FR gegen EI | beide mit den jeweils fremden `board`/`spalte`/Kreis/`aufgabe`-Kennungen; `board=entwicklung` als FR | FR: wie „gibt es nicht“ (404 `board.nicht-gefunden`, byte-gleich Referenz); EI umgekehrt für `personal`/`gemeinsam` | Muss | — |
| B9 | Rolle ohne Objektbezug | KE, K(KE) | alle Zellen von B1 | leere Seite (200), `weiter` null | Muss | — |
| B10 | Key mit zu kleinem/fremdem Zuschnitt | K(EI), K(FR) | Liste | Rechte des **Eigentümers**, keine Rechteerweiterung durch den Key; Key eines anderen Benutzers sieht nicht die Aufgaben des Aufrufers | Muss | — |

## C — Direktweg `GET /api/aufgaben/{kreis}/{nummer}` (E6, E16-Abgrenzung)

Rangfolge: Ausweis 401 → Passwortpflicht 403 → **Form** (`nummer`: nur ASCII-Ziffern, ohne führende Null, 1…`long.MaxValue`; `kreis`: Slug `[a-z0-9-]{1,40}` oder Präfix `[A-Z][A-Z0-9]{1,7}`) 400 `aufgabe.ungueltig` → Existenz/Sichtbarkeit 404 `aufgabe.nicht-gefunden`. Die Form hängt **nur am Wert**, nie an Recht oder Sichtbarkeit.

| # | Variante | Akteur | Anfrage `GET /api/aufgaben/<kreis>/<nr>` | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| C1 | Vier Fälle, eine Antwort (E6) | EI, FR, KE, SA (je Zeile die Spalte „Sichtbar?“) | (a) Kreis unbekannt (`gibt-es-nicht/1`) · (b) Kreis `personal`, Aufgabe da, unsichtbar · (c) Kreis `entwicklung`, Nummer ohne Aufgabe (`999999`) · (d) globaler Kreis `GLB`, Nummer von `aGLB-P` für EI · (e) Kreis des gelöschten/archivierten Boards · (f) `aV` für Nicht-SA | alle **404 `aufgabe.nicht-gefunden`, byte-gleich** (Status, Körper, Köpfe, Länge); gleiche Antwort für jeden Akteur ohne Recht; Differenztest mit und ohne die verborgene Aufgabe | Muss | Fangweg 404 `weg.unbekannt` (rot, anderer Code) |
| C2 | Schreibweise des Kreises | EI | `NUM/1`, `num/1` (je ein gültiges Alphabet, nur einer existiert), `Entwicklung/1`, `ENTWICKLUNG/1`, `entwicklung/01`, `entwicklung /1`-kodiert | Formgültige, aber falsch geschriebene Kreise: 404 (C1); formfremde Kreise (`Entwicklung`, Leerraum, 41 Zeichen, `_`, `%00`, `%C3%A4`): 400 `aufgabe.ungueltig`; Vergleich **ordinal** (kein Groß/Klein-Zugang zum Kreis eines anderen) | Muss | — |
| C3 | Form der Nummer | EI | `nummer` ∈ `0` · `01` · `007` · `+1` · `-1` · ` 1` · `1 ` · `%2B1` · `1.0` · `1e3` · `0x1` · `１` (Vollbreite) · `١` (arabisch) · `1%00` · leer (`entwicklung/`) · `9223372036854775807` · `9223372036854775808` · 300 Ziffern · 5000 Ziffern | `0`, `01`, `007`, `+1`, `-1`, Leerraum, Dezimal/Exponent/Hex, Fremdziffern, `%00`, Überlauf, überlange: 400 `aufgabe.ungueltig` (kein 500, kein `Parse` ohne Prüfung, keine Zeitauffälligkeit); `9223372036854775807`: 404 (Kontrolle: Form gültig) | Muss | — |
| C4 | Aliasformen derselben Aufgabe | EI | `entwicklung%2F12`, `entwicklung/12/`, `ENTWICKLUNG/12`, `/api/aufgaben//entwicklung/12`, `;`, `%252e`, `//` | gültige Formen mit Umweg wie das Routing sie heute ergibt (Bestand unverändert); **nie 200 für eine andere Aufgabe, nie 500**; Punktsegmente (`.`, `..`, `%2e%2e`) 400 `pfad.ungueltig` (Punktsegmentsperre, A00129) | Muss | Bestand |
| C5 | Kollision mit den Wegen unter `{guid}` | EI | `GET /api/aufgaben/<guid>/kommentare` · `…/<guid>/commits`, `/fortschritt`, `/herkunft/x`, `/teilaufgaben` · `entwicklung/kommentare` · `<guid-Text>/5` | `kommentare` wie heute (200/404); `commits`, `fortschritt`, … `GET`: wie heute (405/Fangweg); `entwicklung/kommentare`: ein einziger Code, kein 200 mit fremdem Inhalt; `<guid>/5`: 404 (Kreis gültige Slugform, nicht vorhanden); der neue Weg verschattet **keinen** Bestandsweg (Abtasttest der Wegliste: genau +2 Wege, `FalscheMethode.Keys` wächst um beide) | Muss | — |
| C6 | Gleichheit mit den Bestandswegen | EI, FR, SA | je sichtbare und unsichtbare Aufgabe | Antwort (Status, Körper) **byte-gleich** `GET /api/aufgaben/<guid>` und `GET /api/aufgaben/<kreis>%23<nr>`; kein Weg gibt mehr preis als der andere (`boards` nur sichtbare, Zuständige, Rückverweis auf Quelle nur sichtbar) | Muss | zwei Bestandswege gleich (trägt) |
| C7 | Zeit- und Mengenorakel | EI | 1000 Wiederholungen in zufälliger Reihenfolge je Fall C1(a)…(f), Zähler und Zeit | **Zähler** (Abfragen, gelieferte Zeilen) der 404-Fälle gleich (Sichtbarkeit als **erste** Abfrage, wie `AufgabeLesen`); Antwortzeit nur als Hinweis (Medianunterschied < Rauschen, Last prüfen); kein Fall liest Kopf/Zuständige vor der Sichtbarkeit | Sollte (Zähler: Muss, wenn die Reihenfolge Kopf-vor-Sichtbarkeit wäre) | Einzelweg: Sichtbarkeit zuerst (trägt) |
| C8 | Key | K(EI), K(KE), K(FR) | C1/C3 mit Key | wie Sitzung; Key ohne Recht: 404 wie Sitzung ohne Recht (nicht 403) | Muss | — |

## D — Filter als Orakel (E3, E4, E15)

Kernregel: **Antwort(Filter mit verborgenem Wert) = Antwort(Filter mit Wert, den es nirgends gibt)**, je Akteur ohne Recht.

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| D1 | Board | EI, KE, FR | `board=personal` · `board=gibt-es-nicht` · `board=archiv` (AR) · `board=geloescht` (GL) · `board=entwicklung` (Kontrolle) | die ersten vier **byte-gleich 404 `board.nicht-gefunden`** (auch für SA bei AR/GL, auch für AD); `entwicklung`: 200 | Muss | — |
| D2 | Spalte | EI, KE | `board=entwicklung&spalte=<Id einer P-Spalte>` · `…&spalte=<Id einer E-Spalte eines anderen Boards>` · `…&spalte=999999` · `board=personal&spalte=<P1>` · `spalte=<E1>` ohne `board` · `spalte=0/-1/01/1.0/Überlauf` | Spalte nicht Spalte dieses Boards (verborgen oder nicht vorhanden): **byte-gleich 404 `spalte.nicht-gefunden`**; `board=personal&spalte=…` = D1; ohne `board`: 400 `lesen.filter-ungueltig`; Formfehler 400; Kontrolle `board=entwicklung&spalte=<E1>`: 200 | Muss | — |
| D3 | Label nur auf verborgenem Board | EI | `label=nur-p` · `label=gibt-es-nirgends` · `label=NUR-P` (Faltschlüssel) · `label=nur-e` (Kontrolle) | die ersten drei **byte-gleich 200 mit leerer Seite** (`aufgaben: []`, `weiter: null`); ein Treffer von `aP` nie; Differenztest mit und ohne `aP` | Muss | — |
| D4 | Zuständige | EI | `zustaendige=zp` (nur auf P zuständig) · `zustaendige=nie` · `zustaendige=alt` (abgelöstes Kürzel) · `zustaendige=still` (stillgelegt) · `zustaendige=ZP` · Kontrolle `zustaendige=<EI-Kürzel>` | `zp` und Verzeichnis-Kürzel ohne Treffer: leere Seite (die Person ist im Verzeichnis, Ausnahme 3, kein Orakel); `nie`, `alt`, `ZP` (Binärkollation, falsche Schreibweise): **gleiche** Abweisung 400 `lesen.filter-ungueltig`, byte-gleich — **kein Unterschied zwischen nie vergeben und abgelöst** (D00056: nie umleiten, nie auflösen); `still`: wie ein aktives Kürzel (Aufgaben bleiben zuständig) | Muss (abgelöst = nie vergeben, keine Umleitung; sonst Orakel auf Kürzelhistorie) | — |
| D5 | Signal | EI | `signal=sig-p` · `signal=gibt-es-nicht` · `signal=any` · `signal=none` | Signale sind Instanzverzeichnis (Ausnahme 3): vorhandener Schlüssel ohne Treffer → leere Seite; unbekannter Schlüssel → 400; `any` = mindestens ein Signal **sichtbarer** Aufgaben; `signal=due` → 400 (nicht Teil, ADR Nr. 7) | Muss | — |
| D6 | **Klasse als Orakel** (neu, E4-Klasse) | EI, KE | `klasse=kl-p` (Klasse nur als Boardklasse von P eingeführt, steht in `dbo.Klasse`) · `klasse=gibt-es-nicht` · `klasse=none` · `klasse=<Vorgabeschlüssel>` (Kontrolle) | **byte-gleich**: `kl-p` und `gibt-es-nicht` dieselbe Antwort (beide 400 **oder** beide leere Seite). ADR-0097 Nr. 6 prüft „Schlüssel nicht in `dbo.Klasse`“; `dbo.Klasse` führt aber auch Schlüssel, die nur ein verborgenes Board eingeführt hat (`KlassenRepository.cs:24–35`, `MissSchluessel`) → heute geplant 400 für `gibt-es-nicht`, leere Seite für `kl-p` = **Existenz einer verborgenen Boardklasse** (Ausnahme 3 nennt nur die Klassen-**Vorgabe**) | **Muss** (Zugriffsgrenze, ADR-0089) → siehe Entscheidung 1 | Wächter fehlt; Design trifft zu |
| D7 | Doppelter Wert/Kombination | EI | `label=nur-p&board=entwicklung` · `klasse=kl-p&signal=any` | Und-Verknüpfung; Ergebnis nie größer als die sichtbare Menge; Antwort = Referenz „Wert nirgends“ | Muss | — |
| D8 | Treffer-Schnitt | EI | Filter, deren Treffer nur zum Teil sichtbar sind (`label=gemeinsam` auf `aE` und `aP`) | nur `aE`; `weiter` nur dann nicht null, wenn **sichtbare** Treffer folgen | Muss | — |
| D9 | Normalisierung der Werte | EI | `label` mit Groß/Klein (`Ü`/`ü`, `ß`/`ss`), Kombinationszeichen, Vollbreite, `%C3%9C`, 100/101 Zeichen, nur Leerraum, `%00`, Steuerzeichen, Emoji | gleicher Faltschlüssel wie beim Schreiben (`AufgabeLabel`); 101 Zeichen/Steuerzeichen/leer: 400; kein Treffer: leere Seite; **nie 500**; Faltung erzeugt keinen Zugang zu verborgenem Label (kein Label-Orakel über Faltung) | Muss | — |
| D10 | SQL-Einschleusung (E10) | EI | je Filter und `board`, `spalte`, `nach`, Kreis, Nummer: `' OR 1=1 --`, `'; WAITFOR DELAY '0:0:5'--`, `%' OR '%'='`, `[`, `]`, `^`, `\`, `_`, `%` | nur Parameter: Ergebnis leer oder 400; **keine** Zeitverzögerung (> 2 s), kein 500, Menge nie größer als ohne Filter; Wächter: kein `string.Format`/`+`/`$"` mit Filterwert in SQL (Architekturtest über Aufrufe von `LiesAsync` in `Aufgaben/Liste`) | Muss | — |

## E — Parameter und Kodierung (E9, E14)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| E1 | Unbekannter Name | EI | `?bord=entwicklung` · `?reserviert=nein` · `?archiv=ja` · `?schluessel=x` (kommen erst mit I0037/I0039/I0111) · `?signal=due` · `?q=x` · `?sort=a` | je 400 `lesen.filter-ungueltig`, **nie** die ungefilterte Liste; die drei künftigen Namen bleiben bis zu ihrer Karte 400 (Test wandert mit der Karte) | Muss | — |
| E2 | Namen, Groß/Klein, Kodierung (E14) | EI | `?BOARD=entwicklung` · `?Board=…` · `?%62oard=entwicklung` (kodierter Name = `board`) · `?board[]=entwicklung` · `?board.x=a` · `?board%00=a` · `?bo%61rd=a&board=b` | Name wird dekodiert und **ordinal** verglichen (wie `Uebersichtsendpunkt.Abfrage`, nicht `Request.Query`, das `BOARD`/`board` schon zusammenführt): `BOARD`, `Board`, `board[]`, `board.x`, `board%00`: 400 (unbekannter Name); `%62oard=entwicklung`: wirkt wie `board`; `bo%61rd=a&board=b`: **doppelt** → 400 | Muss | — |
| E3 | Leere und fehlende Werte (E14) | EI | `?board=` · `?board` (ohne `=`) · `?label=` · `?zustaendige=%20` · `?klasse=` · `?limit=` · `?nach=` · `?=x` · `?&` · `?` (leer) | `?` und `?&` leer: 200 wie ohne Parameter; jeder Name mit leerem Wert: **400** `lesen.filter-ungueltig` bzw. `lesen.limit-ungueltig`/`lesen.cursor-ungueltig` — **nie** ungefilterte Liste, nie 500; `?=x` 400 | Muss | — |
| E4 | Doppelte Namen (E9) | EI | `?board=a&board=a` · `?label=x&label=y` · `?limit=5&limit=5` · `?nach=…&nach=…` · Name in zwei Schreibweisen (E2) | je 400 `lesen.filter-ungueltig` (auch bei gleichem Wert), vor der Datenbank | Muss | — |
| E5 | `limit` (E9) | EI | `0` · `1` · `200` · `201` · `-1` · `01` · `+5` · ` 5` · `5 ` · `1e2` · `0x10` · `５` · `99999999999999999999` · 300 Ziffern · `abc` | `1` und `200`: 200 mit höchstens `limit` Elementen; `0`, `201`, `-1`, `01`, `+5`, Leerraum, `1e2`, Hex, Vollbreite, Überlauf, überlang: 400 `lesen.limit-ungueltig`; Vorgabe 50 ohne `limit`; Form wie `Ziffernspanne` | Muss | — |
| E6 | Überlange Werte | EI | `board` 41 Zeichen · `label` 101 Zeichen · `zustaendige` 100 Zeichen · `klasse`/`signal` 25 Zeichen · Abfragezeile 8 KB · 4000 verschiedene unbekannte Namen · 5000-mal `a=1` | 400 vor der Datenbank in kurzer Zeit (< 100 ms, kein Aufbau von Verbindungen), nie 500, Kestrel-Grenze: bestehende Antwort | Muss (Verfügbarkeit mit Konto, Last der Antwort) | — |
| E7 | Körper und Kopf an GET | EI | `GET` mit Körper (`{"board":"personal"}`), `Content-Length` widersprüchlich, `Transfer-Encoding: chunked`; Kopf `X-Original-URL`, `X-Rewrite-URL`, `X-Forwarded-For`, `Host` fremd | Körper wird nicht gelesen und wirkt nie als Filter; Köpfe wirken nicht; Antwort = Kontrolle K1 | Sollte | trägt (Wege lesen keinen Körper) |
| E8 | Fremdziffern, Normalisierung in Slug/Kürzel | EI | `board=ｅntwicklung` (Vollbreite), `board=entwickIung` (großes I statt l), `board=Entwicklung`, `zustaendige=ｚp` | wie D1/D4 (unbekannt/Form, nie Zugang zu einem Board über Normalisierung) | Muss | — |

## F — Cursor (E5)

Cursor = Base64Url über den `Eingang` der **letzten gelieferten** Zeile, versioniert, ≤ 64 Zeichen, **nicht signiert**; stateless, trägt weder Filter noch Benutzer.

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| F1 | Cursor einer verborgenen Aufgabe | EI | `nach=<Cursor mit Eingang von aP>` (selbst gebaut oder aus der Antwort von FR) | 200: nur Sichtbares **unterhalb** dieses Eingangs; `aP` und kein Feld von `aP` erscheint; Antwort = Referenz „Cursor derselben Zahl“ in einer Welt ohne `aP` (byte-gleich, soweit die Sichtbaren gleich sind) | Muss | — |
| F2 | Cursor aus der Antwort eines anderen Benutzers | KE, EI | Cursor aus der Seite von SA (oder FR) bei EI/KE | nur Sichtbares des **Aufrufers** ab dieser Stelle; KE leere Seite; kein Fehler, der Herkunft verrät | Muss | — |
| F3 | `weiter` verrät nichts | EI | Seite, deren Rest nur aus Verborgenen besteht; Seite mit genau `limit` sichtbaren Treffern und danach nur Verborgene; Seite mit `limit` und danach ein sichtbarer | `weiter` **null** im ersten und zweiten Fall (nie ein Cursor „weil noch Zeilen existieren“); im dritten Fall Cursor mit dem `Eingang` der **letzten gelieferten** Zeile, nie der (`limit`+1)-ten und nie einer verborgenen Zeile; Differenztest mit/ohne Verborgene byte-gleich | Muss | — |
| F4 | Form und Grenzen | EI | `nach` ∈ leer · ungültiges Base64 · Standard-Base64 (`+`, `/`, `=`) · Leerraum · 64 Zeichen (gültig) · 65 Zeichen · Nicht-ASCII · `%00` · falsche Version · gültig kodiertes `0` · negativ · `long.MaxValue` · Zahl mit Text hinten · Cursor einer anderen Art (`Kartencursor` aus `GET …/karten`) | gültige Form, beliebiger Wert (`0`, negativ, `long.MaxValue`, sehr groß): 200 (leere oder letzte Seite), nie 500 und kein Überlauf (`Eingang < @nach`); alles andere 400 `lesen.cursor-ungueltig`, ohne den Wert zu nennen; `Kartencursor` 400 | Muss | — |
| F5 | **Folge in den Cursorwerten** (neu) | EI | Cursor aufeinanderfolgender Seiten decodieren | `Eingang` ist eine **globale Folge**: Lücken zwischen den Cursorwerten zeigen, dass anderswo (unsichtbar) Aufgaben angelegt wurden — dieselbe Klasse wie Ausnahme 2 (Nummer im globalen Kreis) und 1 (Ereignisnummer). Erwartung: **kein anderes Feld** der Antwort trägt `Eingang` (nicht im Element, nicht in `boards`, nicht im Direktweg); der Differenztest nimmt genau `weiter` (und `nach` im Echo, falls es eines gibt) aus; die Ausnahmeliste bekommt eine achte Zeile (PO) → Entscheidung 2 | Muss: `Eingang` nirgends außer im Cursor (Sentinel-Test über alle Felder); Sollte: Zeile 8 in der Ausnahmeliste | — |
| F6 | Fälschen/Probieren | EI | 1000 Cursor mit zufälligen Werten | nie 500; nie ein Element, das EI nicht sieht; keine Zeitstufe an Eingängen, die verborgenen Aufgaben gehören (Zähler gleich) | Muss | — |
| F7 | Lauf unter Veränderung (Q2) | EI | Lauf über alle Seiten, während andere anlegen, bewegen, Labels ändern, Boards archivieren | jede beim Start vorhandene und durchgehend passende Aufgabe genau **einmal**; keine doppelte; zufällige Reihenfolge der Störer, nicht an Wartezeit gebunden | Sollte (Nutzerschaden nur Doppel/Fehlende in der Liste; kein Datenverlust) | — |

## G — Antwort, Protokoll, Fremdtext (E2, E13)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| G1 | Feldmenge der Elemente | EI | K1, Direktweg | Element = Karte der Boardsicht + `boards` (nur sichtbare); **weder Beschreibung noch Kommentare noch Teilaufgabentext**, kein `eingang`, keine Benutzer-Ids, keine Rechte anderer; Feldliste in einem Test festgeschrieben (neues Feld ⇒ rot) | Muss | — |
| G2 | Fremdtext (E13) | EI | Titel, Labels, Kürzelname, Boardtitel mit `<script>`, `"`, `\`, `\u0000`, Steuerzeichen, `</script>`, Emoji | JSON-Zeichenketten, `Content-Type: application/json; charset=utf-8`, `X-Content-Type-Options: nosniff` wie die Bestandswege; kein Markup | Muss | Bestand gleich |
| G3 | Protokoll ohne Fremdwerte (E13) | EI, K(EI) | je Weg: Marke in `board`, `label`, `zustaendige`, `klasse`, `signal`, `nach`, `spalte`, im **Kreis** und in der **Nummer** des Direktwegs, im Titel einer Aufgabe | Protokolldatei **und** Konsole (Stufe Debug) enthalten die Marke **nicht**; die Liste schreibt je Aufruf eine Zeile `benutzerId zugang filtername(n) limit zeilen abfragen`; `anfrage.abgewiesen` nennt nur den Grund; **Positivkontrolle** | Muss (Leitplanke 11, Angriffsmatrix I0108 H4) | — |
| G4 | **Pfadfeld für den neuen Weg** (neu) | EI, A0 | `GET /api/aufgaben/<kreis>/<nr>` mit Marke als Kreis (formfremd) und als Nummer, auch `/API/AUFGABEN/…`, `//api/aufgaben//…`, mit Endschrägstrich, 404/400/401 | `Pfadfeld.Standard` kennt den neuen Weg nicht (`Pfadfeld.cs:20–115`: nur `herkunft`, `signale`, `fortschritt`, `zustaendige` an Position 4, sonst `Kappe(pfad)` mit **dem wahren Pfad**): ohne Eintrag stehen Kreis und Nummer der Abfrage im Protokoll jeder Zeile (Anfrage, Abweisung, Fehler); der Weg wird **Vorlage** `/api/aufgaben/{kreis}/{nummer}` (ohne Groß/Klein, mit leeren Abschnitten, ohne Rücksicht, ob eine Route passt); der Kreis ist oft der Slug eines Boards, den der Aufrufer nie sehen darf | Muss (Präzedenz H4) | rot (Pfad wird gekappt, nicht ersetzt) |
| G5 | Fehlerform | EI | alle 400/404/405 der zwei Wege | ein Körper `{"fehler":"<code>"}` aus der Positivliste von ADR-0097/ADR-0090 (`lesen.filter-ungueltig`, `lesen.limit-ungueltig`, `lesen.cursor-ungueltig`, `board.nicht-gefunden`, `spalte.nicht-gefunden`, `aufgabe.ungueltig`, `aufgabe.nicht-gefunden`), ohne eingesandten Wert (Allquantor-Test A00121), kein Rahmentext von Kestrel, kein 422 | Muss | — |
| G6 | Endpunkte-Beschreibung | EI, A0 | `GET /api/endpunkte`, `?weg=GET /api/aufgaben`, `?format=voll`, `openapi.json` | beide Wege mit `wirkung` (`sichtbare` bzw. `aufgabe`) und Zugang `auch-key`; Parameternamen genau die Positivliste; **kein** Name der noch nicht gebauten Filter; Kurzform ≤ 24 576, Voll ≤ 49 152, Scheibe ≤ 16 384 Byte; Beschreibung ohne Fremdwerte und ohne Hinweis auf Verborgenes | Muss (Größen als gemessene Grenze: Sollte, solange Test) | — |

## H — Superadmin-Durchgriff und Instanzverwaltung (E12)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| H1 | Durchgriff nur lesend und nur aktiv | SA | Liste/Direktweg zu `aAR`, `aGL`, `aEAR`, `aV` | siehe B4/B5; kein Weg schreibt; **Wächter der Durchgriffsstellen** (ADR-0091) um genau diese Zeile (+1) erweitert, keine weitere Stelle | Muss | Wächter vorhanden (+1 fehlt) |
| H2 | Administrator ist kein Superadmin | AD | B-Matrix, Zeile `aV`, `aP` | nein (Administrator-Recht endet am eigenen Board) | Muss | — |
| H3 | Instanzverwaltung unberührt | SA, EI | `GET /api/nummernkreise*`, `GET /api/benutzer*` | Bestandsantwort unverändert (Diff der Bestandstests leer) | Sollte | — |
| H4 | Superadmin mit Filter | SA | `board=archiv`, `board=geloescht`, `label` auf `aAR` | wie D1/D3 (aktive Boards nur) | Muss | — |

## I — Last und Menge (E11, Verfügbarkeit)

| # | Variante | Akteur | Anfrage | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| I1 | Zusatzabfragen konstant | SA, EI | Liste mit `limit` 1, 50, 200 an Messbestand | `Lesemass.Abfragen` gleich (feste Zahl ≤ 5: 1 Seite + ≤ 4); nicht von `limit` und nicht von der Zahl Verborgener abhängig | Muss (Zähler) | — |
| I2 | Antwortzeit am Messbestand | SA, Benutzer mit nur Board 7 (älteste 10 000), EI | 100 000 Aufgaben, 1 000 Boards: `limit=200` mit drei Filtern; tiefe Seite; selten/häufig Label | p95 < 300 ms (Messreihe, kein hartes Zeitkriterium im Gate; im Gate der Zähler aus I1) | Sollte | Probe im ADR: Maximum 120 ms |
| I3 | Aufwand hängt nicht an Verborgenem | KE, EI | Welt mit 0 / 100 000 verborgenen Aufgaben | Zähler gleich; Zeit nur als Hinweis (Rauschen, `uptime`); keine tiefe Suche ohne Index auf `Platz(AufgabeId)` (Migration) | Sollte | — |
| I4 | Parallelität | EI | 32 gleichzeitige Seiten `limit=200` | kein 500, kein Verbindungspool-Stau über die Grenze des Bestands, Antworten gleich | Sollte | — |
| I5 | Antwortgröße | EI | `limit=200` mit Aufgaben voller Labels/Zuständigen/Signale | Obergrenze je Element aus den bestehenden Feldgrenzen; Gesamtgröße im Test festgehalten (Messwert im Bericht, keine neue Grenze) | Sollte | — |

## J — Migration und Anlagefolge `Eingang` (E16, Nutzerschaden)

| # | Variante | Akteur | Aktion | danach | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| J1 | Bestand wird rückgefüllt | Start | Datenbank mit Aufgaben (verschiedene `AngelegtAm`, nachgetragene) auf Stand vor der Migration, Programm starten | `Eingang` für **jede** Zeile gesetzt, `NOT NULL`, eindeutig, Reihenfolge `(AngelegtAm, Id)`; **keine Aufgabe fehlt, kein Feld anderer Tabellen verändert** (Zeilenzahl und Prüfsumme je Tabelle vorher/nachher); `IX_Platz_Aufgabe` da | Muss (Datenverlust/Absturz) | — |
| J2 | Zweiter Start | Start | Programm erneut starten | keine Wirkung (idempotent), keine neue Rückfüllung, Folge unverändert | Muss | — |
| J3 | Kein Schreibweg setzt `Eingang` (E16) | Test | Architekturtest über **jedes** `INSERT`/`UPDATE` an `dbo.Aufgabe` im Quelltext (auch `MERGE`, Bulk, Kopie, Ausgliedern, Nachtragen) | keines nennt `Eingang`; Standardwert greift bei Anlegen, Ausgliedern, Nachtragen mit weit zurückliegendem `AngelegtAm` (landet **oben**, nicht hinter dem Cursor), Kopie einer Aufgabe; nach dem Anlegen ändert kein Weg den Wert | Muss (E16; sonst Doppel/Lücken) | — |
| J4 | Eingabe kann `Eingang` nicht setzen | EI | `POST /api/aufgaben`, `PATCH /api/aufgaben/{guid}` mit Feld `eingang`, `Eingang`, `id` im Körper | Feld unbekannt/ignoriert wie bei den Bestandswegen (400 `anfrage.ungueltig` oder ohne Wirkung); `Eingang` danach unverändert, in der Datenbank per Vorher/Nachher belegt | Muss (Massenzuweisung) | — |
| J5 | Folge nach Neustart und Last | Test | Folge `CACHE 50`, Neustart der Datenbank, parallele Anlagen | Werte nur steigend, Lücken erlaubt, **nie** doppelt (`UX_Aufgabe_Eingang`) | Sollte | — |

## Mutanten (jede Zeile: Mutant einbauen, Suite muss rot werden — einmal gesehen)

| M | Mutant | rot in |
|---|---|---|
| M1 | Prädikat `Aufgabensichtbarkeit` weglassen / verwaiste Aufgaben für Nicht-Superadmin zulassen / archivierte Boards nicht ausschließen | B1, B2, B4, B5 |
| M2 | `boards` des Elements ohne Sichtbarkeitsfilter lesen | B3 |
| M3 | `weiter` aus der Zahl **aller** Zeilen (ohne Sichtbarkeit) rechnen oder den `Eingang` der (`limit`+1)-ten Zeile in den Cursor nehmen | F3 |
| M4 | `Request.Query` statt Ordinal-Dekodierung (`BOARD` wirkt, `board`/`BOARD` zusammengeführt) | E2, E4 |
| M5 | Unbekannte Namen ignorieren oder leeren Wert als „kein Filter“ lesen | E1, E3 |
| M6 | `klasse` gegen `dbo.Klasse` statt gegen die **sichtbare** Menge prüfen | D6 |
| M7 | Abgelöstes Kürzel auf die neue Person auflösen oder anders abweisen als `nie` | D4 |
| M8 | Existenz von `board`/`spalte` vor der Form aller Parameter prüfen | A6 |
| M9 | Sichtbarkeit nach dem Lesen von Kopf/Zuständigen | C7 |
| M10 | `nummer` mit `long.TryParse` (nimmt `+1`, ` 1`, `０１`) oder ohne Überlaufprüfung | C3 |
| M11 | Kreisvergleich ohne Ordinal (`NUM` trifft `num`) | C2 |
| M12 | Neuer Weg ohne `.AuchMitKey()`-Eintrag im Abtasttest / Weg ohne `Wirkung` | C8, G6, C5 |
| M13 | Pfadfeld ohne Vorlage für den neuen Weg | G4 |
| M14 | `Eingang` in `INSERT`/`UPDATE` genannt (Rückfüllung, Kopie) | J3 |
| M15 | Filterwert als Text in das SQL (`$"…{label}…"`) | D10 |
| M16 | `Cache-Control: no-store` weglassen / Antwort zwischenspeichern | B6 |
| M17 | `limit` ohne Obergrenze (201 zulassen) / Zusatzabfrage je Aufgabe (N+1) | E5, I1 |
| M18 | Cursor mit Filter oder Benutzer gebunden (Test erwartet zustandslos) bzw. Cursor-Parse mit `Convert.FromBase64String` ohne Längengrenze | F4, F6 |

## Entscheidungen (offen, mit Empfehlung)

1. **Klassenschlüssel in `klasse=`** (Zeile D6): ADR-0097 Nr. 6 verlangt 400 für Schlüssel „nicht in `dbo.Klasse`“. `dbo.Klasse` enthält aber auch Schlüssel, die nur ein verborgenes Board eingeführt hat, und solche, die aus der Vorgabe entfernt wurden. → **Empfehlung**: 400 genau dann, wenn der Schlüssel weder in der Instanzvorgabe noch in einer Klasse eines **sichtbaren** Boards des Aufrufers steht (gleiche Antwort wie „nirgends“); die Tippfehler-Warnung bleibt. Alternative: nur Form prüfen, unbekannt → leere Seite. Begründung: ADR-0089 „nicht sichtbar ist nicht vorhanden“; Ausnahme 3 deckt nur die Vorgabe. Der architekt/PO entscheidet; **bis dahin gilt die Empfehlung**.
2. **`Eingang` im Cursor ist eine globale Folge** (Zeile F5): Lücken zwischen Cursorwerten zeigen Anlagen auf verborgenen Boards. → **Empfehlung**: akzeptieren und als **achte Zeile der festen Ausnahmeliste** (A00144) aufnehmen, gebunden an Weg `GET /api/aufgaben` und Feld `weiter`/`nach`, nie als Feld eines Elements; PO-Zeile nötig (A00144: Erweiterung nur mit eigener PO-Zeile). Alternative (teurer, kein Gewinn für heute): Cursor verschlüsselt/gesalzen. Begründung: dieselbe Klasse wie die Ausnahmen 1, 2, 6, 7; kein Inhalt.
3. **Form des Kreises im Direktweg** (Zeile C2): ADR sagt „Falsche Form: 400 `aufgabe.ungueltig`“ und „falsche Schreibweise: 404“. → **Empfehlung**: Kreis in keinem der zwei Alphabete (oder > 40 Zeichen) = 400; jede formgültige, falsch geschriebene oder unbekannte Zeichenfolge = 404. Gleich dem Bestandsweg `slug#nr`.
4. **Abgelöstes/nie vergebenes Kürzel** (D4): beide 400 `lesen.filter-ungueltig`, byte-gleich. Stillgelegte Person: Filter wirkt wie bei einer aktiven.
5. **Leerer Wert** (E3): 400 statt „kein Filter“. Begründung: ein Tippfehler darf nie die ungefilterte Liste liefern (Qualitätsszenario 4).
6. **Namen ordinal** (E2): `BOARD` ist unbekannt (400), kein stilles Zusammenführen.

## Nicht abgedeckt

- **L3 Proxy/Webserver**: keiner im Projekt.
- **Filter `schluessel`, `reserviert`, `archiv`** (F0113–F0115): kommen mit I0039, I0037, I0111; jede dieser Karten bringt ihre Zeilen D/E/B (Sichtbarkeit archivierter Aufgaben, Reservierung als Orakel) und nimmt diese Matrix als Vorlage; bis dahin E1 (400).
- **`signal=due`, Herkunftsfilter**: nicht Teil (I0066/I0067); E1 prüft 400.
- **Oberfläche**: nicht betroffen (I0128 liest die Liste); ihre Abtastung folgt mit I0128.
- **Schreibende Wege**: nur J3/J4 (Anlagefolge); Anlegen bleibt unverändert.
- **Zeitorakel** nur als Hinweis (C7, I3): Zähler sind die Abnahme, Zeit nur bei ruhigem Rechner und mit Kontrollpaar.
- **Gesamtzahl der Seite**: gibt es nicht (ADR); entstünde sie später, bekäme sie eine Differenzzeile gegen Verborgene.
