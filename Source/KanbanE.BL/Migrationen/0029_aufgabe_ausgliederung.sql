-- Rückverweis einer ausgegliederten Aufgabe auf ihre Quelle (R00088, ADR-0056 Festlegung 7, ADR-0049): je Aufgabe höchstens eine Zeile (der Primärschlüssel ist
-- die neue Aufgabe selbst), Quelle, Aufgabe und Benutzer per Primärschlüssel, nie per Nummer, Kürzel oder Titel. Die Teilaufgabe hat keinen Fremdschlüssel:
-- ihre Zeile verschwindet beim Ausgliedern, die Kennung bleibt in dieser Zeile und im Verlauf der Quelle.
CREATE TABLE dbo.AufgabeAusgliederung
(
    AufgabeId        UNIQUEIDENTIFIER  NOT NULL,
    QuelleAufgabeId  UNIQUEIDENTIFIER  NOT NULL,
    TeilaufgabeId    UNIQUEIDENTIFIER  NOT NULL,
    BenutzerId       INT               NOT NULL,
    Zeitpunkt        DATETIMEOFFSET(7) NOT NULL,
    CONSTRAINT PK_AufgabeAusgliederung PRIMARY KEY CLUSTERED (AufgabeId),
    CONSTRAINT FK_AufgabeAusgliederung_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
    CONSTRAINT FK_AufgabeAusgliederung_Quelle FOREIGN KEY (QuelleAufgabeId) REFERENCES dbo.Aufgabe (Id),
    CONSTRAINT FK_AufgabeAusgliederung_Benutzer FOREIGN KEY (BenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_AufgabeAusgliederung_Quelle CHECK (QuelleAufgabeId <> AufgabeId)
);

-- „Welche Aufgaben sind aus dieser entstanden?“ (die spätere Verlaufsansicht, I0113).
CREATE INDEX IX_AufgabeAusgliederung_Quelle
    ON dbo.AufgabeAusgliederung (QuelleAufgabeId);
