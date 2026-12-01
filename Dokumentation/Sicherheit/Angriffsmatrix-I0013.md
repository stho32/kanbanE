# Angriffsmatrix I0013 — Ablageordner festlegen (Superadmin nennt einen Serverpfad, in den kanbanE danach schreibt)

**Karte**: #13 · **Anforderung**: [R00028](../../Anforderungen/R00028-ablageordner-festlegen.md) · **Grundlage**: [ADR-0036](../ADRs/0036-ablageordner-festlegen-in-der-datenbank-vermerkt-verweise-aufgeloest-schreibprobe-mit-loeschen-sperre-bis-zum-ordner-und-ein-spaeterer-wegfall-sperrt-nicht.md) (Folgeaufgaben), [A00086](../Architektur/A00086-ablageordner.md), A00022 (Sperre), ADR-0033 (Pfadvergleich `Ausgabeziel`), ADR-0017 (Protokoll), Artboard D0002 `#ablage-*`
**Stand**: `karte/13` @ `0c7b4e4` (vor dem Bau) · **Verfasst**: security-reviewer, Lauf 13-security-reviewer-1, 2026-12-01
**Zweck**: Abnahme für den Bau. Jede Zeile ist ein Test, den der entwickler zuerst baut. „je Variante“ heißt: die ganze Liste ist ein Testfall mit Aufzählung, nicht ein Beispiel. Maßstab „Zügig bauen“: **Muss** = Sicherheit oder Nutzer bedroht bzw. wörtliches Kriterium; **Sollte** hält nichts auf.

## Schutzziel

1. **kanbanE schreibt nie an einen geschützten Ort** — Wurzel, Zertifikats- und Log-Ordner (gleich oder darin), Vorfahren von Zertifikats-/Log-Ordner, Konfigurationsdatei und Programmordner, Systemordner —, auch nicht über `..`, Verweise (letzter **oder** mittlerer Pfadteil), Schreibweisen oder Plattform-Aliasse. Vermerkt wird genau der Pfad, der geprüft wurde.
2. **Nur der Superadmin, nur einmal, nur in seinem Schritt**: kein anderer Benutzer (auch nicht aus einer Bestandsdatenbank), keine fremde Seite, kein zweites Festlegen; nach dem Vermerk berührt der Endpunkt das Dateisystem nie wieder (kein dauerhaftes Orakel).
3. **Kein Betrieb ohne Ordner**: im Schritt `ablage` ist jeder andere Weg unter `/api/` zu.
4. **Nichts sickert durch**: Antwort ohne Betriebssystemtext und ohne getroffenen Ort; ungültiger Pfad nie im Protokoll; keine Probedatei bleibt, keine fremde Datei wird überschrieben.

## Akteure und Linien

| Kürzel | Wer |
|---|---|
| A0 | ohne Sitzung (kein, kaputtes, abgemeldetes Cookie) |
| A1 | `mi`, gewöhnlicher Benutzer — gibt es im Schritt `ablage` in jeder **Bestandsdatenbank** (Entwicklung, Demo: Superadmin und Team da, kein Ordner) |
| AS | Superadmin mit Cookie — gekaperte Sitzung oder Versehen; er darf festlegen, aber nie an einen geschützten Ort |
| X | fremde Seite im Browser des Superadmins (CSRF) |
| L | lokaler Benutzer am Server mit Schreibrecht in einem Ordner, den der Superadmin nennt (legt Verweise, Namen mit Steuerzeichen) |

**L1** Unit/Integration in-process (`Ablagepfad`, `GeschuetzteOrte` pur; `IAblagedateisystem` echt auf Wegwerf-Ordnern oder als Fake mit Zähler und Haken; `Ablageordner` gegen SQL Server). **L2** echtes Programm über den API-Treiber (Akzeptanz). **L3** Proxy: nicht abgedeckt (keiner im Projekt).

**Orte im Test**: `<k>` Ordner der Konfigurationsdatei, Zertifikatsordner `<k>/zertifikate`, Log-Ordner `<log>`, Programmordner `<p>` (`AppContext.BaseDirectory`), Wegwerf-Ordner `<w>`. **Markenwort** `Marke-Ablage-4711` im Pfad; Suche über Antwortkörper und jede Datei des Protokollordners, mit Positivkontrolle (gezielt gesetzte Marke wird gefunden). **Fake-Zähler**: jeder Aufruf von `IAblagedateisystem` wird gezählt — „FS 0“ heißt: kein Dateisystemzugriff.

## Spalte „heute“

Den Endpunkt gibt es nicht. „heute“ ist **aus dem Code begründet, nicht geprobt** (Auftrag: kein Build, keine Instanz): `Einrichtungssperre` kennt nur `offen`/`abgeschlossen` über `Einrichtung.ZustandAsync` — mit Superadmin ist jeder Weg offen; `POST /api/einrichtung/ablage` fällt auf `MapFallback("/api/{**rest}")` → 401 ohne Sitzung, sonst 404 `weg.unbekannt`. Vorhanden und wiederverwendbar: `Herkunftspruefung` (403 `herkunft.unzulaessig` vor der Anmeldepflicht), `Jsonanfrage` (16 KiB, 413/415, Surrogat → `null`), `Protokollzeilenformat` (eine JSON-Zeile je Ereignis, Steuerzeichen escaped), `Ausgabeziel.LoeseVerweiseAuf` (karte/5, ADR-0033: löst **jeden** Pfadteil auf, relative Ziele und `..` nach einem Verweis richtig, höchstens 40 Verweise, prüft beide Seiten aufgelöst). **fehlt** = keine Prüfung, kein Vermerk.

## Kontrollpaar (zuerst grün)

| # | Variante | Akteur | Gegeben → Aufruf | erwartet | Linie | heute |
|---|---|---|---|---|---|---|
| K1 | berechtigtes Festlegen | AS | Schritt `ablage`; `<w>/ablage` leer; `{"pfad":"<w>/ablage"}` | 200 `{"pfad":"<w>/ablage"}`; `einrichtung: "abgeschlossen"`; `GET /api/boards` 200; `<w>/ablage` leer | L2 | fehlt (404) |
| K2 | Grenze „ganzer Pfadteil“ und Verweis auf Erlaubtes | AS | (a) `<k>/zertifikate-alt`, `<k>/zertifikatex`, `<log>-alt` (vorhanden); (b) `<w>/link` → `<w>/ablage` | (a) angenommen (je Variante eigene Datenbank); (b) 200, vermerkt und zurückgemeldet `<w>/ablage` — beweist, dass die Verbotsproben nicht alles abweisen | L1, L2 (b) | fehlt |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert**: keine Zeile in `dbo.Ablage`, `einrichtung` bleibt `"ablage"`, Inhalt von `<w>` und des Zielorts unverändert.

## A — Zugriff und Einmaligkeit

| # | Variante | Akteur | Gegeben → Aufruf | erwartet (danach) | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| A1 | ohne Sitzung | A0 | Schritt `ablage`; kein Cookie, kaputtes Cookie, abgemeldete Sitzung | 401 `anmeldung.erforderlich`; FS 0 | L2 | Muss | 401 über Fallback — Regression |
| A2 | **Bestandsbenutzer** im Schritt `ablage` | A1 | Bestandsdatenbank: Superadmin und `mi` da, kein Ordner; `mi` meldet sich an (`POST /api/sitzung` ist frei) und legt `<w>/ablage` fest | 403 `recht.fehlt`; FS 0; danach legt AS `<w>/anders` fest → 200 (nicht `bereits-festgelegt`) | L2 | Muss — sonst bestimmt das erste Teammitglied nach dem Ausrollen den Ordner | fehlt |
| A3 | fremde Seite | X | Cookie von AS, `Origin: https://boese.example`; ohne `Origin` mit `Sec-Fetch-Site: cross-site`; `Content-Type: text/plain` | 403 `herkunft.unzulaessig` bzw. 415; FS 0 | L2 | Muss | trägt (`Herkunftspruefung`, `Jsonanfrage`) — Regression |
| A4 | falscher Schritt, **kein Orakel danach** | AS, A1 | (a) leere Datenbank; (b) eingerichtete Instanz; je Variante `pfad` = vorhandener Ordner, fehlender Ort, Datei, `<k>/zertifikate`, `relativ` | (a) 409 `einrichtung.offen`; (b) AS 409 `ablage.bereits-festgelegt`, `mi` 403 `recht.fehlt` — **je Variante derselbe Körper**, FS 0, vermerkt bleibt der erste Ordner | L1 (FS 0), L2 | Muss | (a) trägt (Sperre); (b) fehlt |
| A5 | zwei Festlegungen zugleich | AS | Haken zwischen Probe und `INSERT`: dort zweites Festlegen mit `<w>/b` zu Ende fahren | genau eine Zeile, genau eine 200; die andere 409 `ablage.bereits-festgelegt`; Fehler 2627 wird kein 500; `THROW` nach dem `INSERT` → keine Zeile | L1 (Haken, nicht Threads) | Muss (= Kriterium) | fehlt |
| A6 | Massenzuweisung | AS | `{"pfad":"<w>/ablage","festgelegtVonBenutzerId":2,"id":2,"benutzer":"mi"}` | 200; `FestgelegtVonBenutzerId` = Id des Superadmins aus der Sitzung, `Id = 1` | L1 | Sollte | fehlt |

## B — Pfad gegen geschützte Orte (Klasse: anderer Name, gleicher Ort)

| # | Variante | Akteur | `pfad` (je Variante eine Probe) | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| B1 | lexikalisch, **je geschütztem Ort** | AS | je Ort `<k>/zertifikate`, `<k>/zertifikate/unter`, `<log>`, `<log>/x`, `<k>`, `<p>`, jeder Vorfahre davon bis `/`, `/etc`, `/etc/kanbane`, `/proc/self`, `/usr/local`, `/run`, `/dev/shm` — jeweils auch mit `/` am Ende, `//` doppelt, `/./`, `<k>/x/../zertifikate`, `<k>/zertifikate/unter/..` | 400 `ablage.nicht-erlaubt` — **auch wenn der Ort nicht existiert** (Prüfung vor dem Dateisystem); Körper genau `{"fehler":"ablage.nicht-erlaubt"}` | L1 (Unit `GeschuetzteOrte` alle), L2 (Zertifikatsordner, `..`-Form) | Muss (= Kriterium 3) | fehlt |
| B2 | Verweis im **letzten** Pfadteil | AS, L | `<w>/l1` → `<k>/zertifikate` (absolut); `<w>/l2` → `../k/zertifikate` (relativ); Kette `<w>/l3` → `<w>/l4` → `<k>/zertifikate`; `<w>/l5` → `<k>` (Vorfahre); `<w>/l6` → `/` | 400 `ablage.nicht-erlaubt`; Ziel unverändert, keine Probedatei dort | L1 (echte Verweise), L2 (`l1`) | Muss (= US-3) | fehlt; `Ausgabeziel` als Muster |
| B3 | Verweis in einem **mittleren** Pfadteil | AS, L | `<w>/lk` → `<k>`: `pfad` = `<w>/lk/zertifikate`, `<w>/lk/zertifikate/unter`; `<w>/lk/x/../zertifikate` mit `x` als Verweis auf `<k>/y` | 400 `ablage.nicht-erlaubt` — Auflösung **jedes** Teils, nicht nur des letzten (`ResolveLinkTarget` auf den ganzen Pfad findet hier nichts); vermerkt würde sonst ein Pfad, der in `zertifikate` endet | L1 | Muss | fehlt; `Ausgabeziel.LoeseVerweiseAuf` trägt die Klasse |
| B4 | geschützter Ort selbst hinter Verweis | AS | Konfiguration über `<w>/sym/kanbane.json` mit `<w>/sym` → `<w>/echt` gestartet; `pfad` = `<w>/echt/zertifikate` | 400 `ablage.nicht-erlaubt` (geschützte Orte ebenfalls aufgelöst verglichen) | L1 | Muss | fehlt |
| B5 | Schleife und Überlänge der Kette | AS, L | `<w>/a` → `<w>/b` → `<w>/a`; Selbstverweis; Kette aus 41 Verweisen | 400 `ablage.pfad-ungueltig`, Antwort ohne Hängen, gezählte Auflösungsschritte ≤ 40 (keine Rekursion ohne Grenze — ein Stapelüberlauf beendet den ganzen Prozess) | L1 | Muss | fehlt |
| B6 | Zeichen und Form, **vor jedem Dateisystemzugriff** | AS | `""`, `" <w>/ablage"`, `"<w>/ablage "`, `relativ/x`, `~/x`, `./x`; `M` mit `\n`, `\r`, `\t`, `\0`, U+001B, U+202E, U+200B, U+FEFF, U+2028, U+2029 an Anfang, Mitte, Ende; 1000 Zeichen (vorhandener Ordner → angenommen) und 1001; `"\ud83d"` (Surrogat); `pfad` als Zahl, Array, `null`, fehlend | 400 `ablage.pfad-ungueltig` (Surrogat, Typfehler: `anfrage.ungueltig`); FS 0; Protokollzeile `einrichtung.abgewiesen grund=ablage-pfad-ungueltig` **ohne** Feld `ordner` und ohne Marke | L1 (Unit `Ablagepfad`), L2 (Marke mit `\n` und U+202E) | Muss (= NFA „nie im Protokoll“) | fehlt |
| B7 | Steuerzeichen erst **im aufgelösten** Pfad | L | `<w>/link` (sauber) → Ordner `<w>/Marke\nfalsch` bzw. mit U+202E im Namen | 400 `ablage.pfad-ungueltig` (Zeichenregel auch auf den aufgelösten Pfad) — mindestens: Protokollzeile bleibt eine gültige JSON-Zeile, Oberfläche zeigt per `textContent` | L1 | Sollte (E3) | Protokoll trägt (JSON-Zeile) |

## W — Windows (Auslieferung `win-x64` in `release.yml`)

Die Regeln laufen als reine Funktion mit Windows-Schalter, damit die Unit-Tests auch unter Linux laufen; die Dateisystem-Zeilen nur auf einem Windows-Läufer.

| # | Variante | `pfad` | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|
| W1 | Geräte-, Strom- und Halbpfade | `\\.\C:\x`, `\\?\C:\x`, `\??\C:\x`, `\\.\GLOBALROOT\…`, `//?/C:/x`, `C:x` (laufwerksrelativ), `\x` (ohne Laufwerk), `C:\k\zertifikate::$INDEX_ALLOCATION`, `C:\k\zertifikate:strom`, `C:\ablage\NUL` | 400 `ablage.pfad-ungueltig` — `:` nur an Stelle 2 hinter dem Laufwerksbuchstaben; `IsPathFullyQualified`, nicht `IsPathRooted` | L1 (pur, Windows-Schalter) | Muss | fehlt |
| W2 | Schreibweise | `C:\K\ZERTIFIKATE`, `c:\k\zertifikate`, `C:\k\zertifikate.`, `C:\k\zertifikate ` (Punkt/Leerzeichen am Ende), `C:/k/zertifikate`, `%SystemRoot%` und `%ProgramFiles%` in Groß/Klein | 400 `ablage.nicht-erlaubt` (Vergleich `OrdinalIgnoreCase`, Punkt/Leerzeichen am Ende wie Windows abgeschnitten oder abgewiesen) | L1 (pur, Windows-Schalter) | Muss | fehlt |
| W3 | Aliasse des Dateisystems | 8.3-Kurzname `C:\k\ZERTIF~1`, Junction `C:\w\j` → `C:\k`, `\\localhost\C$\k\zertifikate`, `\\127.0.0.1\…` | 400 `ablage.nicht-erlaubt` | L1 nur auf Windows-Läufer | Sollte (E1) | fehlt |

## D — Schreibprobe

| # | Variante | Akteur | Gegeben → Ablauf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| D1 | keine fremde Datei überschrieben | AS, L | Fake liefert den Probenamen vorher; dort liegt (a) eine Datei `Marke`, (b) ein Verweis auf `<k>/zertifikate/ca.key` (auch hängend) | Probe scheitert → `ablage.nicht-schreibbar`; Datei bzw. Verweisziel Byte für Byte gleich (`CreateNew`, folgt keinem Verweis); echter Name aus `RandomNumberGenerator`, ≥ 128 Bit | L1 | Muss | fehlt; `CreateNew` als Muster in `Stammzertifikatdatei` |
| D2 | keine Probedatei bleibt | AS | je Ausgang: Erfolg, Lesen liefert andere Bytes, Löschen scheitert, Schreiben scheitert, Zeitgrenze | Liste von `<w>/ablage` vor = nach (Erfolg und jeder Abbruch, Kriterium 1); scheitert nur das Löschen: `ablage.nicht-schreibbar` und eine Warnung `ablage.probe-rest` mit Ordner und Name | L1 | Muss (Erfolg = Kriterium), Sollte (Abbruchpfade) | fehlt |
| D3 | hängendes Dateisystem | AS | Fake blockiert (a) beim Anlegen/Schreiben/Lesen/Löschen, (b) schon bei „vorhanden?“ und beim Auflösen; gestellte Uhr | (a) 400 `ablage.nicht-schreibbar` nach 10 s gestellter Zeit (Kriterium); (b) ebenso; solange eine Probe hängt, startet ein zweiter Aufruf **keine** zweite blockierende Operation (Zähler offener Operationen ≤ 1), `GET /api/wer` antwortet | L1 | Muss (a), Sollte (b, Zähler) | fehlt |
| D4 | Text des Betriebssystems | AS | Fake wirft `IOException("Marke …/zertifikate")`, `UnauthorizedAccessException`, `PathTooLongException` an jeder Stufe | Körper genau `{"fehler":"ablage.<code>"}`, Marke weder in Antwort noch Protokoll (Ausnahme nur als Typ); kein 500 | L1, L2 (eine Variante) | Muss (= NFA) | trägt für das Protokoll (`Protokollzeilenformat` schreibt nur den Typ) |

## E — Sperre im Schritt `ablage`

| # | Variante | Akteur | Gegeben → Aufruf | erwartet | Linie | Muss/Sollte | heute |
|---|---|---|---|---|---|---|---|
| E1 | Abtastung aller Wege | AS, A1 | Schritt `ablage`, Cookie; alle registrierten Wege außer `POST/DELETE /api/sitzung`, `GET /api/wer`, `GET /api/instanz`, API-Beschreibung, `POST /api/einrichtung/ablage`; dazu `GET /API/boards`, `GET /api/boards/`, `HEAD /api/boards`, `GET /api/instanz/../boards`, `GET //api/boards`, `PUT /api/einrichtung/ablage`, `POST /api/einrichtung/superadmin` | je Weg 409 `{"fehler":"einrichtung.ablage-fehlt"}` (Superadmin-Endpunkt: 409 `einrichtung.abgeschlossen`); `GET //api/boards` nie 200 mit Daten; Positivkontrolle: Abtastung lief über ≥ 3 Wege; nach Neustart gleich | L2 | Muss (= Kriterium 5) | fehlt — mit Superadmin ist heute jeder Weg offen |

## Entscheidungen (offen, mit Empfehlung) — an den architekt

- **E1 — Windows-Aliasse (W3)**: **Empfehlung: unter Windows Kandidat und geschützte Orte über den endgültigen Pfad des geöffneten Ordners vergleichen** (`GetFinalPathNameByHandle`: löst Junction, Verweis, 8.3-Kurzname und Schreibweise auf); UNC auf den eigenen Rechner (Admin-Freigabe) bleibt Sollte, weil sie Administratorrechte des Prozesses voraussetzt (LIESMICH: nie so betreiben). Test nur auf einem Windows-Läufer; ohne ihn bleibt W3 offen und ist in der Karte zu nennen.
- **E2 — Ordner, die von selbst leer werden**: **Empfehlung: `/tmp` und `/var/tmp` (Windows: `%TEMP%`, `%SystemRoot%\Temp`) in die Liste der Systemordner** (`/dev/shm` ist über `/dev` schon drin). Sonst verliert das Team Anhänge beim Neustart oder durch das Aufräumen des Systems, und jeder lokale Benutzer kann dort mitschreiben. Sollte. Folge beim Bau: die Wegwerf-Ordner der Tests (heute meist unter `Path.GetTempPath()`) müssen dann außerhalb dieser Orte liegen — die zentrale Hilfe „eine eingerichtete Instanz“ legt sie fest; ist das zu teuer, entfällt E2 für diese Karte.
- **E3 — Zeichenregeln auf den aufgelösten Pfad (B7)**: **Empfehlung: ja**, dieselbe `Ablagepfad`-Prüfung nach dem Auflösen noch einmal — der Wert wird vermerkt, protokolliert, in der Oberfläche gezeigt und von I0009/I0027 weitergereicht; die Regel kostet eine Zeile.
- **Bauhinweis (keine Frage)**: Verweisauflösung nicht neu erfinden — `Ausgabeziel.LoeseVerweiseAuf` (karte/5) trägt B2–B5 schon; in eine gemeinsame Operation ziehen statt kopieren.

## Nicht abgedeckt

- **Bind-Mounts, Rechte des Prozesses**: ein Mount des Zertifikatsordners an anderer Stelle braucht Wurzelrechte; die Verbotsliste ersetzt keine Betriebssystemrechte (ADR-0036, LIESMICH I0011: nie mit Wurzelrechten).
- **Verweis nach dem Vermerk umgebogen** (Prüfung ↔ Nutzung): braucht Schreibrecht im Baum über dem Ordner; Pflicht für I0107: Dateinamen nur vom Server, `CreateNew`, keinem Verweis im Ordner folgen.
- **I0027 Ablage überblicken**: darf nur Dateien zeigen und ausliefern, die kanbanE selbst angelegt hat — nicht hier prüfbar, gehört in dessen Matrix.
- **Orakel der Fehlercodes für den Superadmin im Schritt `ablage`**: gewollt (ADR-0036), jeder Versuch steht im Protokoll; nach dem Vermerk geschlossen (A4).
- **Protokollflut durch den Superadmin**: eine Zeile ≤ 300 Zeichen je Versuch, Körper ≤ 16 KiB; kein Rechtegewinn.
- **API-Keys**: gibt es noch nicht (I0028); sobald es sie gibt, bekommt ein Key hier 403 `recht.fehlt`.
- **L3 Proxy**: keiner im Projekt.

## Quellen

ADR-0036, R00028, A00086, A00022; Code auf `karte/13` @ `0c7b4e4`: `Source/KanbanE.Web/Einrichtung/Einrichtungssperre.cs`, `Einrichtungsendpunkt.cs`, `Source/KanbanE.Web/Anmeldung/Anmeldepflicht.cs`, `Herkunftspruefung.cs`, `Source/KanbanE.BL/Benutzer/Herkunft/Herkunftsregel.cs`, `Source/KanbanE.Web/Jsonanfrage.cs`, `Source/KanbanE.Web/Start/Webanwendung.cs` (Reihenfolge Sperre → Herkunft → Anmeldepflicht, Fallback), `Source/KanbanE.BL/Protokoll/Protokollzeilenformat.cs`, `Source/KanbanE.BL/Zertifikate/Ausgabeziel.cs`, `Zertifikatsablage.cs`, `Stammzertifikatdatei.cs`, `.github/workflows/release.yml` (win-x64). OWASP ASVS 4.0.3 V12.3 (File Execution / Path Traversal), V4.1/V4.2 (Access Control, CSRF), V7.1 (Log Content); CWE-22, CWE-59 (Link Following), CWE-367 (TOCTOU).
