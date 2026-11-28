# Gelerntes

Was ein Lauf an Verständnis gebracht hat. Eine Zeile je Lauf; „nichts Neues" ist ein gültiger Eintrag.

| Datum | Arbeitspaket | Erkenntnis | Folge |
|---|---|---|---|
| 2026-11-28 | I0003 Nur HTTPS mit eigener Zertifizierungsstelle | Ein expliziter Kestrel-`Listen` schließt `ASPNETCORE_URLS` nur aus, solange `PreferHostingUrls` aus ist, und der `Kestrel`-Abschnitt der Umgebung (`Kestrel__Endpoints__…`) fügt trotzdem Endpunkte hinzu — erst `kestrel.Configure(leere Konfiguration)` und `PreferHostingUrls(false)` halten den Prozess auf genau einem TLS-Port; `UnixCreateMode` unterliegt der Dateimaske, deshalb zusätzlich `fchmod` vor dem ersten Byte | Mutanten M1/M2 im Akzeptanztest, Test mit enger Dateimaske |
