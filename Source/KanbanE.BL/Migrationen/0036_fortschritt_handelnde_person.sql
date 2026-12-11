-- Der Fortschritt trägt die handelnde Person (R00111 K9, ADR-0072 Festlegung 4): bisher leitete das Lesen sie aus dem Benutzer ab und hätte einen Agenten still als
-- seinen Eigentümer geführt. Bestandszeilen erhalten die Person ihres Benutzers; ab dann ist die Spalte Pflicht und verweist auf dbo.Person.
-- Ein Batch ohne GO: was die neue Spalte anspricht, läuft über EXEC.
ALTER TABLE dbo.AufgabeFortschritt
ADD GesetztVonPersonId INT NULL;

EXEC (N'
UPDATE f
   SET GesetztVonPersonId = b.PersonId
  FROM dbo.AufgabeFortschritt f
  JOIN dbo.Benutzer           b ON b.Id = f.GesetztVonBenutzerId;
');

EXEC (N'
ALTER TABLE dbo.AufgabeFortschritt
ALTER COLUMN GesetztVonPersonId INT NOT NULL;
');

EXEC (N'
ALTER TABLE dbo.AufgabeFortschritt
ADD CONSTRAINT FK_AufgabeFortschritt_Person FOREIGN KEY (GesetztVonPersonId) REFERENCES dbo.Person (Id);
');
