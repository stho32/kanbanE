-- Kommentare einer Aufgabe (R00049, ADR-0048 Festlegung 4, ADR-0049): eigene Ressource, ändern weder Stand noch „zuletzt geändert“
-- der Aufgabe; Aufgabe, Benutzer und Person per Primärschlüssel, nie per Kürzel. 20 000 Codepunkte außerhalb der Grundebene sind
-- 80 000 Byte. Die Reihenfolge ist die Eingangsreihenfolge (Id), auch bei gleichem Zeitpunkt.
CREATE TABLE dbo.AufgabeKommentar
(
    Id         BIGINT IDENTITY(1, 1) NOT NULL,
    AufgabeId  UNIQUEIDENTIFIER      NOT NULL,
    Text       NVARCHAR(MAX)         NOT NULL,
    Zeitpunkt  DATETIMEOFFSET(7)     NOT NULL,
    BenutzerId INT                   NOT NULL,
    PersonId   INT                   NOT NULL,
    CONSTRAINT PK_AufgabeKommentar PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_AufgabeKommentar_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
    CONSTRAINT FK_AufgabeKommentar_Benutzer FOREIGN KEY (BenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_AufgabeKommentar_Person FOREIGN KEY (PersonId) REFERENCES dbo.Person (Id),
    CONSTRAINT CK_AufgabeKommentar_Text CHECK (DATALENGTH(Text) BETWEEN 2 AND 80000)
);

-- Trägt die Seiten rückwärts: neueste zuerst je Aufgabe, Schranke Id < frueher.
CREATE INDEX IX_AufgabeKommentar_Aufgabe
    ON dbo.AufgabeKommentar (AufgabeId, Id);

-- Was geschrieben ist, bleibt (US-2). Löschen kommt mit dem endgültigen Löschen der Aufgabe (I0112).
EXEC (N'
CREATE TRIGGER dbo.TR_AufgabeKommentar_Unveraenderlich
    ON dbo.AufgabeKommentar
INSTEAD OF UPDATE
AS
BEGIN
    THROW 50001, N''Ein Kommentar kann nicht geändert werden.'', 1;
END;
');
