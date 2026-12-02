SELECT Id, Pfad, FestgelegtAm, FestgelegtVonBenutzerId
  INTO #AblageBestand
  FROM dbo.Ablage;

DROP TABLE dbo.Ablage;

CREATE TABLE dbo.Ablage
(
    Id                      INT             NOT NULL IDENTITY(1, 1),
    Pfad                    NVARCHAR(1000)  NOT NULL,
    PfadSchluessel          AS CAST(HASHBYTES('SHA2_256', Pfad) AS BINARY(32)) PERSISTED,
    FestgelegtAm            DATETIMEOFFSET  NOT NULL,
    FestgelegtVonBenutzerId INT             NOT NULL,
    AbgeloestAm             DATETIMEOFFSET  NULL,
    AbgeloestVonBenutzerId  INT             NULL,
    CONSTRAINT PK_Ablage PRIMARY KEY (Id),
    CONSTRAINT UQ_Ablage_Pfad UNIQUE (PfadSchluessel),
    CONSTRAINT CK_Ablage_Abloesung CHECK ((AbgeloestAm IS NULL AND AbgeloestVonBenutzerId IS NULL)
                                       OR (AbgeloestAm IS NOT NULL AND AbgeloestVonBenutzerId IS NOT NULL)),
    CONSTRAINT FK_Ablage_Benutzer FOREIGN KEY (FestgelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_Ablage_AbgeloestVon FOREIGN KEY (AbgeloestVonBenutzerId) REFERENCES dbo.Benutzer (Id)
);

EXEC (N'
CREATE UNIQUE INDEX UX_Ablage_Aktuell
    ON dbo.Ablage (AbgeloestAm)
 WHERE AbgeloestAm IS NULL;
');

EXEC (N'
SET IDENTITY_INSERT dbo.Ablage ON;
INSERT INTO dbo.Ablage (Id, Pfad, FestgelegtAm, FestgelegtVonBenutzerId)
     SELECT Id, Pfad, FestgelegtAm, FestgelegtVonBenutzerId
       FROM #AblageBestand;
SET IDENTITY_INSERT dbo.Ablage OFF;
');

DROP TABLE #AblageBestand;
