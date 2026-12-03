-- Kürzel änderbar, ein vergebenes Kürzel nie wieder frei (R00052, ADR-0049 „Folgen für #202“, Angriffsmatrix I0199 E3, F4, F7).
-- Das Register hält jedes Kürzel, das je eine Person trug, mit einer UNIQUE-Bedingung in Binärkollation: die Datenbank selbst
-- weist ein früheres Kürzel ab, für jeden Schreibweg auf dbo.Person und ohne Prüfen-dann-Handeln (unter RCSI blockiert ein
-- SELECT nicht). Gespeist wird es vom Auslöser auf dbo.Person; ein Verstoß bricht die Transaktion ab (Fehler im Auslöser).
-- Ein Batch ohne GO: was die neue Tabelle anspricht und jeder Auslöser läuft über EXEC.
DROP TRIGGER dbo.TR_Person_KuerzelFest;

CREATE TABLE dbo.Kuerzelregister
(
    Id                     INT                                    NOT NULL IDENTITY(1, 1),
    Kuerzel                NVARCHAR(8) COLLATE Latin1_General_100_BIN2 NOT NULL,
    PersonId               INT                                    NOT NULL,
    VergebenAm             DATETIMEOFFSET                         NOT NULL,
    AbgeloestAm            DATETIMEOFFSET                         NULL,
    AbgeloestVonBenutzerId INT                                    NULL,
    CONSTRAINT PK_Kuerzelregister PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Kuerzelregister_Kuerzel UNIQUE (Kuerzel),
    CONSTRAINT FK_Kuerzelregister_Person FOREIGN KEY (PersonId) REFERENCES dbo.Person (Id),
    CONSTRAINT FK_Kuerzelregister_AbgeloestVon FOREIGN KEY (AbgeloestVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_Kuerzelregister_Kuerzel CHECK (LEN(Kuerzel) > 0 AND Kuerzel NOT LIKE N'%[^a-z0-9]%'),
    CONSTRAINT CK_Kuerzelregister_Abloesung CHECK (AbgeloestVonBenutzerId IS NULL OR AbgeloestAm IS NOT NULL)
);

CREATE INDEX IX_Kuerzelregister_Person
    ON dbo.Kuerzelregister (PersonId, Id);

-- Bestand: jedes heutige Kürzel, auch das stillgelegter Personen, ist vergeben.
EXEC (N'
INSERT INTO dbo.Kuerzelregister (Kuerzel, PersonId, VergebenAm)
     SELECT Kuerzel, Id, AngelegtAm
       FROM dbo.Person;
');

EXEC (N'
CREATE TRIGGER dbo.TR_Person_Kuerzelregister
    ON dbo.Person
 AFTER INSERT, UPDATE
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO dbo.Kuerzelregister (Kuerzel, PersonId, VergebenAm)
         SELECT i.Kuerzel, i.Id, SYSDATETIMEOFFSET()
           FROM inserted i
           LEFT JOIN deleted d ON d.Id = i.Id
          WHERE d.Id IS NULL
             OR i.Kuerzel COLLATE Latin1_General_100_BIN2 <> d.Kuerzel COLLATE Latin1_General_100_BIN2
             OR DATALENGTH(i.Kuerzel) <> DATALENGTH(d.Kuerzel);
END;
');

