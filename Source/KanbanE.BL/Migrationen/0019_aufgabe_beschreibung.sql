-- Stand der Aufgabe (jede Änderung +1, neu angelegt 1) und ihre Beschreibung als eigene Zeile ab der ersten nicht leeren
-- Beschreibung (ADR-0048, Festlegungen 4 und 6). 20 000 Codepunkte außerhalb der Grundebene brauchen 80 000 Byte.
ALTER TABLE dbo.Aufgabe
  ADD Version INT NOT NULL CONSTRAINT DF_Aufgabe_Version DEFAULT 1;

CREATE TABLE dbo.AufgabeBeschreibung
(
    AufgabeId UNIQUEIDENTIFIER NOT NULL,
    Text      NVARCHAR(MAX)    NOT NULL,
    CONSTRAINT PK_AufgabeBeschreibung PRIMARY KEY (AufgabeId),
    CONSTRAINT FK_AufgabeBeschreibung_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
    CONSTRAINT CK_AufgabeBeschreibung_Text CHECK (DATALENGTH(Text) BETWEEN 2 AND 80000)
);
