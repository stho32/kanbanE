# ADR-0038: Signale der Instanz pflegen — eigene Tabelle, Schlüssel fest, Farbe aus der Palette, Entfernen lässt Karten unberührt, Pflege nur mit Sitzung

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Director, Karte #22)
**Kontext-Anforderung**: — (WBS I0022; Auftrag „Signale“ und „Superadmin“; Vision Leitplanken 2, 11)
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; die Palette prüft ein Test gegen `kd-tokens.css`)
**Ergänzt**: ADR-0020 (gleiche Rechtelinie wie Benutzer anlegen), ADR-0036 (Pflege nur mit Sitzung, Protokollzeile statt Historie)

## Kontext

Der Auftrag: „Signale sind in der Instanz definiert, z.B. ‚Ich habe Fragen‘, ‚in Arbeit‘, ‚Wartet auf Systemressourcen‘, je mit Farbe … Fälligkeit wirkt als eingebautes Signal (`due`).“ Nur der Superadmin pflegt, was für die ganze Instanz gilt (Klassen-Vorgabe und Signale). Fertig-Kriterium I0022: der Superadmin legt „Ich habe Fragen“ mit Farbe an, benennt um oder entfernt; dann bietet jede Aufgabe genau die eingerichteten Signale an, `due` steht als eingebautes daneben und lässt sich nicht entfernen, ein Benutzer ohne Superadmin-Recht bekommt 403.

Bestand: `Instanzrecht` (Topic `Benutzer`, rein), Anmeldepflicht und Herkunftsprüfung als Vorgabe (ADR-0012), Körpergrenze 16 KiB (`Jsonanfrage`), Fehlerform `{code}` mit Reihenfolge 401, 403, 400, 404, 409, Artboards als `Dokumentation/Wireframes/D00xx.dc.html`, Palette der 16 Klassenfarben in `kd-tokens.css` (je Thema Grund und Linie), Vorlage `Wireframes/Instanz.html` (Abschnitt „Signale“ mit Farbfeld, Bezeichnung, `due, eingebaut`). Das Setzen eines Signals an einer Aufgabe ist I0110 (Spätere Karte); I0022 liefert nur die Definitionen. Kein Signal-Code im Bestand.

Die Karte öffnet **keine neue Zugriffsgrenze**: dieselbe Grenze wie „Benutzer anlegen“ (`IstSuperadmin`, Sitzung), Eingaben sind kurze Texte ohne Datei- oder Pfadbezug. Keine Angriffsmatrix; der security-reviewer prüft die Rechte- und Eingabestellen im Bau-Review.

## Optionen

### Frage 1 — Speicherung

**A: Tabelle `dbo.Signal`, eine Zeile je Signal. Gewählt.**
- Stärke: Eindeutigkeit von Schlüssel und Bezeichnung hält die Datenbank (Unique-Index, auch bei zwei gleichzeitigen Aufrufen); Datenhoheit bei einem Topic; I0110 und I0067 lesen über dessen Einstieg.
- Schwäche: eine Migration mehr; I0023 (Klassen) und I0024 (Register) bekommen eigene Tabellen mit gleicher Form statt einer gemeinsamen — bewusst, ihre Regeln (Board-Kopie, Kürzel) unterscheiden sich.

**B: Eine Einstellungszeile mit JSON-Dokument (wie kanbanD `kanbanD.md`).** Stärke: eine Tabelle für alle Instanzvorgaben. Schwäche: Eindeutigkeit und Obergrenze nur im Code, Wettlauf zweier Schreiber überschreibt sich, Abfrage „welche Signale“ braucht JSON. Verworfen.

**C: Konfigurationsdatei.** Schwäche: der Superadmin pflegt zur Laufzeit im Browser (Auftrag), nicht der Betreiber per Neustart. Verworfen.

### Frage 2 — was geschieht mit Karten, die ein entferntes Signal tragen?

**A: Nichts. Die Aufgabe behält den Schlüssel; unbekannt heißt Text ohne Farbe, Zurücknehmen bleibt möglich, Setzen wird mit 400 abgewiesen. Gewählt.** Dasselbe Verhalten legt der Auftrag für Klassen fest („kennt das Board ihn nicht, steht er als Text ohne Farbe“) und kanbanD für Signale. Es gibt **keinen Fremdschlüssel** von der Tabelle der Aufgabensignale (I0110) auf `dbo.Signal`.
- Stärke: Entfernen ist billig und nie blockiert; keine Massenänderung an fremden Aufgaben, keine Historienflut; ein Tippfehler beim Entfernen ist durch Wiederanlegen mit demselben Schlüssel heilbar (die Karten tragen es wieder).
- Schwäche: ein Schlüssel kann nach Entfernen und späterem Wiederanlegen mit **anderer** Bedeutung alte Karten treffen; und Karten mit totem Signal bleiben sichtbar. Benannt, hingenommen (siehe Frage an den PO).

**B: Entfernen verweigern, solange eine Aufgabe das Signal trägt (409).** Stärke: nie ein totes Signal. Schwäche: braucht Zählung über alle Boards (auch unsichtbare), der Superadmin müsste Karten einzeln bereinigen; blockiert die Pflege. Verworfen.

**C: Beim Entfernen von allen Aufgaben abziehen.** Schwäche: schreibt in fremde Aufgaben außerhalb ihres Topics, erzeugt Historie je Karte, nicht umkehrbar. Verworfen.

### Frage 3 — Farbe

**A: Nur ein Name der 16 Klassenfarben (`yellow … grey`). Gewählt.** Die Oberfläche löst den Namen in die Token `--kd-c-<name>` und `--kd-c-<name>-line` auf, die für beide Themen gepflegt sind; ein Kontrastnachweis ist durch die Palette gegeben.
- Stärke: keine Kontrastrechnung auf dem Server, nie eine unlesbare Karte, Vorlage und Artboard zeigen genau diese Farben.
- Schwäche: keine freie Farbe; I0023 verlangt sie für Klassen („frei gewählt, Kontrastprobe 4,5:1 in beiden Themen“).

**B: Palette oder freie `#rrggbb` mit Kontrastprobe wie I0023.** Verworfen für I0022: Die Probe ist **nicht eindeutig**. Eine einzelne Farbe kann gegen die helle Seitenfläche (`oklch(0.995 …)`, Y ≈ 1) **und** die dunkle (`oklch(0.25 …)`, Y ≈ 0,02) nicht je 4,5:1 erreichen (es verlangt L ≥ 0,27 und L ≤ 0,18 zugleich). Gemeint sein kann nur ein Vergleich mit der je Thema abgeleiteten Fläche der Karte (Grund = Mischung der Linie mit Weiß bzw. Dunkel). Diese Klärung gehört zu I0023 (Frage an den PO), nicht in eine Karte, die sie nicht braucht. Die Farbwerte der Antwort sind als Zeichenkette ohne Form `#…` entworfen, sodass I0023 `#rrggbb` ergänzen kann, ohne die Antwort der Signale zu ändern (Erweiterung, kein Bruch).

### Frage 4 — Rechte und Weg

**A: Lesen für jeden angemeldeten Aufrufer (Sitzung oder Key), Pflegen nur Superadmin mit Sitzung, kein Key. Gewählt.** Wie ADR-0036/0018: ein Key (Agent) ändert nie die Vorgaben der Instanz; `Instanzrecht.DarfSignalePflegen(benutzer)` ist rein (`IstSuperadmin`), eine Methode je Recht wie im Bestand.
- Stärke: der Weg ist derselbe wie Benutzer anlegen, der Agent liest, was er setzen darf (I0110), und ändert nichts.
- Schwäche: ein Superadmin-Key (Automatisierung der Einrichtung) ginge nicht; heute gibt es keinen Bedarf.

**B: Pflegen auch mit Key des Superadmins.** Schwäche: größere Fläche für ein gestohlenes Key-Geheimnis ohne Nutzen. Verworfen.

### Entschieden ohne echte Wahl

- **Schlüssel** ist fest (kein Umbenennen des Schlüssels): `^[a-z]([a-z0-9-]{0,22}[a-z0-9])?$`, höchstens 24 Zeichen. Grund: die Filtersprache (`signal:<schlüssel>`, I0067) und die Aufgaben tragen ihn; **reserviert** sind `due` und `any` (`signal:any`). „Umbenennen“ im Kriterium heißt: **Bezeichnung** ändern.
- **Bezeichnung**: nach Trimmen 1–60 Zeichen, keine Steuer- und Zeilenumbruchzeichen, eindeutig ohne Beachtung von Groß/Klein (auch gegen „Fällig“, die Bezeichnung von `due`). Ausgabe überall als Text, nie als Markup.
- **Obergrenze**: 50 Signale (409 `signal.zu-viele`) — schützt Menü und Spaltenköpfe, kein Anwendungsfall darüber.
- **Reihenfolge**: Anlegereihenfolge (Spalte `Position`); kein Umsortieren, kein Bedarf im Auftrag.
- **`due`**: nicht in der Tabelle; die Liste hängt es **am Ende** an: `{schluessel:"due", bezeichnung:"Fällig", farbe:"amber", eingebaut:true}`. Es gilt nur als Anzeige (gespeichert wird `due` nie, Auftrag); Entfernen, Ändern, Anlegen → 409 `signal.eingebaut` (Anlegen mit `due` → 400 `signal.schluessel-reserviert`).
- **Keine Historie**: wie ADR-0036 gehört die Historie der Instanz-Vorgaben zu D0004 als Ganzes; Nachweis sind die Protokollzeilen und `GeaendertAm`/`GeaendertVonBenutzerId`.
- **Kein Ereignisstrom**: der Strom ist je Board gefiltert (ADR-0007); offene Boards holen die Liste beim Öffnen des Signalmenüs, Antwort `Cache-Control: no-cache`.
- **Gleichzeitiges Ändern**: letzter Schreiber gewinnt beim Ändern (ein Superadmin); Anlegen und Entfernen sind durch Schlüssel und Index geordnet.

## Entscheidung

**Gewählt: 1 A (Tabelle), 2 A (Karten unberührt), 3 A (Palettenname), 4 A (Lesen jeder, Pflegen nur Superadmin mit Sitzung).**

### Form der Schnittstelle (Topic `Signale`, Host `Signale/Signaleendpunkt`)

| Aufruf | Antwort |
|---|---|
| `GET /api/signale` | 200 `{ "signale": [ {schluessel, bezeichnung, farbe, eingebaut} … ] }`, eingerichtete in Anlegereihenfolge, `due` zuletzt |
| `POST /api/signale` `{schluessel, bezeichnung, farbe}` | 201 das angelegte Signal |
| `PUT /api/signale/{schluessel}` `{bezeichnung, farbe}` | 200 das geänderte Signal (beide Felder Pflicht) |
| `DELETE /api/signale/{schluessel}` | 204 |

Abweisungen (Reihenfolge 401, 403, 413/415, 400, 404, 409; alle `{code}`): 401 ohne Sitzung (Lesen auch mit Key); 403 `recht.fehlt` für Nicht-Superadmin **und** für einen Key beim Pflegen; 413 `anfrage.zu-gross` (Bestand 16 KiB, vor dem Lesen); 415 `anfrage.kein-json`; 400 `anfrage.ungueltig`, `signal.schluessel-ungueltig`, `signal.schluessel-reserviert`, `signal.bezeichnung-ungueltig`, `signal.farbe-ungueltig`; 404 `signal.unbekannt`; 409 `signal.schluessel-vergeben`, `signal.bezeichnung-vergeben`, `signal.zu-viele`, `signal.eingebaut`. Unbekannte Felder im Körper: 400 `anfrage.ungueltig`. Body-Grenze nach Projektregel: Bestand 16 KiB, Grenzprobe fürs Gate `Content-Length: 16385` und chunked 1 MiB.

### Ablauf (Interaktor je Operation im Topic `Signale`)

Recht prüfen → Eingabe prüfen (rein: `Signalschluessel`, `Signalbezeichnung`, `Signalfarbe`) → eine Transaktion: Zählen und Einfügen mit `UPDLOCK, HOLDLOCK` bzw. Ändern/Löschen der Zeile; Verletzung des Unique-Index (2627/2601) wird zu 409, nie zu 500 → Protokollzeile → Ergebnis. Zeit über `TimeProvider`.

### Datenmodell

`dbo.Signal (Schluessel VARCHAR(24) PK, Bezeichnung NVARCHAR(60) NOT NULL, Farbe VARCHAR(16) NOT NULL, Position INT NOT NULL, GeaendertAm DATETIMEOFFSET NOT NULL, GeaendertVonBenutzerId INT NOT NULL → Benutzer)`; `UX_Signal_Bezeichnung (Bezeichnung)` mit Sortierung ohne Beachtung von Groß/Klein (`Latin1_General_100_CI_AS_SC`); Schlüssel binär-sortiert (`..._BIN2`), damit der Vergleich der Regex-Form entspricht. Migration `0009_signal.sql` (Nummer beim Rebase nach #13 prüfen). **Kein** Fremdschlüssel von Aufgaben auf `dbo.Signal`.

### Protokoll (ADR-0017)

`signal.angelegt`, `signal.geaendert`, `signal.entfernt` (Schlüssel, Benutzer; nie die Bezeichnung), `signal.abgewiesen grund=<code>`.

### Oberfläche

Dialog D0004 „Superadmin: Einstellungen der Instanz“, Abschnitt „Signale“ (Vorlage `Wireframes/Instanz.html`). **Das Artboard D0004 fehlt** in `Dokumentation/Wireframes/`; es wird mit dieser Karte ergänzt (siehe Bericht). Sprechende Fehler je Code, kein Roh-Code; Entfernen mit Bestätigung, die den Satz „Karten, die es tragen, behalten es als Text ohne Farbe“ nennt.

## Konsequenzen

- Neues Topic `Signale` (A00087); Datenhoheit über `dbo.Signal`; I0067, I0069, I0110 lesen über `SignalAuskunft.LiesAsync()`, schreiben nie.
- `Instanzrecht` bekommt `DarfSignalePflegen`.
- I0110 muss unbekannte Schlüssel beim Zurücknehmen erlauben und beim Setzen mit 400 `signal.unbekannt` abweisen; I0069 zeigt unbekannte Schlüssel als Text ohne Farbe.
- Die Palettennamen sind eine zweite Quelle neben `kd-tokens.css`; ein Test hält beide gleich.
- Bau nach #13: die Einrichtungssperre lässt `/api/signale` erst im Zustand `abgeschlossen` durch (wie alles unter `/api/`); die zentrale Testhilfe „eingerichtete Instanz“ aus #13 ist der Ausgangszustand aller Tests dieser Karte.

## Pre-Mortem

- *Es ist gescheitert, weil* ein Schlüssel nach Entfernen mit anderer Bedeutung wiederverwendet wurde und alte Karten falsch leuchten. Gegenmittel: Entfernen-Bestätigung nennt es; PO-Frage 1.
- *…weil* zwei Superadmin-Fenster gleichzeitig anlegten und 500 kamen. Gegenmittel: Unique-Verletzung wird 409, Test mit zwei parallelen Anlegungen desselben Schlüssels.
- *…weil* die Bezeichnung als Markup in der Karte landete. Gegenmittel: Text-Ausgabe, Test mit `<b>`.
- *…weil* ein Agent per Key Signale änderte. Gegenmittel: Test „Key → 403 beim Pflegen“.
- *…weil* I0023 eine freie Farbe verlangt und die Antwort bricht. Gegenmittel: `farbe` ist eine Zeichenkette, `#rrggbb` ergänzt nur.

## Fragen an den PO (mit Empfehlung)

1. Dürfen entfernte Signale an Karten als Text ohne Farbe stehen bleiben (wie Klassen)? Empfehlung: ja; Entfernen-Bestätigung weist darauf hin.
2. Signale nur aus der Palette der 16 Farben (freie Farbe erst mit I0023, dort mit geklärter Kontrastprobe gegen die je Thema abgeleitete Fläche)? Empfehlung: ja.
3. Genügt die Anlegereihenfolge als Reihenfolge im Menü? Empfehlung: ja, Umsortieren erst bei Bedarf.

## Quellen / Bezuege

`Dokumentation/Auftrag/kanbanE-auftrag.md` (Signale, Superadmin), WBS I0022, I0067, I0069, I0110, Vorlage `Dokumentation/Auftrag/Wireframes/Instanz.html`, Referenz kanbanD `src/dienst/signale.rs` (Setzen nur mit eingerichtetem, Zurücknehmen immer), ADR-0012, ADR-0017, ADR-0018, ADR-0020, ADR-0036, `kd-tokens.css` (16 Klassenfarben).
