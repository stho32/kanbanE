CREATE TABLE dbo.AufgabeFortschritt
(
    AufgabeId            UNIQUEIDENTIFIER NOT NULL,
    Prozent              TINYINT          NULL,
    Kurzstatus           NVARCHAR(240)    NULL,
    GesetztAm            DATETIMEOFFSET   NOT NULL,
    GesetztVonBenutzerId INT              NOT NULL,
    CONSTRAINT PK_AufgabeFortschritt PRIMARY KEY CLUSTERED (AufgabeId),
    CONSTRAINT FK_AufgabeFortschritt_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
    CONSTRAINT FK_AufgabeFortschritt_Benutzer FOREIGN KEY (GesetztVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_AufgabeFortschritt_Prozent CHECK (Prozent BETWEEN 0 AND 100),
    CONSTRAINT CK_AufgabeFortschritt_Gesetzt CHECK (Prozent IS NOT NULL OR Kurzstatus IS NOT NULL),
    CONSTRAINT CK_AufgabeFortschritt_Kurzstatus CHECK (Kurzstatus IS NULL OR DATALENGTH(Kurzstatus) BETWEEN 2 AND 480)
);
