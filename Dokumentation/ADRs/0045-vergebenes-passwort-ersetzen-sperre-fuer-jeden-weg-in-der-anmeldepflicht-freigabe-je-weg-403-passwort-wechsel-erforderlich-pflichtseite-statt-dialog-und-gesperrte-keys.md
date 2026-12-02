# ADR-0045: Vergebenes Passwort ersetzen — Sperre für jeden Weg an einer Stelle der Anmeldepflicht, Freigabe je Weg als Metadatum (zu, bis gekennzeichnet), 403 `passwort.wechsel-erforderlich`, Pflichtseite statt Dialog, Keys unter der Pflicht gesperrt

**Status**: Akzeptiert
**Datum**: 2026-12-02
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #17)
**Kontext-Anforderung**: — (WBS I0017; Vision Leitplanken 6, 7, 12, 15; Auftrag Abschnitt „Anmeldung → Benutzer“)
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; die Wettläufe belegen Integrationstests mit Haken)
**Ergänzt**: ADR-0018 (die Pflicht ändert eine Regel: bei gesetztem Merkmal ist „neues = bisheriges“ 400), ADR-0020 (Punkt 5 und Risiko „das vergebene Passwort gilt dauerhaft“), ADR-0042 (Keys unter der Pflicht), ADR-0043 (Neusetzen setzt dieselbe Pflicht)

## Kontext

Der Superadmin legt seit #188 im Browser Benutzer mit einem vergebenen Passwort an; der Benutzer kommt heute ohne Wechsel an Startseite und `GET /api/boards` (Beleg `.factory/laeufe/188-entwicklertester-1.md`). ADR-0020 hat die Pflicht als Spalte `MussPasswortAendern` gespeichert und die Durchsetzung auf I0017 gelegt. Belege aus dem Code (Stand `karte/17`):

- `dbo.Benutzer.MussPasswortAendern` wird nur geschrieben (`BenutzerRepository.cs:31,38`) und von der Key-Auflösung gelesen (`ApiKeyRepository.cs:36`, `Schluesselaufloesung.cs:34`, ab I0028); die **Sitzungsauflösung liest sie nicht** (`LiesSitzungNachIdHash`, `BenutzerRepository.cs:55–61`; `Sitzung.cs:37` baut `AngemeldeterBenutzer` ohne das Merkmal). `AngemeldeterBenutzer.MussPasswortAendern` ist da, aber für Sitzungen immer `false`.
- **Das eigene Ändern setzt das Merkmal nie zurück**: `ErsetzeHashWennUnveraendert` ändert nur `PasswortHash` (`BenutzerRepository.cs:91–96`). Auch nach I0016 bliebe die Pflicht ewig bestehen und die Liste (ADR-0043: Zustand `muss-passwort-aendern`) zeigte es falsch.
- Es gibt zwei Sperren-Muster im Bestand: `Einrichtungssperre` (Middleware vor Routing, Pfadliste, 409; kennt noch keinen Benutzer) und die Key-Freigabe (`Keyfreigabe.AuchMitKey()`, Metadatum am Weg, **zu, bis gekennzeichnet**, geprüft in `Anmeldepflicht.cs:44–49` nach der Auflösung; Abtasttest über die Routentabelle, ADR-0042). Die API-Beschreibung ergänzt Abweisungen je Weg aus denselben Metadaten (`Wegtransformer.ErgaenzeAbweisungen`).
- `GET /api/wer` ist `.AuchMitKey()` (`Anmeldeendpunkt.cs`); die Oberfläche entscheidet beim Start und nach jeder Anmeldung allein nach `GET /api/wer` (`seite.js:29`, `anmeldung.js:170`). `PUT /api/wer/passwort` verlangt Sitzung (ADR-0018), `DELETE /api/sitzung` ist anonym.
- Hinweis aus der Angriffsmatrix #28 (Director, 2026-12-01): unter der Pflicht muss das Anlegen eines Keys 403 und die Auflösung eines Keys 401/403 ergeben — sonst überlebt ein mit dem vergebenen Passwort angelegter Key die spätere Änderung.
- Vorlage `Anmelden.html` („Neues Passwort festlegen“: Hinweis „Dein Passwort hat der Superadmin vergeben. Ändere es jetzt.“, Bisheriges, Neues, Wiederholung, „Passwort ändern“, „Abmelden“); Artboard D0003 trägt die Kontoseite `#/konto/passwort` (I0016) ausdrücklich ohne diesen Hinweis.

Qualitätsszenarien, die den Schnitt treiben:

1. **Keine Lücke** — Solange das Merkmal gesetzt ist, ergibt jeder Weg unter `/api/` außer „wer“, „Passwort ändern“ und den anonymen 403 `passwort.wechsel-erforderlich`, mit Sitzung wie mit Key, ohne Körper zu lesen und ohne Zustandsänderung; ein **neuer** Weg ist ohne Zutun gesperrt (Abtasttest über die Routentabelle: freie Menge = genau die zwei Wege).
2. **Sofortige Wirkung** — Mit Commit des Wechsels öffnet dieselbe Sitzung bei der nächsten Anfrage alle Wege (0 Zwischenspeicher, eine Abfrage mehr als heute: keine); mit Commit von „Neusetzen“ greift die Sperre bei der nächsten Anmeldung.
3. **Nur das neue Passwort** — Nach dem Wechsel: Anmeldung mit dem vergebenen 401, mit dem neuen 200; andere Sitzungen des Benutzers enden; Zahl der Hashes je Wechsel bleibt 1 (ADR-0018, Lastprofil p95 < 300 ms).
4. **Der Mensch sieht, was zu tun ist** — Nach der Anmeldung erscheint ohne Umweg die Pflichtseite; kein Board-, Listen- oder Fehlerbild eines gesperrten Aufrufs wird sichtbar (0 Anfragen an gesperrte Wege aus der Oberfläche vor dem Wechsel).

## Optionen

### Frage 1 — Wo sitzt die Sperre

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **In `Anmeldepflicht`, direkt nach Auflösung und Key-Prüfung; Freigabe als Metadatum `.AuchBeiPasswortpflicht()` am Weg (zu, bis gekennzeichnet)**. Gewählt | eine Stelle für „wer darf was in welchem Zustand des Ausweises“; nach der Auflösung ist das Merkmal bekannt (Sitzung und Key); ein neuer Weg ist ohne Zutun gesperrt; dieselbe Form wie die Key-Freigabe, derselbe Abtasttest und dieselbe Quelle für die API-Beschreibung | `Anmeldepflicht` wächst um eine Entscheidung (eine Zeile, eine Bedingung); die Freigabe steht am Weg, nicht in einer Liste |
| B | **Eigene Middleware nach `Anmeldepflicht` mit Pfadliste** (wie `Einrichtungssperre`) | getrennte Datei, vertrautes Muster | zweite Stelle, die den aufgelösten Benutzer aus `Items` liest; die Liste dupliziert Routenwissen (Groß-/Kleinschreibung, Slash, Fallback) und die API-Beschreibung bräuchte eine dritte Quelle; vergessene Pfade sind offen |
| C | **Prüfung je Endpunkt** (Endpoint-Filter oder Aufruf im Handler) | nahe am Weg | **offen, bis jemand daran denkt**; jede neue Karte kann den Weg vergessen — der Fehler, den I0017 beheben soll, wiederholt sich je Weg |
| D | **Eingeschränkte Sitzung** (Spalte an `dbo.Sitzung`, Anmeldung legt sie „klein“ an) | kein Merkmal in der Auflösung | Keys sind keine Sitzungen und brauchen das Merkmal ohnehin; Neusetzen müsste alle Sitzungen umbauen statt löschen; zwei Wahrheiten für dieselbe Pflicht |

### Frage 2 — Statuscode und Fehlercode

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **403 `passwort.wechsel-erforderlich`**. Gewählt | der Ausweis ist gültig, der Zugang ist verwehrt (wie `anmeldung.sitzung-erforderlich`, `recht.fehlt`); die Oberfläche folgt jedem **401** auf die Anmeldeseite (ADR-0012, ADR-0018) — ein 401 zerstörte die Pflichtseite; ein eigener Code trennt die Pflicht von „kein Recht“ | zwei 403 mit verschiedener Bedeutung; `.Fehler(403, …)` am Weg ist je Status nur einmal erlaubt, die Beschreibung fügt den Code wie bei `herkunft.unzulaessig` selbst hinzu |
| B | 409 `passwort.wechsel-erforderlich` | „Zustand des Kontos verhindert es“; wie die Einrichtungssperre | 409 meint dort den Zustand der **Instanz** (`einrichtung.offen`); `409` an jedem Weg verwischt die Fehlerliste der Wege (409 ist bei vielen Wegen fachlicher Konflikt) |
| C | 401 `anmeldung.erforderlich` | keine neue Antwort | die Oberfläche meldet ab und der Benutzer kann nie wechseln; Skripte lesen es als „Ausweis falsch“ und rotieren Keys |

### Frage 3 — Oberfläche

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Pflichtseite als Zustand der Seite (nicht als Adresse)**: wer `mussPasswortAendern` hört, sieht statt jeder Route die Seite „Neues Passwort festlegen“ im Anmelderahmen; die Adresse bleibt unberührt, nach dem Wechsel gilt die zuletzt gewählte. Gewählt | die Vorlage zeigt genau dies; eine Seite statt Dialog über einer Seite, die ohnehin nichts laden darf; kein Merken eines Rückkehrziels, keine Schleife mit „Zurück“; die Eingabelogik von `passwort-aendern.js` wird wiederverwendet | ein weiterer Seitenzustand in `anmeldung.js` (Vorrang vor `zeigeKontoroute`) |
| B | Pflichtdialog (`<dialog>`) über der Startseite | Seite dahinter bleibt sichtbar | die Seite dahinter dürfte nichts laden (403) und wäre leer; Fokusfalle für ein Formular mit drei Feldern, Fehlern und Wiederholung; M3 rät bei Formularen dieser Größe zur Vollseite |
| C | Weiterleitung auf `#/konto/passwort` (I0016-Seite) | kein neuer Zustand | die zuletzt gewählte Adresse geht verloren oder muss gemerkt werden; „Zurück“ springt auf die Boardadresse und die Seite lädt wieder (Schleife); Kopfzeile mit Umschalter und Navigation bleibt bedienbar (Aufrufe mit 403) |

### Frage 4 — Keys unter der Pflicht

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Das Merkmal sperrt jeden Ausweis des Benutzers gleich**: Anlegen (nur Sitzung) und Gebrauch eines Keys sind 403 `passwort.wechsel-erforderlich`; `GET /api/wer` bleibt frei und nennt `mussPasswortAendern`. Gewählt | eine Regel für den Zustand des Kontos, keine Sonderfälle je Zugangsart; kein mit dem vergebenen Passwort erzeugter Key; ein Skript sieht die Ursache an einem eindeutigen Code; nach dem Wechsel arbeiten dieselben Keys weiter | Nach „Passwort neu setzen“ (ADR-0043: Keys bleiben) pausieren die Keys des Benutzers, bis ein Mensch das Passwort wechselt |
| B | Nur das **Anlegen** sperren, bestehende Keys arbeiten weiter | Automatisierungen laufen durch | gestohlenes Passwort **und** vorher angelegter Key: Neusetzen sperrt den Dieb nicht aus; zwei Regeln je Zugangsart |
| C | Keys unter der Pflicht **widerrufen** | kompromittierte Keys sind weg | zerstört Automatisierungen bei jedem „vergessen“; widerspricht PO-Entscheidung zu ADR-0043 (Keys bleiben); Widerruf ist unumkehrbar |

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, 4 A.**

### Wirkung der Sperre

- `Anmeldepflicht.Setze` prüft nach Auflösung und nach dem Key-Test (403 `anmeldung.sitzung-erforderlich`): `benutzer.MussPasswortAendern && !Passwortpflicht.GiltFuer(endpunkt)` → 403 `{fehler: "passwort.wechsel-erforderlich"}` (über `WeiseAbAsync`, also mit `Cache-Control: no-store` und der Abweisungsmarke), **bevor** der Körper gelesen wird. Anonyme Wege erreichen die Prüfung nicht (kein Ausweis nötig); der Fallback `/api/{**rest}` ist nicht gekennzeichnet und ergibt unter der Pflicht 403 statt 404.
- **Reihenfolge der Abweisungen** (jeder Weg): 409 Einrichtung → 403 `herkunft.unzulaessig` → 401 `anmeldung.erforderlich` → 403 `anmeldung.sitzung-erforderlich` → **403 `passwort.wechsel-erforderlich`** → 403 `recht.fehlt` → 415 → 413 → 400 → 404 → 409.
- **Frei unter der Pflicht** (Metadatum `.AuchBeiPasswortpflicht()` in `Source/KanbanE.Web/Anmeldung/Passwortpflicht.cs`, Form wie `Keyfreigabe`): `GET /api/wer` und `PUT /api/wer/passwort`; dazu die anonymen Wege (Anmelden, Abmelden, Instanz, Zertifikat, API-Beschreibung). Die Menge ist fest und wird im Abtasttest als Diff erwartet.
- **Merkmal wird bei jeder Auflösung gelesen**, nie zwischengespeichert: `LiesSitzungNachIdHash` liest `b.MussPasswortAendern` mit (dieselbe Zeile, kein zusätzlicher Zugriff), `GespeicherteSitzung` und `Sitzung.LiesGueltigeSitzungAsync` reichen es in `AngemeldeterBenutzer`; die Key-Auflösung tut es schon.
- **API-Beschreibung**: `Wegtransformer.ErgaenzeAbweisungen` nennt 403 `passwort.wechsel-erforderlich` an jedem nicht anonymen Weg ohne die Freigabe (derselbe Mechanismus wie `herkunft.unzulaessig`); der Beschreibungstest („jeder dokumentierte Status tritt auf“) trägt ihn.

### Wechsel

- `PUT /api/wer/passwort` bleibt der einzige Weg (ADR-0018: nur Sitzung, bisheriges nötig, Bremse über I0015, Körper 16 KiB, 413/415 unverändert). Das `UPDATE` setzt in derselben Anweisung `PasswortHash = @neu, MussPasswortAendern = 0` (mit dem Vergleich auf den gelesenen Hash); danach `DELETE` der anderen Sitzungen — eine Transaktion wie heute. Die aufrufende Sitzung bleibt, kein `Set-Cookie`; die nächste Anfrage liest `0`.
- **Neues Passwort darf nicht gleich dem vergebenen sein** (nur wenn die aufgelöste Sitzung das Merkmal trägt): 400 `passwort.unveraendert`, entschieden **vor** der Bremsenbuchung und vor jedem Hash (ein Vergleich der beiden Eingaben; die Antwort hängt nur von der Anfrage ab, nie vom Geheimnis). Ohne Merkmal gilt weiter ADR-0018 („neues = bisheriges ist erlaubt“). Ohne die Regel wäre „danach gilt nur das neue“ leer.
- `BenutzerEreignis` bekommt `benutzer.passwort-ersetzt` (nur beim Wechsel unter Merkmal, `BenutzerId` = Benutzer, gleiche Transaktion; ohne Hash, ohne Wert); das gewöhnliche Ändern schreibt weiter nichts. Die Verlaufsanzeige der Maske (ADR-0043) zeigt es als „Vergebenes Passwort ersetzt“.
- **Neusetzen** (I0020, ADR-0043) und **Anlegen** (ADR-0020) setzen das Merkmal; **nur** ein Wechsel unter der Pflicht setzt es zurück. Kein Körperfeld und kein anderer Weg schreibt die Spalte (Probe „Massenzuweisung“: `mussPasswortAendern` im Körper von Anlegen und Wechsel wird ignoriert).
- **Invariante für Sitzungen**: das Merkmal wird nur zusammen mit dem Löschen aller Sitzungen des Benutzers auf `1` gesetzt (Anlegen: es gibt noch keine; Neusetzen: gleiche Transaktion). Darum braucht ein offener Ereignisstrom keine eigene Regel; der Herzschlag-Test `PruefeOhneVermerkAsync` liefert das Merkmal mit und beendet den Strom, falls es doch `1` ist (Tiefenverteidigung, keine zusätzliche Abfrage).

### Ereignisströme

- `GET /api/ereignisse?board=…` ist kein freier Weg: unter der Pflicht 403 **vor** den Köpfen des Stroms (kein `200 text/event-stream`, kein Herzschlag). Es entsteht kein Board- und kein Benutzerereignis außer `benutzer.passwort-ersetzt`; die Pflichtseite öffnet keinen Strom. Nach dem Wechsel öffnet die Oberfläche den Strom wie nach einer Anmeldung.

### `GET /api/wer`

- `Werantwort` bekommt `mussPasswortAendern: bool` (Sitzung und Key; für Keys ist es die Diagnose der Sperre). `Anmeldeantwort` bleibt unverändert: die Oberfläche fragt nach der Anmeldung ohnehin `GET /api/wer`.

### Oberfläche (Hinweis an den Gestalter)

- Pflichtseite als **Seitenzustand mit Vorrang vor jeder Kontoroute** (`kanbanE.anmeldung`: `zeigeAngemeldet` prüft zuerst `mussPasswortAendern`; die Adresse wird nicht angefasst). Eintrittswege: (a) `GET /api/wer` beim Start und nach der Anmeldung; (b) **ein zentraler Haken in `seite.frage`** für Antworten `403 passwort.wechsel-erforderlich` (veralteter Zustand, Neuladen mit zwei Tabs) — nicht je Aufrufer. Kopfzeile: Marke, Anmeldename und „Abmelden“; **kein** Board-Umschalter, **keine** Navigation, im Kontomenü kein „Passwort ändern“. Vor dem Wechsel entsteht keine Anfrage an einen gesperrten Weg.
- Formular und Fehlertexte aus I0016 (`passwort.bisheriges-falsch`, `zu-kurz`, `zu-lang`, `ungleich`, `nicht geklappt`), dazu `passwort.unveraendert` am Feld „Neues Passwort“; die Wiederholung bleibt im Browser (`ungleich`). Erfolg (204): kein eigener Erfolgsbildschirm; Live-Ansage „Passwort geändert.“, die zuletzt gewählte Adresse erscheint, Fokus auf deren Hauptfläche. Ist die gewählte Adresse `#/konto/passwort`, zeigt sich der Erfolgszustand der I0016-Seite. 401 → Anmeldeseite „Deine Sitzung ist abgelaufen“ (Bestand).

## Konsequenzen

- **Neue Zugriffsgrenze**: der Zustand des Ausweises (nicht seine Echtheit, nicht sein Recht) entscheidet über den Zugang. Sie sitzt an derselben Stelle wie die Zugangsart (`Anmeldepflicht`) und gilt für Sitzung und Key gleich. Angriffsmatrix-Kandidaten im Bericht.
- Geändert: `Anmeldepflicht` (eine Prüfung), neue Datei `Passwortpflicht.cs` (Metadatum, `GiltFuer`), `Anmeldeendpunkt` und `Passwortendpunkt` (Kennzeichnung), `Werantwort`, `Wegtransformer` (403-Code), `GespeicherteSitzung`, `Sitzung`, `BenutzerRepository` (Lesen, `UPDATE` mit Rücksetzen, Ereigniszeile), `Passwortaenderung` (Eingabe `mussWechseln`, Ausgang `Unveraendert`), `EreignisstromEndpunkt` (Herzschlag liest das Merkmal mit), Oberfläche (`seite.js`, `anmeldung.js`, `passwort-aendern.js`, `index.html`, Artboard D0003).
- A00022 und X00003 nennen die Sperre, A00041 den Wechsel unter Pflicht, A00021 die Auflösung mit Merkmal, A00091 die Key-Wirkung, A00092 das Neusetzen als Setzer der Pflicht.
- **Bestehende Tests**: Fälle, die einen **über die Maske oder `POST /api/benutzer` angelegten** Benutzer anmelden und dann Wege außer `GET /api/wer` rufen, laufen unter der Pflicht (`BenutzerAnlegenTests`, `BenutzerverwaltungBrowserTests`, Treiber `Anmeldeseite`); Fälle mit Fixtures über `Benutzeranlage` (SQL, `MussPasswortAendern = 0`) bleiben unberührt. Der Treiber bekommt einen Baustein „meldet sich an und ersetzt das vergebene Passwort“.
- **Durchsetzung** (Makro „Unter der Pflicht ist alles zu“): (1) Abtasttest über die Routentabelle mit Benutzer unter Pflicht — jeder nicht anonyme Weg außer der festen Menge {`GET /api/wer`, `PUT /api/wer/passwort`} ergibt 403 `passwort.wechsel-erforderlich`, Positivkontrolle ≥ 20 Wege, mit Sitzung **und** mit Key, Körper ungelesen (Zähler am Strom), nichts geschrieben; (2) Test „API-Beschreibung nennt den Code an jedem dieser Wege“; (3) Test über die SQL-Texte: `MussPasswortAendern = 1` steht nur im Anlegen und im Neusetzen (mit `DELETE FROM dbo.Sitzung` in derselben Transaktion), `= 0` nur im Wechsel; (4) Mutantenprobe: Sperre abgeschaltet → Test (1) rot.
- **Offene Fenster, benannt**: (a) Wer das vergebene Passwort kennt, kann den Wechsel vor dem Berechtigten ausführen (das Erstpasswort ist ein geteiltes Geheimnis; die Bremse I0015 gilt, der Berechtigte merkt es an der fehlgeschlagenen Anmeldung, die Liste zeigt „aktiv“ und der Verlauf `benutzer.passwort-ersetzt`; Gegenmittel ist Neusetzen). (b) Eine vor dem Neusetzen laufende Anfrage endet normal (ADR-0043). (c) Keys pausieren nach Neusetzen bis zum Wechsel (Frage 4 A, akzeptiert).
- **Body-Grenze** (Gelerntes „Body-Grenze vor dem Bau“): kein neuer Weg liest einen Körper. `PUT /api/wer/passwort` bleibt bei `Jsonanfrage.LiesBegrenztAsync` (16 KiB, vor dem Puffern, Content-Length und chunked), Ablehnung 413 `anfrage.zu-gross` (ADR-0018); die Sperre ergibt 403 **vor** dem Lesen bei allen anderen Wegen. Grenzprobe fürs Gate: Körper 16 KiB + 1 Byte als Benutzer unter der Pflicht an einem gesperrten Weg → 403 (nicht 413: nichts gelesen), am Wechselweg → 413.
- **Protokoll**: `passwort.geaendert … pflicht=<ja|nein>`; jede Sperre läuft über `Abweisung.Merke` (Weg, Code, nie Körper oder Passwort); `passwort.aenderung-abgewiesen grund=unveraendert`. Nie ein Passwort (Probe „Markenwort im Log“).
- **Betrieb**: keine Konfiguration, kein neuer Dienst; Fehlerpfad der Sperre ist die Datenbank (ohne Auflösung 401/500 wie bisher). Bei Notweg (ADR-0035) bleibt der Superadmin ohne Merkmal.

## Pre-Mortem

- *Es ist gescheitert, weil* ein neuer Weg `.AuchBeiPasswortpflicht()` aus Bequemlichkeit trug (oder eine neue Route außerhalb der Routentabelle entstand). Gegenmittel: die Menge der freien Wege ist ein fester Diff im Abtasttest; Frühindikator: der Test ist rot, sobald jemand ein Metadatum ergänzt.
- *…weil* die Oberfläche vor der Antwort von `GET /api/wer` Boardwege rief und der Mensch ein Ladefehlerbild statt der Pflichtseite sah, oder weil ein zweiter Tab nach dem Neusetzen beim 403 hängenblieb. Gegenmittel: `GET /api/wer` zuerst (Bestand), zentraler 403-Haken in `seite.frage`; Browserprobe mit Netzwerkzähler (0 Anfragen an gesperrte Wege vor dem Wechsel) und mit zwei Tabs.
- *…weil* das Merkmal zwischengespeichert wurde (Sitzung oder Key) und die Sperre nach dem Wechsel weiterbestand oder nach dem Neusetzen fehlte. Gegenmittel: kein Zwischenspeicher (wie ADR-0043 für Gelöschte); Probe: Wechsel → nächste Anfrage derselben Sitzung 200; Neusetzen → nächste Anmeldung gesperrt.
- *…weil* die Rücksetzung fehlte oder zu großzügig war (`MussPasswortAendern = 0` im Notweg, im Neusetzen oder durch einen Körper). Gegenmittel: SQL-Abtasttest (3), Massenzuweisungsprobe; Frühindikator: Liste zeigt „aktiv“ für einen Benutzer, der nie gewechselt hat.
- *…weil* ein Wettlauf Neusetzen gegen Wechsel das Merkmal löschte (Wechsel nach Neusetzen mit dem alten Hash). Gegenmittel: der Vergleich auf den gelesenen Hash im `UPDATE` (Bestand); deterministische Probe mit Haken zwischen Lesen und `UPDATE`, nicht Threads mit Barrier — Ausgang `passwort.bisheriges-falsch`, Merkmal bleibt `1`, Sitzungen des Neusetzens bleiben weg.
- *…weil* Automatisierungen nach Neusetzen still stehen und niemand den Grund findet. Gegenmittel: der eindeutige Code, `GET /api/wer` mit `mussPasswortAendern` auch per Key, Liste und Verlauf der Maske; die PO-Frage unten.

## Fragen an den PO (mit Empfehlung)

1. Sollen die Keys eines Benutzers unter der Pflicht (nach „Passwort neu setzen“) 403 geben, bis ein Mensch das Passwort gewechselt hat? Empfehlung: ja — der Superadmin setzt neu, weil etwas faul sein könnte; ein Key, der weiter alles darf, macht die Pflicht wirkungslos. Die Alternative (Keys unberührt) lässt einen vorher gestohlenen Key unter der Pflicht arbeiten.
2. Darf das neue Passwort nicht gleich dem vergebenen sein? Empfehlung: ja (nur beim Wechsel unter der Pflicht) — sonst ist „danach gilt nur das neue“ leer, und das gewöhnliche Ändern bleibt wie in I0016.

## Quellen / Bezüge

`Dokumentation/Auftrag/Wireframes/Anmelden.html` (Abschnitt „Neues Passwort festlegen“), `Dokumentation/Wireframes/D0003.dc.html` und `_wireframes.md`, `Anforderungen/R00012-benutzer-anlegen.md`, `Dokumentation/Planung/kanbane.md` (I0017, I0016, I0019, I0020, I0028), `Dokumentation/Sicherheit/Angriffsmatrix-I0028.md` (Hinweis Director #28), `.factory/laeufe/188-entwicklertester-1.md`, ADR-0010, ADR-0012, ADR-0018, ADR-0019, ADR-0020, ADR-0035, ADR-0042, ADR-0043, A00021, A00022, A00041, A00062, A00081, A00091, A00092, X00003, X00012, `Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs`, `Keyfreigabe.cs`, `Source/KanbanE.Web/Einrichtung/Einrichtungssperre.cs`, `Source/KanbanE.Web/Api/Wegtransformer.cs`, `Source/KanbanE.BL/Benutzer/BenutzerRepository.cs`, `Source/KanbanE.BL/Benutzer/Sitzung.cs`, `Source/KanbanE.BL/Benutzer/Aendern/Passwortaenderung.cs`, `Source/KanbanE.Web/wwwroot/seite.js`, `anmeldung.js`, `passwort-aendern.js`; `AI-Team/architekt.md` (Body-Grenze vor dem Bau); `gemeinsam/gelerntes.md` der Factory (Prüfen-dann-Handeln, Mutationsprobe für Wächter, Fehlerpfade durch die Oberfläche, Allquantor-Kriterien abtasten).
