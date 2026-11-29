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

-- Ein angelegtes Board gilt seit dieser Migration sofort als benutzt; für den Altbestand wird das nachgeholt.
-- Nur Boards, die ihr Anleger noch sehen darf (Superadmin oder Recht ab der Stufe 1 „eingeladen“), nur nicht gelöschte.
INSERT INTO dbo.BoardNutzung (BenutzerId, BoardId, ZuletztAm)
SELECT b.AngelegtVonBenutzerId, b.Id, b.AngelegtAm
  FROM dbo.Board b
  JOIN dbo.Benutzer anleger ON anleger.Id = b.AngelegtVonBenutzerId
 WHERE b.GeloeschtAm IS NULL
   AND (anleger.IstSuperadmin = 1
        OR EXISTS
           (
               SELECT 1
                 FROM dbo.BoardRecht r
                WHERE r.BoardId = b.Id
                  AND r.BenutzerId = b.AngelegtVonBenutzerId
                  AND r.Stufe >= 1
           ));
