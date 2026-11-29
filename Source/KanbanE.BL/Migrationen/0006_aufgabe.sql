-- Aufgabe, Zuständige, Platz oben per Folge und die Aufgaben-Historie (ADR-0016).
-- Ein Batch ohne GO: Trigger entstehen über EXEC.
CREATE TABLE dbo.Aufgabe
(
    Id                     UNIQUEIDENTIFIER NOT NULL,
    NummernkreisId         INT              NULL,
    Nummer                 BIGINT           NULL,
    -- 200 Codepunkte außerhalb der Grundebene brauchen 400 UTF-16-Einheiten.
    Titel                  NVARCHAR(400)    NOT NULL,
    AngelegtAm             DATETIMEOFFSET   NOT NULL,
    AngelegtVonBenutzerId  INT              NOT NULL,
    GeaendertAm            DATETIMEOFFSET   NOT NULL,
    GeaendertVonBenutzerId INT              NOT NULL,
    CONSTRAINT PK_Aufgabe PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_Aufgabe_Nummernkreis FOREIGN KEY (NummernkreisId) REFERENCES dbo.Nummernkreis (Id),
    CONSTRAINT FK_Aufgabe_AngelegtVon FOREIGN KEY (AngelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_Aufgabe_GeaendertVon FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_Aufgabe_Nummer CHECK
    (
        (NummernkreisId IS NULL AND Nummer IS NULL)
        OR (NummernkreisId IS NOT NULL AND Nummer > 0)
    )
);

CREATE UNIQUE INDEX UX_Aufgabe_Nummer
    ON dbo.Aufgabe (NummernkreisId, Nummer)
 WHERE Nummer IS NOT NULL;

CREATE TABLE dbo.AufgabeZustaendige
(
    AufgabeId UNIQUEIDENTIFIER NOT NULL,
    Kuerzel   NVARCHAR(8)      NOT NULL,
    CONSTRAINT PK_AufgabeZustaendige PRIMARY KEY (AufgabeId, Kuerzel),
    CONSTRAINT FK_AufgabeZustaendige_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
    CONSTRAINT FK_AufgabeZustaendige_Person FOREIGN KEY (Kuerzel) REFERENCES dbo.Person (Kuerzel)
);

CREATE INDEX IX_AufgabeZustaendige_Kuerzel
    ON dbo.AufgabeZustaendige (Kuerzel, AufgabeId);

-- Werte dieser Folge sind 0 oder kleiner und fallen; eine Neuordnung einer Spalte vergibt nur Werte über 0.
CREATE SEQUENCE dbo.PlatzOben AS BIGINT START WITH 0 INCREMENT BY -1024 CACHE 50;

-- Plätze ohne Aufgabe gab es nur aus Testumgebungen; sie zeigen nichts und brächen den Fremdschlüssel.
DELETE p
  FROM dbo.Platz p
 WHERE NOT EXISTS
       (
           SELECT 1
             FROM dbo.Aufgabe a
            WHERE a.Id = p.AufgabeId
       );

ALTER TABLE dbo.Platz
  ADD CONSTRAINT FK_Platz_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id);

CREATE TABLE dbo.AufgabeEreignis
(
    Nr            BIGINT           NOT NULL CONSTRAINT DF_AufgabeEreignis_Nr DEFAULT NEXT VALUE FOR dbo.EreignisNr,
    Zeitpunkt     DATETIMEOFFSET   NOT NULL,
    GeschriebenAm DATETIMEOFFSET   NOT NULL,
    Nachgetragen  BIT              NOT NULL,
    BenutzerId    INT              NOT NULL,
    PersonId      INT              NULL,
    Art           VARCHAR(64)      NOT NULL,
    AufgabeId     UNIQUEIDENTIFIER NOT NULL,
    BoardId       INT              NULL,
    AlterWert     NVARCHAR(MAX)    NULL,
    NeuerWert     NVARCHAR(MAX)    NULL,
    CONSTRAINT PK_AufgabeEreignis PRIMARY KEY (Nr),
    CONSTRAINT CK_AufgabeEreignis_Zeitpunkt CHECK (Zeitpunkt <= GeschriebenAm)
);

CREATE INDEX IX_AufgabeEreignis_Aufgabe
    ON dbo.AufgabeEreignis (AufgabeId, Nr);

CREATE TABLE dbo.Spaltenwechsel
(
    Nr            BIGINT           NOT NULL CONSTRAINT DF_Spaltenwechsel_Nr DEFAULT NEXT VALUE FOR dbo.EreignisNr,
    Zeitpunkt     DATETIMEOFFSET   NOT NULL,
    GeschriebenAm DATETIMEOFFSET   NOT NULL,
    Nachgetragen  BIT              NOT NULL,
    BenutzerId    INT              NOT NULL,
    PersonId      INT              NULL,
    AufgabeId     UNIQUEIDENTIFIER NOT NULL,
    BoardId       INT              NOT NULL,
    VonSpalteId   INT              NULL,
    NachSpalteId  INT              NOT NULL,
    CONSTRAINT PK_Spaltenwechsel PRIMARY KEY (Nr),
    CONSTRAINT CK_Spaltenwechsel_Zeitpunkt CHECK (Zeitpunkt <= GeschriebenAm)
);

CREATE INDEX IX_Spaltenwechsel_Board_Zeitpunkt
    ON dbo.Spaltenwechsel (BoardId, Zeitpunkt) INCLUDE (AufgabeId, VonSpalteId, NachSpalteId);

CREATE INDEX IX_Spaltenwechsel_Aufgabe
    ON dbo.Spaltenwechsel (AufgabeId, Nr);

EXEC (N'
CREATE TRIGGER dbo.TR_AufgabeEreignis_Unveraenderlich
    ON dbo.AufgabeEreignis
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 50001, N''Die Aufgaben-Historie kann nur ergänzt werden.'', 1;
END;
');

EXEC (N'
CREATE TRIGGER dbo.TR_Spaltenwechsel_Unveraenderlich
    ON dbo.Spaltenwechsel
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 50001, N''Die Spaltenwechsel können nur ergänzt werden.'', 1;
END;
');
