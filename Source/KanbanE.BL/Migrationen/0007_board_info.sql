CREATE TABLE dbo.BoardInfo
(
    BoardId INT NOT NULL,
    Text NVARCHAR(MAX) NOT NULL,
    Version INT NOT NULL,
    GeaendertAm DATETIMEOFFSET NOT NULL,
    GeaendertVonBenutzerId INT NOT NULL,
    GeaendertVonPersonId INT NULL,
    CONSTRAINT PK_BoardInfo PRIMARY KEY (BoardId),
    CONSTRAINT FK_BoardInfo_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id),
    CONSTRAINT FK_BoardInfo_Benutzer FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_BoardInfo_Person FOREIGN KEY (GeaendertVonPersonId) REFERENCES dbo.Person (Id),
    CONSTRAINT CK_BoardInfo_Version CHECK (Version >= 1),
    CONSTRAINT CK_BoardInfo_Text CHECK (DATALENGTH(Text) <= 40000)
);
