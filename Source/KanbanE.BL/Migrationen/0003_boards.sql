CREATE TABLE dbo.Nummernkreis
(
    Id      INT         NOT NULL IDENTITY(1, 1),
    Art     VARCHAR(6)  NOT NULL,
    Kennung VARCHAR(40) NOT NULL,
    Letzte  BIGINT      NOT NULL,
    CONSTRAINT PK_Nummernkreis PRIMARY KEY (Id),
    CONSTRAINT UQ_Nummernkreis_Art_Kennung UNIQUE (Art, Kennung),
    CONSTRAINT CK_Nummernkreis_Art CHECK (Art IN ('eigen', 'global')),
    CONSTRAINT CK_Nummernkreis_Letzte CHECK (Letzte >= 0)
);

CREATE TABLE dbo.Board
(
    Id                     INT            NOT NULL IDENTITY(1, 1),
    Slug                   VARCHAR(40)    NOT NULL,
    Titel                  NVARCHAR(200)  NOT NULL,
    StandardNummernkreisId INT            NOT NULL,
    AngelegtAm             DATETIMEOFFSET NOT NULL,
    AngelegtVonBenutzerId  INT            NOT NULL,
    GeaendertAm            DATETIMEOFFSET NOT NULL,
    GeaendertVonBenutzerId INT            NOT NULL,
    GeloeschtAm            DATETIMEOFFSET NULL,
    CONSTRAINT PK_Board PRIMARY KEY (Id),
    CONSTRAINT UQ_Board_Slug UNIQUE (Slug),
    CONSTRAINT FK_Board_Nummernkreis FOREIGN KEY (StandardNummernkreisId) REFERENCES dbo.Nummernkreis (Id),
    CONSTRAINT CK_Board_Slug CHECK
    (
        DATALENGTH(Slug) BETWEEN 1 AND 40
        AND Slug COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^a-z0-9-]%'
        AND LEFT(Slug, 1) <> '-'
        AND RIGHT(Slug, 1) LIKE '[a-z0-9]'
    )
);

CREATE TABLE dbo.Spalte
(
    Id                    INT            NOT NULL IDENTITY(1, 1),
    BoardId               INT            NOT NULL,
    Name                  NVARCHAR(200)  NOT NULL,
    Position              INT            NOT NULL,
    AngelegtAm            DATETIMEOFFSET NOT NULL,
    AngelegtVonBenutzerId  INT            NOT NULL,
    GeaendertAm           DATETIMEOFFSET NOT NULL,
    GeaendertVonBenutzerId INT            NOT NULL,
    EntferntAm            DATETIMEOFFSET NULL,
    CONSTRAINT PK_Spalte PRIMARY KEY (Id),
    CONSTRAINT FK_Spalte_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id),
    CONSTRAINT CK_Spalte_Position CHECK (Position > 0)
);

CREATE UNIQUE INDEX UX_Spalte_AktivePosition
    ON dbo.Spalte (BoardId, Position)
 WHERE EntferntAm IS NULL;

CREATE TABLE dbo.BoardRecht
(
    BoardId    INT     NOT NULL,
    BenutzerId INT     NOT NULL,
    Stufe      TINYINT NOT NULL,
    CONSTRAINT PK_BoardRecht PRIMARY KEY (BoardId, BenutzerId),
    CONSTRAINT FK_BoardRecht_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id),
    CONSTRAINT FK_BoardRecht_Benutzer FOREIGN KEY (BenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_BoardRecht_Stufe CHECK (Stufe BETWEEN 1 AND 3)
);

CREATE INDEX IX_BoardRecht_Benutzer
    ON dbo.BoardRecht (BenutzerId) INCLUDE (BoardId, Stufe);

CREATE SEQUENCE dbo.EreignisNr AS BIGINT START WITH 1 INCREMENT BY 1 NO CYCLE;

CREATE TABLE dbo.BoardEreignis
(
    Nr             BIGINT         NOT NULL CONSTRAINT DF_BoardEreignis_Nr DEFAULT NEXT VALUE FOR dbo.EreignisNr,
    BoardId        INT            NOT NULL,
    Zeitpunkt      DATETIMEOFFSET NOT NULL,
    GeschriebenAm  DATETIMEOFFSET NOT NULL,
    Nachgetragen   BIT            NOT NULL,
    BenutzerId     INT            NOT NULL,
    PersonId       INT            NULL,
    Art            VARCHAR(64)    NOT NULL,
    AlterWert      NVARCHAR(MAX)  NULL,
    NeuerWert      NVARCHAR(MAX)  NULL,
    CONSTRAINT PK_BoardEreignis PRIMARY KEY (Nr),
    CONSTRAINT CK_BoardEreignis_Zeitpunkt CHECK (Zeitpunkt <= GeschriebenAm)
);

CREATE INDEX IX_BoardEreignis_Board
    ON dbo.BoardEreignis (BoardId, Nr);

EXEC(N'CREATE TRIGGER dbo.TR_BoardEreignis_Unveraenderlich
ON dbo.BoardEreignis
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 50001, N''Die Board-Historie kann nur ergänzt werden.'', 1;
END;');
