# Angriffsmatrix I0093 — Superadmin sieht alle Boards: der Durchgriff gilt für das eine Konto-Merkmal, mit Sitzung und Key, nie für Namen, Kopf oder Instanz, und er wächst nicht still

Karte #93 · R00137 · WBS I0093, B1387–B1394 · Zweig karte/93 (Stand d4508287) · Grundlage ADR-0091 (Zeilen S1–S6), A00146, A00111, A00120, PO #93 (1) Key behält den Durchgriff, (2) kein Kennzeichen. Nachbarn lesend: `karte/89` (Angriffsmatrix-I0089: Wegliste, `wirkung`, Welt des Eingeladenen), `karte/90` (Angriffsmatrix-I0090: Markerscan, Lesewege).

Schutzziel: Genau ein Konto (das Konto-Merkmal `IstSuperadmin`) sieht und bearbeitet jedes aktive Board und jede Aufgabe wie ein Administrator — kein anderer Mensch und kein Agent erbt es durch Name, Kürzel, Kopf, Rechtezeile oder Massenzuweisung; ein gestohlener Key dieses Kontos reicht nie über Boardinhalte hinaus (nicht auf Ausweis, Rechte, Keys, Instanz); die Menge der Stellen, die den Durchgriff kennen, ist festgeschrieben.

Akteure (Welt aus R00133/R00136, Kürzel wie in R00137):
- A0 ohne Konto
- A1 `jb` „Jonas Bauer“: auf „Entwicklung“ (E) nur eingeladen, auf „Personal“ (P) kein Recht, eigener Key; Agent = Aufruf mit seinem Key (mit/ohne `X-KanbanE-Wer`)
- A2 `fr` ohne jedes Recht (Fremder)
- A3 `mi` Administratorin von E und P, Positivkontrolle (Sitzung und Key)
- A5 `sa` Superadmin ohne eine einzige `BoardRecht`-Zeile (Sitzung / Key); `xa` = `sa` nach Kürzelwechsel, `sa` dann abgelöst (D00056)
- Boards zusätzlich: „Altakte“ (gelöscht), „Altsystem“ (archiviert), je mit einer Aufgabe, die **nur** auf diesem Board liegt (S6)
- Marker `zqx7personal` in jedem Textfeld von P (Welt aus I0090)

Linien:
- L1 Unit/Architekturtest im Framework (Wächter, Wegmenge, Startprüfung)
- L2 echtes Programm über den Einstieg (Kestrel, API-Treiber, eigene Test-Datenbank); jede Kopf-, Pfad- und Zugangsvariante läuft hier
- L2b Browser gegen dasselbe Programm (nur B1387, Umschalter)
- L3 vorgelagerter Server: nicht abgedeckt — das Projekt konfiguriert keinen (Kestrel direkt)

Spalten: M/S = Muss (Sicherheit: Grenze umgangen, Geheimnis offen, Probe blind) oder Sollte (hält nichts auf). „heute“ = nach Code am Stand von `karte/93` gelesen (kein Build): `grün*` = Code antwortet laut Lesung richtig, erste Fahrt bestätigt es, Zeile bleibt als Regression · `rot` = Baustein fehlt · `LOCH` = Lesung zeigt eine Abweichung vom Soll · `offen` = nur eine Fahrt klärt es.

„Gleich wie `mi`“ heißt: Statuscode, Fehlercode, Zustand danach (Ereigniszähler und -inhalt, Aufgabenstand, Spalten, Titel, Archivstand, Rechtezeilen, Keyzahl, Instanzzähler vorher/nachher), je Weg — nie über Wege. Ausgenommen: Nutzungsvermerk des Keys, „zuletzt gesehen“ der Sitzung, `BoardNutzung`.

## Kontrollpaar (muss heute UND danach gelten, sonst misst die Matrix nichts)

- K1 `mi` (Sitzung) ruft `PUT /api/boards/personal/titel` mit gültigem Körper → 200, Titel geändert; derselbe Aufruf als `jb` → 404 (wie ein Board, das es nicht gibt).
- K2 Vorbedingung der Welt, vor **und** nach jedem Lauf: `sa` hat 0 `BoardRecht`-Zeilen (Zählung, nicht Annahme) und die Rechteliste von P nennt ihn nicht. Sonst misst der ganze Lauf das Recht einer Zeile statt des Durchgriffs.
- K3 Positivkontrolle im selben Lauf: jeder Aufruf, den `sa` bekommt, geht mit gleichem gültigem Körper in frischer Welt auch an `mi`; ein Aufruf, der schon als `mi` 400/422 liefert, beweist nichts (die Prüfung des Körpers könnte vor dem Recht abweisen).
- K4 Negativkontrolle: derselbe Allquantor mit `jb` auf P liefert je Weg 404 `board.nicht-gefunden` bzw. `board.unbekannt` (je Weg verschieden) — beweist, dass der Vergleich Unterschiede findet.
- K5 Zählung: Wegmenge zu klein (< 40 Schreib-, < 15 Lesewege) ist rot, nie grün.

---

## S1 — Schreibwege mit Sitzung (B1389)

| # | Variante | Akteur | Anfrage | Erwartung (L2) | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| S1.1 | Allquantor Schreibwege | `sa` Sitzung gegen `mi` Sitzung | je Weg der Liste `GET /api/endpunkte` mit Wirkung `board` (24) oder `aufgabe` (16), `{slug}` = `entwicklung`, `{guid}` = `entwicklung#1`, gültiger Körper, frische Welt je verbrauchendem Weg (Löschen, Archivieren, Kopie) | Status wie `mi` (2xx, oder 409 mit demselben benannten Grund), nie 403 `recht.fehlt`, nie 404; Zustand danach wie bei `mi`; Ereignis jeder gelungenen Änderung nennt `sa` als Handelnden | Muss | B1389 | grün* (Bestand, einzeln getestet; kein Allquantor) |
| S1.2 | Wegmenge nicht von Hand, nicht zu klein | — | Zählung der Wege mit Wirkung `board`/`aufgabe` aus der Beschreibung; Menge gegen `app.DataSources` abgeglichen (wie I0089 V5) | ≥ 24 + 16 = 40, sonst Test rot; ein Schreibweg ohne Wirkung scheitert schon an der Startprüfung (#89) | Muss | B1389 | rot (hängt an #89) |
| S1.3 | `Rechte`-Wege als Verwaltung | `sa` Sitzung | `PUT/DELETE /api/boards/personal/rechte/jb`, `GET …/rechte`, `GET …/loeschfolgen` | wie `mi` (200/204/409 `recht.letzter-administrator`), nie 403/404; `Rechteregel` lässt `sa` auch ohne Zeile verwalten | Muss | B1389 | grün* |
| S1.4 | Teilobjekt fehlt | `sa` | `DELETE …/herkunft/gibt-es-nicht`, `…/spalten/9999`, `…/teilaufgaben/9999` | 404 desselben Codes wie bei `mi` (nicht 403) | Sollte | B1389 | offen |
| S1.5 | Körper ungültig | `sa` | je Weg leerer/falscher/zu großer Körper | gleiche 400/413/415 wie `mi` | Sollte | B1389 | offen |
| S1.6 | Board anlegen und duplizieren | `sa` | `POST /api/boards`, Duplizieren | 201; **keine** `BoardRecht`-Zeile für `sa` (`GewaehrenAsync` überspringt `sa`), Rechteliste des neuen Boards nennt ihn nicht; Board hat dann 0 Administratoren, `sa` verwaltet es über den Durchgriff | Muss (die Liste nennt `sa` nie) | B1389 | grün* (`RechteRepository.cs:187`) |
| S1.7 | Merkmal bei jedem Aufruf frisch | `sa` | Sitzung offen lassen, in der Test-Datenbank `IstSuperadmin` auf 0 setzen, nächster Aufruf | Durchgriff weg (404 auf P) ohne neue Anmeldung; Merkmal wird nie aus der Sitzung zwischengespeichert | Sollte | B1389 | offen |
| S1.8 | Sitzung abgemeldet/abgelaufen | `sa` alte Sitzung | beliebiger Weg nach Abmelden | 401, kein Durchgriff | Sollte (gilt für alle Konten, nicht diese Karte) | — | grün* (Anmeldepflicht) |

## S2 — Key des Superadmin (B1390)

Akzeptierte Schwäche, wörtlich aus ADR-0091 Entscheidung 2 und PO #93 (1): **Ein gestohlener Key des Superadmin liest und ändert jedes Board und jede Aufgabe, nicht Ausweis, Rechte, Keys oder Instanz.** Gegenmaß, schon da: Keys einzeln widerrufbar, jede Handlung nennt Key und handelnde Person in der Historie (ADR-0072); Rechte vergeben, Keys anlegen und die Instanz bleiben Sitzung. Die Zeilen S2.1–S2.6 halten fest, dass der Schaden bei Boardinhalten endet; sie machen die Schwäche nicht kleiner. Lesen durch den Key wird nicht protokolliert (siehe unten).

| # | Variante | Akteur | Anfrage | Erwartung (L2) | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| S2.1 | Key-Wege wie Sitzung | `sa` Key gegen `mi` (Sitzung **und** Key) | alle Wege der Menge S1.1, die `.AuchMitKey()` tragen | Status wie `mi`, Zustand wie `mi`, Ereignis nennt `sa` (Key-Eigentümer) und den Key | Muss | B1390 | grün* |
| S2.2 | Sitzungswege mit Key | `sa` Key | die übrigen Wege der Menge (ohne `.AuchMitKey()`: Spalten, Klassen, Termine, Berichtsbasis, Fever, Rechte, Titel, Archiv, Löschen, Kopie …) | 403 `anmeldung.sitzung-erforderlich` **vor** Körper und Slug-Auflösung (auch für ein gelöschtes oder unbekanntes Board dieselbe Antwort, kein Orakel); Zustand unverändert | Muss | B1390 | grün* |
| S2.3 | Instanz-Schreibwege mit Key | `sa` Key | alle 25 Wege mit Wirkung `instanz` (Nummernkreise, Klassenvorgabe, Anwendungsregister, Remotes, Ablage, Benutzer anlegen/stilllegen/Passwort, Transkriptvorgabe, Kürzel, Anmeldungen einrichten) | 403, Instanz danach unverändert (Zählung Nummernkreise, Vorgaben, Register, Remotes, Benutzer, Keys) | Muss | B1390 | grün* |
| S2.4 | Zusatz: **kein Weg mit Wirkung `instanz` trägt `.AuchMitKey()`** | — | Menge-Test (L1) über die Beschreibung: Wirkung `instanz` ⇒ Zugang nur Sitzung; Mutant: `.AuchMitKey()` an einen Instanzweg | Test rot mit Wegname. Grund: `DarfBenutzerVerwalten`, `DarfKlassenvorgabePflegen`, `DarfAnwendungsregisterPflegen`, `DarfAblageFestlegen` prüfen nur `IstSuperadmin`, nicht den Zugang (`Instanzrecht.cs:7-16`); allein das Fehlen von `.AuchMitKey()` hält den Key des Superadmin draußen — die I0089-Probe mit `jb` fängt das nicht (jb scheitert auch ohne den Zugang am Merkmal) | Muss | B1390 | rot (keine Probe mit `sa`-Key auf Instanzwegen) |
| S2.5 | Rechte und Schlüssel mit Key | `sa` Key | `PUT /api/boards/personal/rechte/jb` (jb bekäme `bearbeiten`), `POST` Key anlegen, Key eines anderen widerrufen, Passwort setzen | 403 `anmeldung.sitzung-erforderlich`; Rechtezeilen und Keyzahl danach unverändert | Muss | B1390 | grün* |
| S2.6 | Instanzlesen mit Key | `sa` Key | `GET /api/personen`, Benutzerliste | 200, aber ohne Anmeldename, Zustand der Anmeldung, Anlegedatum und das Merkmal Superadmin (`DarfAnmeldungenSehen` nur Sitzung) | Muss | B1390 | grün* (Angriffsmatrix I0233) |
| S2.7 | Key ungültig/widerrufen/abgelaufen/fremd | A0 | Key von `sa` widerrufen; Key mit falscher Prüfsumme; Key von `jb` | 401; kein Durchgriff; der Key von `jb` gibt auf P 404 wie sonst | Muss | B1390 | grün* |
| S2.8 | Kopf `X-KanbanE-Wer` am Key von `sa` | `sa` Key | `Wer: <aktiver Agent>` · `Wer: <Mensch, z. B. mi>` · `Wer: <stillgelegter Agent>` | Agent: Rechte bleiben die von `sa` (Durchgriff bleibt), Ereignis nennt den Agenten als Handelnden **und** den Key-Eigentümer `sa`; Mensch: 403 `wer.keine-vertretung`; stillgelegt: 403 `wer.stillgelegt`; Rechte hängen nie am Kopf (A00120) | Muss | B1390 | grün* |
| S2.9 | Agent-Kürzel an fremdem Key | `jb` Key | `Wer: <Agent, den `sa` führt>` auf P | Rechte bleiben die von `jb`: 404 auf P; kein Ereignis auf P | Muss | B1392 | grün* |
| S2.10 | Lesen mit Key | `sa` Key | Lesewege der Menge S3 | Status wie `mi` (Key), Marker vollständig | Muss | B1390 | grün* |
| S2.11 | Strom mit Key | `sa` Key | Ereignisstrom (`AuchMitKey`) öffnen, `mi` legt auf P an | genau eine Zeile dazu; `jb` bekommt keine | Muss | B1390 | grün* |

## S3 — Lesewege (B1391)

Vergleich **gegen `mi`**, nicht „Marker da“: `…/rechte` und `…/loeschfolgen` tragen keinen Marker und würden mit „Marker da“ rot, obwohl sie richtig antworten.

| # | Variante | Akteur | Anfrage | Erwartung (L2) | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| S3.1 | Allquantor Lesewege | `sa` gegen `mi` | die 15 Wege mit Wirkung `board` (10), `aufgabe` (2), `sichtbare` (3) für P; Mengenwege mit Suche `zqx7personal` | Status wie `mi` (200); jede Fundstelle des Markers aus der Antwort an `mi` steht auch bei `sa`; Mengenwege nennen P genau einmal (Liste, Suche, Übersicht, Info, Aufgabe, Kommentare, Umschalter) | Muss | B1391 | grün* |
| S3.2 | Wegmenge | — | Zählung aus der Beschreibung | < 15 ⇒ rot | Muss | B1391 | rot (hängt an #89/#90) |
| S3.3 | Gegenprobe `jb` | `jb` | derselbe Satz | 404 je Weg wie „nicht vorhanden“, Marker 0 (Differenz zu `gibt-es-nicht` leer) | Muss | B1391 | grün* (#90) |
| S3.4 | Strom | `sa` | Strom von P öffnen, **auf das Ereignis warten** (kein fester Schlaf), dann legt `mi` auf P an | genau eine Zeile dazu | Muss | B1391 | grün* |
| S3.5 | Übersicht | `sa` | `GET` Boardübersicht | P trägt „Eigene Rolle: über Superadmin“; E trägt „Administrator“ nur, wenn `sa` dort eine Zeile hätte (hat keine) | Sollte | B1391 | grün* |
| S3.6 | Umschalter/Suche | `sa` | Suche „Personal“ | genau ein Treffer P; archivierte nie | Muss | B1387/B1391 | grün* |
| S3.7 | Seitenkanal Existenz | `jb` | Suche, Strom, Zähler, Kopf auf P | wie I0090; **kein** Verhalten an `sa` verrät P | Muss | I0090 | — (nur Verweis) |

Akzeptiert (keine Vorschrift): **Lesen durch den Superadmin wird nicht protokolliert** (ADR-0091 Entscheidung 3, Vision Zielbild 4: Archiv der Änderungen). Heißt: ein Superadmin oder ein gestohlener Key kann jedes Board lesen, ohne Spur; erst Schreiben steht in der Historie. Sichtbar bleibt nur „über Superadmin“ in der Übersicht. Kein Kennzeichen in Umschalter und Board-Kopf (PO #93 (2)).

## S4 — Name, Kürzel, Kopf, Massenzuweisung (B1392)

Das Merkmal kommt allein aus der Benutzerzeile (`Sitzung.cs:42`, `Schluesselaufloesung.cs:98`); `Wer` gibt nie ein Recht. **Abweichung vom Wortlaut der Karte:** R00137 nennt für den Kopf „dieselben Antworten wie ohne den Kopf“. Nach A00120 und `Handelndenaufloesung` bekommt `jb` mit `Wer: sa` an **jedem** Weg 403 `wer.keine-vertretung` (`sa` ist ein Mensch), auch dort, wo ihm ohne Kopf 200 oder 404 zustünde. Die Matrix verlangt das genau; der planer berichtigt den Wortlaut des Kriteriums (Sollte, kein Schaden).

| # | Variante | Akteur | Anfrage | Erwartung (L2) | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| S4.1 | Kopf `sa` lesen | `jb` Key | `GET /api/boards/personal` mit `X-KanbanE-Wer: sa`; ebenso `GET /api/boards/entwicklung` | 403 `wer.keine-vertretung` an beiden (nie 200 auf P); kein Marker | Muss | B1392 | grün* |
| S4.2 | Kopf `sa` schreiben | `jb` Key | `POST /api/aufgaben` auf P mit Kopf `sa` | 403 `wer.keine-vertretung`; P hat danach **kein** neues Ereignis, Aufgabenzahl unverändert | Muss | B1392 | grün* |
| S4.3 | Kopf nach Kürzelwechsel | `jb` Key | `Wer: xa` · `Wer: sa` (abgelöst) | `xa`: 403 `wer.keine-vertretung`; `sa`: 403 `wer.umbenannt`; nie Durchgriff | Muss | B1392 | grün* |
| S4.4 | Kopf-Form | `jb` Key | `Wer: SA` · `Wer: sa ` (Leerraum) · zwei `Wer`-Köpfe · `Wer: sa, jb` · leer · 9 Zeichen | 400 `wer.ungueltig` bzw. 403 `wer.unbekannt`/`keine-vertretung`; nie 2xx auf P | Muss | B1392 | grün* |
| S4.5 | Kürzelwechsel des Superadmin | `sa` → `xa` | danach Aufgabe auf P anlegen | 201, Ereignis nennt `xa`; Durchgriff bleibt (keine Kopplung an das Kürzel `sa`) | Muss | B1392 | grün* |
| S4.6 | abgelöstes Kürzel einnehmen | `jb` | Kürzelwechsel auf `sa` (D00056), auf `xa`, auf `SA` | abgewiesen (vergeben/abgelöst), Kürzel von `jb` unverändert; `jb` liest P weiter wie nicht vorhanden. **Beide Identitäten:** vor dem Wechsel (`sa` aktiv) und nach dem Wechsel (`sa` abgelöst) | Muss | B1392 | grün* (D00056) |
| S4.7 | Konto mit dem Namen des Superadmin | Instanz-Admin (nur der Superadmin legt Benutzer an) | `POST` Benutzer mit Anmeldename `superadmin`, `Superadmin`, `SUPERADMIN `, Kürzel `sa`/`SA`, Name „Superadmin“ | 409/400 (vergeben); ein existierendes Konto dieses Namens hätte trotzdem **keinen** Durchgriff (Merkmal liegt in der Zeile) | Muss | B1392 | offen (Kürzel/Name ordinal geprüft? Fahrt) |
| S4.8 | Massenzuweisung des Merkmals | Superadmin-Sitzung (Benutzer anlegen/ändern), A0 (Einrichtung) | Körper mit `istSuperadmin: true`, `superadmin: true`, `IstSuperadmin`, `"istSuperadmin":true,"istSuperadmin":false`, `"rolle":"superadmin"`; zweiter `POST` Einrichtung nach der ersten; zwei Einrichtungen gleichzeitig vor der ersten | Feld ignoriert oder 400; danach **genau ein** Konto mit dem Merkmal (Zählung); zweite Einrichtung „abgeschlossen“, parallele: ein Gewinner (gefilterter eindeutiger Index `IstSuperadmin = 1`, `CK_Benutzer_Superadmin_nicht_geloescht`) | Muss | B1392 | grün* für Index/Einrichtung (`BenutzerRepository.cs:LegeAnWennKeinerBestehtAsync`); Körperfelder offen |
| S4.9 | Superadmin stilllegen oder löschen | `sa` | Person `sa` stilllegen, Benutzer `sa` löschen, Passwort durch andere setzen | 409/403 (`HatBenutzer`, `SuperadminNichtLoeschbar`, `SuperadminNurNotweg`); der Durchgriff entfällt nicht still | Sollte | B1392 | grün* |
| S4.10 | Herkunfts- und Hostkopf | `jb` | `X-Forwarded-For: 127.0.0.1`, `Host: localhost`, `Origin: fremd` auf P | keine Wirkung auf den Durchgriff: 404 wie sonst | Sollte | B1392 | grün* (kein Weg liest sie fürs Recht) |

Nicht abgedeckt: der Notweg am Server (Startargument `IstSuperadminNotweg`, Passwort des Superadmin setzen) — Zugang zur Maschine, keine Grenze der Anwendung.

## S5 — keine Rechtezeile für den Superadmin (B1392)

| # | Variante | Akteur | Anfrage | Erwartung (L2) | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| S5.1 | Recht geben | `mi` | `PUT /api/boards/personal/rechte/sa` (und, nach dem Wechsel, `…/rechte/xa`) mit `bearbeiten` | 409 `recht.superadmin`; Rechteliste unverändert und nennt ihn nie. Ein Weg über `…/rechte/xa` nach dem Wechsel ebenso (die Prüfung hängt am Merkmal, nicht am Kürzel) | Muss | B1392 | grün* (`Rechteregel.cs:74`) |
| S5.2 | Recht entziehen | `mi` | `DELETE …/rechte/sa` | 409 `recht.superadmin` (kein stilles 204) | Muss | B1392 | grün* |
| S5.3 | Abgelöstes Kürzel als Ziel | `mi` | `PUT …/rechte/sa` nach Kürzelwechsel (`sa` jetzt abgelöst, Konto heißt `xa`) | nicht 200; 404 `benutzer.unbekannt` oder 409 — festgelegt in der ersten Fahrt, nie eine Zeile für das Konto | Muss (keine Zeile) | B1392 | offen |
| S5.4 | Recht an sich selbst | `sa` | `PUT …/rechte/sa` | 409 `recht.superadmin` | Muss | B1392 | grün* |
| S5.5 | Liste | `sa`, `mi` | `GET …/rechte` | 200 für beide; `sa` steht nicht darin; Zeile `Er steht nicht in dieser Liste` | Muss | B1392 | grün* |
| S5.6 | Massenzuweisung der Zeile | `mi` | `PUT …/rechte/jb` mit Körperfeld `kuerzel: sa`, `benutzerId` des `sa` | Pfad gewinnt/400; nie eine Zeile für `sa` (Zählung `BoardRecht` des `sa` = 0 danach) | Muss | B1392 | offen |
| S5.7 | Mutation der Datenbank | Test | Zeile für `sa` von Hand einfügen (Altbestand) | Durchgriff und Antworten bleiben gleich (Zeile ändert nichts); Liste nennt ihn dann — als Befund der Fahrt notieren, nicht Anforderung | Sollte | B1392 | offen |

## S6 — gelöschte und archivierte Boards (B1393)

| # | Variante | Akteur | Anfrage | Erwartung (L2) | M/S | Bubble | heute |
|---|---|---|---|---|---|---|---|
| S6.1 | gelöscht, Boardwege | `sa` gegen `mi` | alle Wege der Mengen S1/S3 auf „Altakte“ | 404 je Weg, derselbe Code wie `mi` (auch für `sa`) | Muss | B1393 | grün* für Boardwege |
| S6.2 | gelöscht, **Aufgabe nur auf diesem Board** | `sa` gegen `mi` | `PATCH …/fortschritt`, Zuständige, Signale, Herkunft, Ausgliedern, Ändern, Nachtrag auf die Aufgabe | 404 wie `mi`; Aufgabe unverändert. **Lesung: `sa` kommt durch** — `Platzanzahl == 0 && !IstSuperadmin` (`AufgabenherkunftTransaktion.cs:34`, `AufgabensignalTransaktion.cs:34`, `ZustaendigeTransaktion.cs:36`, `Aenderungsentscheidung.cs:12`) und `AufgabeExistiertAsync` ohne Boardzustand (`AufgabeFortschrittAendern.cs:50`) lassen den Superadmin auch dann schreiben, wenn kein aktives Board die Aufgabe trägt | Sollte (nur der Superadmin, kein Fremder; das Kriterium „gleich `mi`“ macht den Test rot) | B1393 | **LOCH** (Lesung, erste Fahrt von B1393 bestätigt) |
| S6.3 | archiviert, Umschalter/Suche/Übersicht | `sa` | Suche „Altsystem“; Übersicht Filter „aktiv“ | nicht gefunden; in der Archivliste ja | Muss | B1387/B1393 | grün* |
| S6.4 | archiviert, Zurückholen | `sa` gegen `mi` | `POST …/zurueckholen` (Weg der Archivliste) | 2xx wie `mi`, danach im Umschalter | Muss | B1393 | grün* |
| S6.5 | archiviert, Leseweg Aufgabe | `sa` gegen `mi` | `GET /api/aufgaben/{guid}` einer Aufgabe nur auf „Altsystem“ | 404 wie `mi` (`LiegtAufArchiviertemBoardAsync`, R00108) | Muss | B1393 | grün* |
| S6.6 | archiviert, **Schreibwege der Aufgabe** | `sa` gegen `mi` | dieselben Wege wie S6.2 | Antwort gleich `mi` (404/409 des Archivs); Aufgabe unverändert. Lesung: dieselbe Stelle wie S6.2; Lesen verbirgt die Aufgabe (S6.5), Schreiben nicht | Sollte | B1393 | **LOCH** (Lesung) |
| S6.7 | Boardwege auf archiviertes Board | `sa` gegen `mi` | Titel, Rechte, Spalten … auf „Altsystem“ | Antwort gleich `mi` je Weg | Muss | B1393 | offen |

**Entscheidung (Empfehlung):** S6.2/S6.6 — der Superadmin bekommt auf Aufgaben ohne aktives Board dieselbe Antwort wie `mi` (404): die vier Transaktionen und der Fortschritt nutzen dieselbe Frage wie `AufgabeLesen` (`Platzanzahl == 0` ohne Superadmin-Ausnahme, es sei denn die Aufgabe liegt auf **keinem** Board — dann ist sie verwaist und gehört der Instanz). Alternative: Test auf die Abweichung begrenzen und die Ausnahme dokumentieren. Empfehlung wegen der Zeile im Kriterium („dasselbe Ergebnis wie ein Administrator“): angleichen. Die Entscheidung trifft der PO; sie ist kein Muss.

---

## Wächter (B1388) — kein Matrixeintrag, Halt gegen neue Ausnahmen

`DurchgriffNurAnDenBenanntenStellen` (L1): feste Menge der 17 Dateien unter `Boards/` und `Aufgaben/`, die `IstSuperadmin` oder `AufruferIstSuperadmin` nennen, `Is.EquivalentTo`; eine achtzehnte macht rot, ebenso eine, die wegfällt. Nenne den Dateinamen. Die Menge heute (28 Zeilen in 17 Dateien): `Boards/Suche/BoardsuchRepository` · `Boards/Uebersicht/BoarduebersichtRepository` · `Boards/Rechte/Sichtbarkeitsfilter` · `Boards/Rechte/RechteRepository` · `Boards/Rechte/Verwaltung/Rechtelage` · `…/Rechteregel` · `…/Rechtelageleser` · `Aufgaben/Bearbeitungsrecht` · `Aufgaben/Nachtragsrecht` · `Aufgaben/Aendern/Aenderungsentscheidung` · `Aufgaben/Aufgabenherkunft/AufgabenherkunftTransaktion` · `Aufgaben/Aufgabensignale/AufgabensignalTransaktion` · `Aufgaben/Zustaendige/ZustaendigeTransaktion` · `Aufgaben/Ausgliedern/TeilaufgabeAusgliedern` · `Aufgaben/Fortschritt/AufgabeFortschrittAendern` · `Aufgaben/Kommentare/KommentareLesen` · `Aufgaben/Lesen/AufgabeLesen`. Positivkontrolle: Mutant „achtzehnte Datei“ (Probedatei mit dem Merkmal) → rot; Datei aus der Liste entfernt → rot.
Hinweis: der Wächter zählt nur `Boards/` und `Aufgaben/`. Andere Orte, an denen „Superadmin“ unterschieden wird (`Instanzrecht`, `Zustandsregel`, `BenutzerverzeichnisRepository` …), sind Instanz, nicht Boardgrenze; ein Boardweg, der außerhalb dieser Ordner (z. B. `Berichte/`, `Boardkopie/`, `Personen/`) den Superadmin unterscheidet, fiele nicht auf. Sollte: Wächter auf alle Ordner mit Boardwirkung ausdehnen oder `Instanzrecht`-Aufrufe aus Boardwegen verbieten.

## Mutationsprobe (B1394) — jede Zeile S1–S6 tötet mindestens einen Mutanten

Je der 28 Stellen einzeln auf „kein Superadmin“ stellen (committeter Stand, `git checkout HEAD -- <pfad>` danach); die Abtastung muss rot werden mit dem betroffenen Weg:

| Zeile | Mutanten (Datei: Stellen) |
|---|---|
| S1 | `Bearbeitungsrecht`, `Nachtragsrecht`, `RechteRepository` (Darf, `LiesWirksameStufeAsync`, `LiesVorlagenrechtUnterSperreAsync`, `DarfAsync`, `FindeSichtbaresAsync`), `Rechteregel` Z. 57 und 63, `Rechtelageleser`, `Aenderungsentscheidung`, die drei Transaktionen, `TeilaufgabeAusgliedern`, `AufgabeFortschrittAendern` |
| S2 | Gegenmutanten ohne Merkmalstelle: `.AuchMitKey()` an einen Instanzweg (S2.4); `Zugangsart`-Prüfung eines Sitzungsweges entfernt |
| S3 | `Sichtbarkeitsfilter` (4), `BoardsuchRepository`, `BoarduebersichtRepository` (2), `AufgabeLesen` (2), `KommentareLesen` |
| S4 | `Handelndenaufloesung`: Kopf `sa` gibt `Durchgriff` (Mutant: Kopfkürzel ersetzt das Merkmal); Merkmal aus dem Kürzel `sa` statt der Zeile abgeleitet |
| S5 | `Rechteregel` Z. 74 (`Ziel.IstSuperadmin`) entfernt |
| S6 | `Boardzustand`-Filter in `QuelleFuerSuperadmin` (gelöschte) und `LiegtAufArchiviertemBoardAsync` entfernt |
| Querschnitt | Mutant „alle 28 an“ gegen die Positivkontrolle `mi`: bleibt grün (Gegenprobe der Abtastung) |

Überlebt ein Mutant, ist die Abtastung blind an diesem Weg: Zeile oder Weg ergänzen, nicht den Mutanten streichen.

## Weg, der fehlt — vom security-reviewer ergänzt

1. **S2.4** (Instanzwege tragen kein `.AuchMitKey()`): Schutz des Superadmin-Keys vor der Instanz hängt allein am fehlenden Zugangsmerkmal, nicht an `Instanzrecht`; ohne diesen Menge-Test hält die Probe mit `jb` das nicht.
2. **S6.2/S6.6** (Aufgabe ohne aktives Board): `sa` schreibt, wo `mi` 404 bekommt — Lesung an fünf Stellen.
3. **S4.1** Wortlaut „wie ohne Kopf“ ist falsch (403 `wer.keine-vertretung`).
4. **S4.7/S4.8** Name des Superadmin vergeben; Massenzuweisung des Merkmals (ein Konto, Index).
5. **S1.6/S5.3/S5.6** keine Zeile für `sa` über Anlegen, Duplizieren, abgelöstes Kürzel, Körperfeld.
6. **S2.8/S2.9** Kopf am Key von `sa` und Agentenkürzel am Key von `jb`; Instanzwege bleiben nur Sitzung (S2.3, S2.5).

## Entscheidungen offen

- **S6.2/S6.6 angleichen oder dokumentieren** — Empfehlung: angleichen (gleich `mi`); Sollte, kein Muss; an den PO.
- **Wortlaut S4 im Kriterium** — Empfehlung: „dieselbe Abweisung 403 `wer.keine-vertretung`“ statt „wie ohne Kopf“; an den planer.
- **Lesen protokollieren** — Entscheidung des PO/ADR-0091 E3: nein; hier als akzeptiert festgehalten.

## Nicht abgedeckt

- L3 (Proxy): keiner konfiguriert.
- Pfad-, Methoden- und Übertragungsvarianten (`..`, kodiert, `HEAD`, Override-Köpfe, chunked, Tröpfeln): Aufgabe der Matrizen I0089 (V7–V14) und I0090; hier keine neue Fläche (kein neuer Weg, kein neuer Körper).
- Zwei Superadmins gleichzeitig am Board (Gleichzeitigkeit): kein Zustand, der vom Durchgriff abhängt.
- Der Notweg am Server; Datenschutzfragen zum nicht protokollierten Lesen (Sammelkarte „Ohne Mensch nicht lösbar“).
