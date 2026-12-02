-- Verweise per Primärschlüssel (ADR-0049): Zuständige zeigen auf die Person, die Anwendung bekommt eine eigene Id.
-- Ein Batch ohne GO: was die neuen Spalten anspricht, läuft über EXEC. Die Transaktion stellt der Läufer;
-- bricht ein Schritt ab, bleibt der Ausgangsstand, und der Start wird verweigert.
ALTER TABLE dbo.AufgabeZustaendige
  ADD PersonId INT NULL;

-- Der Join vergleicht in der Kollation der Spalte, genau wie der bisherige Fremdschlüssel auf Person(Kuerzel):
-- jede Zeile kommt zu der Person, die die Datenbank bisher als Ziel garantierte.
EXEC (N'
UPDATE z
   SET PersonId = p.Id
  FROM dbo.AufgabeZustaendige z
  JOIN dbo.Person             p ON p.Kuerzel = z.Kuerzel;

IF EXISTS
   (
       SELECT 1
         FROM dbo.AufgabeZustaendige
        WHERE PersonId IS NULL
   )
BEGIN
    THROW 51017, N''migration.zustaendige-ohne-person'', 1;
END;

ALTER TABLE dbo.AufgabeZustaendige
 DROP CONSTRAINT FK_AufgabeZustaendige_Person, PK_AufgabeZustaendige;

DROP INDEX IX_AufgabeZustaendige_Kuerzel ON dbo.AufgabeZustaendige;

ALTER TABLE dbo.AufgabeZustaendige
ALTER COLUMN PersonId INT NOT NULL;
');

EXEC (N'
ALTER TABLE dbo.AufgabeZustaendige
  ADD CONSTRAINT PK_AufgabeZustaendige PRIMARY KEY (AufgabeId, PersonId),
      CONSTRAINT FK_AufgabeZustaendige_Person FOREIGN KEY (PersonId) REFERENCES dbo.Person (Id);

ALTER TABLE dbo.AufgabeZustaendige
 DROP COLUMN Kuerzel;

CREATE INDEX IX_AufgabeZustaendige_Person
    ON dbo.AufgabeZustaendige (PersonId, AufgabeId);
');

-- Der Name PK_Anwendung bleibt: das Register sperrt beim Anlegen die ganze Tabelle über INDEX(PK_Anwendung).
-- Das Kürzel bleibt eindeutig über eine UNIQUE-Bedingung (Fehler 2627, gemeldet als anwendung.kuerzel-vergeben).
ALTER TABLE dbo.Anwendung
 DROP CONSTRAINT PK_Anwendung;

ALTER TABLE dbo.Anwendung
  ADD Id INT NOT NULL IDENTITY(1, 1);

EXEC (N'
ALTER TABLE dbo.Anwendung
  ADD CONSTRAINT PK_Anwendung PRIMARY KEY CLUSTERED (Id),
      CONSTRAINT UQ_Anwendung_Kuerzel UNIQUE (Kuerzel);
');
