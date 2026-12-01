CREATE TABLE dbo.Ablage
(
    Id INT NOT NULL,
    Pfad NVARCHAR(1000) NOT NULL,
    FestgelegtAm DATETIMEOFFSET NOT NULL,
    FestgelegtVonBenutzerId INT NOT NULL,
    CONSTRAINT PK_Ablage PRIMARY KEY (Id),
    CONSTRAINT CK_Ablage_EinzigerVermerk CHECK (Id = 1),
    CONSTRAINT FK_Ablage_Benutzer FOREIGN KEY (FestgelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id)
);
