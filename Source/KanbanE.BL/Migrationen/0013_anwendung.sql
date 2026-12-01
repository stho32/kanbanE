CREATE TABLE dbo.Anwendung
(
    Kuerzel                VARCHAR(8)     COLLATE Latin1_General_100_BIN2     NOT NULL,
    Name                   NVARCHAR(120)  COLLATE Latin1_General_100_CI_AS_SC NOT NULL,
    Repository             NVARCHAR(1000)                                    NULL,
    GeaendertAm            DATETIMEOFFSET                                    NOT NULL,
    GeaendertVonBenutzerId INT                                               NOT NULL,
    CONSTRAINT PK_Anwendung PRIMARY KEY CLUSTERED (Kuerzel),
    CONSTRAINT FK_Anwendung_Benutzer FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id)
);

CREATE UNIQUE INDEX UX_Anwendung_Name ON dbo.Anwendung (Name);
