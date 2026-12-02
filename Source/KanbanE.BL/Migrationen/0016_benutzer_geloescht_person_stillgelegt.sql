-- Löschen ist Stilllegen (ADR-0043): die Zeile des Benutzers bleibt, GeloeschtAm schließt seinen Zugang; die Person bleibt
-- lesbar und fehlt nur in der Auswahl. Der Superadmin ist nie gelöscht, auch nicht an der Anwendung vorbei.
-- Ein Batch ohne GO: was die neuen Spalten anspricht, läuft über EXEC, sonst scheitert die Übersetzung.
ALTER TABLE dbo.Benutzer
  ADD GeloeschtAm DATETIMEOFFSET NULL;

ALTER TABLE dbo.Person
  ADD StillgelegtAm DATETIMEOFFSET NULL;

EXEC (N'
ALTER TABLE dbo.Benutzer
  ADD CONSTRAINT CK_Benutzer_Superadmin_nicht_geloescht CHECK (IstSuperadmin = 0 OR GeloeschtAm IS NULL);
');
