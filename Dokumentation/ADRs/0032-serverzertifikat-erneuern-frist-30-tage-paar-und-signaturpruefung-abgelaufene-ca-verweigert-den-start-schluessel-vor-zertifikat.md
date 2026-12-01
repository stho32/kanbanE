# ADR-0032: Serverzertifikat erneuern — Frist unter 30 Tagen, Paar- und Signaturprüfung, abgelaufene CA verweigert den Start, Schlüssel vor Zertifikat

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber)
**Kontext-Anforderung**: — (Vision Leitplanke 15; WBS I0004, Karte #4; Hinweis des Directors aus Karte #3)
**Erprobt durch**: — (Entscheidung auf dem Code von `karte/4`, `KanbanE.BL/Zertifikate/`; kein Versuch nötig, jede Festlegung ist am Bau mit gestellter Uhr prüfbar)
**Ergänzt**: ADR-0005 (Laufzeiten und Frist werden übernommen, nicht neu entschieden), ADR-0008 (Ausstellbedarf und Ablage)

## Kontext

ADR-0005 legt fest: CA 10 Jahre, Serverzertifikat 1 Jahr, Erneuerung beim Start unter 30 Tagen Restlaufzeit (WBS-Beschluss 2026-11-28). ADR-0008 hat den Adressvergleich in `Ausstellbedarf.Bestimme` vorgezogen und die Ablaufprüfung I0004 überlassen. Der Bestand (I0003) kennt heute nur: CA fehlt, CA-Teil fehlt, SAN weicht ab. Offen und mit mehreren möglichen Bauweisen:

1. Wie der Ablauf erkannt wird (Grenze, Uhr, „noch nicht gültig“).
2. Was zusammenpassen muss, bevor mit `ca.key` unterschrieben wird: `ca.pem`↔`ca.key`, `server.pem`↔`server.key`, `server.pem` von dieser CA signiert (Hinweis aus #3, Sollte beider Reviewer).
3. Was bei abgelaufener CA geschieht.
4. Wie die zwei Dateien `server.key`/`server.pem` ausgetauscht werden — `SchreibeGemeinsam` benennt nacheinander um, ein Abbruch dazwischen lässt ein ungleiches Paar.
5. Was im Protokoll steht.

## Optionen

### Frage 3 — abgelaufene (oder noch nicht gültige) CA

**A: Start verweigern (`ZertifikateNichtVerfuegbarException`, Exit-Code 2), Grund mit Datum und dem Handgriff („`zertifikate/ca.*` bewusst entfernen erzeugt eine neue CA; alle Clients müssen ihr dann neu vertrauen“).**
- Vorteil: gleiche Haltung wie „`ca.pem` ohne `ca.key`“ (WBS-Frage Stammzertifikat ohne Schlüssel): nie still eine neue Vertrauensbasis. Der Betreiber entscheidet.
- Nachteil: Instanz steht bis zum Eingriff; nach 10 Jahren ist das ein einmaliges Ereignis, das die Warnung vorher ankündigt.

**B: automatisch neue CA und neuer Server.** Vorteil: läuft weiter. Nachteil: jeder Client und Agent verliert das Vertrauen ohne Hinweis — genau, was ADR-0005 als Schwäche nennt.

**C: abgelaufene CA ignorieren, Server mit ihr unterschreiben.** Nachteil: Clients lehnen die Kette ab; die Instanz wäre erreichbar und unbrauchbar, der Fehler läge beim Client statt im Start.

### Frage 4 — Austausch von `server.key` und `server.pem`

**A: Schlüssel zuerst, dann Zertifikat umbenennen (Zwischendateien mit `0600` bestehen schon); jeder Zwischenzustand ist beim nächsten Start erkennbar (Paarprüfung) und heilt durch Neuausstellen.**
- Vorteil: keine neue Ablagestruktur, ADR-0008-Dateien bleiben; ein Abbruch kostet höchstens einen Neustart.
- Nachteil: nicht atomar über beide Dateien; zwischen den beiden Umbenennungen ist das Paar ungleich (nur beim Absturz, nie für einen laufenden Leser — der Server lädt erst nach dem Sicherstellen).

**B: Ordnerwechsel (`zertifikate/aktuell` als Verweis oder Umbenennen eines Ordners).** Vorteil: wirklich atomar. Nachteil: ändert die Ablage aus ADR-0008, Verweise und Ordner-Umbenennen verhalten sich unter Windows und Linux verschieden; mehr Teile für einen Fall, den A ohnehin heilt.

**C: eine einzige Datei (Zertifikat + Schlüssel).** Nachteil: ADR-0008 hat vier Dateien entschieden; `ca.pem` bleibt öffentlich, eine Mischdatei wäre es nicht — für den Server-Teil gäbe es zwei Formen.

### Frage 1 und 2 — Erkennung und Prüfung

Hier gibt es keine echte Wahl: Frist und Laufzeit sind entschieden (ADR-0005), Prüfen vor dem Unterschreiben ist Pflicht. Zu entscheiden war nur der Ort (eine Regel in `Ausstellbedarf`, pur mit Uhr) und der Weg der Signaturprüfung: **Kette bauen** (`X509Chain`, `CustomRootTrust` mit `ca.pem`, `RevocationMode.NoCheck`, `IgnoreNotTimeValid`, Gültigkeit getrennt geprüft) statt nur Aussteller-Name vergleichen — der Namensvergleich erkennt kein fremdes Zertifikat mit gleichem Namen; und **öffentliche Schlüssel vergleichen** (SPKI-Bytes des Zertifikats gegen den aus dem Schlüssel abgeleiteten) statt auf eine Ausnahme von `CreateFromPem` zu bauen — deren Typ und Verhalten bei unpassendem Schlüssel ist nicht zugesichert (`CryptographicException` oder `ArgumentException`); der Test legt das fest, nicht diese ADR.

## Entscheidung

**Erneuerungsfrist und Laufzeit** bleiben wie ADR-0005: Server 1 Jahr, CA 10 Jahre, Neuausstellung beim Start, wenn die Restlaufzeit des Serverzertifikats **unter 30 Tagen** liegt (`NotAfter − jetzt < 30 Tage`; genau 30 Tage: keine Erneuerung). Erkannt wird **nur beim Start** — ein Prozess, der länger als 335 Tage läuft, läuft in den Ablauf (bewusste Lücke, siehe Konsequenzen).

**Prüfreihenfolge in `Ausstellbedarf.Bestimme(bestand, aktuell, jetzt)`** (pur, `jetzt` kommt von außen; erste zutreffende Regel gewinnt):

1. keine CA-Datei → CA + Server neu (Bestand).
2. `ca.pem` ohne `ca.key` oder umgekehrt → `Unmoeglich` (Bestand).
3. `ca.pem`/`ca.key` nicht lesbar **oder öffentliche Schlüssel verschieden** → `Unmoeglich`, Grund „ca.pem passt nicht zu ca.key“ (neu; vor jedem Unterschreiben).
4. CA abgelaufen oder noch nicht gültig (`jetzt` außerhalb `NotBefore…NotAfter`) → `Unmoeglich` (Frage 3, Option A).
5. `server.pem` oder `server.key` fehlt / nicht lesbar / Schlüssel passt nicht zum Zertifikat → `NurServer`, Grund nennt, was fehlt.
6. `server.pem` nicht von dieser CA signiert (Kette gegen `ca.pem` ohne Zeitprüfung scheitert) → `NurServer`, Grund „server.pem nicht von dieser Zertifizierungsstelle signiert“. Die CA bleibt, die Clients vertrauen weiter.
7. SAN weicht ab (Bestand) → `NurServer`.
8. `jetzt` vor `NotBefore` (Uhr zurückgestellt) oder `NotAfter − jetzt < 30 Tage` oder bereits abgelaufen → `NurServer`, Grund „läuft in N Tagen ab“ bzw. „abgelaufen“ bzw. „noch nicht gültig“.
9. sonst `Keine`.

Der Grund ist ein Satz im Protokoll; er enthält nie Schlüsselmaterial, nur Dateinamen, Daten und Tage.

**Deckelung durch die CA.** `NotAfter` des neuen Serverzertifikats ist `min(jetzt + 1 Jahr, ca.NotAfter)`; ein Blatt darf die CA nicht überleben (sonst bricht die Kette am Tag des CA-Endes, obwohl das Blatt „gültig“ aussieht). Folge in den letzten 30 Tagen der CA: jeder Start erneuert (Ablauf des Blatts bleibt unter 30 Tagen); das ist tragbar (ein Schlüsselpaar je Start) und kommt nur dort vor, wo ohnehin die Warnung steht (siehe Protokoll). Nicht entschieden und nicht Teil dieser Karte: Erneuerung der CA selbst.

**Gleiche CA, gleiches Vertrauen.** Neu ausgestellt wird mit `ca.key` und dem Ausstellerzertifikat aus `ca.pem` (Aussteller-Schlüsselkennung des Blatts = Schlüsselkennung der CA, schon im Bestand). `ca.pem` und `ca.key` werden bei `NurServer` nie geschrieben (Probe: Bytes vorher gleich nachher). Das Blatt bekommt ein **neues** Schlüsselpaar und eine neue Seriennummer; der Blatt-Pin des Browser-Treibers (ADR-0008, Frage 3) ändert sich damit je Erneuerung — die Testumgebung liest ihn ohnehin je Lauf.

**Austausch (Frage 4 → A).** `Zertifikatsablage.ErsetzeServer` schreibt beide Zwischendateien (Rechte vor dem ersten Byte, wie heute) und benennt **zuerst `server.key`, dann `server.pem`** um. Bricht der Prozess dazwischen ab, liegt neuer Schlüssel zum alten Zertifikat; Regel 5 erkennt das beim nächsten Start und stellt neu aus. Zwischendateien (`.server.*.neu`) übrig gebliebener Läufe werden beim nächsten Schreiben nicht gelesen und stören Regel 1–9 nicht; die Ablage räumt sie bei einem Fehler im selben Lauf weg (Bestand).

**Protokoll** (Ereignisnamen nach ADR-0017, Zeilenform nach ADR-0006, Felder klein und flach):

| Ereignis | Stufe | Wann | Felder |
|---|---|---|---|
| `zertifikate.bereit` (besteht) | Information | immer, nach dem Sicherstellen | `ordner`, `ausgestellt` (`Keine`/`NurServer`/`ZertifizierungsstelleUndServer`), **neu:** `server_ablauf` (UTC, ISO 8601), `restlaufzeit_tage` des Servers, `ca_ablauf` |
| `zertifikate.erneuert` | Information | bei `NurServer` | `grund` (Satz der Regel), `alter_ablauf` (falls ein Blatt lesbar war), `neuer_ablauf`, `san_anzahl` |
| `zertifikate.ca-laeuft-ab` | Warnung | CA-Restlaufzeit unter 90 Tagen | `ca_ablauf`, `restlaufzeit_tage` |
| `start.verweigert` (besteht) | — | Regel 3 oder 4 | Schlüssel `zertifikate`, Grund wie oben, Exit-Code 2 |

Keine Pfade zu Schlüsseln mit Inhalt, kein PEM, kein Fingerabdruck des privaten Schlüssels in einer Zeile.

**Sicherheit (Angriffsmatrix nicht nötig).** Die Karte öffnet keine Zugriffsgrenze: `ca.key` wird wie bisher im Prozess des Betreibers aus dem `0700`-Ordner gelesen und verlässt ihn nie (kein Endpunkt, keine Ausgabe, keine Zeile); I0005 gibt nur `ca.pem` aus. Neu ist nur, dass vor dem Unterschreiben Paar und Signatur geprüft werden — das schließt die Lücke, dass ein vertauschtes oder fremdes `ca.key` ein Blatt ausstellt, dem kein Client vertraut, ohne dass der Start es meldet.

## Konsequenzen

**Positiv:**
- Eine Regel an einem Ort (`Ausstellbedarf`), pur und mit gestellter Uhr testbar; kein Ablauf ohne Protokollzeile.
- Vertauschte, fremde oder halb geschriebene Dateien werden beim Start erkannt und, wo die CA heil ist, selbst geheilt; wo die CA betroffen ist, bleibt der Start stehen statt Vertrauen zu entziehen.
- Eine zweite Erneuerung nach der ersten ist `Keine` (Probe: byte-gleich).

**Negativ / Inkauf zu nehmen:**
- **Nur beim Start erkannt**: ein Prozess, der über das Ende des Serverzertifikats hinaus läuft, ohne neu gestartet zu werden, verliert TLS für neue Verbindungen. Das Protokoll zeigt `restlaufzeit_tage` bei jedem Start; ein Neuladen im Lauf (Kestrel-Zertifikatswechsel ohne Neustart) wäre ein eigener Slice. Vorschlag an den Director: Karte „Zertifikat im Lauf erneuern“ erst anlegen, wenn Betrieb über ein Jahr ohne Neustart zur Anforderung wird (Release-Aktualisierungen starten ohnehin neu).
- Nicht atomar über beide Dateien (Frage 4, A) — geheilt statt verhindert.
- Letzte 30 Tage der CA: Schlüsselgenerierung (RSA 2048) bei jedem Start.
- CA-Erneuerung bleibt Handarbeit des Betreibers (Verzeichnis leeren, allen Clients neu vertrauen lassen) — mit der Warnung 90 Tage vorher.

**Folgeentscheidungen / Aufgaben:**
- [ ] I0004 bauen nach den Bauhinweisen der Karte #4 (Ausstellbedarf mit Uhr, Paar-/Signaturprüfung, Deckelung, Reihenfolge im Austausch, Protokollzeilen).
- [ ] Prüfpunkt für den code-reviewer: `ca.key` erscheint in keiner Zeile, keine Prüfung mit `DangerousAcceptAnyServerCertificateValidator`, Chain-Prüfung ohne Zeit nur in Regel 6 (Zeit in Regel 8 getrennt).

## Quellen / Bezuege

- [ADR-0005](0005-https-mit-eigener-ca.md) (Laufzeiten, Frist), [ADR-0008](0008-zertifikatsablage-san-liste-und-treiberpruefung.md) (Ablage, Bedarf), [ADR-0011](0011-start-verweigern-exit-codes-und-reihenfolge.md) (Exit 2), [ADR-0017](0017-protokollzeile-ereignisname-abweisung-und-geheimnisse.md) (Ereignisnamen), [ADR-0006](0006-logging-mit-serilog.md) (Zeilenform)
- WBS `Dokumentation/Planung/kanbane.md` I0004 und Offene Fragen „Laufzeit und Erneuerungsfrist“, „Stammzertifikat ohne Schlüssel“
- Code: `Source/KanbanE.BL/Zertifikate/Ausstellbedarf.cs`, `Zertifikatsablage.cs`, `Zertifikatsaussteller.cs`, `ZertifikateSicherstellen.cs`; `Source/KanbanE.Web/Program.cs` (Zeile `zertifikate.bereit`)
- [A00019 Zertifikate](../Architektur/A00019-zertifikate.md)
