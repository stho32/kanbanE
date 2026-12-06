---
id: R00091
status: Erledigt
datum: 2026-12-05
---

# R00091: Port belegt — Quelle und Fehlernummer melden

## Beschreibung

Verweigert kanbanE den Start, weil der Port belegt ist (Exit-Code 4), dann nennt die Logzeile `start.verweigert` künftig auch, welche Stelle den Port belegt fand: die Port-Vorprobe vor den Migrationen oder das Binden des Webservers. Außerdem nennt sie die Fehlernummer des Betriebssystems. Die Zeile auf stderr bleibt Wort für Wort gleich. Dazu sichert ein Test ab, was heute schon gilt: Liegen auf einem Port nur noch TIME-WAIT-Reste einer beendeten Instanz, dann meldet die Port-Vorprobe ihn frei.

Anlass ist eine Beobachtung vom 2026-12-04 22:27. Beim Tausch einer Instanz auf Port 46780 verweigerte der Neustart zweimal mit Code 4, obwohl kein Listener mehr da war, nur TIME-WAIT-Verbindungen. Die Vermutung „die Vorprobe bindet ohne `ReuseAddress`“ hat der architekt am Code und per Probe widerlegt (A00023, Befund Karte #235). Welche der beiden Stellen damals den Port belegt fand und warum, lässt sich aus dem Protokoll nicht mehr lesen. Diese Anforderung macht den nächsten solchen Fall lesbar. Sie behebt ihn nicht.

Zahlt ein auf: [Vision](R00000-vision.md) — Leitplanken 11 (Logging) und 13 (von Hand gestartetes CLI-Programm): Ein verweigerter Start muss sich aus dem Protokoll erklären lassen.

### Domänenbezug
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md) — `start.verweigert` ist eine Protokollzeile mit neuen Feldern
- [Ereignisname (Protokoll)](../Dokumentation/Domaenenwissen/D00026-ereignisname-protokoll.md) — der Ereignisname `start.verweigert` bleibt unverändert

Begriffe, die das Glossar nicht führt (Betriebsbegriffe, kein Produktbegriff):
- **TIME-WAIT-Rest**: eine TCP-Verbindung, die die Serverseite zuerst geschlossen hat. Das Betriebssystem führt sie danach etwa 60 s im Zustand TIME_WAIT, mit dem Port der Instanz als lokalem Port. Ein Listener ist das nicht.
- **Quelle**: die Stelle, die den Port belegt fand — `vorprobe` (Port-Vorprobe vor den Migrationen, ADR-0011) oder `kestrel` (Binden des Webservers nach den Migrationen).
- **Fehlernummer**: die Nummer des Betriebssystems für den Fehler beim Binden (`SocketException.NativeErrorCode`, unter Linux 98 = `EADDRINUSE`), dazu der Name aus .NET (`SocketErrorCode`, hier `AddressAlreadyInUse`).

## User Stories

### US-1
**Neustart nach dem Beenden scheitert nicht an TIME-WAIT-Resten**

Als Betreiber, der eine Instanz beendet und auf demselben Port sofort neu startet, möchte ich, dass die Port-Vorprobe Reste beendeter Verbindungen nicht als belegten Port wertet. Sonst muss ich nach jedem Tausch eine Minute warten.

**Szenario: nur TIME-WAIT, kein Listener**
- **Gegeben** auf 127.0.0.1 Port P lief ein Server, der seine letzte Verbindung zuerst geschlossen hat und dann beendet wurde: im Betriebssystem steht eine Verbindung mit lokalem Port P im Zustand TIME_WAIT, und niemand lauscht auf P
- **Wenn** die Port-Vorprobe P für `127.0.0.1`, `localhost`, `0.0.0.0` und `::` prüft
- **Dann** meldet sie P jedes Mal frei
- **Und** die TIME-WAIT-Verbindung besteht danach noch (die Lage wurde wirklich geprüft)

**Szenario: echter Listener**
- **Gegeben** dieselbe Lage, und danach lauscht ein anderer Prozess auf P
- **Wenn** die Port-Vorprobe P prüft
- **Dann** weist sie P mit Code 4 ab

### US-2
**Die Logzeile nennt Quelle und Fehlernummer**

Als Betreiber, der einen verweigerten Start nachträglich aus dem Protokoll erklären will, möchte ich in der Logzeile lesen, welche Stelle den Port belegt fand und mit welcher Fehlernummer, damit ich einen echten Listener von einem flüchtigen Rest unterscheiden kann, ohne den Fall nachzustellen.

**Szenario: Vorprobe findet einen Listener**
- **Gegeben** eine leere Test-Datenbank und ein anderer Prozess, der auf 127.0.0.1 Port P lauscht
- **Wenn** ich `kanbanE --konfiguration <datei>` mit Port P starte
- **Dann** endet kanbanE mit Exit-Code 4
- **Und** auf stderr steht genau `kanbanE: Start verweigert (4): Port P auf 127.0.0.1 ist belegt.`
- **Und** die Logzeile `start.verweigert` trägt `code` 4, `quelle` `vorprobe`, `socketfehler` `AddressAlreadyInUse`, `fehlernummer` 98 (Linux) und als `ursache` denselben Text wie stderr nach dem Doppelpunkt

**Szenario: anderer Grund, keine Felder**
- **Gegeben** eine Konfiguration ohne den Schlüssel `port`
- **Wenn** ich kanbanE starte
- **Dann** endet es mit Exit-Code 2, und die Logzeile `start.verweigert` trägt weder `quelle` noch `socketfehler` noch `fehlernummer`

### US-3
**Belegt erst beim Webserver**

Als Betreiber möchte ich auch dann die Quelle lesen, wenn der Port erst zwischen Vorprobe und Webserver belegt wurde, damit ein Wettlauf mit einem anderen Prozess erkennbar ist.

**Szenario: Kestrel findet den Port belegt**
- **Gegeben** das Binden des Webservers scheitert mit der Ausnahmekette `IOException` → `AddressInUseException` → `SocketException` (`AddressAlreadyInUse`, 98)
- **Wenn** kanbanE daraus die Startverweigerung bildet
- **Dann** ist der Code 4, die stderr-Zeile lautet wie in US-2
- **Und** die Logzeile trägt `quelle` `kestrel`, `socketfehler` `AddressAlreadyInUse`, `fehlernummer` 98

## Funktionale Anforderungen

- Die Port-Vorprobe meldet einen Port frei, an dem nur TIME-WAIT-Reste liegen; ein Listener wird weiter mit Code 4 abgewiesen (Verhalten von heute, jetzt durch einen Test gesichert).
- Jede Verweigerung mit Code 4 trägt die Quelle (`vorprobe` oder `kestrel`).
- Jede Verweigerung mit Code 4 trägt `socketfehler` und `fehlernummer` der ersten `SocketException` in der Ausnahmekette. Fehlt eine solche, fehlen beide Felder; ein Wert wird nie erfunden.
- Die Logzeile `start.verweigert` bekommt die Felder `quelle`, `socketfehler` und `fehlernummer` nur bei Code 4; `code` und `ursache` bleiben, wie sie sind.
- Die stderr-Zeile und der Text der Startverweigerung bleiben Zeichen für Zeichen unverändert.

## Nicht-funktionale Anforderungen

- Betrieb: Exit-Codes und Ereignisname bleiben (ADR-0011, R00004). Skripte und Tests, die stderr oder `ursache` lesen, laufen unverändert.
- Sicherheit: Die neuen Felder enthalten nur Quelle, Fehlername und Zahl, keine Adresse aus fremden Eingaben und keine Verbindungszeichenkette.
- Keine neue Abhängigkeit.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene, die endgültige nennt der entwickler im Bericht. Der Programmstart ist selbst das Verhalten (Exit-Code, stderr und Logzeile gibt es nur am Prozess), deshalb läuft K3 als Akzeptanztest gegen das echte Programm; die Vorprobe ist die Operation hinter dem dünnen Adapter `Program.cs` und läuft als Integrationstest. Kein Browser.

### Vorprobe und TIME-WAIT (F0034)

- [ ] **K1 TIME-WAIT-Rest ist frei** (Integrationstest, Linux)
  - Gegeben ein Port P auf 127.0.0.1, an dem ein Listener eine Verbindung angenommen und die Serverseite zuerst geschlossen hat, danach Klient und Listener geschlossen: in `/proc/net/tcp` bzw. `/proc/net/tcp6` steht mindestens ein Eintrag mit lokalem Port P im Zustand `06` (TIME_WAIT) und keiner im Zustand `0A` (LISTEN). Wenn die Port-Vorprobe P prüft, je einmal mit `127.0.0.1`, `localhost`, `0.0.0.0` und `::`, dann meldet sie P frei. Der TIME-WAIT-Eintrag steht vor und nach jeder Prüfung.
  - Positivkontrolle der Lage: schließt in derselben Hilfe der Klient zuerst, steht kein TIME-WAIT-Eintrag mit lokalem Port P (Probe des planer, Python, 2026-12-05).
  - Ein Test muss rot werden können: ein Mutant, der den Rest als belegt wertet, macht K1 rot. Zwei Vorschläge: „die Vorprobe meldet belegt, sobald eine TCP-Verbindung mit lokalem Port P besteht (`IPGlobalProperties.GetActiveTcpConnections`)“ oder „Bind ohne `SO_REUSEADDR`“. Python-Probe 2026-12-05: ein Bind ohne `SO_REUSEADDR` auf den TIME-WAIT-Port scheitert mit errno 98, mit `SO_REUSEADDR` gelingt er. Welcher Mutant in .NET baubar ist, nennt der entwickler. .NET setzt `SO_REUSEADDR` vor jedem Bind selbst (235-architekt-1).
  - Heute: grün (Probe 235-architekt-1 auf eigenen Ports, .NET 10.0.100).
- [ ] **K2 Listener bleibt abgewiesen** (Integrationstest)
  - Gegeben die Lage aus K1, und danach lauscht ein `TcpListener` auf 127.0.0.1 Port P. Wenn die Port-Vorprobe P mit `127.0.0.1` prüft, dann wirft sie die Startverweigerung mit Code 4 und dem Text `Port P auf 127.0.0.1 ist belegt.`
  - Heute: grün.

### Quelle und Fehlernummer (F0035)

- [ ] **K3 Vorprobe nennt Quelle und Fehlernummer** (Akzeptanztest, echtes Programm)
  - Gegeben eine leere Test-Datenbank und ein Prozess, der auf 127.0.0.1 Port P lauscht. Wenn kanbanE mit P startet, dann endet es mit Exit-Code 4, auf stderr steht genau eine Zeile `kanbanE: Start verweigert (4): Port P auf 127.0.0.1 ist belegt.`, und die eine Logzeile `start.verweigert` trägt `code` 4, `quelle` `vorprobe`, `socketfehler` `AddressAlreadyInUse`, `fehlernummer` gleich der Nummer, die ein zweiter Bind auf P im Test selbst liefert (unter Linux 98), und `ursache` gleich `Port P auf 127.0.0.1 ist belegt.`
  - Rechenbeispiel: P = 51234 → stderr `kanbanE: Start verweigert (4): Port 51234 auf 127.0.0.1 ist belegt.`; Logzeile `{"ereignis":"start.verweigert", …, "code":4, "quelle":"vorprobe", "socketfehler":"AddressAlreadyInUse", "fehlernummer":98, "ursache":"Port 51234 auf 127.0.0.1 ist belegt."}` (Reihenfolge der Felder beliebig).
  - Heute: rot an `quelle` (das Feld fehlt; `Program.cs:55` schreibt nur `code` und `ursache`). Grün bleiben heute schon Exit-Code, stderr und `ursache`.
- [ ] **K4 Webserver nennt Quelle `kestrel`** (Unit-Test der Abbildung)
  - Gegeben die Ausnahmekette, die Kestrel beim belegten Port wirft (`IOException` → `AddressInUseException` → `SocketException` mit `AddressAlreadyInUse`, 98; im Test von `KanbanE.BL` nachgebaut als `IOException` → `InvalidOperationException` → `SocketException`, weil `AddressInUseException` von `InvalidOperationException` erbt und `KanbanE.BL` ASP.NET nicht kennt). Wenn daraus die Startverweigerung und der Startausgang gebildet werden, dann ist der Code 4, die Zeile lautet `kanbanE: Start verweigert (4): Port 51234 auf 127.0.0.1 ist belegt.`, und die Diagnose nennt `kestrel`, `AddressAlreadyInUse`, 98.
  - Grenze: am Programm ist der Wettlauf „Listener erst nach der Vorprobe“ nicht deterministisch herstellbar (B0058); die Weiche in `Webanwendung.StarteAsync` bleibt ein dünner Adapter, den der code-reviewer liest.
  - Heute: rot (es gibt keine Quelle).
- [ ] **K5 Ohne `SocketException` keine erfundene Nummer** (Unit-Test der Abbildung)
  - Gegeben eine Ausnahmekette ohne `SocketException` (`IOException` → `InvalidOperationException`). Wenn daraus die Startverweigerung mit Code 4 gebildet wird, dann nennt die Diagnose die Quelle, aber weder `socketfehler` noch `fehlernummer`.
  - Heute: rot (es gibt keine Diagnose).
- [ ] **K6 Andere Codes ohne die Felder** (Akzeptanztest, echtes Programm)
  - Gegeben eine Konfiguration ohne den Schlüssel `port`. Wenn kanbanE startet, dann endet es mit Exit-Code 2, und die Logzeile `start.verweigert` trägt weder `quelle` noch `socketfehler` noch `fehlernummer`.
  - Heute: grün (die Felder gibt es noch nicht); K6 hält fest, dass sie nur bei Code 4 kommen.
- [ ] **K7 Bestand unverändert**
  - Gegeben die bestehenden Tests zu R00004 (`StartVerweigernTests`, `PortprobeTests` beider Testprojekte, `StartausgangTests`, `ProtokollSchreibenTests` mit `start.verweigert`, `AuslieferungStartTests`). Wenn sie nach dem Bau laufen, dann sind sie ohne Änderung an ihren Erwartungen grün; insbesondere bleibt `ursache` gleich dem stderr-Text (Treiber `Startverweigerung`).

## Betroffene Verzeichnisstruktur

- Topic `Start`: `Source/KanbanE.BL/Start/` (`StartVerweigertException`, `Startausgang`, `Portprobe`), [A00023](../Dokumentation/Architektur/A00023-start.md).
- Einstieg: `Source/KanbanE.Web/Program.cs` (Logzeile `start.verweigert`, Zeile 55) und `Source/KanbanE.Web/Start/Webanwendung.cs` (`StarteAsync`, Zeilen 199–208), beide dünne Adapter.
- Tests: `Source/KanbanE.BL.Tests/Start/` (Abbildung), `Source/KanbanE.BL.IntegrationTests/Start/PortprobeTests.cs` (TIME-WAIT, Quelle `vorprobe`), `Source/KanbanE.AcceptanceTests/Testfaelle/Start/StartVerweigernTests.cs` und `Treiber/Startverweigerung.cs`.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (F0034: B0891, B0892; F0035: B0893–B0895); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Regressionsschutz zuerst** (F0034)
   - 1.1 Testhilfe: Port mit TIME-WAIT der Serverseite herstellen und den Zustand aus `/proc/net/tcp`/`tcp6` lesen (B0891)
   - 1.2 Integrationstest über die vier Adressarten, mit Listener-Gegenprobe und Mutant (B0892)
2. **Diagnose** (F0035)
   - 2.1 Fehlernummer aus der Ausnahmekette lesen: erste `SocketException` → Socketfehler und Fehlernummer, sonst keine (B0893)
   - 2.2 `StartVerweigertException.PortBelegt` nimmt die Quelle; die Vorprobe übergibt `vorprobe`, `Webanwendung.StarteAsync` übergibt `kestrel`; der Text bleibt (B0894)
   - 2.3 `Startausgang` reicht die Diagnose durch; `Program.cs` schreibt die drei Felder nur, wenn sie da sind (B0895)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Program.cs:52–58` (`catch` → `Startausgang` → Logzeile und stderr); `Webanwendung.StarteAsync` (Filter `AddressInUseException`); `Portprobe.BindeKurz` (Filter `AddressAlreadyInUse`).

- `Portquelle` (Aufzählung) — `Vorprobe`, `Kestrel`; im Protokoll klein geschrieben.
- `Portbelegung` (DTO, immutable) — Quelle, Socketfehler und Fehlernummer (beide optional).
  - `static Portbelegung Aus(Portquelle quelle, Exception fehler)`
- `StartVerweigertException` — bekommt eine optionale `Portbelegung`.
  - `static StartVerweigertException PortBelegt(string adresse, int port, Portquelle quelle, Exception ursache)`
- `Startausgang` — trägt die `Portbelegung` der Verweigerung weiter (nur Code 4).

Namen und Schnitt wählt der entwickler nach `csharp-stil`; der Entwurf zeigt nur, dass Text und Diagnose getrennt bleiben.

### Änderungen an bestehenden Klassen

- `StartVerweigertException.PortBelegt`: neuer Parameter Quelle; `Message` unverändert.
- `Portprobe.BindeKurz`: übergibt `vorprobe`.
- `Webanwendung.StarteAsync`: übergibt `kestrel`.
- `Startausgang.Abbilden`: reicht die Diagnose durch. `SchuetzeDiagnose` (Notweg) ist nicht betroffen, dort gibt es keinen Code 4.
- `Program.cs`: Logzeile mit den drei Feldern bei Code 4.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: Unit-Tests für die Abbildung (Kette → Fehlernummer, Quelle `kestrel`, Leerfall), Integrationstests für die Vorprobe gegen echte Sockets (TIME-WAIT, Listener, Quelle `vorprobe`), ein Akzeptanztest am Programm für die Logzeile (Code 4 mit Feldern, Code 2 ohne). Kein Browser. TIME-WAIT-Test nur unter Linux (`/proc/net/tcp`); unter Windows wird er übersprungen und sagt das.

**Kandidaten für Unit Tests (pure Logik nach IOSP):** Lesen der Fehlernummer aus der Ausnahmekette, Bildung des Startausgangs mit Diagnose.
**Integration:** `Portprobe` gegen echte Sockets.
**E2E:** keiner im Browser; Programmstart als Akzeptanztest (K3, K6).

## Abhängigkeiten

- Abhängig von: R00004 Start verweigern bei Fehler (I0002 grün).
- Blockiert: keine. Ein Wiederholen beim Binden (Variante 2 der Architektur) ist erst zu erwägen, wenn ein neuer Fall mit dieser Diagnose einen flüchtigen Rest zeigt.

## Offene Fragen

- keine. Die Frage „Wiederholen bei Code 4?“ hat der Director nach der Empfehlung des architekt entschieden: erst nach der Diagnose (Kommentar 2026-12-05 03:47 an Karte #235).

## Manuelle Vorbereitungstätigkeiten

- keine

## Manuelle Nachbereitungstätigkeiten

- Beim nächsten verweigerten Start mit Code 4 ohne Listener: Logzeile `start.verweigert` lesen und Quelle und Fehlernummer an die Karte des Directors hängen.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser ist ein Neustart, der zweimal mit „Port belegt“ scheiterte, obwohl kein Listener mehr da war. Die naheliegende Ursache (Bind ohne `ReuseAddress`) ist widerlegt. Die Meldung entsteht an zwei Stellen und sieht an beiden gleich aus. Wenn die Logzeile Quelle und Fehlernummer trägt, dann zeigt der nächste Fall, ob die Vorprobe oder der Webserver scheiterte und mit welchem Fehler. Damit lässt sich gezielt entscheiden, ob ein Wiederholen beim Binden (Variante 2) hilft oder ein fremder Listener im Spiel ist, statt auf Verdacht Wartezeiten einzubauen, die einen echten Konflikt verdecken. Der Test aus F0034 hält zugleich fest, dass TIME-WAIT-Reste die Vorprobe nicht aufhalten. So kann eine spätere Änderung an der Vorprobe genau diesen Fehler nicht unbemerkt einführen.

## Missing-Docs

- Wann .NET unter Linux `SO_REUSEADDR` setzt (vor jedem `Bind`, auch nach `SetSocketOption(ReuseAddress, false)`), ist nur per strace belegt (235-architekt-1), nicht aus der Dokumentation.
- Ob `SocketException.NativeErrorCode` unter Linux die errno (98) oder die Windows-Nummer (10048) liefert: K3 vergleicht deshalb mit der Nummer eines zweiten Binds im Test selbst statt mit einer festen Zahl.

## Notizen

**Herkunft:** Karte #235 (Label `betrieb`), Architektur 235-architekt-1 (Commit 36cd234f, A00023), Entscheidung des Directors 2026-12-05 für Variante 1.

**Weiche:** fehlt, nicht falsch gebaut. R00004 sagt zu TIME-WAIT nichts zu, und das Verhalten hält nach der Probe. Es fehlt die Diagnose, deshalb eine neue Interaction I0230 und kein `aus-bug` an R00004.

**Feldnamen:** drei Felder (`quelle`, `socketfehler`, `fehlernummer`) statt eines zusammengesetzten Texts, weil Tests und Skripte Zahl und Name getrennt lesen und die Zahl je Betriebssystem verschieden ist. `ursache` bleibt gleich dem stderr-Text, weil der Treiber `Startverweigerung` genau das prüft.

**Verworfene Alternativen** (Architektur 235-architekt-1):
- Wiederholen beim Binden (bis 3 s): heilt flüchtige Reste, verdeckt aber die Ursache und verzögert die Abweisung eines echten Listeners — erst nach der Diagnose.
- `ReuseAddress` ausdrücklich setzen: wirkungslos, .NET setzt es schon.
- Vorprobe weglassen: bricht ADR-0011 (Port vor Migrationen).
- Quelle und Fehlernummer in die stderr-Zeile: ändert eine Zeile, die Skripte und Tests wörtlich lesen.
- Betriebsseite (Demo-Tausch wartet, bis der Vorgänger weg ist): fährt der Director ohne Code.
