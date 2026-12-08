# ADR-0068: Ereignisstrom mit Key — Öffnen per `.AuchMitKey()`, Herzschlag und Rechteprüfung über eine Ausweisprüfung ohne Vermerk und ohne Zwischenspeicher, Widerruf spätestens am Herzschlag, Schlussrahmen nur solange der Ausweis lebt, letzte Nutzung nur beim Öffnen

**Status**: Akzeptiert — Fragen an den PO beantwortet (2026-12-08, `AI-Team/po-entscheidungen.md` Zeilen #264 I0238 (1)–(6))
**Datum**: 2026-12-08
**Entscheider**: Claude (autonom, architekt, Karte #264 I0238, Lauf 264-architekt-1)
**Kontext-Anforderung**: — (WBS I0238 Ereignisstrom mit Key; Auftrag „Agenten“ erfahren Änderungen über den Ereignisstrom; Vision Leitplanken 2, 6, 11)
**Erprobt durch**: — (Bestand per Lesen belegt; jede Festlegung ist am Bau je Test prüfbar, keine Wegwerf-Probe nötig)
**Ergänzt**: ADR-0064 (Frage 5 A: eigene Interaction, hier ausgeführt), ADR-0062 (Frage 4: Invariante „kein Zwischenspeicher“, Strom-Probe E6), ADR-0063 (letzte Nutzung), ADR-0045 (Passwortpflicht gilt für jeden Ausweis), ADR-0046 (Rechteentzug beendet den Strom sofort), ADR-0042 (benanntes „Fenster der offenen Verbindung“)

## Kontext

**Bestand (`main` 90f3551d, gelesen 2026-12-08)**:

- `EreignisstromEndpunkt` trägt kein `.AuchMitKey()`; `Anmeldepflicht` weist einen Key dort mit 403 `anmeldung.sitzung-erforderlich` ab (`Anmeldepflicht.cs`, Zeile `verlangtSitzung`). `OeffneAsync` nimmt `Anmeldepflicht.BenutzerAus(kontext)`, abonniert über `BoardstromAbonnieren` (Sichtbarkeit zweimal geprüft, Rechte des Benutzers wie überall) und belegt einen Platz (`Stromplaetze`, 10 je `benutzer.Id`).
- `PruefeHerzschlagAsync` ruft `Sitzung.PruefeOhneVermerkAsync(benutzer.IdHash)`. Die Auflösung eines Keys baut den `AngemeldeterBenutzer` mit `IdHash = ""` (`Schluesselaufloesung.cs`): bei einem Key lieferte die Sitzungsprüfung `null`, der Strom endete beim ersten Herzschlag mit Grund `sitzung`. Das Gerüst für Keys fehlt also in genau der Prüfung, die den Strom am Leben hält.
- Der Herzschlag (20 s, `PeriodicTimer`) und jedes Ereignis `recht.*` (`BoardstromAbonnieren.VerlangtSichtbarkeitspruefung`) rufen dieselbe Prüfung: Ausweis → `MussPasswortAendern` → `SichtbareBoardIdAsync`. Ein Schlussrahmen `zugriff.beendet` wird nur für Grund `recht` geschrieben, jeder andere Grund endet ohne Rahmen (`SchreibeSchlussrahmenAsync`).
- `Schluesselaufloesung.AufloesenAsync` liest die Zeile über den Hash, entscheidet Widerruf im Code, **vermerkt die letzte Nutzung** (ein bedingtes `UPDATE` höchstens je Key und Minute, Fehler lassen den Aufruf gelten, ADR-0063) und liefert den Benutzer. Es gibt keine Abfrage über `KeyId`; `dbo.ApiKey.KeyId` ist eindeutig (`UQ_ApiKey_KeyId`, Migration 0012).
- Ein Key unter Passwortpflicht löst auf und wird erst von `Anmeldepflicht` mit 403 gesperrt; das Neusetzen des Passworts löscht alle Sitzungen, **nicht** die Keys (ADR-0045 Frage 4 A, ADR-0043). Löschen eines Benutzers widerruft alle Keys und setzt `GeloeschtAm` (ADR-0043).
- PO 2026-12-08 (#31): I0238 als eigene Interaction; Stromplätze 10 je Benutzer gemeinsam für Sitzung und alle Keys, je Key mit I0047.

**Kräfte**: Die drei Zusagen des Fertig-Kriteriums sind verschieden stark — Widerruf „spätestens mit dem nächsten Herzschlag ohne Schlussrahmen“, Entzug „sofort mit `zugriff.beendet`“. Ein offener Strom ist die einzige Verbindung, die einen Ausweis **überlebt**: ADR-0062 verbietet jeden Zwischenspeicher der Auflösung und verlangt eine Strom-Probe. Die Prüfung muss Sitzung und Key an **einem** Ort gleich behandeln, sonst wächst eine zweite Rechtewelt.

## Optionen

### Frage 1 — Wie prüft der offene Strom einen Key

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Eine Ausweisprüfung `Ausweispruefung.PruefeOhneVermerkAsync(benutzer)`: je nach `Zugang` Sitzung über `IdHash` (Bestand) oder neu `Schluesselaufloesung.PruefeAsync(keyId)`; eine Abfrage über `KeyId` mit denselben Regeln wie die Auflösung (Widerruf, Benutzer nicht gelöscht, `MussPasswortAendern`), ohne Vermerk, ohne Zwischenspeicher.** Gewählt | Widerruf, Löschen und Passwortpflicht liegen an dem Ort, an dem die Sitzung schon liegt; eine Frage, zwei Antworten je Zugang; der Endpunkt kennt `Zugang` nicht mehr; fail-closed bei unbekanntem Zugang | eine Abfrage mehr je Herzschlag und Key-Strom (siehe Last) |
| B | Den Key beim Herzschlag über die vollständige Auflösung (`AufloesenAsync`) prüfen | kein neuer Code | braucht den Klartext des Keys (steht nach dem Öffnen nicht mehr im Strom; ihn zu halten wäre ein Geheimnis im Prozess) und vermerkt Nutzung bei jedem Herzschlag |
| C | Widerruf **schiebt** das Ende: der Interactor meldet dem Verteiler, der Verteiler schließt die Ströme des Keys sofort | Ende in unter 1 s | der Verteiler kennt Boards, keine Benutzer oder Keys (ADR-0046 B hat das bewusst vermieden); ein Weg mehr, den man vergessen kann (Löschen, Entzug der Anmeldung, Passwortpflicht müssten ebenfalls melden); das Kriterium verlangt nur „spätestens am Herzschlag“ |
| D | Strom für Keys gar nicht prüfen, Lebensdauer begrenzen (z. B. 5 min, dann neu öffnen) | einfach | ein Widerruf wirkt bis zu fünf Minuten nicht; der Agent muss alle fünf Minuten neu verbinden (Lücke im Nachlesen) |

**Gewählt: A.** Ablauf je Herzschlag und je `recht.*`-Ereignis unverändert: Ausweis → Passwortpflicht → Sichtbarkeit; das Ergebnis ist ein Grund oder nichts.

### Frage 2 — Gründe und Schlussrahmen

| Grund | Auslöser | Schlussrahmen | Wiederöffnen |
|---|---|---|---|
| `sitzung` | Sitzung beendet, abgelaufen, Benutzer gelöscht | nein | 401 |
| `key` (neu) | Key widerrufen, Benutzer gelöscht | nein | 401 |
| `passwortpflicht` | Merkmal gesetzt (bei Keys ein **echter** Weg, ADR-0045 Frage 4: das Neusetzen löscht Sitzungen, nicht Keys) | nein | 403 `passwort.wechsel-erforderlich` |
| `recht` | Board nicht mehr sichtbar | **ja**, `zugriff.beendet` `{"grund":"recht"}` | 404 `board.nicht-gefunden` |

**Regel**: Der Schlussrahmen steht nur, solange der **Ausweis lebt**. Dann hat der Halter noch alle Mittel, das Wiederöffnen zu versuchen, und bekäme ohne Rahmen eine stille Schleife (`retry: 2000`, jedes Mal 404 ohne Erklärung); der Rahmen sagt ihm, was er ohnehin gleich erführe, und verrät nichts über das Board. Ist der Ausweis tot, sagt das Wiederöffnen (401) alles; ein Rahmen an einen Halter, dessen Ausweis soeben ungültig wurde, wäre eine Antwort des Servers an jemanden, der nicht mehr berechtigt ist, und die Oberfläche der Sitzung zeigte fälschlich „Zugriff verloren“ statt der Anmeldung. Die Reihenfolge Ausweis vor Recht in der Prüfung macht die Regel zur Folge: ein widerrufener Key mit zugleich entzogenem Recht bekommt nie einen Rahmen.

### Frage 3 — Letzte Nutzung (ADR-0063)

| | Variante | Stärke | Schwäche |
|---|---|---|---|
| **A** | **Das Öffnen zählt (die Auflösung vermerkt wie bei jedem Aufruf), der Herzschlag nie.** Gewählt | der Herzschlag ist Takt des Servers, keine Handlung des Keys; er bleibt rein lesend wie `PruefeOhneVermerk` der Sitzung; „zuletzt benutzt“ sagt, wann der Agent zuletzt etwas **getan** hat (öffnen, lesen, schreiben), kein Schreiben je Herzschlag | ein Key mit nur einem tagelang offenen Strom zeigt die Zeit des Öffnens; wer ihn aufräumt, sieht „vor drei Tagen“ trotz offener Verbindung |
| B | Jeder Herzschlag vermerkt (gedrosselt auf die Minute) | die Anzeige stimmt für Dauerströme | ein offener Strom hielte „zuletzt benutzt“ ewig auf „jetzt“ und machte die Anzeige zum Lebenszeichen der Verbindung statt der Handlung; Schreiben und Roundtrip im Herzschlag, Fehlerpfad dort neu zu bedenken |
| C | Gar nicht (auch das Öffnen nicht) | kein Zusatz | der Strom wäre der einzige Weg, auf dem ein Key benutzt wird, ohne dass es die Liste zeigt |

**Gewählt: A** (PO-Frage 1).

### Frage 4 — Last und Intervall

Der Herzschlag bleibt **standardmäßig bei 20 s** (Bestand, X00012; setzbar 1–60 s, siehe Entscheidung); er ist auch die Obergrenze für „spätestens am nächsten Herzschlag“. Je offenem Strom kostet der Herzschlag heute zwei Abfragen (Sitzung, Sichtbarkeit); beim Key sind es dieselben zwei, nur die erste über `KeyId` statt `IdHash`: dieselbe Zahl, kein Zwischenspeicher. Rechnung am Lastprofil (Vision: 30 Agenten, 20 Menschen, Spitze 50 Anfragen/s; Annahme ein Strom je Mensch und zwei je Agent): 20 + 60 Ströme · 2 Abfragen / 20 s = 8 Abfragen/s, davon 6 neu. Selbst die Obergrenze von 10 Strömen für 50 Benutzer (500 Ströme, 50 Abfragen/s) ist kein Lastprofil, sondern die Flut (I0047). Eine Prüfung je Weckruf (`recht.*` ausgenommen) wäre die Vervielfachung mit der Zahl der Ereignisse und wird verworfen. Ein `recht.*`-Ereignis löst wie bisher die Prüfung **aller** Abonnenten des Boards sofort aus (ADR-0046); jetzt auch der Key-Ströme.

### Frage 5 — Stromplätze

Bestand und PO-Entscheidung: 10 je `benutzer.Id`, gemeinsam für alle Zugänge desselben Benutzers. Ein Key-Strom belegt den Platz seines Eigentümers; es wird nichts **verdrängt** (anders als ADR-0064 formulierte), sondern der elfte Strom bekommt 503 `strom.zu-viele` mit `Retry-After`. Folge: ein Agent in einer Wiederverbindungsschleife kann der Sitzung desselben Benutzers die Live-Ansicht verwehren (der Browser verbindet nach `retry` erneut und wird, bis ein Platz frei ist, abgewiesen). Das ist **Schaden für den Eigentümer**, kein Zugewinn für einen Angreifer; je Key begrenzt I0047. Die Plätze werden im `finally` freigegeben, also auch beim Ende durch Widerruf.

## Entscheidung

**Gewählt: 1 A, 2 (Tabelle, Regel), 3 A, 4 (20 s, keine Prüfung je Weckruf), 5 (belassen).**

- **Öffnen**: `.AuchMitKey()` am Strom; Reihenfolge der Abweisungen unverändert (401, 403 Passwortpflicht, 400, 404 `board.nicht-gefunden`, 503 `strom.zu-viele`); die Beschreibung nennt den Weg über `Zugangsgrenze` als `auch-key` ohne weitere Zeile (ADR-0064 Frage 3), die feste Liste im Abtasttest wächst um `GET /api/ereignisse`. Regel 1–3 aus ADR-0064: Fachdaten über Boardrecht (ja), Agent braucht ihn (ja), größter Schaden = Weckrufe ohne Inhalt der Boards, die der Eigentümer sehen darf (ja).
- **Prüfung**: neue Klasse `Ausweispruefung` (BL, Topic Benutzer) mit `PruefeOhneVermerkAsync(AngemeldeterBenutzer, ct)`; sie sendet je `Zugang` an `Sitzung.PruefeOhneVermerkAsync(IdHash)` oder `Schluesselaufloesung.PruefeAsync(KeyId)`; ein unbekannter `Zugang` ist `ArgumentOutOfRangeException` (fail-closed wie `Zugangstext`). Ergebnis: der frische `AngemeldeterBenutzer` oder der Grund (`sitzung`, `key`). Der Endpunkt prüft danach `frisch.Id == benutzer.Id` und für Keys `frisch.KeyId == benutzer.KeyId`, dann `MussPasswortAendern`, dann Sichtbarkeit — die Reihenfolge ist Teil der Zusage (Frage 2).
- **`Schluesselaufloesung.PruefeAsync(keyId, ct)`**: eine Abfrage `… WHERE k.KeyId = @KeyId AND b.GeloeschtAm IS NULL` mit derselben Spaltenliste und demselben `AlsKeybenutzer` wie `LiesIdentitaet` (ein SELECT-Teil, zwei `WHERE`), Widerruf im Code entschieden; **kein** Aufruf von `VermerkeWennNoetigAsync`, **kein** `MemoryCache`, keine Merkliste. Invariante aus ADR-0062 gilt unverändert und ist hier die Durchsetzung der Strom-Probe.
- **Protokoll**: `strom.geoeffnet` und `strom.beendet` tragen zusätzlich `zugang` (`sitzung | key`) und beim Key die `keyId` (GUID, nie Name, Schlüssel, Hash, Kopf); `strom.beendet grund=key` ist die Zeile der Probe. Die Zeilen `key.ausgewiesen` und `key.abgewiesen` des Öffnens stehen schon (Anmeldepflicht).
- **Keine Migration, keine Oberfläche**; **ein neues Konfigurationsfeld** (PO 2026-12-08, Zeile #264 I0238 (4); hebt den früheren Satz „keine neue Konfiguration“ auf, gemeint war „kein Schalter für Betreiber“, die Prüfbarkeit nach R00107 K0c braucht ihn): `Herzschlag` in ganzen Sekunden, Feld der Startkonfiguration (`Konfiguration`, Name wie `Port`), Standard 20, Spanne 1–60; Quellen wie die übrigen Werte: Datei `kanbanE.json`, Umgebung `KANBANE_HERZSCHLAG`, Befehlszeile (Vorrang Argument > Umgebung > Datei > Vorgabe, A00017). Die Prüfung läuft **beim Start**: ein Wert außerhalb der Spanne lässt den Start mit Meldung scheitern (Exit 2), nicht erst den ersten Strom (`PeriodicTimer` würfe sonst erst beim Öffnen). Die Spanne gilt in jedem Build, es gibt keinen Testschalter; sie begrenzt das Widerrufsfenster auf höchstens 60 s und schließt Takt 0 aus. In der Betriebsdoku wird das Feld nicht beworben. (Browser verbindet weiter mit der Sitzung; ein Key-Client braucht einen SSE-Leser, der Kopfzeilen sendet — `EventSource` kann es nicht, das ist Sache des Agenten).

## Konsequenzen

- **Fenster, benannt**: zwischen Widerruf (oder Löschen, Passwortpflicht) und dem nächsten Herzschlag bekommt der Halter bis zu einem Herzschlag (Standard 20 s, höchstens 60 s) weiter Weckrufe (`id`, `art`, `board`, `zeit`, **ohne Inhalt**). Lesen ist in dieser Zeit schon zu (jeder Aufruf mit dem Key ist sofort 401, ADR-0062); die Weckrufe verraten nur das Aktivitätsprofil des Boards. Das Kriterium nimmt dieses Fenster ausdrücklich hin (PO-Frage 2 bestätigt die Lesart). Ein **Rechteentzug** hat kein Fenster (ADR-0046).
- **Akzeptierte Schwächen**: ein Strom je Herzschlag eine Abfrage mehr als „nichts prüfen“; „zuletzt benutzt“ zeigt für einen Dauerstrom nur das Öffnen; ein Agent in einer Schleife kann die Live-Ansicht seines Meisters mit 503 aussperren (I0047).
- **Neu für den Entwickler** (Aufteilung, ein Slice, drei Schritte in dieser Reihenfolge — ADR-0064 Pre-Mortem: den Strom erst öffnen, wenn die Prüfung gebaut und probiert ist): (1) `Schluesselaufloesung.PruefeAsync` und `Ausweispruefung` mit Naht, Tests zuerst; (2) der Endpunkt ruft `Ausweispruefung`; das Verhalten für Sitzungen bleibt byte-gleich (alle bestehenden Stromtests unverändert grün, das ist der Beleg); (3) `.AuchMitKey()`, Abtastliste, Beschreibungstest, Akzeptanz mit Key.
- **Durchsetzung**: (a) Integrationstest über den echten Programmstart, Takt 1 s: Key öffnet, bekommt `info.geaendert` wie die Sitzung; `mi` widerruft den Key über die Sitzung (`DELETE /api/wer/keys/{id}`) ⇒ der Strom endet binnen einem Takt **ohne** Rahmen `zugriff.beendet` (Bytes nach dem letzten Herzschlag: keine), Wiederöffnen 401 byte-gleich zum erfundenen Key; Platz wieder frei (elfter Strom nach dem Ende geht). (b) Entzug: Takt 30 s, Administrator entzieht `mi` das Recht ⇒ Ende unter 1 s mit `zugriff.beendet`, Key bleibt gültig (`GET /api/wer` 200). (c) Benutzer gelöscht und Passwort neu gesetzt (Key-Strom endet binnen eines Takts, Wiederöffnen 401 bzw. 403 `passwort.wechsel-erforderlich`). (d) Mutanten: Herzschlag prüft nur die Sitzung ⇒ (a) schon beim Öffnen rot; `PruefeAsync` ohne Widerrufsprüfung ⇒ (a) rot; Recht vor Ausweis geprüft ⇒ ein widerrufener Key mit entzogenem Recht bekommt einen Rahmen, Probe rot; Herzschlag vermerkt Nutzung ⇒ Zähler der `UPDATE`-Aufrufe über drei Takte muss 0 sein (Positivkontrolle: das Öffnen vermerkt genau einmal); Zwischenspeicher ⇒ (a) mit Widerruf zwischen zwei Takten rot; Abfragezähler „je Herzschlag je Key-Strom genau eine Key-Abfrage“. (e) Review-Punkt des `architektur-reviewer`: ein Ausweis kommt im Strom nur über `Ausweispruefung`, nie über `Sitzung` oder `Schluesselaufloesung` direkt.
- **Sicherheitsmatrix vor dem Bau** (security-reviewer, Zugriffsgrenze, Zugriffsgrenze mit Dauer): Ziele — Key ohne Ausweisform, erfundener, widerrufener, fremder Eigentümer ⇒ 401 byte-gleich mit allen Gründen; Cookie plus ungültiger Key (kein Rückfall auf die Sitzung, Bestand); Key eines Benutzers ohne Recht auf das Board ⇒ 404 `board.nicht-gefunden` byte-gleich zum unbekannten Slug; Superadmin-Key; Herzschlag-Fenster (nur Weckrufe ohne Inhalt, kein Lesen); gleichzeitiges Widerrufen und Öffnen (Wettlauf: der Strom, der nach dem Commit öffnet, bekommt 401; einer, der davor auflöste, endet am ersten Herzschlag); gleichzeitiges Widerrufen und Rechteentzug (nie Rahmen nach Widerruf); Plätze (elf Ströme mit Key + Sitzung, Freigabe nach Ende; Wiederverbindungsschleife ohne Platzverlust); `Retry-After`; Protokollmarke (nie Key, Kopf oder Name in `strom.*`); Fremdtext in `zugriff.beendet` (feste Zeichenfolge); abgebrochene Verbindung beim Widerruf (`finally` räumt Abo und Platz); langsamer Leser (Überlauf schließt das Abo, Bestand).
- **Vorschlag für Anforderung** (an den planer): I0238 bis Bubbles (Rolling Wave, eigene Karte): ein Feature „Strom prüft Keys“ (Schritt 1+2), ein Feature „Strom öffnet für Keys“ (Schritt 3), Akzeptanz wie Durchsetzung (a)–(c). Ein Artboard entfällt (keine sichtbare Änderung der Oberfläche).

## Pre-Mortem

- *Es ist gescheitert, weil* der Strom eines widerrufenen Keys weiterlief (die Prüfung las den Key nicht oder aus einem Zwischenspeicher). Früh-Indikator: Probe (a) im Gate, Mutant „nur Sitzung prüfen“ rot. Gegenmittel: Invariante ADR-0062 in `PruefeAsync` als Kommentar und Test (Zähler).
- *…weil* die Sitzungsprüfung beim Umbau still anders wurde. Früh-Indikator: alle bisherigen Stromtests (ADR-0030, -0045, -0046) unverändert grün nach Schritt 2. Gegenmittel: erst Umbau, dann Freigabe.
- *…weil* ein widerrufener Key einen Rahmen bekam und so zum Orakel „der Key war gültig bis eben“. Früh-Indikator: Mutant „Recht vor Ausweis“. Gegenmittel: Reihenfolge als Zusage und Test.
- *…weil* die Key-Abfrage je Herzschlag die Datenbank unter Flut trug. Früh-Indikator: Abfragezähler je Takt und Strom; I0047 setzt die Grenze der Ströme je Key. Gegenmittel: 20 s bleibt, nichts je Weckruf.
- *…weil* ein Agent mit dauernd offenem Strom für „ungenutzt“ gehalten und widerrufen wurde. Früh-Indikator: Rückfrage des Betreibers. Gegenmittel: PO-Frage 1; Rücknahme ist Variante B (ein gedrosselter Vermerk am Herzschlag).

## Fragen an den PO (mit Empfehlung)

**Entschieden (PO, 2026-12-08)**: Fragen 1–3 wie empfohlen, Quelle `AI-Team/po-entscheidungen.md` Zeilen #264 I0238 (1) bis (3). Zusätzlich entschieden: Herzschlag als Konfigurationsfeld (Zeile (4), siehe Entscheidung), Matrix E2 (Zeile (5)), E4–E7 (Zeile (6)).

1. *(entschieden: ja, PO 2026-12-08, Zeile #264 I0238 (1))* **„Zuletzt benutzt“ und der offene Strom**: nur das Öffnen zählt, der Herzschlag nicht? Empfehlung: **ja** (Frage 3 A); Folge: ein Key mit nur einem tagelang offenen Strom zeigt die Zeit des Öffnens.
2. *(entschieden: ja, PO 2026-12-08, Zeile #264 I0238 (2))* **Fenster bis zum nächsten Herzschlag**: darf ein widerrufener Key bis zu 20 s Weckrufe ohne Inhalt bekommen (Lesen ist sofort zu)? Empfehlung: **ja**, so liest es das Kriterium; Gegenvariante C (sofortiges Schließen über den Verteiler) wäre ein eigener Baustein.
3. *(entschieden: ja, PO 2026-12-08, Zeile #264 I0238 (3))* **Passwort neu gesetzt beendet den Key-Strom** (am nächsten Herzschlag, Wiederöffnen 403 `passwort.wechsel-erforderlich`), wie ADR-0045 es für jeden Ausweis verlangt? Empfehlung: **ja**.

## Quellen / Bezüge

`Dokumentation/Planung/kanbane.md` (I0238), `Dokumentation/Auftrag/kanbanE-auftrag.md` (Agenten, API-Keys), Vision Leitplanken 2, 6, 11, ADR-0007, ADR-0030, ADR-0042 (Zeile „Offenes Fenster“), ADR-0043, ADR-0045 (Frage 4), ADR-0046 (Entscheidung 5), ADR-0062 (Frage 4, E6), ADR-0063, ADR-0064 (Frage 5), `AI-Team/po-entscheidungen.md` (2026-12-08 #31 Fragen 3 und 4, #29 E6, #264 I0238 (1)–(6)), `Source/KanbanE.Web/Strom/EreignisstromEndpunkt.cs` (`PruefeHerzschlagAsync`, `SchreibeSchlussrahmenAsync`), `Source/KanbanE.BL/Benutzer/Sitzung.cs` (`PruefeOhneVermerkAsync`), `Source/KanbanE.BL/Benutzer/Keys/Schluesselaufloesung.cs`, `ApiKeyRepository.cs` (`LiesIdentitaet`), `Source/KanbanE.BL/Ereignisse/Stromplaetze.cs`, `Source/KanbanE.BL/Boards/Strom/BoardstromAbonnieren.cs`, Migration `0012_api_key.sql` (`UQ_ApiKey_KeyId`).
