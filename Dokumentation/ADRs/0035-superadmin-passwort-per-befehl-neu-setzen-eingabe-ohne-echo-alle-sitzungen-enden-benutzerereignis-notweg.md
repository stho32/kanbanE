# ADR-0035: Superadmin-Passwort per Befehl neu setzen — Eingabe ohne Echo (Terminal oder Standardeingabe), alle Sitzungen des Superadmins enden, Historie als `BenutzerEreignis`, keine Protokolldatei

**Status**: Akzeptiert
**Datum**: 2026-12-01
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber, Karte #10)
**Kontext-Anforderung**: — (WBS I0010; Auftrag „Superadmin“, Notweg; Vision Leitplanken 6, 7, 15, Nicht-Ziel „keine E-Mails“)
**Erprobt durch**: — (jede Festlegung ist am Bau prüfbar; die Wettläufe belegen Integrationstests mit Haken)
**Ergänzt**: ADR-0004 (Sonderlauf), ADR-0010 (Passwort, Sitzungen), ADR-0011 (Exit-Codes), ADR-0014 (Historie), ADR-0033 (Sonderlauf-Einstieg)

## Kontext

Der Auftrag verlangt einen Notweg: „Ein Befehl auf dem Server setzt das Passwort des Superadmins neu … Wer Zugang zum Server hat, kann ohnehin alles; einen Weg über E-Mail gibt es nicht.“ (`Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitt Superadmin). ADR-0004 nennt den Sonderlauf `--superadmin-passwort` ohne Serverlauf, ADR-0011 die Exit-Codes, ADR-0033 den Einstieg in `Program.cs` vor `Startkonfiguration.Lies` („zwei Sonderläufe zugleich ergeben Exit 2“), ADR-0010 „Neusetzen des Passworts (I0010 …) löscht seine Sitzungen in derselben Transaktion“. Offen waren: wie das Passwort in den Prozess kommt, ohne in Prozessliste, Umgebung oder Protokoll zu stehen; was „Historie“ für einen Vorgang ohne Board bedeutet (ADR-0014 kennt nur Board, Aufgabe, Spaltenwechsel); ob der Befehl die Datei-Protokolle der laufenden Instanz mitbenutzt; was mit einer laufenden Instanz geschieht.

Der Befehl öffnet eine Zugriffsgrenze: er setzt ein Passwort an der Anmeldung vorbei. Er ist nur auf dem Server erreichbar (Prozess mit Zugang zur Konfiguration und zur Datenbank), nie über HTTP.

## Optionen

### Frage 1 — wie kommt das Passwort in den Prozess?

**A: Abfrage ohne Echo; auf einem Terminal zeichenweise ohne Anzeige, bei umgeleiteter Standardeingabe zwei Zeilen (Passwort, Wiederholung). Gewählt.**
- Stärke: nichts in Prozessliste (`ps`), Umgebung (`/proc/<pid>/environ`) oder Befehlsverlauf der Shell; die Zweiteingabe fängt Tippfehler; die Standardeingabe macht den Befehl ohne Terminal prüfbar (Test, Skript, `ssh` ohne `-t`).
- Schwäche: wer das Passwort per `echo … | kanbanE --superadmin-passwort` übergibt, legt es selbst in den Verlauf; der Befehl kann das nicht verhindern (Hinweis in der LIESMICH, I0011).

**B: Passwort als Wert (`--superadmin-passwort <pw>`) oder Umgebungsvariable.** Stärke: einfachste Automatik. Schwäche: Prozessliste, Verlauf, Umgebung — ADR-0004 schließt genau das aus („nie in der Prozessliste“). Verworfen.

**C: Passwortdatei (`--passwort-datei <pfad>`).** Stärke: skriptbar ohne Verlauf. Schwäche: eine Klartextdatei auf dem Server, die jemand liegen lässt; die Standardeingabe deckt das Skript (`< datei`) schon ab. Verworfen.

**D: Zufallspasswort erzeugen und ausgeben.** Stärke: nie schwach. Schwäche: Ausgabe im Terminal-Verlauf; das Kriterium der Karte verlangt die zweimal gleiche Eingabe. Verworfen.

### Frage 2 — was geschieht mit den Sitzungen des Superadmins?

**A: Alle enden, in derselben Transaktion. Gewählt.** Stärke: der Notweg wird gefahren, weil das Passwort verloren ist oder in falsche Hände geriet; eine offene Sitzung (auch ein entwendetes Cookie) wäre danach das einzige, was den neuen Zustand unterläuft; ADR-0010 legt „Neusetzen löscht die Sitzungen“ fest. Schwäche: ein Superadmin, der in dem Moment im Browser arbeitet, wird abgemeldet (der Befehl läuft nur, wenn jemand ihn bewusst anstößt).
**B: Sitzungen bleiben.** Schwäche: ein gestohlenes Cookie überlebt die Gegenmaßnahme. Verworfen (anders als bei ADR-0018 gibt es hier keine „aufrufende“ Sitzung, die man schonen müsste).

### Frage 3 — wo steht „die Historie vermerkt den Notweg“?

**A: Neue anhängende Tabelle `dbo.BenutzerEreignis` (Gegenstand Benutzer), geschrieben vom Topic `Ereignisse`. Gewählt.** Stärke: ADR-0014 verlangt je Gegenstand eine typisierte Tabelle mit gemeinsamem Kopf (`Nr` aus `EreignisNr`, Zeitpunkt, Nachgetragen, Handelnder, Art), `INSTEAD OF`-Trigger, Bezugs-Id ohne Fremdschlüssel; spätere Benutzer-Vorgänge (I0020 Passwort durch den Superadmin setzen, I0021 Löschen, I0019 Anlegen) hängen dort an, ohne neue Tabelle. Schwäche: eine Migration und ein Schreibweg mehr, solange nichts die Zeilen liest (die Anzeige gehört zu einer späteren Karte).
**B: `BoardEreignis` mit `BoardId = 0` oder `NULL`.** Schwäche: die Spalte ist `NOT NULL` und bedeutet „Board“; ein Platzhalter verfälscht jede Abfrage über Boards (Verlauf, Berichte). Verworfen.
**C: Nur die Protokolldatei.** Schwäche: das Kriterium sagt „Historie“; das Protokoll ist nicht unveränderlich, rotiert und wird gelöscht (ADR-0034). Verworfen.

### Frage 4 — Konfiguration, Protokoll, laufende Instanz

- **Konfiguration**: der Befehl liest die volle Startkonfiguration (`Startkonfiguration.Lies`, ohne den Schalter) — er braucht `datenbank`; ein zweiter, schmalerer Leser wäre ein zweiter Weg mit eigenen Fehlern. Anders als bei `--stammzertifikat` (ADR-0033, Frage 1 A) gibt es hier keinen Grund, ohne Datenbankangabe zu laufen. Schwäche: ein fehlender `port` verweigert auch den Notweg (Exit 2) — die Datei ist für den Serverstart ohnehin unvollständig.
- **Protokoll**: nur der Startlogger (Konsole). Der Befehl öffnet **nie** die Protokolldatei: eine laufende Instanz hält sie mit dem rollierenden, nicht geteilten Datei-Ziel offen (`Protokollaufbau`, ADR-0006/0034), ein zweiter Schreiber scheiterte oder verdrängte sie. Beleg ist die Historie.
- **Laufende Instanz**: der Befehl **verlangt keine gestoppte Instanz** (der Server ist oft der Grund, warum man sich aussperrt). Keine Port-Vorprobe, keine Migrationen, keine Zertifikate.

## Entscheidung

**Gewählt: Eingabe A, Sitzungen A, Historie A, volle Startkonfiguration, keine Protokolldatei, läuft neben der Instanz.**

### Form

`kanbanE --superadmin-passwort [--konfiguration <pfad>] [weitere Konfigurationsschalter]`. Der Schalter nimmt **keinen Wert**: folgt ihm ein Argument, das nicht mit `--` beginnt, oder steht er zweimal, oder zusammen mit `--stammzertifikat`, endet der Lauf mit Exit 2 und einer Zeile, die das Argument **nicht wiederholt** (es könnte das Passwort sein). Eine Umgebungsvariable `KANBANE_SUPERADMIN_PASSWORT` wird nicht gelesen und bleibt wirkungslos. Die Erkennung ist eine reine Operation im Topic `Start` (derselbe Einstieg, der mit I0005 entsteht; er liefert „Serverlauf“, „Stammzertifikat mit Ziel“ oder „Superadmin-Passwort“ und die übrigen Argumente ohne den Sonderlauf-Schalter).

### Eingabe

- **Terminal** (Standardeingabe nicht umgeleitet): Aufforderung auf stderr, Zeichen über `Console.ReadKey(intercept: true)` ohne Anzeige (Rückschritt löscht, Enter beendet, kein Sternchen); zweimal. Bei Abweichung der beiden Eingaben oder verletzter Regel bis zu **3** Versuche, danach Exit 2. Strg+C beendet vor dem Schreiben (nichts verändert).
- **Umgeleitet**: genau zwei Zeilen von der Standardeingabe (Passwort, Wiederholung), nur Zeilenende `\n` bzw. `\r\n` entfernt, sonst nichts (Leerzeichen am Rand gehören zum Passwort); keine Aufforderung; ein einziger Versuch. Fehlt eine Zeile (Ende der Eingabe): Exit 2 „keine Eingabe“.
- **Grenze vor dem Lesen**: je Zeile werden höchstens **4096** Zeichen gelesen; erreicht eine Zeile die Grenze, gilt sie als „zu lang“ (Exit 2), der Rest wird nicht mehr gelesen und nichts gehasht. Das gilt für beide Wege.
- Das Lesen ist eine Schnittstelle `IPassworteingabe` im Topic (Fake im Test, Terminal- und Standardeingabe-Umsetzung im Host); der Interactor kennt kein `Console`.

### Regeln und Ablauf (Interactor `SuperadminNotweg`)

1. Beide Eingaben lesen; **ungleich → Exit 2** („Die beiden Eingaben stimmen nicht überein“).
2. `Passwortregel.Pruefe` (12–128 Zeichen, dieselbe Regel wie I0012/I0016/I0020; Reihenfolge wie ADR-0018: Regel vor Hash) → `ZuKurz`/`ZuLang` ergeben Exit 2 mit der Mindest- bzw. Höchstzahl in der Zeile.
3. **Genau ein** Hash (`Passwort.Hashe`, ADR-0010) **vor** der Transaktion; kein Prüfplatz und keine Bremse (kein Angreifer-Pfad, kein Raten).
4. **Eine Transaktion** ([X00007](../Architektur/Aspekte/X00007-transaktionen-und-nebenlaeufigkeit.md)): `UPDATE dbo.Benutzer SET PasswortHash = @neu OUTPUT INSERTED.Id INTO @Betroffen WHERE IstSuperadmin = 1` (**bedingungslos**, kein Vergleich auf den alten Hash — der Notweg gewinnt gegen jede gleichzeitige Änderung); dann `DELETE dbo.Sitzung WHERE BenutzerId IN (SELECT Id FROM @Betroffen)` (zählt `n`); dann `Ereignisse` hängt ein `BenutzerEreignis` an; Commit. `MussPasswortAendern` und alle anderen Spalten bleiben unberührt. Scheitert ein Schritt, bleibt keiner.
5. **Kein Superadmin** (`UPDATE` trifft keine Zeile): Exit 2, „Die Instanz hat noch keinen Superadmin; ihn legt die Einrichtung im Browser an.“ Nichts geschrieben. **Mehrere** Superadmins kann es nicht geben (gefilterter Unique-Index, ADR-0010); der Befehl behandelt die Zeile über `IstSuperadmin = 1`, nicht über den Anmeldenamen, und stützt sich nicht auf eine Zählung im Code.
6. **Datenbank nicht erreichbar** → Exit 5 (ADR-0011); **Schema steht aus** (SQL-Fehler 208 „ungültiger Objektname“ auf `dbo.Benutzer` oder `dbo.BenutzerEreignis`: die Instanz wurde mit dieser Programmversion noch nie gestartet) → Exit 2 mit dem Hinweis „Instanz zuerst einmal starten“ (wie ADR-0033 ohne CA); der Befehl spielt **nie** Migrationen ein. Alles Unerwartete → Exit 1.
7. Ausgabe nach Erfolg auf stdout, **Exit 0**: `Superadmin-Passwort neu gesetzt · beendete Sitzungen: <n>` und eine zweite Zeile „Hinweis: Eine laufende Instanz hebt eine Anmeldesperre erst nach Ablauf (höchstens 15 Minuten) oder nach Neustart auf.“ (die Zähler der Fehlversuchsbremse liegen im Speicher der Instanz, ADR-0019; der Befehl erreicht sie nicht). Meldungen der Fehler über `Startausgang` unverändert (`kanbanE: Start verweigert (2): …`, ohne Passwort).

### Historie

`dbo.BenutzerEreignis` mit der Migration `0008_benutzer_ereignis.sql` (Nummer: nächste freie auf dem Stand des Baus): `Nr` (Vorgabe `NEXT VALUE FOR dbo.EreignisNr`, Primärschlüssel), `Zeitpunkt`, `GeschriebenAm` (beide die Uhr der Anwendung, `CHECK (Zeitpunkt <= GeschriebenAm)`), `Nachgetragen BIT` (hier immer 0), `BenutzerId INT NULL` (Handelnder; **NULL = niemand angemeldet, der Server**), `PersonId INT NULL`, `BetroffenerBenutzerId INT NOT NULL` (ohne Fremdschlüssel, ADR-0014), `Art VARCHAR(64)`, `AlterWert`, `NeuerWert NVARCHAR(MAX)`; Index `(BetroffenerBenutzerId, Nr)`; `INSTEAD OF UPDATE, DELETE`-Trigger mit `THROW 50001` als `EXEC(N'…')` ohne `GO`. Zeile des Notwegs: `Art = 'benutzer.passwort-notweg'`, `NeuerWert = {"beendeteSitzungen":<n>,"osBenutzer":"<Betriebssystem-Benutzer des Prozesses>"}`, `AlterWert` leer. Nie ein Passwort, nie ein Hash. Der Betriebssystem-Benutzer ist die einzige Auskunft darüber, wer am Server gearbeitet hat; er kommt als Parameter vom Host (`Environment.UserName`), der Interactor ruft ihn nicht selbst. Geschrieben wird nur über das Topic `Ereignisse` (Architekturtest R4 aus ADR-0014 gilt auch hier); nach dem Commit gibt es **keine Meldung an den Verteiler** (kein Board, anderer Prozess, kein Strom-Abonnent betroffen).

### Rechte

Es gibt keine Anmeldung und keine Rechteprüfung im Programm: wer den Befehl ausführen kann, hat Zugang zum Server, liest die Konfiguration mit den Datenbank-Zugangsdaten und erreicht die Datenbank — das ist die Zugriffsgrenze (Auftrag: „Wer Zugang zum Server hat, kann ohnehin alles“). Der Befehl prüft **nicht** den Betriebssystem-Benutzer (ein Vergleich mit dem Eigner der Datei wäre Scheinschutz, `root` und die Datenbank selbst gehen daran vorbei). Schutz der Zugangsdaten ist Betrieb: Konfigurationsdatei nur für den Betreiber lesbar (Hinweis in der LIESMICH, I0011). Es gibt keinen HTTP-Weg zum Notweg.

## Konsequenzen

**Positiv:**
- Das Passwort steht nie in Argument, Umgebung, Prozessliste, Protokoll, Ausgabe, Fehlermeldung oder Historie.
- Der Notweg wirkt sofort auf eine laufende Instanz (jede Anfrage liest die Sitzung aus der Datenbank, ADR-0010); eine Anmeldung, die mit dem alten Passwort zeitgleich läuft, scheitert beim Ausstellen der Sitzung, weil `TauscheSitzungAsync` den erwarteten alten Hash gegenprüft (ADR-0012).
- `BenutzerEreignis` ist der Haken für alle weiteren Benutzer-Vorgänge.

**Negativ / Inkauf zu nehmen:**
- Wer das Passwort über eine Pipe liefert, legt es selbst in den Verlauf.
- Die Protokolldatei der Instanz zeigt den Notweg nicht; nur die Historie.
- Eine Sperre der Fehlversuchsbremse in der laufenden Instanz bleibt bis zum Ablauf oder Neustart (Hinweiszeile).
- Zwei gleichzeitige Notwege gewinnen letzter zuerst: beide schreiben Zeile und Ereignis, das später committete Passwort gilt; zwei Historiezeilen belegen das.
- Ein Superadmin, der gerade arbeitet, wird abgemeldet.
- Die Migration `0008` ist eine Nummer, um die parallele Karten konkurrieren können; wer später merget, nummeriert um.
- Die Historie hat noch keinen Leser (Anzeige gehört zu I0020/I0021).

**Durchsetzung:**
- Akzeptanztest am Programm (Standardeingabe, ohne Terminal), je einmal rot gewesen: Neu setzen → Exit 0, Anmeldung mit neuem 200, mit altem 401; Eingaben ungleich → Exit 2, altes Passwort gilt; `--superadmin-passwort <Markenwort>` → Exit 2, Markenwort in keiner Ausgabe; erfolgreicher Lauf: Markenwort in keiner Ausgabe, keiner Protokolldatei, keiner Historienzeile.
- Integrationstest `SuperadminNotweg` gegen SQL Server: Sitzungen enden (zweiter Benutzer unberührt), genau eine Zeile `benutzer.passwort-notweg`, `THROW` nach dem `UPDATE` → Hash, Sitzungen und Ereignis unverändert; kein Superadmin → nichts geschrieben; Haken: Anmeldung mit altem Passwort zwischen Prüfung und Sitzungsausstellung → keine Sitzung.
- Grenzprobe der Eingabe: Zeile mit 128 / 129 / 4096 / 1 000 000 Zeichen → gültig / zu lang / zu lang ohne Hash / zu lang, Rest ungelesen.

**Folgeentscheidungen / Aufgaben:**
- [ ] Anforderung für I0010 (Vorschlag im Bericht); der Bau folgt dem Merge von Karte #5 (Sonderlauf-Einstieg, `Program.cs`).
- [ ] I0011: LIESMICH nennt den Befehl, die Eingabe ohne Echo, die Pipe-Warnung und die Dateirechte der Konfiguration.
- [ ] I0020/I0021: Lesen und Anzeigen von `BenutzerEreignis` für den Superadmin (nicht hier).
- [ ] Prüfpunkt für den code-reviewer: kein `Console`/`Environment` im Interactor; Passwort nirgends in Log, Ausnahme, Meldung; kein Schreiben in `BenutzerEreignis` außerhalb des Topics `Ereignisse`; kein Öffnen der Protokolldatei im Sonderlauf.

## Pre-Mortem

| Wir sind gescheitert, weil … | Früh-Indikator | Gegenmaßnahme im Entwurf |
|---|---|---|
| das Passwort doch irgendwo steht (Ausnahmetext, Fehlerzeile mit Argument, Protokoll) | Markenwort-Probe findet es in Ausgabe, Datei oder Historie | Fehlertexte nennen das Argument nie; Markenwort-Probe im Akzeptanztest |
| der Befehl bei laufender Instanz die Protokolldatei sperrt oder verdrängt | zweiter Prozess scheitert an der Dateisperre | Sonderlauf nutzt nur den Startlogger; Test: Instanz läuft, Notweg gelingt |
| Altsitzung oder Anmeldung mit dem alten Passwort überlebt den Notweg | Anfrage mit altem Cookie liefert 200 | alle Sitzungen in derselben Transaktion; `TauscheSitzungAsync` prüft den alten Hash |
| der Notweg nach Schemaänderung auf einer alten Datenbank ein Halbes schreibt | SQL-Fehler 208 mitten im Lauf | alles in einer Transaktion; Fehler 208 → Exit 2 mit Hinweis |
| jemand den Befehl als Hintertür sieht und die Datenbankzugangsdaten ungeschützt liegen | Konfigurationsdatei lesbar für alle | Zugriffsgrenze benannt; Hinweis in der LIESMICH; keine Scheinprüfung des Benutzers |

## Quellen / Bezuege

- `Dokumentation/Auftrag/kanbanE-auftrag.md` (Superadmin, Notweg); Vision Leitplanken 6, 7, 15; WBS `Dokumentation/Planung/kanbane.md` I0010 (braucht I0012)
- [ADR-0004](0004-konfiguration.md), [ADR-0010](0010-superadmin-einrichtung-passwort-und-sitzung.md), [ADR-0011](0011-start-verweigern-exit-codes-und-reihenfolge.md), [ADR-0012](0012-anmelden-und-abmelden.md), [ADR-0014](0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md), [ADR-0018](0018-eigenes-passwort-aendern.md), [ADR-0019](0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md), [ADR-0033](0033-stammzertifikat-per-befehl-ausgeben-nur-ca-pem-ohne-konfigurationspruefung-keine-ausstellung-ziel-ausserhalb-des-zertifikatsordners.md)
- [A00085 Superadmin-Notweg](../Architektur/A00085-superadmin-notweg.md), [A00021 Benutzer](../Architektur/A00021-benutzer.md), [A00023 Start](../Architektur/A00023-start.md), [A00026 Ereignisse](../Architektur/A00026-ereignisse.md), Aspekt [X00003](../Architektur/Aspekte/X00003-authentifizierung-und-sitzung.md)
- Beleg im Code: `Source/KanbanE.BL/Benutzer/Einrichtung.cs`, `Passwortregel.cs`, `Passwort.cs`, `BenutzerRepository.Passwortaenderung.cs`, `Source/KanbanE.BL/Protokoll/Protokollaufbau.cs` (Datei-Ziel `RollingInterval.Day`), `Source/KanbanE.Web/Program.cs`
