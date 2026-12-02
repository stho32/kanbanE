# ADR-0036: Ablageordner festlegen — in der Datenbank vermerkt, Verweise aufgelöst, Schreibprobe mit Lesen und Löschen, Sperre bis zum Ordner, ein späterer Wegfall sperrt nicht

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber, Karte #13)
**Kontext-Anforderung**: — (WBS I0013; Auftrag „Ablageordner“ und „Einrichten → Erster Start“; Vision Leitplanken 2, 11; Fragen an den PO unten mit Empfehlung)
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; Verweis- und Rechteproben laufen als Integrationstests auf Wegwerf-Ordnern)
**Ergänzt durch**: [ADR-0047](0047-ablageordner-aendern-neue-ablage-im-neuen-ordner-jede-datei-verweist-ueber-den-schluessel-auf-ihren-ordner-kein-umzug-durch-kanbane-nur-superadmin-mit-sitzung.md) (2026-12-02: Ändern, mehrere Zeilen in `dbo.Ablage`; „einmalig“ gilt nur noch für das Festlegen im Einrichtungsschritt)
**Ergänzt**: ADR-0004 (Schlüssel `ablage` entfällt, Startprüfung wird Meldung), ADR-0010 (Einrichtungszustand), ADR-0017 (Protokollzeilen), ADR-0033 (Pfadvergleich gegen den Zertifikatsordner)

## Kontext

Der Auftrag: „In der Datenbank ist ein lokaler Ordner vermerkt, in dem kanbanE Anhänge ablegt … Den Ablageordner legt der Superadmin fest … Danach fragt es nach dem Ablageordner“; Fertig-Kriterium von I0013: Hat der Superadmin sein Passwort gesetzt und ist kein Ordner vermerkt, dann vermerkt ein Pfad, in den kanbanE schreiben kann, den Ordner, und der normale Betrieb beginnt; ein Pfad ohne Schreibrecht wird mit Grund abgewiesen, die Frage bleibt stehen.

Der Schritt öffnet eine **Zugriffsgrenze nach innen**: ein Superadmin-Aufruf nennt einen Serverpfad, in den das Programm später schreibt (Anhänge, Transkripte). Ein Fehlschnitt macht aus dem Programm ein Werkzeug, das in `zertifikate/`, in den Log-Ordner oder in einen Systemordner schreibt, oder das eine Sicherung („Datenbank und Ablageordner“) mit dem CA-Schlüssel füllt. Dazu kommt ein Schnitt im Zustandsautomaten der Einrichtung: bisher heißt „abgeschlossen“ nur „Superadmin vorhanden“ (ADR-0010).

Bestand, auf dem die Entscheidung steht: `Einrichtung.Zustand()` (Topic `Benutzer`) und die `Einrichtungssperre` im Host (A00022), `GET /api/instanz` mit Feld `einrichtung` (`offen`/`abgeschlossen`, A00016), Zertifikatsordner mit Pfadvergleich (ADR-0033), Protokollzeilen `einrichtung.*` (ADR-0017), Artboard D0002 mit gezeichnetem, inaktivem Schritt 2. Der Bindungstyp `Konfiguration` im Code hat **keinen** Schlüssel `ablage` — ADR-0004 nennt ihn nur als Vorgabe.

## Optionen

### Frage 1 — wo wird der Ablageordner vermerkt?

**A: In der Datenbank, eine Zeile in `dbo.Ablage`. Gewählt.**
- Stärke: Auftrag und Fertig-Kriterium („in der Datenbank ist … vermerkt“, „kein Ablageordner ist vermerkt“); der Vermerk reist mit der Datenbank (Sicherung, Wiederherstellung, zweiter Rechner), die Datenhoheit liegt bei einem Topic; „vermerkt oder nicht“ ist eine Tatsache, die der Zustandsautomat lesen kann.
- Schwäche: Wird die Datenbank auf einen anderen Rechner gespielt, zeigt der Vermerk auf einen Pfad, den es dort nicht gibt (siehe Wegfall, Frage 5).

**B: In der Konfigurationsdatei (`ablage`).** Stärke: der Betreiber setzt ihn von Hand, kein Browser-Schritt. Schwäche: widerspricht dem Auftrag („legt der Superadmin fest“), die Sicherung „Datenbank und Ablageordner zusammen“ verlöre die Zuordnung, und der Superadmin hätte nichts zu fragen. Verworfen.

**C: Konfiguration als Vorgabe, die die Einrichtung übernimmt** (ADR-0004 nennt „Vorgabe“). Stärke: Tests und Demo ohne Browser-Schritt. Schwäche: ein zweiter Weg zum gleichen Vermerk, den das Fertig-Kriterium nicht kennt, ohne Prüfung durch den Superadmin; ein Pfad aus der Datei würde unbesehen übernommen. Verworfen; der Schlüssel `ablage` wird **nicht gebaut** (Testläufe setzen den Ordner über den Endpunkt, ein Hilfsbaustein der Testsprache übernimmt das, siehe Konsequenzen).

### Frage 2 — was geschieht zwischen Superadmin und Ablageordner?

**A: Sperre bis zum Ordner (strikt). Gewählt.** Der Zustand der Einrichtung hat drei Schritte: Superadmin (`offen`), Ablageordner (`ablage`), fertig (`abgeschlossen`). Im Schritt `ablage` bleibt die Sperre bis auf die Wege der Anmeldung und den neuen Endpunkt zu; alles andere unter `/api/` antwortet 409 `einrichtung.ablage-fehlt`.
- Stärke: „der normale Betrieb beginnt“ (Kriterium) ist eine prüfbare Tatsache; jeder spätere Baustein (I0027, I0107, Anhänge) darf annehmen, dass ein Ordner vermerkt ist, und braucht keinen Fall „nie festgelegt“.
- Schwäche: jede Instanz mit Superadmin, aber ohne Ordner (alle Entwicklungs- und Demo-Datenbanken heute, jeder Testlauf) steht nach dem Ausrollen im Schritt `ablage`; **alle Akzeptanztests, die einen Superadmin anlegen, brauchen den zweiten Schritt** (zentrale Hilfe in der Testsprache), und `einrichtung` heißt nach dem Passwort nicht mehr `abgeschlossen`.

**B: Weich — Betrieb ab dem Superadmin, nur Wege mit Dateien antworten 409 `ablage.fehlt`.** Stärke: kein Umbau der Tests, keine Sperre im Weg. Schwäche: der Satz „der normale Betrieb beginnt“ aus dem Kriterium wird falsch; jede Dateiaufgabe braucht den Fall „nie festgelegt“; ein Superadmin kann die Frage dauerhaft überspringen (Leitplanke 11 verlangt einen eindeutigen Zustand). Verworfen.

**C: Passwort und Ordner in einer Anfrage** (ein Formular, ein Schritt, kein Zwischenzustand). Stärke: kein neuer Zustand, kein Umbau. Schwäche: I0012 ist gebaut und trennt beide; ein ungültiger Pfad würde das Setzen des Passworts verhindern (das Kriterium nennt als Voraussetzung ein bereits gesetztes Passwort); das Artboard D0002 zeichnet zwei Schritte. Verworfen.

### Frage 3 — was geschieht mit Verweisen (Symlinks, Verbindungen) im Pfad?

**A: Auflösen, den aufgelösten Pfad prüfen und vermerken. Gewählt.** Die Verbotsregeln (Frage 4) laufen gegen den **echten** Ort; gespeichert und zurückgemeldet wird er, nicht die Eingabe.
- Stärke: ein Verweis `ablage -> zertifikate/` wird als der erkannt, der er ist; der Vermerk bleibt stabil, auch wenn der Verweis später umgebogen wird; übliche Aufbauten (`/home` → Datenplatte, `/var/lib/kanbane` → Mount) bleiben möglich.
- Schwäche: wer den Verweis später auf einen anderen Ort umbiegt, hat Zugang zum Server und die Prüfung ist umgangen (Wettlauf zwischen Prüfung und Nutzung, Inkauf; der Prozess läuft mit den Rechten seines Betriebssystem-Benutzers, siehe Konsequenzen).

**B: Jeden Verweis im Pfad abweisen.** Stärke: einfachste Regel. Schwäche: sperrt übliche Aufbauten (Datenplatte unter `/home`, Mount über Verweis) aus; Betreiber wüssten keinen Grund. Verworfen.

**C: Nur normalisieren (`..`, `.`), Verweise ungeprüft lassen.** Stärke: keine Dateizugriffe in der Pfadregel. Schwäche: ein Verweis auf `zertifikate/` oder `/etc` besteht jede Pfadprüfung. Verworfen.

### Frage 4 — verbotene Ziele

Der aufgelöste Pfad (und die ebenso aufgelösten geschützten Orte) wird verglichen; Ausgang `ablage.nicht-erlaubt`:

1. **Wurzel** des Dateisystems (`/`, `C:\`).
2. **Zertifikatsordner** und **Log-Ordner** (gleich oder darin) — dort liegen `ca.key`/`server.key` bzw. die Protokolle (Vision: Protokolle „nicht im Ablageordner“).
3. **Vorfahren** von Zertifikatsordner, Log-Ordner, **Konfigurationsdatei** und Programmordner (gleich oder enthaltend) — ein Ablageordner, der sie enthält, ließe die Sicherung „Datenbank und Ablageordner“ den CA-Schlüssel und die Datenbank-Zugangsdaten tragen.
4. **Systemordner** (feste Liste, Linux: `/etc /proc /sys /dev /boot /bin /sbin /lib /lib64 /usr /run`; Windows: `%SystemRoot%`, `%ProgramFiles%`, `%ProgramFiles(x86)%`) — gleich oder darin.

Stärke: kleine, prüfbare Regelmenge, die genau die Orte schützt, an denen kanbanE selbst Geheimnisse hält. Schwäche: eine Liste fester Ordner ist kein Ersatz für Betriebssystemrechte — die Wirkung des Prozesses endet an seinem Benutzer; die Liste fängt Versehen und eine gekaperte Superadmin-Sitzung, nicht einen Prozess mit Wurzelrechten. Die Antwort nennt nur den Code, nie, **welcher** geschützte Ort getroffen wurde.

### Frage 5 — was geschieht, wenn der Ordner später fehlt?

**A: Betrieb läuft weiter, der Zustand der Einrichtung bleibt `abgeschlossen`; Gesundheit und Dateizugriffe melden den Mangel. Gewählt.** Der Einrichtungsschritt hängt am **Vermerk**, nie an der Erreichbarkeit: `Ablage vermerkt` ist einmal wahr und bleibt es (wie das gemerkte `Abgeschlossen` des Superadmins). I0009 meldet den Zustand in `GET /api/instanz` (Feld des Ordners heißt dort `ablageordner`, nicht `einrichtung`); Zugriffe auf Dateien antworten später mit eigenem Code (503 `ablage.nicht-erreichbar`, I0107 ff.); jeder Eintrag zeigt „fehlt“ statt zu verschwinden (Auftrag). Die Startprüfung „Ablageordner beschreibbar → Exit 2“ aus ADR-0004 **entfällt**: die Datenbank wird vor dem Server nicht gelesen, und ein Start, der wegen eines fehlenden Anhangsordners verweigert, sperrt das ganze Team aus.
- Stärke: ein ausgehängter Datenträger legt Boards, Anmeldung und Historie nicht lahm; der Mangel ist sichtbar (I0009, Protokoll) statt ein Neustart-Hindernis.
- Schwäche: ein Anhang kann beim ersten Zugriff fehlschlagen, statt dass der Start es vorher gemeldet hätte.

**B: Wegfall sperrt wieder in den Schritt `ablage`.** Schwäche: ein Hänger des Datenträgers schaltet die Instanz auf „Einrichtung“ zurück; ein zweiter Superadmin-Aufruf könnte den Ordner ersetzen und damit alle Einträge ins Leere zeigen lassen. Verworfen.

**C: Start verweigern (Exit 2, wie ADR-0004).** Schwäche: siehe oben, plus eine Abhängigkeit des Starts von der Datenbank vor der Migration. Verworfen.

### Frage 6 — Prüfung des Schreibrechts

**A: Probe — eine Datei mit nicht erratbarem Namen anlegen (`CreateNew`), schreiben, zurücklesen, löschen. Gewählt.** Stärke: prüft genau, was die späteren Anhänge brauchen (anlegen, schreiben, lesen, löschen), und fängt Eigenheiten, die Rechtebits nicht zeigen (ACL, schreibgeschützter Mount, volle Platte, Kontingent, SELinux); `CreateNew` überschreibt nie fremde Dateien. Schwäche: die Probe schreibt einmal auf die Platte; bei einem hängenden Netzlaufwerk blockiert sie (Zeitgrenze 10 s → `ablage.nicht-schreibbar`).
**B: Nur Rechte lesen (`access()`, Attribute).** Schwäche: sagt nichts über Mounts, ACL, Kontingent; Windows kennt kein Modusbit. Verworfen.
**C: Schreiben ohne Löschen.** Schwäche: ein Ordner, in dem nur angelegt, aber nicht gelöscht werden darf, besteht und macht später „Anhang entfernen“ unmöglich. Verworfen.

Die Probe ist **eine** Operation, `Ablagepruefung`, die I0009 wiederverwendet (dort höchstens die Erreichbarkeitsstufe ohne Schreiben, die Schreibstufe nur gemerkt alle 60 s; die Wahl trifft I0009).

### Entschieden ohne echte Wahl

- **Der Ordner muss vorhanden sein.** kanbanE legt ihn nicht an (`ablage.nicht-vorhanden`): ein Tippfehler legte sonst einen Baum im falschen Ort an, und ein Superadmin-Aufruf wäre ein `mkdir -p` auf dem Server. Der Betreiber legt ihn an (LIESMICH, I0011). (Frage an den PO unten.)
- **Ein nicht leerer Ordner ist erlaubt** — bei einer Wiederherstellung enthält er bereits Dateien.
- **Einmalig**: ein zweites Festlegen antwortet 409 `ablage.bereits-festgelegt`; ein Ändern gibt es nicht (siehe PO-Frage).
- **Recht**: nur Superadmin mit **Cookie-Sitzung** (kein Key, wie ADR-0018): `Instanzrecht.DarfAblageFestlegen` (rein, `IstSuperadmin`) im Topic `Benutzer`; 401 ohne Sitzung, 403 `recht.fehlt` sonst.
- **Datenhoheit**: neues Topic `Ablage` in `KanbanE.BL` besitzt `dbo.Ablage`; kein anderes Topic schreibt dort, `Instanz` liest über den Einstieg des Topics.
- **Keine Historienzeile** (`Ereignisse`): die Einrichtung schreibt auch für den Superadmin keine; Nachweis ist die Zeile des Protokolls und `FestgelegtAm`/`FestgelegtVonBenutzerId` in `dbo.Ablage`. Die Historie der Instanz-Vorgaben gehört zu D0004.
- **Name im Antwortfeld**: `einrichtung` in `GET /api/instanz` kennt `offen` (kein Superadmin, unverändert), `ablage` (Superadmin da, kein Ordner), `abgeschlossen` (beides).

## Entscheidung

**Gewählt: 1 A (Datenbank), 2 A (Sperre bis zum Ordner), 3 A (Verweise auflösen), 4 (Wurzel, Zertifikat-, Log-, Konfigurations-, Programm-Vorfahren, Systemordner), 5 A (Wegfall sperrt nicht), 6 A (Schreib-, Lese-, Löschprobe), vorhandener Ordner, einmalig, nur Superadmin per Cookie.**

### Form der Schnittstelle

`POST /api/einrichtung/ablage` mit `{ "pfad": "<absoluter Pfad auf dem Server>" }`, `Content-Type: application/json`.

| Antwort | wann |
|---|---|
| 200 `{ "pfad": "<aufgelöster Pfad>" }` | vermerkt; der Zustand ist `abgeschlossen`; kein neues Cookie |
| 400 `anfrage.ungueltig` | Körper kein Objekt oder `pfad` fehlt / kein Text |
| 400 `ablage.pfad-ungueltig` | leer, über 1000 UTF-16-Einheiten, Rand mit Leerraum, Zeichen der Kategorien Cc, Cf, Zl, Zp oder unpaariges Surrogat, nicht absolut (auch `~`), Windows-Gerätepfad (`\\.\`, `\\?\`), zu tiefe oder kreisende Verweiskette |
| 400 `ablage.nicht-vorhanden` | Ort fehlt |
| 400 `ablage.kein-ordner` | Ort ist eine Datei |
| 400 `ablage.nicht-erlaubt` | Frage 4 |
| 400 `ablage.nicht-schreibbar` | die Probe scheitert (anlegen, schreiben, lesen oder löschen) oder braucht über 10 s |
| 401 `anmeldung.erforderlich` / 403 `recht.fehlt` | keine Sitzung / kein Superadmin oder Key; 403 auch bei fremdem `Origin` (A00027) |
| 409 `einrichtung.offen` | Schritt Superadmin noch offen (Sperre) |
| 409 `ablage.bereits-festgelegt` | Ordner schon vermerkt (auch der unterlegene Wettlauf) |
| 413 `anfrage.zu-gross` / 415 `anfrage.kein-json` | wie `POST /api/einrichtung/superadmin` |

Die Antwort nennt **nie** den Ausnahmetext des Betriebssystems, nie, welcher geschützte Ort getroffen wurde, nie einen Pfad außer dem aufgelösten bei Erfolg. Die Codes sind Absicht verschieden (der Superadmin muss wissen, was er beheben kann); sie sind ein Orakel nur für die Sitzung des Superadmins, und die Versuche stehen im Protokoll.

### Ablauf (Interactor `Ablageordner.FestlegenAsync`)

1. Recht prüfen (`Instanzrecht.DarfAblageFestlegen`); danach die Reihenfolge **billig vor teuer**: Zeichenregeln und Länge (pur) → absolut? → `Path.GetFullPath` (Normalisierung `.`/`..`/doppelte Trenner, Schlusstrenner weg; Vergleich mit `OrdinalIgnoreCase` unter Windows, sonst `Ordinal`) → verbotene Ziele gegen den normalisierten Pfad (Wurzel, Zertifikat, Log, Vorfahren, Systemordner; auch für noch nicht vorhandene Orte) → **Dateisystem**: Ort vorhanden und Ordner → Verweise auflösen → verbotene Ziele **noch einmal** gegen den aufgelösten Pfad → Probe → Vermerk.
2. **Vermerk**: `INSERT dbo.Ablage (Id = 1, Pfad, FestgelegtAm, FestgelegtVonBenutzerId)`; verletzt der Primärschlüssel (Fehler 2627), antwortet das Ergebnis `Abgeschlossen` (Wettlauf — das Muster von `LegeSuperadminMitSitzungAn`). Probe vor Vermerk, nicht innerhalb der Transaktion (kein Dateizugriff unter Sperre).
3. **Serialisiert** durch eine Sperre im Interactor (höchstens ein Festlegen zugleich im Prozess; eine Instanz je Datenbank, Leitplanke 2).
4. **Zustand**: `Einrichtungsstand` im Topic `Instanz` (liest den Einstieg von `Benutzer` und `Ablage`; Ergebnis `Superadmin | Ablage | Abgeschlossen`, ein positives Ergebnis wird gemerkt). Die Einrichtungssperre fragt ihn statt `Einrichtung.Zustand()`; `Einrichtung.Zustand()` bleibt unverändert (es meint den Superadmin, `einrichtung.offen`/`einrichtung.abgeschlossen` des Superadmin-Endpunkts bleiben).
5. **Sperre je Schritt** (Host, A00022): Schritt `offen` wie bisher. Schritt `ablage` lässt zusätzlich frei: `POST /api/sitzung`, `DELETE /api/sitzung`, `GET /api/wer`, `POST /api/einrichtung/ablage` (Anmeldepflicht und Rechte gelten wie sonst); alles andere unter `/api/` → 409 `einrichtung.ablage-fehlt`. Schritt `abgeschlossen`: keine Sperre; `POST /api/einrichtung/ablage` → 409 `ablage.bereits-festgelegt`.

### Datenmodell

Migration `NNNN_ablage.sql` (Nummer: nächste freie auf dem Stand des Baus; `0008` ist an #10 vergeben, ein späterer Merge nummeriert um):

```sql
CREATE TABLE dbo.Ablage
(
    Id                     TINYINT         NOT NULL,
    Pfad                   NVARCHAR(1000)  NOT NULL,
    FestgelegtAm           DATETIMEOFFSET  NOT NULL,
    FestgelegtVonBenutzerId INT            NOT NULL,
    CONSTRAINT PK_Ablage PRIMARY KEY (Id),
    CONSTRAINT CK_Ablage_EineZeile CHECK (Id = 1),
    CONSTRAINT FK_Ablage_Benutzer FOREIGN KEY (FestgelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id)
);
```

„Höchstens eine Zeile“ erzwingt die Datenbank (Primärschlüssel und Prüfung), nicht der Code.

### Protokoll (ADR-0017)

- `einrichtung.ablage-festgelegt ordner={Ordner}` (Information; der aufgelöste Pfad)
- `einrichtung.abgewiesen grund={Grund}` (Information; Gründe `ablage-pfad-ungueltig`, `ablage-nicht-vorhanden`, `ablage-kein-ordner`, `ablage-nicht-erlaubt`, `ablage-nicht-schreibbar`, `ablage-bereits-festgelegt`, `kein-json`, `anfrage-ungueltig`, `anfrage-zu-gross`); ab `ablage-nicht-vorhanden` zusätzlich `ordner={Ordner}`, **normalisiert**, auf 300 Zeichen gekürzt; bei `ablage-pfad-ungueltig` **nie** der Pfad (er trägt dann Steuerzeichen oder ist zu lang)
- `ablage.probe-rest ordner={Ordner} datei={Name}` (Warnung): die Probedatei ließ sich nicht löschen — die Probe gilt dann als gescheitert (`ablage-nicht-schreibbar`), der Rest wird gemeldet, nicht versteckt
- Kein Pfad, den die Eingabe lieferte, wird unnormalisiert protokolliert; Serilog schreibt Eigenschaften ohnehin als JSON-escapte Werte.

### Artboard D0002

Muss ergänzt werden (Auftrag an den gestalter, nicht an diese Rolle): Schritt 2 wird **aktiv**: Feld „Pfad auf dem Server“, Knopf, Fehlerzeile je Code (`ablage.pfad-ungueltig`, `-nicht-vorhanden`, `-kein-ordner`, `-nicht-erlaubt`, `-nicht-schreibbar`), Zustand „sendet“, Erfolg (weiter zur Startseite); dazu der Fall **Neuladen oder anderer Browser im Schritt `ablage`**: erst „Anmelden“ (die Schritte 1 und 2 sind dann bei 1 erledigt), dann Schritt 2; und der Fall „kein Superadmin hat Zugriff auf Schritt 2“ (403). Die Vorbelegung des Felds entfällt (kein Konfigurationswert, Frage 1 C). Der Hinweis „Der Ordner muss auf dem Server vorhanden und für kanbanE beschreibbar sein“ gehört in den Text des Schritts.

## Konsequenzen

**Positiv:**
- „Eine Sicherung besteht aus Datenbank und Ablageordner“ bekommt eine Datenbank, die den Ort nennt; „vermerkt oder nicht“ ist ein harter Zustand.
- Die Probe prüft, was die späteren Anhänge brauchen; die Verbotsliste schützt die zwei Orte mit Geheimnissen.
- Ein ausgehängter Datenträger legt den Betrieb nicht lahm; I0009 und I0027 haben eine saubere Grundlage (Vermerk wahr, Erreichbarkeit getrennt).

**Negativ / Inkauf zu nehmen:**
- Der Wert `einrichtung: abgeschlossen` ändert seine Bedeutung („beides erledigt“): der Test in `SuperadminFestlegenTests` („nach dem Setzen `abgeschlossen`“) und die Oberfläche `einrichtung.js` (kennt nur `offen`/`abgeschlossen`) müssen den Wert `ablage` kennen; R00003 und der Wortlaut „eingerichtete Instanz“ (R00006) bleiben gültig, wenn „eingerichtet“ = beide Schritte.
- Bestehende Datenbanken (Entwicklung, Demo, Testsysteme) mit Superadmin ohne Ordner stehen nach dem Ausrollen im Schritt `ablage`; der Superadmin meldet sich an und nennt den Ordner einmal.
- Jede Testsprache, die einen Superadmin anlegt (heute Boards, Aufgaben, Benutzer, Protokoll), braucht den zweiten Schritt auf einem Wegwerf-Ordner; eine **zentrale** Hilfe („eine eingerichtete Instanz“) trägt ihn, nicht jede Testklasse einzeln.
- Das Ändern des Ordners fehlt; der Umzug geht über den Betrieb (Ordner an den vermerkten Pfad verschieben oder einhängen). Der Vermerk einer anderen Datenbank (Wiederherstellung auf einem anderen Rechner) zeigt auf einen fehlenden Pfad; I0009 meldet das.
- Der Wettlauf Prüfung ↔ Nutzung (Verweis später umgebogen) bleibt; er verlangt Schreibrechte im Verzeichnisbaum des Servers und damit Serverzugang.
- Die Orte, die die Pfadprüfung braucht (Zertifikatsordner, Log-Ordner, Konfigurationsdatei, Programmordner), müssen dem Interactor beim Bau übergeben werden (ein Wert `GeschuetzteOrte` aus der Startkonfiguration), ein dritter Weg neben `Zertifikatsablage` und `Protokollordner`.

**Durchsetzung (Test zuerst, je einmal rot gewesen):**
- Unit `Ablagepfad` (pur): `relativ/ordner` und `~/x` → `pfad-ungueltig`; `/srv/a/../b/` → `/srv/b`; 1000 / 1001 Zeichen; Steuerzeichen, U+202E, U+2028, NUL; Rand-Leerraum; Windows `\\?\C:\x`.
- Unit `GeschuetzteOrte` (pur, Orte gestellt): Wurzel, `<konfig>/zertifikate`, `<konfig>/zertifikate/x`, Vorfahre der Konfigurationsdatei, `/etc/kanbane`, nahe Fehltreffer (`/srv/zertifikate-alt` ist **erlaubt**, Positivkontrolle der Grenze „ganzer Pfadteil“).
- Integration `Ablagepruefung` auf Wegwerf-Ordnern: schreibbar → ok, **keine** Probedatei bleibt; Ordner mit Modus 0500 (Test übersprungen, wenn der Prozess Wurzelrechte hat — mit Positivkontrolle des Schreibens im Nachbarordner) → `nicht-schreibbar`; Symlink auf den Zertifikatsordner → `nicht-erlaubt`; Symlink auf einen erlaubten Ordner → vermerkt ist der **aufgelöste** Pfad; Symlinkschleife → `pfad-ungueltig`; Datei statt Ordner → `kein-ordner`; Probe mit gestelltem hängendem Dateisystem → `nicht-schreibbar` nach der Zeitgrenze (gestellte Uhr).
- Integration `Ablageordner` gegen SQL Server: zwei gleichzeitige Festlegungen → genau eine Zeile, eine Antwort `Abgeschlossen`; `THROW` nach dem `INSERT` → keine Zeile.
- Akzeptanztest am Programm (API-Treiber, eigene Datenbank): die Zeilen unten (Kriterienvorschläge) und je Fehlercode eine Zeile im Protokoll mit Positivkontrolle der Marke; Abtastung der Sperre je Schritt (Wege je Schritt, nicht dieselbe Liste wie im Schritt `offen`).
- Browser-Test (ein Fall, Einrichtung ist Browser-Eigenes): Anmeldung im Schritt `ablage` führt auf Schritt 2, ein abgewiesener Pfad zeigt die Fehlerzeile mit dem Grund, Erfolg führt zur Startseite.

**Folgeentscheidungen / Aufgaben:**
- [ ] Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0013.md` durch den security-reviewer (Eingaben: Pfad-`..`, Verweis auf geschützten Ort, Verweis-Wettlauf, Steuer- und Umkehrzeichen im Pfad und Protokoll, Überlänge, Windows-Gerätepfade und UNC, Systemordner, Orakel der Fehlercodes, Probe-Reste, hängendes Dateisystem, Wettlauf zweier Festlegungen, fremder Origin, Key statt Cookie, Nicht-Superadmin).
- [ ] I0009: Feld `ablageordner` mit der Prüfung `Ablagepruefung` (Erreichbarkeit), Warnzeile beim Start, wenn der Vermerk auf einen fehlenden Ort zeigt; Kein Exit.
- [ ] I0011 (LIESMICH): der Ordner muss vor dem Festlegen vorhanden und für den Benutzer des Programms beschreibbar sein; kanbanE läuft mit den Rechten eines gewöhnlichen Benutzers (nie mit Wurzelrechten) — die Verbotsliste ist kein Ersatz.
- [ ] Spätere Dateizugriffe (I0107 ff.): kanbanE vergibt jeden Dateinamen im Ordner selbst (nie vom Client), öffnet mit `CreateNew`, und löst den vermerkten Pfad bei jedem Start nicht neu auf (Vermerk ist der aufgelöste).
- [ ] Domänenwissen D00012 „Einrichtung“: Bestandteile um den Zustand `ablage` ergänzen (`/domaenenwissen aendern`, nicht diese Rolle).

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| ein Verweis oder `..` den Ordner doch auf `zertifikate/` zeigen ließ | Test mit Symlink auf den Zertifikatsordner ergibt 200 | Prüfung gegen den **aufgelösten** Pfad, zweimal (vor und nach dem Auflösen) |
| die Probe auf einem hängenden Laufwerk den Prozess blockiert | Antwort braucht über 10 s | Zeitgrenze, Probe auf einem Arbeitsfaden, Ergebnis `nicht-schreibbar` |
| nach dem Ausrollen niemand mehr in Boards kommt (Instanz im Schritt `ablage`) | Demo und Entwicklungsdatenbanken antworten 409 | Abschnitt Konsequenzen: einmaliger Schritt für den Superadmin; Hinweis im Bericht an den Director |
| die Akzeptanztests aller Slices rot werden (kein Ordner vermerkt) | zahlreiche Tests ohne `einrichtung: abgeschlossen` | eine zentrale Hilfe in der Testsprache; ein Test, der die Hilfe selbst belegt |
| ein Superadmin den Ordner falsch festlegt und es keinen Weg zurück gibt | Frage der Betreiber | Umzug über den Betrieb (Verschieben/Einhängen), PO-Frage nach einer Änderungs-Interaction |
| ein Wegfall des Ordners die Instanz lahmlegt | ein ausgehängter Datenträger → alle 409 | Vermerk statt Erreichbarkeit entscheidet den Zustand (Frage 5 A) |
| die Fehlercodes ein Orakel des Dateisystems für jemanden mit gekaperter Superadmin-Sitzung bilden | viele Versuche mit verschiedenen Pfaden im Protokoll | jeder Versuch steht im Protokoll (`einrichtung.abgewiesen`); Codes nennen nie den geschützten Ort; Orakel setzt Superadmin-Sitzung voraus |

## Fragen an den PO (mit Empfehlung)

1. **Soll der Superadmin den Ordner später ändern können?** Empfehlung: nein in der ersten Fassung; ein Ändern muss Dateien umziehen und alte Einträge prüfen, das ist eine eigene Interaction in D0004 nach I0107; bis dahin ist der Weg der Betrieb (Ordner verschieben oder einhängen). Ohne Antwort gilt die Empfehlung.
2. **Darf kanbanE einen fehlenden Ordner anlegen?** Empfehlung: nein (Tippfehler, `mkdir -p` auf dem Server); der Betreiber legt ihn an. Ohne Antwort gilt die Empfehlung.

## Quellen / Bezuege

- `Dokumentation/Auftrag/kanbanE-auftrag.md` (Ablageordner, Einrichten → Erster Start); Vision Leitplanken 2, 11 (Gesundheit, Protokolle nicht im Ablageordner); WBS `Dokumentation/Planung/kanbane.md` I0013 (braucht I0012), I0009, I0027
- [ADR-0004](0004-konfiguration.md), [ADR-0010](0010-superadmin-einrichtung-passwort-und-sitzung.md), [ADR-0011](0011-start-verweigern-exit-codes-und-reihenfolge.md), [ADR-0014](0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md), [ADR-0017](0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md), [ADR-0018](0018-eigenes-passwort-aendern.md), [ADR-0033](0033-stammzertifikat-per-befehl-ausgeben-nur-ca-pem-ohne-konfigurationspruefung-keine-ausstellung-ziel-ausserhalb-des-zertifikatsordners.md)
- [A00086 Ablageordner](../Architektur/A00086-ablageordner.md), [A00016 Instanz](../Architektur/A00016-instanz.md), [A00022 Einrichtungssperre und Sitzung im Host](../Architektur/A00022-einrichtungssperre-und-sitzung-im-host.md), [A00021 Benutzer](../Architektur/A00021-benutzer.md), [A00003 Host und API](../Architektur/A00003-host-und-api.md), Aspekt [X00006](../Architektur/Aspekte/X00006-konfiguration-und-geheimnisse.md)
- Beleg im Code: `Source/KanbanE.BL/Benutzer/Einrichtung.cs`, `Source/KanbanE.Web/Einrichtung/Einrichtungssperre.cs` und `Einrichtungsendpunkt.cs`, `Source/KanbanE.BL/Instanz/InstanzInteractor.cs`, `Source/KanbanE.BL/Konfiguration/Konfiguration.cs` (kein Schlüssel `ablage`), `Source/KanbanE.BL/Zertifikate/Zertifikatsablage.cs`
- Wireframe `Dokumentation/Wireframes/D0002.dc.html` (Schritt 2, inaktiv), `_wireframes.md` (Eintrag 2026-11-28 „Schritt 2 im Artboard“)
