---
id: R00029
status: Neu
datum: 2026-12-01
---

# R00029: Stammzertifikat von der Anmeldeseite laden

## Beschreibung

Wer kanbanE an einem neuen Rechner öffnet, lädt das Stammzertifikat der Instanz direkt von der Anmeldeseite, ohne Anmeldung und ohne Zugang zum Server, und importiert es in Browser oder System. Der Download liefert dieselben Bytes wie `kanbanE --stammzertifikat` (R00025), nur das Zertifikat, nie einen Schlüssel, und steht in jedem Schritt der Einrichtung offen. Ist das Zertifikat auf dem Server nicht lesbar, erfährt der Anonyme nur „nicht verfügbar“, der Betreiber findet die Ursache im Protokoll.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanke 15 („das Stammzertifikat lässt sich herunterladen (Anmeldeseite, CLI-Befehl) … Jeder Rechner vertraut ihm einmal“).

### Domänenbezug

- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md), [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md), [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md)
- [Protokoll](../Dokumentation/Domaenenwissen/D00023-protokoll.md), [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md), [Protokollstufe](../Dokumentation/Domaenenwissen/D00025-protokollstufe.md)
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md), [API-Beschreibung](../Dokumentation/Domaenenwissen/D00053-api-beschreibung.md)

## User Stories

„Datei des Befehls“ heißt: die Datei, die `kanbanE --stammzertifikat <datei>` auf demselben Server schreibt (R00025). „Bestand vom 2026-12-01“ heißt: Zertifikatsordner aus dem Aussteller mit `jetzt` = 2026-12-01 12:00 UTC.

### US-1

**Stammzertifikat an einem neuen Rechner holen**

Als Benutzer `mi`, der kanbanE an einem neuen Laptop öffnet und dessen Browser der Instanz noch nicht vertraut,
möchte ich das Stammzertifikat von der Anmeldeseite laden,
damit ich es einmal importiere und danach ohne Zertifikatswarnung arbeite, ohne den Betreiber um eine Datei zu bitten.

**Szenario: Download ohne Anmeldung**
- **Gegeben** eine eingerichtete Instanz und ein Browser ohne Sitzung, der die Anmeldeseite zeigt
- **Wenn** `mi` „Stammzertifikat herunterladen“ wählt
- **Dann** speichert der Browser die Datei `kanbanE-ca.pem`
- **Und** sie ist byte-gleich der Datei des Befehls und enthält genau einen Block `CERTIFICATE`

### US-2

**Vertrauen herstellen, bevor die Einrichtung fertig ist**

Als Betreiber, der eine neue Instanz einrichtet und dem der Browser die Instanz noch nicht glaubt,
möchte ich das Stammzertifikat schon während der Einrichtung laden,
damit ich das Superadmin-Passwort erst eintippe, wenn die Verbindung vertraut ist.

**Szenario: Abruf in jedem Einrichtungsschritt**
- **Gegeben** eine Instanz im Einrichtungsschritt `offen` (noch kein Superadmin), ohne Sitzung
- **Wenn** der Betreiber `GET /api/zertifikat` abruft
- **Dann** antwortet kanbanE 200 mit der Datei des Befehls, nicht 409 `einrichtung.offen` und nicht 401
- **Und** dasselbe gilt in den Schritten `ablage` und `abgeschlossen`

### US-3

**Nur das Zertifikat geht hinaus**

Als Betreiber, der den Zertifikatsordner von Hand angefasst hat,
möchte ich sicher sein, dass der anonyme Download nie einen Schlüssel ausliefert,
damit ein Fehlgriff im Ordner nicht zur Preisgabe von `ca.key` wird.

**Szenario: Schlüsselblock in `ca.pem`**
- **Gegeben** ein Bestand vom 2026-12-01, in dessen `ca.pem` hinter dem Zertifikat ein Block `-----BEGIN PRIVATE KEY-----` angehängt wurde
- **Wenn** jemand ohne Sitzung `GET /api/zertifikat` abruft
- **Dann** antwortet kanbanE 200, und der Körper enthält nur den Zertifikatsblock, keine Zeile des Schlüsselblocks

### US-4

**Zertifikat nicht lesbar**

Als Betreiber, dessen `ca.pem` nach dem Start verschwunden oder verdorben ist,
möchte ich im Protokoll sehen, dass ein Download scheiterte,
damit ich den Ordner reparieren kann — ohne dass ein Anonymer Pfade oder Fehlertexte zu sehen bekommt.

**Szenario: `ca.pem` fehlt**
- **Gegeben** eine laufende Instanz, deren `ca.pem` danach gelöscht wurde
- **Wenn** jemand ohne Sitzung `GET /api/zertifikat` abruft
- **Dann** antwortet kanbanE 404 mit `{"fehler": "zertifikat.nicht-verfuegbar"}`, ohne Pfad und ohne Ausnahmetext
- **Und** im Protokoll steht eine Warnzeile `zertifikat.nicht-verfuegbar` ohne Pfad
- **Und** wählt `mi` auf der Anmeldeseite den Download, bleibt die Anmeldeseite mit seinen Eingaben stehen

## Funktionale Anforderungen

- `GET /api/zertifikat` liefert ohne Sitzung das Stammzertifikat aus derselben Operation wie der Befehl (`Stammzertifikat.Lies`, liest nur `ca.pem`).
- Die Antwort trägt `Content-Type: application/x-pem-file`, `Content-Disposition: attachment; filename="kanbanE-ca.pem"`, `Cache-Control: no-store` und `X-Content-Type-Options: nosniff`.
- Der Weg ist in jedem Einrichtungsschritt frei und in der API-Beschreibung als anonym (`immer`) gekennzeichnet; er nimmt keine Eingabe.
- Ist `ca.pem` nicht lesbar oder kein Zertifikat, antwortet der Weg 404 `zertifikat.nicht-verfuegbar` und schreibt eine Warnzeile; ein erfolgreicher Abruf schreibt nur auf Stufe Debug.
- Die Anmeldeseite bietet in jedem Zustand, der das Anmeldeformular zeigt, den Link „Stammzertifikat herunterladen“.

## Nicht-funktionale Anforderungen

- Sicherheit: kein Körper, keine Fehlerantwort und keine Protokollzeile des Wegs enthält Schlüsseltext, Zertifikatstext oder einen Pfad des Zertifikatsordners; keine Anfrage kann den gelesenen Ort ändern.
- Betrieb: ein erfolgreicher anonymer Abruf schreibt bei Stufe Information keine eigene Zeile.
- Barrierefreiheit: der Link ist per Tastatur erreichbar und auslösbar, mit sichtbarem Fokus; bei 320 px Breite kein waagrechtes Scrollen.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. Heute (Stand `karte/18`, 1715225) ist jedes Kriterium rot: es gibt weder den Weg `/api/zertifikat` noch den Link.

### Herunterladen

- [ ] Gegeben eine eingerichtete Instanz und ein Browser ohne Sitzung auf der Anmeldeseite, wenn „Stammzertifikat herunterladen“ gewählt wird, dann speichert der Browser `kanbanE-ca.pem`, byte-gleich der Datei des Befehls derselben Instanz. (Browser-Test über den Download des Browsers — Browser-Eigenes; dazu Akzeptanztest mit API-Treiber, der Befehl und Weg nebeneinander fährt und die Bytes vergleicht)
- [ ] Gegeben eine Instanz im Einrichtungsschritt `offen`, `ablage` bzw. `abgeschlossen`, wenn `GET /api/zertifikat` ohne Sitzung kommt, dann antwortet kanbanE jeweils 200 mit `Content-Type: application/x-pem-file`, `Content-Disposition: attachment; filename="kanbanE-ca.pem"`, `Cache-Control: no-store` und dem Körper der Datei des Befehls (kein 409, kein 401); bei Protokollstufe Information entsteht dabei keine Zeile `zertifikat.heruntergeladen`, bei Stufe Debug genau eine mit dem Fingerabdruck der Datei. (Akzeptanztest gegen das echte Programm; drei Einrichtungsschritte je ein Fall)
- [ ] Gegeben ein Bestand vom 2026-12-01, in dessen `ca.pem` hinter dem Zertifikat ein Block `PRIVATE KEY` steht, und `ca.key` mit Rechten 000 (Positivkontrolle: direktes Lesen wirft, der Schlüsselblock steht wirklich in `ca.pem`), wenn `GET /api/zertifikat` kommt, dann enthält der Körper genau einen Block `CERTIFICATE` und keine Zeile mit `PRIVATE KEY`. (Integrationstest am Interactor; ein Akzeptanztest mit manipulierter `ca.pem`)

### Fehlerpfad

- [ ] Gegeben eine laufende Instanz, deren `ca.pem` gelöscht bzw. durch den Text `kein zertifikat` ersetzt wurde, wenn `GET /api/zertifikat` kommt, dann antwortet kanbanE 404 mit genau `{"fehler": "zertifikat.nicht-verfuegbar"}`, der Körper enthält weder den Namen des Zertifikatsordners noch `ca.pem`, und im Protokoll steht eine Warnzeile `zertifikat.nicht-verfuegbar`, die weder den Zertifikatsordner noch `ca.pem` nennt; wählt ein Benutzer in dieser Lage auf der Anmeldeseite den Download, bleibt die Anmeldeseite mit dem eingetippten Anmeldenamen stehen. (Integrationstest am Interactor für beide Ursachen; Akzeptanztest mit API-Treiber und Protokoll für das Löschen; Browser-Test für die stehende Anmeldeseite)

### Weg und Anonymität

- [ ] Gegeben eine laufende Instanz, wenn `GET /api/endpunkte` gelesen wird, dann steht dort `GET /api/zertifikat` mit `anonym: "immer"`, und die Abtastung aller registrierten Wege ohne Sitzung führt ihn als einzigen neuen anonymen Weg (die erwartete Liste wächst um genau `GET /api/zertifikat immer`); `POST`, `PUT` und `DELETE` auf `/api/zertifikat` ergeben nie 200. (Akzeptanztest; Erweiterung der bestehenden Abtastung in `AnmeldenUndAbmeldenTests`)

### Anmeldeseite

- [ ] Gegeben die Anmeldeseite in den Zuständen leer, sendet, fehlgeschlagen, nicht geklappt und Wartezeit, dann zeigt sie jeweils den Link „Stammzertifikat herunterladen“; er ist per Tabulator mit sichtbarem Fokus erreichbar und mit Enter auslösbar, und bei 320 px Breite scrollt die Seite nicht waagrecht. (Browser-Test, Abtastung aller fünf Zustände — Browser-Eigenes: Darstellung und Tastatur)

## Betroffene Verzeichnisstruktur

- Logik: `Source/KanbanE.BL/Zertifikate/` (Topic `Zertifikate`) — Interactor „Stammzertifikat bereitstellen“ neben `StammzertifikatAusgebenInteractor`.
- Host: `Source/KanbanE.Web/Zertifikate/Stammzertifikatendpunkt.cs` (neu, dünn), Bindung in `Webanwendung.cs`, Freigabe in `Source/KanbanE.Web/Einrichtung/Einrichtungssperre.cs`.
- Oberfläche: `Source/KanbanE.Web/wwwroot/` (Anmeldeseite).
- Tests: `Source/KanbanE.BL.IntegrationTests/Zertifikate/` (Interactor), `Source/KanbanE.AcceptanceTests/Treiber/StammzertifikatTreiber.cs` und `Testfaelle/Zertifikate/` (echtes Programm, Browser-Test der Anmeldeseite), `Testfaelle/Benutzer/AnmeldenUndAbmeldenTests.cs` (Abtastung).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0351–B0355) und ADR-0037; welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Anfrage** `GET /api/zertifikat` (kein Parameter, kein Körper)
   - 1.1 Einrichtungssperre: Weg steht in `FreigegebeneWege` → weiter in jedem Schritt (B0353)
   - 1.2 Anmeldepflicht: Weg ist `.Anonym()` → weiter ohne Sitzung
2. **Stammzertifikat bereitstellen** (Interactor, B0351)
   - 2.1 Ablage der laufenden Instanz (`Zertifikatsablage.NebenDerKonfiguration`, wie der Befehl)
   - 2.2 `Stammzertifikat.Lies(ablage)` — liest nur `ca.pem`, gibt nur den Zertifikatsblock aus (bestehend, B0322/B0323)
   - 2.3 Fehlt `ca.pem` oder ist sie kein Zertifikat → Ergebnis „nicht verfügbar“ (fängt `ZertifikateNichtVerfuegbarException` und die Verweigerung aus `Stammzertifikat.Bilde`, deren Meldung den Ordner nennt)
3. **Antwort** (Endpunkt, B0352)
   - 3.1 verfügbar → 200 mit PEM und Köpfen, Debug-Zeile `zertifikat.heruntergeladen fingerabdruck=…`
   - 3.2 nicht verfügbar → 404 `{fehler: "zertifikat.nicht-verfuegbar"}`, Warnzeile ohne Pfad
4. **Anmeldeseite** (B0354): `<a href="/api/zertifikat" download="kanbanE-ca.pem">` unter der Karte, kein Skript, kein eigener Zustand.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Webanwendung.cs` (Bindung neben `/api/instanz`), `Einrichtungssperre.FreigegebeneWege`, Anmeldeseite in `wwwroot/`.

- Interactor „Stammzertifikat bereitstellen“ (Integration, Name nach Wahl des entwicklers) — Ablage rein, Abruf-Ergebnis raus; fängt die beiden Verweigerungen, damit der Endpunkt ohne Logik bleibt.
- Abruf-Ergebnis (DTO, immutable) — verfügbar mit `Stammzertifikat` oder nicht verfügbar, ohne Ordner und ohne Ausnahmetext.
- `Stammzertifikatendpunkt` (dünner Adapter) — `const string Pfad = "/api/zertifikat"`, Bindung mit `.Anonym()`, `.Beschreibe(...)`, `.Produces`, `.Fehler` (A00062, A00063).

### Änderungen an bestehenden Klassen

- `Einrichtungssperre`: Zeile `("GET", Stammzertifikatendpunkt.Pfad)` in `FreigegebeneWege` (alle Schritte), nicht in den Freigaben nur für `ablage`.
- `Webanwendung`: Bindung des Endpunkts.
- `StammzertifikatTreiber`: HTTP-Weg neben dem Befehl, Bytes-Vergleich beider Wege.
- `AnmeldenUndAbmeldenTests`: erwartete anonyme Wege um `GET /api/zertifikat immer`.

Artboard: [D0003](../Dokumentation/Wireframes/D0003.dc.html) — der Link unter der Karte in den Formularzuständen; ergänzt der gestalter vor dem Bau der Oberfläche (die Offen-Liste des Artboards nennt den Punkt noch).

### Bauhinweise für den entwickler

- **Bau erst nach Merge von #13** (I0013 Ablageordner festlegen): #13 ändert `Einrichtungssperre.cs` und bringt den Einrichtungsschritt `ablage`, den das zweite Kriterium abtastet; nach dem Merge rebasen.
- **Test zuerst**: zuerst den Akzeptanztest rot — `StammzertifikatTreiber` um den HTTP-Weg erweitern (Abruf ohne Sitzung über den API-Treiber der Testumgebung) und die Bytes des Downloads mit der Datei des Befehls derselben Instanz vergleichen; dann Interactor (Integration mit Bestand vom 2026-12-01), dann Endpunkt und Freigabe, zuletzt der Browser-Test für den Link.
- Rechte 000 auf `ca.key` schützen nicht, wenn der Test als root läuft — Positivkontrolle im Test (direktes Lesen wirft).
- Mutanten, die rot werden müssen: `ca.pem` byteweise statt über `Stammzertifikat.Lies` ausliefern (Schlüsselblock geht mit), Freigabe nur für `abgeschlossen`, Ausnahmetext in die 404-Antwort oder die Warnzeile, Debug-Zeile auf Information, `.Anonym()` entfernt.
- Die 404 läuft wie jede Abweisung zusätzlich als `anfrage.abgewiesen` (Stufe Information, mit dem Anfragepfad `/api/zertifikat`, nicht dem Ordner) — Grund über `Abweisung.Merke` wie bei den anderen Endpunkten, damit die Zeile nicht `unbenannt` heißt.
- Prüfpunkte für den security-reviewer (ADR-0037): Körper ohne `PRIVATE KEY`, 404 ohne Pfad, keine Eingabe ändert den gelesenen Ort.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: Lesen, Bilden und das Ergebnis „nicht verfügbar“ laufen als Integrationstest am Interactor gegen einen echten temporären Ordner; Köpfe, Einrichtungsschritte, Protokoll und Anonymität als Akzeptanztest gegen das echte Programm mit API-Treiber; Browser-Tests nur für Browser-Eigenes — Download des Browsers, Darstellung in den Zuständen, Tastatur, 320 px, stehende Seite bei 404.

**Kandidaten für Unit Tests:** keine neuen — die pure Logik (`Stammzertifikat.Bilde`) ist mit R00025 getestet.
**Integration:** Interactor „Stammzertifikat bereitstellen“.
**Akzeptanz:** Testfälle in `Testfaelle/Zertifikate` neben `StammzertifikatAusgebenTests`, Abtastung in `AnmeldenUndAbmeldenTests`.

## Abhängigkeiten

- Abhängig von: R00025 Stammzertifikat per Befehl ausgeben (I0005 — Code auf `main`), R00005 Anmelden und abmelden (I0014 — Anmeldeseite, Anmeldepflicht, Abtastung auf `main`), R00028 Ablageordner festlegen (I0013, Karte #13 — Einrichtungsschritt `ablage`, gleiche Datei `Einrichtungssperre.cs`); ADR-0033, ADR-0036, ADR-0037; Architektur A00019, A00022.
- Blockiert: keine.

## Offene Fragen

- Keine. Freigabe je Einrichtungsschritt, Verhalten ohne CA, Zwischenspeicher, Methoden, Protokollstufe und Platz auf der Anmeldeseite entschied ADR-0037.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: Seit R00002 spricht kanbanE nur HTTPS mit eigener Zertifizierungsstelle; an einem neuen Rechner warnt der Browser, und das Stammzertifikat gibt es bisher nur über den Befehl auf dem Server (R00025) — wer keinen Serverzugang hat, muss den Betreiber um eine Datei bitten oder die Warnung wegklicken. Wenn die Anmeldeseite das Zertifikat anonym über dieselbe Operation wie der Befehl anbietet, dann holt sich jeder Benutzer die Datei selbst im ersten Moment, importiert sie einmal und arbeitet danach ohne Warnung, auch nach Erneuerung des Serverzertifikats (R00024). Weil der Weg nur `ca.pem` liest, als Zertifikat neu ausgibt und keine Eingabe nimmt, bleibt `ca.key` unerreichbar, obwohl der Weg anonym ist. Der Hebel liegt auf der Anmeldeseite, weil sie die erste Seite ist, die ein neuer Rechner sieht, und weil sie in jedem Einrichtungsschritt erreichbar ist — vor dem ersten Passwort.

## Missing-Docs

- Verhalten von Chromium und Firefox bei `<a download>` auf eine 404-Antwort (Download scheitert still oder Seite navigiert) — im Projekt noch nicht erprobt; der Browser-Test des vierten Kriteriums legt es fest.

## Notizen

**Verworfene Alternativen** (aus ADR-0037, dort mit Begründung):
- Download erst nach abgeschlossener Einrichtung — der Link stünde in `ablage` ohne Wirkung, kein Schutzgewinn.
- Download nur mit Sitzung — widerspricht dem Zweck (Vertrauen vor dem ersten Passwort).
- 500 statt 404 ohne CA — Fehlerbehandler könnten Ausnahmetext preisgeben.
- CA bei Bedarf neu ausstellen — nur der Start stellt aus (ADR-0033).
- `ETag` statt `no-store` — ein Mechanismus ohne Bedarf bei rund 1,5 KiB.

**Außerhalb dieses Slices:** Fingerabdruck auf der Anmeldeseite (ADR-0037: derselbe Server zeigte beides, keine Gegenprobe); Erklärtext zum Vertrauen beim ersten Mal (TOFU); DER-Format oder Formatwahl (dann mit Angriffsmatrix, ADR-0037).

**Umfang:** I0018: 5 Bubbles — 4 Standardmuster (2h), 1 unklar (2–4h): 10–12h, ungemessen (0 von 5 Werten belegt, Richtwerte).
