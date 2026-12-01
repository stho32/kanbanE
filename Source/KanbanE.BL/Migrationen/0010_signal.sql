CREATE TABLE dbo.Signal
(
    Schluessel               VARCHAR(24)    COLLATE Latin1_General_100_BIN2        NOT NULL,
    Bezeichnung              NVARCHAR(60)   COLLATE Latin1_General_100_CI_AS_SC    NOT NULL,
    Farbe                    VARCHAR(16)                                          NOT NULL,
    Position                 INT             IDENTITY(1, 1)                       NOT NULL,
    GeaendertAm              DATETIMEOFFSET                                      NOT NULL,
    GeaendertVonBenutzerId   INT                                                  NOT NULL,
    CONSTRAINT PK_Signal PRIMARY KEY CLUSTERED (Schluessel),
    CONSTRAINT CK_Signal_BezeichnungNichtFaellig CHECK (Bezeichnung <> N'Fällig'),
    CONSTRAINT FK_Signal_Benutzer FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id)
);

CREATE UNIQUE INDEX UX_Signal_Bezeichnung ON dbo.Signal (Bezeichnung);
