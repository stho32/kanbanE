# ADR-0004: Konfiguration aus Datei, Umgebungsvariablen und Argumenten

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Vision Leitplanken 1, 13; WBS I0001, I0002, I0006)
**Erprobt durch**: —
**Pfade nach ADR-0009**: der Bindungstyp `Konfiguration` und das Lesen der Dateien liegen in `Source/KanbanE.BL/Konfiguration/` (Dateizugriff als API-Klasse mit Interface); Quellen, Vorrang und Prüfung beim Start gelten unverändert
**Ergänzt durch ADR-0011**: Exit-Codes als feste Liste, Port-Vorprobe vor den Migrationen (Exit 4 bleibt); „Datenbank-Verbindung vorhanden“ heißt Schlüssel gesetzt, Erreichbarkeit ist Exit 5

## Kontext

kanbanE ist ein CLI-Programm, das von Hand gestartet wird; kein Dienst, kein Browser-Öffnen (Leitplanken 1 und 13). Die Konfiguration nennt die Verbindung zur Datenbank, Adresse und Port (Auftrag, Abschnitt „kanbanE"); dazu kommen Log-Ordner und Log-Stufe (Leitplanke 11, F12) und ein Vorgabewert für den Ablageordner. Der Director startet Demo und Tests mit derselben Datei und anderen Werten; die Testumgebung braucht jeden Lauf einen anderen Port und eine eigene Datenbank.

## Optionen

### Option A: JSON-Datei, Umgebungsvariablen, Argumente über `Microsoft.Extensions.Configuration`
Ein Bindungstyp `Konfiguration`, Reihenfolge Argumente > Umgebungsvariablen > Datei > Vorgaben, beim Start vollständig geprüft.

- Vorteile: Standardweg des Hauses und von ASP.NET Core; JSON für die Demo lesbar; Umgebungsvariablen für Tests und Skripte; Argumente für Einzelfälle; ein Prüfpunkt, ein Fehlerbild.
- Nachteile: drei Quellen, deren Vorrang man verstehen muss; ein Paket mehr (`Microsoft.Extensions.Configuration.*` — im Web-SDK enthalten).

### Option B: Nur Kommandozeilen-Argumente
- Vorteile: ein Ort, keine Vorrangregel, in der Prozessliste sichtbar.
- Nachteile: lange Zeilen bei Demo und Dienst; das Passwort stünde in der Prozessliste; kein fester Satz für die Demo.

### Option C: Nur Umgebungsvariablen (12-Faktor)
- Vorteile: keine Datei, gut für Container und Skripte.
- Nachteile: von Hand starten heißt `set -a; . env; set +a` vor jedem Start; ein Rechner mit zwei Instanzen braucht zwei Sätze; Demo schwer nachvollziehbar.

### Option D: Eigenes INI/TOML lesen
- Vorteile: keine Konfigurationsbibliothek.
- Nachteile: Parser, Fehlerfälle und Vorrangregel selbst bauen und testen; kein Gewinn gegenüber A.

## Entscheidung

**Gewählt: Option A.**

Die drei Quellen entsprechen den drei Benutzern: Datei für die Demo (einmal schreiben), Umgebungsvariablen für Tests und Werkzeuge (je Lauf anders), Argumente für einmalige Abweichungen (`--port`). Das Passwort steht nur in der Datei oder Umgebung, nie in der Prozessliste.

Bewusst in Kauf genommen: eine Vorrangregel, die dokumentiert und getestet sein muss (Test: gleicher Schlüssel in drei Quellen, Argument gewinnt); leere oder unbekannte Schlüssel werden nicht stillschweigend übernommen, sondern gemeldet.

## Konsequenzen

**Positiv:**
- Demo, Test und Handstart nutzen denselben Bindungstyp; ein Ort für Prüfung und Fehlermeldung.
- Neue Werte (z. B. Flutgrenzen aus I0047) kommen als Schlüssel dazu, ohne Umbau.

**Negativ / Inkauf zu nehmen:**
- Zwei Wege, das Passwort zu hinterlegen (Datei, Umgebungsvariable) — beide müssen die Regel „nie ins Repository, nie ins Protokoll" einhalten.

**Festlegungen, die dazugehören:**
- Datei: `kanbanE.json` neben dem Programm oder `--konfiguration <pfad>`; Aufbau flach:
  `datenbank` (Verbindungszeichenkette, Pflicht), `adresse` (Vorgabe `127.0.0.1`), `port` (Pflicht), `ablage` (Vorgabe, die der Superadmin beim ersten Start in der Datenbank festlegt), `log-ordner` (Vorgabe `log/` neben der Konfiguration), `log-stufe` (Vorgabe `Information`), später `flut-anfragen-je-key`, `flut-stroeme-je-benutzer`, `lange-transaktion-ms`.
- Umgebungsvariablen: Präfix `KANBANE_`, z. B. `KANBANE_DATENBANK`, `KANBANE_ADRESSE`, `KANBANE_PORT`, `KANBANE_LOG_ORDNER`, `KANBANE_LOG_STUFE` (Bindestriche als `_`; Doppelunterstrich für verschachtelte Werte, falls später nötig).
- Argumente: `--konfiguration`, `--datenbank`, `--adresse`, `--port`, `--ablage`, `--log-ordner`, `--log-stufe`; dazu die Sonderläufe `--stammzertifikat <datei>` (I0005) und `--superadmin-passwort` (I0010), die ohne Serverlauf arbeiten.
- Prüfung beim Start: Port 1–65535, Adresse als IP oder Hostname auflösbar, Datenbank-Verbindung vorhanden, Log-Ordner anlegbar und beschreibbar, Ablageordner (falls gesetzt) beschreibbar. Verstoß: eine Zeile mit dem Schlüssel und dem Grund auf stderr, Exit-Code 2, kein Port geöffnet.
- Kein Ausweichen: Ist der Port belegt, endet der Start mit Exit-Code 4 und nennt den Port (F11, I0002).
- Es gibt keine Startoption, die einen Browser öffnet; die Konsolenausgabe nennt am Ende Adresse und Port, unter denen die Instanz erreichbar ist.

## Quellen / Bezuege

- Vision Leitplanken 1, 11, 13; Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Konfiguration); WBS I0001, I0002, I0006, I0013, I0047
- `Dokumentation/Vorgaenger/kanband/offene-fragen.md`, F11, F12
- Verwandt: [ADR-0002](0002-datenzugriff-und-migrationen.md), [ADR-0005](0005-https-mit-eigener-ca.md), [ADR-0006](0006-logging-mit-serilog.md)
