# ADR-0033: Stammzertifikat per Befehl ausgeben — nur `ca.pem` gelesen, keine Konfigurationsprüfung, keine Ausstellung, Ziel außerhalb des Zertifikatsordners

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Vision Leitplanke 15; WBS I0005, Karte #5; Folge I0018)
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; kein Versuch nötig)
**Ergänzt**: ADR-0005 (Ausgabe), ADR-0008 (Bytes von `ca.pem`), ADR-0004 (Sonderlauf), ADR-0011 (Exit-Codes)

## Kontext

ADR-0005 und ADR-0004 haben den Befehl als Sonderlauf `kanbanE --stammzertifikat <datei>` festgelegt, ADR-0008 die Bytes (`ca.pem` unverändert, ohne Schlüssel). Offen waren: wie viel Konfiguration der Sonderlauf liest, was ohne CA geschieht, wie die Bytes entstehen, wohin geschrieben wird, welcher Exit-Code gilt und wie I0018 (`GET /api/zertifikat`) dieselbe Datei bekommt. Der Befehl öffnet eine Zugriffsgrenze nach innen: er liest im Ordner, in dem `ca.key` liegt, und schreibt an einen vom Betreiber genannten Pfad.

## Optionen

### Frage 1 — wie viel Konfiguration liest der Sonderlauf?

**A: Nur den Pfad der Konfigurationsdatei** (`--konfiguration` oder neben dem Programm, `Konfigurationsdatei.Ermittle`); der Zertifikatsordner liegt daneben (`Zertifikatsablage.NebenDerKonfiguration`). Gewählt.
- Stärke: der Befehl gibt Auskunft, auch wenn Datenbank, Port oder Log-Ordner (noch) nicht stimmen — etwa wenn der Betreiber das Stammzertifikat holt, bevor die Datenbank steht; er braucht weder Datenbank noch Port.
- Schwäche: eine Konfigurationsdatei mit falschem Pfad wird nicht gemeldet, sondern als „keine CA unter …“ (der Pfad steht in der Meldung).

**B: Volle Konfiguration prüfen** (`Startkonfiguration.Lies`, Pflichtschlüssel `datenbank`, `port`). Stärke: ein Weg für alle Läufe. Schwäche: ein Befehl, der nur eine öffentliche Datei kopiert, scheitert an einer unvollständigen Datenbankangabe; ADR-0004 nennt Sonderläufe ausdrücklich „ohne Serverlauf“.

### Frage 2 — was geschieht ohne vorhandene CA?

**A: Verweigern, Exit 2, nichts ausstellen und nichts schreiben.** Gewählt.
- Stärke: es gibt genau einen Ort, an dem Zertifikate entstehen (`ZertifikateSicherstellen`, ADR-0008); eine CA, die der Befehl anlegte, hätte kein Serverzertifikat und keinen Serverlauf, der Clients sie zeigte. Die Meldung nennt den Handgriff („Instanz zuerst einmal starten“).
- Schwäche: ein Skript, das vor dem ersten Start das Stammzertifikat verteilen will, muss erst starten.

**B: CA und Server ausstellen und dann ausgeben.** Stärke: ein Befehl genügt. Schwäche: ein zweiter Ausstellpfad neben dem Start (zwei Prozesse, die gleichzeitig ausstellen, überschreiben einander die CA — alle Clients verlieren das Vertrauen); ADR-0032 hat aus demselben Grund „nie still eine neue Vertrauensbasis“ gewählt.

### Frage 3 — woher kommen die Bytes?

**A: `ca.pem` lesen, als Zertifikat parsen und mit `ExportCertificatePem()` ausgeben.** Gewählt.
- Stärke: ausgegeben wird nachweislich nur ein Zertifikat — ein Rest an Schlüsselzeilen oder Kommentaren in `ca.pem` erreicht den Befehl nie; für jede von kanbanE geschriebene Datei sind die Bytes gleich denen von `ca.pem` (der Aussteller schreibt dieselbe Ausgabe, `Zertifikatsaussteller`), „unverändert“ aus ADR-0008 bleibt wahr. Ein unlesbares oder kein Zertifikat ergibt Exit 2.
- Schwäche: eine von Hand veränderte `ca.pem` wird normalisiert statt kopiert.

**B: Datei byteweise kopieren.** Stärke: einfachstes. Schwäche: ein Versehen im Ordner (Schlüssel in `ca.pem` angehängt) ginge unbemerkt an die Öffentlichkeit; I0018 hätte dieselbe Lücke ohne Gegenprobe.

### Entschieden ohne echte Wahl

- **Form**: Schalter `--stammzertifikat <datei>` (ADR-0004, Kriterium der Karte). Ohne Wert, oder zusammen mit einem anderen Sonderlauf: Exit 2, eine Zeile.
- **Format**: PEM. DER ist nicht vorgesehen (Leitplanke 15, ADR-0005: „als PEM“); Windows und Browser importieren PEM, `.pem` oder `.crt` wählt der Betreiber im Dateinamen. Ein DER-Schalter wäre ein Zusatz, wenn ein Client PEM nicht liest; heute kein Fall.
- **Ausgabe**: nur in die Datei. Kein `-` für die Standardausgabe: die Startlog-Zeilen laufen über die Konsole, und eine Pipe müsste sie sauber trennen — kein Anlass, solange `ssh server kanbanE --stammzertifikat /tmp/ca.pem` genügt. Auf der Standardausgabe steht nach Erfolg eine Zeile mit Pfad, Fingerabdruck (SHA-256) und Ablaufdatum; der Fingerabdruck erlaubt dem Betreiber, am Client zu prüfen, dass er dieselbe Datei hat.
- **Exit-Codes**: 0 Erfolg; **2** für alles, was der Betreiber beheben kann (keine `ca.pem`, `ca.pem` unlesbar oder kein Zertifikat, Ziel nicht schreibbar, Ziel liegt im Zertifikatsordner, Argument fehlt) — passt zu „Konfiguration ungültig oder Zertifikate nicht anlegbar/ladbar“ in ADR-0011; **1** für Unerwartetes. Kein neuer Code; die Meldung kommt aus `Startausgang` unverändert (`kanbanE: Start verweigert (2): …`, ohne Schlüssel und ohne Zertifikatstext).
- **Abgelaufene CA** wird trotzdem ausgegeben; das Ablaufdatum steht in der Erfolgszeile. Der Befehl braucht keine Uhr; Ablehnung ist Sache des Starts (ADR-0032).

### Frage 4 — Ziel der Ausgabe

**Das Ziel darf nicht im Zertifikatsordner liegen** (Vergleich der vollständigen Pfade, bei vorhandenem Ziel nach Auflösen eines Verweises). Stärke: `kanbanE --stammzertifikat zertifikate/ca.key` würde sonst den CA-Schlüssel überschreiben, und die nächste CA ginge still verloren. Schwäche: ein Betreiber, der bewusst in den Ordner schreiben will, nimmt einen Pfad daneben. Ein vorhandenes Ziel außerhalb wird **überschrieben** (der Befehl ist wiederholbar); geschrieben wird über eine Zwischendatei im Zielordner und Umbenennen, Rechte `0644` (öffentlich), Verzeichnis als Ziel oder fehlender Zielordner: Exit 2.

### Frage 5 — Verhältnis zu I0018

Befehl und Download teilen **eine** Operation `Stammzertifikat.Lies(ablage)` im Topic `Zertifikate` (liest nur `ca.pem`, parst, gibt PEM, Fingerabdruck und Ablauf). `GET /api/zertifikat` (I0018, anonym, ADR-0008) ruft dieselbe Operation; die Gleichheit beider Wege ist damit Bauart, nicht Zufall. I0018 prüft sie trotzdem am Ergebnis („dieselbe PEM-Datei wie der Befehl“).

## Entscheidung

**Gewählt: 1 A, 2 A, 3 A, Ziel außerhalb des Zertifikatsordners, eine gemeinsame Operation für I0005 und I0018.**

Neu im Modell: Der Zugriff auf Dateien des Zertifikatsordners läuft über `IZertifikatsablage.LiesStammzertifikat()` — liest **nur** `ca.pem`. Der Befehl öffnet `ca.key` nie und hat ihn nie im Speicher; das ist die Zugriffsgrenze, nicht ein Filter auf der Ausgabe.

## Konsequenzen

**Positiv:**
- Der Befehl läuft ohne Datenbank und ohne Serverstart, ist wiederholbar und kann `ca.key` weder lesen noch ausgeben noch überschreiben.
- I0018 ist ein dünner Endpunkt über der Operation.

**Negativ / Inkauf zu nehmen:**
- Vor dem ersten Start gibt es nichts auszugeben (Exit 2 mit Handgriff).
- Eine falsche `--konfiguration` zeigt sich als „keine Zertifizierungsstelle unter <Ordner>“.
- Die Meldungszeile spricht von „Start verweigert“, obwohl kein Start versucht wurde; eine eigene Form wäre ein zweiter Ort für Meldungen.
- Die Prüfung „Ziel nicht im Zertifikatsordner“ ist ein Pfadvergleich; harte Verweise auf `ca.key` außerhalb des Ordners erkennt sie nicht.

**Folgeentscheidungen / Aufgaben:**
- [ ] I0018: Endpunkt ruft `Stammzertifikat.Lies`; `Content-Type: application/x-pem-file`, `attachment; filename="kanbanE-ca.pem"` (ADR-0008), anonym.
- [ ] I0010: `--superadmin-passwort` nutzt denselben Sonderlauf-Einstieg in `Program.cs`; zwei Sonderläufe zugleich ergeben Exit 2.
- [ ] Prüfpunkt für den code-reviewer: kein Lesen von `ca.key`/`server.key` im Pfad des Befehls (`LiesStammzertifikat` liest eine Datei); keine Schlüsselzeile in Ausgabe, Protokoll oder Fehlermeldung.

## Quellen / Bezuege

- [ADR-0005](0005-https-mit-eigener-ca.md), [ADR-0008](0008-zertifikatsablage-san-liste-und-treiberpruefung.md), [ADR-0004](0004-konfiguration.md), [ADR-0011](0011-start-verweigern-exit-codes-und-reihenfolge.md), [ADR-0032](0032-serverzertifikat-erneuern-frist-30-tage-paar-und-signaturpruefung-abgelaufene-ca-verweigert-den-start-schluessel-vor-zertifikat.md)
- Vision Leitplanke 15; WBS `Dokumentation/Planung/kanbane.md` I0005, I0018
- [A00019 Zertifikate](../Architektur/A00019-zertifikate.md), [A00023 Start](../Architektur/A00023-start.md), [A00017 Konfiguration](../Architektur/A00017-konfiguration.md)
