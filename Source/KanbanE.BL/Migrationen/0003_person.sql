-- Kürzel und Name ziehen aus dbo.Benutzer in die Person; jeder vorhandene Benutzer wird seine Person der Art Mensch.
-- Ein Batch ohne GO: was die neuen Spalten von dbo.Benutzer anspricht, läuft über EXEC, sonst scheitert die Übersetzung.
CREATE TABLE dbo.Person
(
    Id                    INT             NOT NULL IDENTITY(1, 1),
    Kuerzel               NVARCHAR(8)     NOT NULL,
    Name                  NVARCHAR(200)   NOT NULL,
    Art                   TINYINT         NOT NULL,
    AngelegtAm            DATETIMEOFFSET  NOT NULL,
    AngelegtVonBenutzerId INT             NULL,
    CONSTRAINT PK_Person PRIMARY KEY (Id),
    CONSTRAINT UQ_Person_Kuerzel UNIQUE (Kuerzel),
    -- Binärkollation: unter der Kollation der Datenbank träfe [a-z] auch Großbuchstaben.
    CONSTRAINT CK_Person_Kuerzel CHECK (LEN(Kuerzel) > 0 AND Kuerzel COLLATE Latin1_General_BIN2 NOT LIKE N'%[^a-z0-9]%'),
    CONSTRAINT CK_Person_Art CHECK (Art IN (1, 2)),
    CONSTRAINT FK_Person_AngelegtVon FOREIGN KEY (AngelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id)
);

ALTER TABLE dbo.Benutzer
  ADD PersonId              INT NULL,
      AngelegtVonBenutzerId INT NULL;

INSERT INTO dbo.Person (Kuerzel, Name, Art, AngelegtAm, AngelegtVonBenutzerId)
     SELECT Kuerzel, Name, 1, AngelegtAm, NULL
       FROM dbo.Benutzer;

EXEC (N'
UPDATE b
   SET PersonId = p.Id
  FROM dbo.Benutzer b
  JOIN dbo.Person p ON p.Kuerzel = b.Kuerzel;

ALTER TABLE dbo.Benutzer
ALTER COLUMN PersonId INT NOT NULL;

ALTER TABLE dbo.Benutzer
  ADD CONSTRAINT UQ_Benutzer_Person UNIQUE (PersonId),
      CONSTRAINT FK_Benutzer_Person FOREIGN KEY (PersonId) REFERENCES dbo.Person (Id),
      CONSTRAINT FK_Benutzer_AngelegtVon FOREIGN KEY (AngelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id);
');

ALTER TABLE dbo.Benutzer
 DROP COLUMN Kuerzel, Name;

EXEC (N'
CREATE TRIGGER dbo.TR_Person_KuerzelFest
    ON dbo.Person
 AFTER UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    IF EXISTS (SELECT 1
                 FROM inserted i
                 JOIN deleted d ON d.Id = i.Id
                WHERE i.Kuerzel COLLATE Latin1_General_BIN2 <> d.Kuerzel COLLATE Latin1_General_BIN2)
    BEGIN
        THROW 51000, N''person.kuerzel-fest'', 1;
    END;
END;
');
