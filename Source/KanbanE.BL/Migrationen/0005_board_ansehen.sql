CREATE TABLE dbo.Platz
(
    BoardId   INT              NOT NULL,
    SpalteId  INT              NOT NULL,
    Position  BIGINT           NOT NULL,
    AufgabeId UNIQUEIDENTIFIER NOT NULL,
    CONSTRAINT PK_Platz PRIMARY KEY CLUSTERED (BoardId, SpalteId, Position),
    CONSTRAINT UQ_Platz_Board_Aufgabe UNIQUE (BoardId, AufgabeId),
    CONSTRAINT FK_Platz_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id),
    CONSTRAINT FK_Platz_Spalte FOREIGN KEY (SpalteId) REFERENCES dbo.Spalte (Id)
);

CREATE TABLE dbo.BoardNutzung
(
    BenutzerId INT            NOT NULL,
    BoardId    INT            NOT NULL,
    ZuletztAm  DATETIMEOFFSET NOT NULL,
    CONSTRAINT PK_BoardNutzung PRIMARY KEY (BenutzerId, BoardId),
    CONSTRAINT FK_BoardNutzung_Benutzer FOREIGN KEY (BenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_BoardNutzung_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id)
);

CREATE INDEX IX_BoardNutzung_Benutzer_ZuletztAm
    ON dbo.BoardNutzung (BenutzerId, ZuletztAm DESC) INCLUDE (BoardId);
