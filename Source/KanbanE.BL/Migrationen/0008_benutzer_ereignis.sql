CREATE TABLE dbo.BenutzerEreignis
(
    Nr                    BIGINT         NOT NULL CONSTRAINT DF_BenutzerEreignis_Nr DEFAULT NEXT VALUE FOR dbo.EreignisNr,
    BetroffenerBenutzerId INT            NOT NULL,
    Zeitpunkt             DATETIMEOFFSET NOT NULL,
    GeschriebenAm         DATETIMEOFFSET NOT NULL,
    Nachgetragen          BIT            NOT NULL,
    BenutzerId            INT            NULL,
    PersonId              INT            NULL,
    Art                   VARCHAR(64)    NOT NULL,
    AlterWert             NVARCHAR(MAX)  NULL,
    NeuerWert             NVARCHAR(MAX)  NULL,
    CONSTRAINT PK_BenutzerEreignis PRIMARY KEY (Nr),
    CONSTRAINT CK_BenutzerEreignis_Zeitpunkt CHECK (Zeitpunkt <= GeschriebenAm)
);

CREATE INDEX IX_BenutzerEreignis_Betroffener
    ON dbo.BenutzerEreignis (BetroffenerBenutzerId, Nr);

EXEC(N'CREATE TRIGGER dbo.TR_BenutzerEreignis_Unveraenderlich
ON dbo.BenutzerEreignis
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 50001, N''Die Benutzerhistorie kann nur ergänzt werden.'', 1;
END;');
