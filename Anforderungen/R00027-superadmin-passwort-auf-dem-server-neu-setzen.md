---
id: R00027
status: Neu
datum: 2026-12-01
---

# R00027: Superadmin-Passwort auf dem Server neu setzen

## Beschreibung

Hat niemand mehr das Passwort des Superadmins, setzt der Betreiber es auf dem Server mit `kanbanE --superadmin-passwort` neu: das Passwort wird zweimal ohne Anzeige eingegeben (am Terminal) oder als zwei Zeilen über die Standardeingabe geliefert, nie als Argument. Danach gelingt die Anmeldung nur noch mit dem neuen Passwort, alle Sitzungen des Superadmins sind beendet, und die Historie vermerkt den Notweg — ohne Passwort und ohne Hash. Der Befehl läuft neben einer laufenden Instanz, ohne sie anzuhalten.

Zahlt ein auf: [Vision](R00000-vision.md) — Superadmin betreibt die Instanz; Leitplanke 7 („Jede schreibende Aktion ist eine Transaktion; die Historie wird nie geändert“); Auftrag „Notweg: Ein Befehl auf dem Server setzt das Passwort des Superadmins neu … einen Weg über E-Mail gibt es nicht“.

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [Historie](../Dokumentation/Domaenenwissen/D00015-historie.md)
- [Ereignis](../Dokumentation/Domaenenwissen/D00016-ereignis.md)
- [Einrichtung](../Dokumentation/Domaenenwissen/D00012-einrichtung.md)

## User Stories

Als Superadmin, der sein Passwort verloren hat und Zugang zum Server der Instanz hat,
möchte ich es dort mit einem Befehl neu setzen,
damit ich die Instanz wieder verwalten kann, ohne Datenbank von Hand zu ändern und ohne dass ein altes Passwort oder eine alte Sitzung weiter gilt.

„Notweg“ heißt in dieser Anforderung: der Befehl `kanbanE --superadmin-passwort`. „Altes Passwort“ ist `altes-passwort-0815`, „neues Passwort“ `neues-passwort-2026`. Die Instanz läuft in allen Szenarien (Einrichtung abgeschlossen), außer wo anders genannt.

### US-1

**Passwort neu setzen**

- **Gegeben** eine laufende Instanz mit dem Superadmin `superadmin` und dem Passwort `altes-passwort-0815`
- **Wenn** ich auf dem Server `kanbanE --superadmin-passwort` aufrufe und zweimal `neues-passwort-2026` eingebe
- **Dann** endet der Befehl mit Exit-Code 0 und meldet „Superadmin-Passwort neu gesetzt · beendete Sitzungen: 0“ sowie den Hinweis zur Anmeldesperre
- **Und** die Anmeldung als `superadmin` gelingt mit `neues-passwort-2026` und scheitert mit `altes-passwort-0815`, ohne dass die Instanz neu gestartet wurde

### US-2

**Tippfehler ändert nichts**

- **Gegeben** die Instanz aus US-1
- **Wenn** ich `neues-passwort-2026` und als Wiederholung `neues-passwort-2027` eingebe
- **Dann** endet der Befehl mit Exit-Code 2 und der Zeile, dass die beiden Eingaben nicht übereinstimmen
- **Und** die Anmeldung gelingt weiter mit `altes-passwort-0815`, und die Historie hat keine neue Zeile

### US-3

**Offene Sitzungen enden**

- **Gegeben** der Superadmin ist in zwei Browsern angemeldet und der Benutzer `mi` in einem
- **Wenn** ich den Notweg mit `neues-passwort-2026` fahre
- **Dann** meldet der Befehl „beendete Sitzungen: 2“, beide Browser des Superadmins sind abgemeldet
- **Und** `mi` arbeitet ohne neue Anmeldung weiter

### US-4

**Die Historie vermerkt den Notweg**

- **Gegeben** die Instanz aus US-3, und ich arbeite am Server als Betriebssystem-Benutzer `betrieb`
- **Wenn** der Notweg gelingt
- **Dann** steht in der Historie genau ein Ereignis „Passwort per Notweg neu gesetzt“ zum Superadmin, ohne Handelnden (niemand war angemeldet), mit 2 beendeten Sitzungen und `betrieb`
- **Und** das Ereignis enthält weder das neue noch das alte Passwort noch einen Hash

### US-5

**Fehlbedienung und fehlende Voraussetzungen**

- **Gegeben** eine Instanz, die gestartet, aber noch nicht eingerichtet wurde (kein Superadmin)
- **Wenn** ich den Notweg fahre
- **Dann** endet der Befehl mit Exit-Code 2 und der Zeile, dass die Instanz noch keinen Superadmin hat und die Einrichtung im Browser ihn anlegt; geschrieben wird nichts

- **Gegeben** die Instanz aus US-1
- **Wenn** ich `kanbanE --superadmin-passwort neues-passwort-2026` aufrufe (Passwort als Argument)
- **Dann** endet der Befehl mit Exit-Code 2, `neues-passwort-2026` steht in keiner Ausgabe, und das alte Passwort gilt weiter

## Funktionale Anforderungen

- `kanbanE --superadmin-passwort` nimmt keinen Wert; ein folgendes Argument ohne `--`, ein doppelter Schalter und die Kombination mit `--stammzertifikat` ergeben Exit-Code 2 mit einer Zeile, die das Argument nicht wiederholt.
- Am Terminal wird zweimal ohne Anzeige gelesen, bis zu 3 Versuche; bei umgeleiteter Standardeingabe genau zwei Zeilen, ein Versuch, nur das Zeilenende wird entfernt.
- Je Zeile werden höchstens 4096 Zeichen gelesen; eine längere Zeile gilt als zu lang, der Rest wird nicht gelesen und nichts gehasht.
- Es gilt die Passwortregel der Einrichtung (12 bis 128 Zeichen); die Prüfung der Regel kommt vor dem Hash, gehasht wird genau einmal und vor dem Schreiben.
- Passwort ersetzen, alle Sitzungen des Superadmins löschen und das Ereignis `benutzer.passwort-notweg` anhängen geschieht in einer Transaktion; alle anderen Angaben des Superadmins bleiben unberührt.
- Der Notweg ersetzt bedingungslos (ohne Vergleich mit dem bisherigen Hash) und braucht keine gestoppte Instanz.
- Der Befehl liest die Startkonfiguration wie der Serverlauf, spielt keine Migrationen ein, öffnet weder Port, Zertifikate noch Protokolldatei und schreibt nur über den Startlogger auf die Konsole.
- Eine Umgebungsvariable mit dem Passwort wird nicht gelesen.

## Nicht-funktionale Anforderungen

- Sicherheit: das Passwort steht nie in Argument, Umgebung, Ausgabe, Fehlermeldung, Protokoll oder Historie; es gibt keinen HTTP-Weg zum Notweg; Zugriffsgrenze ist der Zugang zum Server (Konfiguration und Datenbank), eine Prüfung des Betriebssystem-Benutzers gibt es nicht (ADR-0035 „Rechte“).
- Betrieb: Exit-Codes nach ADR-0011 — 0 Erfolg, 2 Eingabe/kein Superadmin/Schema steht aus, 5 Datenbank nicht erreichbar, 1 Unerwartetes.

## Akzeptanzkriterien

Vorgeschlagene Testebene je Kriterium in Klammern; die endgültige Ebene nennt der entwickler im Bericht. „Laufende Instanz“ heißt: Programm als Kindprozess auf eigener Test-Datenbank, Einrichtung mit `altes-passwort-0815` abgeschlossen; „Notweg“ heißt: zweiter Prozess `kanbanE --superadmin-passwort` mit derselben Konfiguration und umgeleiteter Standardeingabe.

### Neu setzen

- [ ] Gegeben eine laufende Instanz, wenn der Notweg mit den zwei Zeilen `neues-passwort-2026` läuft, dann endet er mit Exit-Code 0, stdout zeigt `Superadmin-Passwort neu gesetzt · beendete Sitzungen: 0` und die Hinweiszeile zur Anmeldesperre, und ohne Neustart der Instanz gelingt die Anmeldung als `superadmin` mit `neues-passwort-2026` (200) und scheitert mit `altes-passwort-0815` (401). (Akzeptanztest gegen das echte Programm)
- [ ] Gegeben eine laufende Instanz, wenn der Notweg mit verschiedenen Zeilen (`neues-passwort-2026` / `neues-passwort-2027`), mit zweimal 11 bzw. zweimal 129 Zeichen, mit nur einer Zeile oder mit einer ersten Zeile aus 1 000 000 Zeichen läuft, dann endet er jeweils mit Exit-Code 2 und einer Zeile mit dem Grund (bei zu kurz bzw. zu lang mit 12 bzw. 128), die Anmeldung mit `altes-passwort-0815` gelingt weiter, und es entsteht keine Historienzeile; mit zweimal 12 und zweimal 128 Zeichen gelingt er; aus der Eingabe mit 1 000 000 Zeichen liest er höchstens 4096 Zeichen. (Akzeptanztest für verschieden und 11 Zeichen; Integrationstest am Interactor mit Fake-Eingabe für die übrigen Längen; Test der Standardeingabe-Umsetzung mit zählendem Strom für 4096)

### Sitzungen und Historie

- [ ] Gegeben der Superadmin mit zwei Sitzungen und `mi` mit einer, wenn der Notweg gelingt, dann lautet das Ergebnis „beendete Sitzungen: 2“, beide Sitzungen des Superadmins werden abgewiesen (401), die Sitzung von `mi` gilt weiter (200); läuft zeitgleich eine Anmeldung mit `altes-passwort-0815`, die ihr Passwort vor dem Notweg geprüft hat, so erhält sie keine Sitzung. (Integrationstest am Interactor gegen SQL Server; Wettlauf mit Haken zwischen Passwortprüfung und Sitzungsausstellung, nicht mit Threads)
- [ ] Gegeben der Superadmin mit zwei Sitzungen und der Betriebssystem-Benutzer `betrieb`, wenn der Notweg gelingt, dann steht in der Historie genau eine Zeile `benutzer.passwort-notweg` zum Superadmin, ohne Handelnden, mit `beendeteSitzungen` 2 und `osBenutzer` `betrieb`, ohne Passwort und ohne Hash; scheitert der Vorgang nach dem Ersetzen des Passworts (Haken wirft), dann sind Passwort, Sitzungen und Historie wie vorher. (Integrationstest am Interactor gegen SQL Server)

### Das Passwort bleibt geheim

- [ ] Gegeben eine laufende Instanz mit Protokollordner, wenn der Notweg mit zweimal `Marke-Notweg-4711` gelingt, dann steht `Marke-Notweg-4711` in keiner Zeile von stdout und stderr, in keiner Datei des Protokollordners und in keiner Historienzeile; wenn `kanbanE --superadmin-passwort Marke-Notweg-4711` aufgerufen wird, dann endet er mit Exit-Code 2, das Markenwort steht in keiner Ausgabe, und die Anmeldung mit `altes-passwort-0815` gelingt weiter. Positivkontrolle: dieselbe Suche findet ein gezielt in eine Datei des Protokollordners geschriebenes Markenwort. (Akzeptanztest gegen das echte Programm)

### Fehlerpfad

- [ ] Gegeben eine gestartete Instanz ohne Einrichtung (kein Superadmin), wenn der Notweg läuft, dann endet er mit Exit-Code 2 und der Zeile „Die Instanz hat noch keinen Superadmin; ihn legt die Einrichtung im Browser an.“, und weder Benutzer noch Historie haben eine neue Zeile; gegen eine leere Datenbank, auf der die Instanz nie lief, endet er mit Exit-Code 2 und dem Hinweis „Instanz zuerst einmal starten“, ohne eine Migration einzuspielen; ist die Datenbank nicht erreichbar, endet er mit Exit-Code 5; `--superadmin-passwort` zweimal oder zusammen mit `--stammzertifikat x.pem` ergibt Exit-Code 2 ohne Datei `x.pem`. (Akzeptanztest für kein Superadmin und nie gestartet; Integrationstest bzw. Unit „Sonderlauf erkennen“ für die übrigen)

## Betroffene Verzeichnisstruktur

- Logik: `Source/KanbanE.BL/Benutzer/Notweg/` (Interactor `SuperadminNotweg`, `IPassworteingabe`, Ergebnis), Repository-Erweiterung im Topic `Benutzer`; Schreiben der Historie in `Source/KanbanE.BL/Ereignisse/`; Migration in `Source/KanbanE.BL/Migrationen/`.
- Start: `Source/KanbanE.BL/Start/Sonderlauf.cs` (Erkennen, entsteht mit #5), `Source/KanbanE.Web/Start/` (Terminal- und Standardeingabe-Umsetzung), `Source/KanbanE.Web/Program.cs` als dünner Adapter.
- Tests: `Source/KanbanE.BL.Tests/Start/` (Unit), `Source/KanbanE.BL.IntegrationTests/Benutzer/Notweg/` und `…/Ereignisse/` (Integration), `Source/KanbanE.AcceptanceTests/Testfaelle/Benutzer/` (echtes Programm).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0333–B0340) und ADR-0035; welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Programmstart** (`Program.cs`): Sonderlauf erkennen (B0333) vor `Startkonfiguration.Lies`
   - 1.1 `--superadmin-passwort` → `Startkonfiguration.Lies` mit den übrigen Argumenten **ohne** den Schalter (B0339)
   - 1.2 Schalter mit Wert, doppelt oder mit `--stammzertifikat` → `StartVerweigertException` Code 2, Meldung ohne Argument
2. **Notweg** (Interactor `SuperadminNotweg`, B0337)
   - 2.1 Eingabe lesen (`IPassworteingabe`, B0338); fehlt eine Zeile → keine Eingabe; Zeile ≥ 4096 → zu lang
   - 2.2 gleich? sonst Eingaben verschieden
   - 2.3 `Passwortregel.Pruefe` → zu kurz / zu lang
   - 2.4 genau ein `Passwort.Hashe` vor der Transaktion
   - 2.5 Transaktion (B0336): `UPDATE … WHERE IstSuperadmin = 1` mit `OUTPUT INTO @Betroffen` → `DELETE dbo.Sitzung` der Betroffenen → `BenutzerEreignis` anhängen (B0335) → Commit; keine Zeile getroffen → kein Superadmin
3. **Ausgabe** (`Program.cs`): Erfolg zwei Zeilen auf stdout, Exit 0; Ausgänge → Code 2; SQL-Fehler 208 → Code 2 „Instanz zuerst einmal starten“; nicht erreichbar → 5; sonst 1 über `Startausgang`.

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Program.cs` (Verzweigung), `Sonderlauf` (Erkennen), `IBenutzerRepository` (neue Methode), Topic `Ereignisse` (neue Tabelle).

- `SuperadminNotweg` (Interactor, Integration) — Eingabe und Betriebssystem-Benutzer rein, Ausgang raus; kein `Console`, kein `Environment`.
  - `Task<Notwegausgang> SetzeNeuAsync(IPassworteingabe eingabe, string osBenutzer)`
- `IPassworteingabe` (Schnittstelle; Umsetzungen Terminal und Standardeingabe im Host, Fake im Test) — liefert Passwort und Wiederholung oder „keine Eingabe“ bzw. „zu lang“.
- `Notwegausgang` (DTO, immutable) — gesetzt mit Anzahl beendeter Sitzungen, Eingaben verschieden, zu kurz, zu lang, keine Eingabe, kein Superadmin.
- `IBenutzerRepository` (Ressource) — neue Methode: Superadmin-Hash bedingungslos ersetzen, Sitzungen löschen, Ereignis anhängen, eine Transaktion; Ergebnis ersetzt mit Anzahl oder kein Superadmin.
- Anhängen eines Benutzerereignisses im Topic `Ereignisse` (Ressource) — Transaktion, Art, betroffener Benutzer, Handelnder (optional), `NeuerWert`, Uhr.
- `Sonderlauf` (pure Operation in `Start`) — liefert zusätzlich „Superadmin-Passwort mit übrigen Argumenten“.

### Änderungen an bestehenden Klassen

- `Sonderlauf` (karte/5): dritter Ausgang, Fehler für zwei Sonderläufe.
- `IBenutzerRepository`, `BenutzerRepository` und ihre Testdoppel (`RepositoryMitHaken`): Notweg-Methode.
- `Program.cs`: Verzweigung, Ausgabe.

### Bauhinweise für den entwickler

- **Bau erst nach Merge von Karte #5** (I0005 bringt `Sonderlauf.cs` und die Verzweigung in `Program.cs`); sonst Konflikt in beiden Dateien.
- **Test zuerst** je Bubble, in dieser Reihenfolge: Sonderlauf (Unit), Migration und Ereignis anhängen (Integration), Repository mit Haken (Integration), Interactor mit Fake `IPassworteingabe` (Integration), Standardeingabe-Umsetzung mit zählendem Strom, zuletzt der Akzeptanztest am Programm.
- **Eingabe im Test ohne Terminal**: im Interactor-Test ein Fake `IPassworteingabe`; im Akzeptanztest der zweite Prozess mit `RedirectStandardInput = true`, zwei Zeilen schreiben, Strom schließen. Die Terminal-Umsetzung (`ReadKey(intercept: true)`) über eine Tastenquelle als Naht testen, nie mit echtem TTY.
- `Startkonfiguration.Lies` **ohne** den Schalter aufrufen — `AddCommandLine` nähme `--superadmin-passwort` sonst als Schlüssel und das nächste Argument als Wert oder würfe `FormatException`.
- **Markenwort-Probe mit Positivkontrolle**: die Suchfunktion des Tests muss ein gezielt platziertes Markenwort finden, sonst beweist „nirgends“ nichts.
- **Wettlauf deterministisch** (gemeinsames Gelerntes „Prüfen-dann-Handeln“): Haken in der Anmeldung zwischen Kandidat lesen und Sitzung tauschen, dort den Notweg fahren — keine Threads mit Barrier.
- Mutanten, die rot werden müssen: Sitzungs-`DELETE` entfernt, `IstSuperadmin`-Filter entfernt (zweiter Benutzer bekäme das Passwort), Transaktion entfernt (Haken-Test), Regel nach dem Hash (zählende Naht), Schalter nicht aus den Argumenten entfernt.
- Prüfpunkte für den code-reviewer (ADR-0035): kein `Console`/`Environment` im Interactor; Passwort nirgends in Log, Ausnahme, Meldung; `BenutzerEreignis` nur aus dem Topic `Ereignisse`; keine Protokolldatei im Sonderlauf.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“: Erkennen des Sonderlaufs ist pure Logik (Unit); Migration, Ereignis, Repository und Interactor laufen gegen SQL Server (Integration, Treiber in-process); gegen das echte Programm laufen Erfolg, Tippfehler, Markenwort und die Fehlerpfade ohne Superadmin bzw. ohne Schema. Kein Browser-E2E — keine Oberfläche, kein Hot Path.

**Kandidaten für Unit Tests:** `Sonderlauf` (Argumente → Ausgang).
**Integration:** Migration `BenutzerEreignis`, Ereignis anhängen, Repository-Notweg mit Haken, `SuperadminNotweg` mit Fake-Eingabe, Standardeingabe-Umsetzung mit zählendem Strom.
**Akzeptanz:** Testfälle in `Testfaelle/Benutzer` mit zweitem Programmprozess und umgeleiteter Standardeingabe.

## Abhängigkeiten

- Abhängig von: R00003 Superadmin-Passwort festlegen (I0012 — Code auf `main`); R00025 Stammzertifikat per Befehl ausgeben (I0005, Karte #5 — `Sonderlauf`, noch nicht auf `main`); R00005 Anmelden und abmelden (Sitzungstausch mit Hash-Gegenprüfung, ADR-0012); ADR-0004, ADR-0010, ADR-0011, ADR-0014, ADR-0019, ADR-0033, ADR-0035; Architektur A00085, A00021, A00023, A00026.
- Blockiert: keine Interaction mit `Braucht I0010`; I0020/I0021 lesen später `BenutzerEreignis`.

## Offene Fragen

- Keine für den Bau. Entschieden (Director #10, 2026-12-01, nach Empfehlung): die Historie wird in dieser Anforderung nicht angezeigt, die Anzeige kommt mit I0020/I0021; die Hinweiszeile zur Anmeldesperre bleibt.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- LIESMICH (I0011): Befehl, Eingabe ohne Echo, Warnung vor `echo … |` (Verlauf der Shell), Dateirechte der Konfiguration.

## Warum löst diese Anforderung das Problem? (Pflicht)

Auslöser: kanbanE kennt keine E-Mails und genau einen Superadmin; verliert er sein Passwort, kommt niemand mehr an Benutzer und Instanzvorgaben, und der einzige Ausweg wäre ein Eingriff in die Datenbank von Hand, der Sitzungen, Regel und Historie umgeht. Wenn ein Befehl auf dem Server das Passwort in einer Transaktion ersetzt, die Sitzungen des Superadmins beendet und das Ereignis anhängt, dann hat der Betreiber einen Weg, der die Passwortregel einhält, ein entwendetes Cookie mit entwertet und eine unveränderliche Spur hinterlässt. Weil das Passwort nur über eine Eingabe ohne Echo bzw. die Standardeingabe hereinkommt, landet es nicht in Prozessliste, Umgebung oder Protokoll. Der Hebel liegt am Server statt an der Anmeldung, weil nur dort die Zugriffsgrenze (Zugang zu Konfiguration und Datenbank) schon besteht und keine neue Angriffsfläche über HTTP entsteht.

## Missing-Docs

- `Console.ReadKey(intercept: true)` bei umgeleiteter Standardeingabe wirft `InvalidOperationException`; die Wahl über `Console.IsInputRedirected` ist im Projekt noch nicht erprobt.

## Notizen

**Verworfene Alternativen** (aus ADR-0035, dort mit Begründung):
- Passwort als Wert oder Umgebungsvariable — Prozessliste, Umgebung und Verlauf.
- Passwortdatei — Klartext auf dem Server; die Standardeingabe deckt Skripte schon ab.
- Zufallspasswort ausgeben — steht im Terminal-Verlauf, das Kriterium verlangt die zweimal gleiche Eingabe.
- Sitzungen behalten — ein entwendetes Cookie überlebte den Notweg.
- Historie in `BoardEreignis` oder nur im Protokoll — verfälscht Board-Abfragen bzw. ist nicht unveränderlich.

**Außerhalb dieses Slices:** Anzeige der Historie (I0020/I0021); Aufheben einer Anmeldesperre in der laufenden Instanz (die Zähler liegen in deren Speicher, ADR-0019 — nur Hinweiszeile).

**Umfang:** I0010: 8 Bubbles — 5 Standardmuster (2h), 3 unklar (2–4h): 16–22h, ungemessen (0 von 8 Werten belegt, Richtwerte).
