# Gelerntes

Was ein Lauf an Verständnis gebracht hat. Eine Zeile je Lauf; „nichts Neues" ist ein gültiger Eintrag.

| Datum | Arbeitspaket | Erkenntnis | Folge |
|---|---|---|---|
| 2026-11-28 | I0003 Nur HTTPS mit eigener Zertifizierungsstelle | Ein expliziter Kestrel-`Listen` schließt `ASPNETCORE_URLS` nur aus, solange `PreferHostingUrls` aus ist, und der `Kestrel`-Abschnitt der Umgebung (`Kestrel__Endpoints__…`) fügt trotzdem Endpunkte hinzu — erst `kestrel.Configure(leere Konfiguration)` und `PreferHostingUrls(false)` halten den Prozess auf genau einem TLS-Port; `UnixCreateMode` unterliegt der Dateimaske, deshalb zusätzlich `fchmod` vor dem ersten Byte | Mutanten M1/M2 im Akzeptanztest, Test mit enger Dateimaske |
| 2026-11-28 | I0012 Superadmin-Passwort festlegen | Zwei Linien gegen denselben Wettlauf (INSERT … WHERE NOT EXISTS unter UPDLOCK/HOLDLOCK und gefilterter Unique-Index) verdecken sich gegenseitig: Mutanten an der ersten Linie überleben, solange die zweite greift, und ein zu breiter Fang (jede 2601/2627) verdeckt sogar den Primärschlüsselfehler einer Folgezeile — der Fang muss den Index benennen, und jede Linie braucht eine Probe, in der die andere fehlt (Index gedroppt bzw. INSTEAD-OF-Trigger als Haken zwischen Prüfung und Anlegen). Playwrights `APIRequest` prüft TLS in Node und kennt den Schlüssel-Pin des Browsers nicht — Aufrufe mit der Sitzung des Browsers aus der Seite per `fetch` | Mutanten M10/M12 im Repository-Test; Hints-Mutant M20 überlebt bewusst (zweite Linie) |
