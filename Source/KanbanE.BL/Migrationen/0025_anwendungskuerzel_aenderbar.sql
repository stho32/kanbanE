-- Abgelöste Kürzel überdauern die Anwendung; alte Herkunftsangaben dürfen nie eine andere Anwendung treffen.
CREATE TABLE dbo.Anwendungskuerzelregister
(
    Id                     INT                                 NOT NULL IDENTITY(1, 1),
    Kuerzel                VARCHAR(8) COLLATE Latin1_General_100_BIN2 NOT NULL,
    AnwendungId            INT                                 NOT NULL,
    AbgeloestAm            DATETIMEOFFSET                      NULL,
    AbgeloestVonBenutzerId INT                                 NULL,
    CONSTRAINT PK_Anwendungskuerzelregister PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_Anwendungskuerzelregister_Kuerzel UNIQUE (Kuerzel),
    CONSTRAINT FK_Anwendungskuerzelregister_Benutzer
        FOREIGN KEY (AbgeloestVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_Anwendungskuerzelregister_Abloesung CHECK
    (
        (AbgeloestAm IS NULL AND AbgeloestVonBenutzerId IS NULL)
        OR (AbgeloestAm IS NOT NULL AND AbgeloestVonBenutzerId IS NOT NULL)
    )
);

CREATE UNIQUE INDEX UX_Anwendungskuerzelregister_AktuelleAnwendung
    ON dbo.Anwendungskuerzelregister (AnwendungId)
 WHERE AbgeloestAm IS NULL;

EXEC (N'
INSERT INTO dbo.Anwendungskuerzelregister (Kuerzel, AnwendungId)
     SELECT Kuerzel, Id
       FROM dbo.Anwendung;
');

EXEC (N'
CREATE TRIGGER dbo.TR_Anwendung_Kuerzelregister
    ON dbo.Anwendung
 AFTER INSERT, UPDATE, DELETE
AS
BEGIN
    SET NOCOUNT ON;

    DELETE r
      FROM dbo.Anwendungskuerzelregister r
      JOIN deleted d ON d.Id = r.AnwendungId
      LEFT JOIN inserted i ON i.Id = d.Id
     WHERE i.Id IS NULL
       AND r.AbgeloestAm IS NULL;

    UPDATE r
       SET AbgeloestAm = i.GeaendertAm,
           AbgeloestVonBenutzerId = i.GeaendertVonBenutzerId
      FROM dbo.Anwendungskuerzelregister r
      JOIN deleted d ON d.Id = r.AnwendungId
      JOIN inserted i ON i.Id = d.Id
     WHERE r.AbgeloestAm IS NULL
       AND (i.Kuerzel <> d.Kuerzel OR DATALENGTH(i.Kuerzel) <> DATALENGTH(d.Kuerzel));

    INSERT INTO dbo.Anwendungskuerzelregister (Kuerzel, AnwendungId)
         SELECT i.Kuerzel, i.Id
           FROM inserted i
           LEFT JOIN deleted d ON d.Id = i.Id
          WHERE d.Id IS NULL
             OR i.Kuerzel <> d.Kuerzel
             OR DATALENGTH(i.Kuerzel) <> DATALENGTH(d.Kuerzel);
END;
');
