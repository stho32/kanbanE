-- Abhängigkeiten zwischen Aufgaben (R00166, ADR-0120 Entscheidung 1 Festlegung A, A00179): zwei Tabellen, eine Zeile je Beziehung mit zwei Sichten — dbo.AufgabeBraucht (gerichtet:
-- AufgabeId braucht VorgaengerId; „gebraucht von“ ist dieselbe Zeile aus Sicht des Vorgängers) und dbo.AufgabeVerwandt (ungerichtet, kanonisch NiedrigId < HochId) — und die Wächterzeile
-- dbo.AbhaengigkeitSperre, auf der jeder Schreibweg das eine Schloss der Abhängigkeiten nimmt (Entscheidung 3 Festlegung B).
-- Die Schemaregel (ADR-0049 Festlegung 4) gilt auch hier: Primärschlüssel und Fremdschlüssel tragen nur die Primärschlüssel der Aufgaben; keine Spalte mit Zeit oder Person, wer und wann
-- steht in der Historie. Fremdschlüssel ohne Kaskade: das Löschen einer Aufgabe räumt ihre Kanten ausdrücklich ab (Abhaengigkeitsablage.LoeseAlleAsync, I0112); eine Aufgabe mit Kante zu löschen scheitert mit 547.
-- Die Reihenfolge der ungerichteten Kante bestimmt SQL Server, nicht .NET: uniqueidentifier ordnet in SQL Server nach der letzten Byte-Gruppe zuerst, Guid.CompareTo anders; die schreibende
-- Anweisung ordnet selbst (CASE WHEN @A < @B …), sonst wiese der CHECK einen Teil der Kanten ab (Angriffsmatrix I0109 Z26, Mutant W19).
-- Einziger Schreiber ist das Topic Aufgaben/Abhaengigkeiten (Architekturtest). Jeder Schritt prüft zuerst, ob er schon getan ist: ein zweiter Lauf ändert nichts.
IF OBJECT_ID(N'dbo.AufgabeBraucht', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AufgabeBraucht
    (
        AufgabeId    UNIQUEIDENTIFIER NOT NULL,
        VorgaengerId UNIQUEIDENTIFIER NOT NULL,
        CONSTRAINT PK_AufgabeBraucht PRIMARY KEY CLUSTERED (AufgabeId, VorgaengerId),
        CONSTRAINT FK_AufgabeBraucht_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
        CONSTRAINT FK_AufgabeBraucht_Vorgaenger FOREIGN KEY (VorgaengerId) REFERENCES dbo.Aufgabe (Id),
        CONSTRAINT CK_AufgabeBraucht_NichtSelbst CHECK (AufgabeId <> VorgaengerId)
    );
END;

-- Die Gegenrichtung („wer braucht diese Aufgabe“, die Nachfolger) und die Kreissuche von B aus lesen über VorgaengerId.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AufgabeBraucht') AND name = N'IX_AufgabeBraucht_Vorgaenger')
BEGIN
    CREATE INDEX IX_AufgabeBraucht_Vorgaenger
        ON dbo.AufgabeBraucht (VorgaengerId, AufgabeId);
END;

IF OBJECT_ID(N'dbo.AufgabeVerwandt', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AufgabeVerwandt
    (
        NiedrigId UNIQUEIDENTIFIER NOT NULL,
        HochId    UNIQUEIDENTIFIER NOT NULL,
        CONSTRAINT PK_AufgabeVerwandt PRIMARY KEY CLUSTERED (NiedrigId, HochId),
        CONSTRAINT FK_AufgabeVerwandt_Niedrig FOREIGN KEY (NiedrigId) REFERENCES dbo.Aufgabe (Id),
        CONSTRAINT FK_AufgabeVerwandt_Hoch FOREIGN KEY (HochId) REFERENCES dbo.Aufgabe (Id),
        CONSTRAINT CK_AufgabeVerwandt_Ordnung CHECK (NiedrigId < HochId)
    );
END;

-- Die Gegenseite der Kante (Aufgabe ist HochId) liest über diesen Index.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AufgabeVerwandt') AND name = N'IX_AufgabeVerwandt_Hoch')
BEGIN
    CREATE INDEX IX_AufgabeVerwandt_Hoch
        ON dbo.AufgabeVerwandt (HochId, NiedrigId);
END;

-- Die Wächterzeile: genau eine Zeile, auf der jeder Schreibweg UPDLOCK nimmt. Der CHECK lässt keine zweite zu.
IF OBJECT_ID(N'dbo.AbhaengigkeitSperre', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AbhaengigkeitSperre
    (
        Id INT NOT NULL,
        CONSTRAINT PK_AbhaengigkeitSperre PRIMARY KEY CLUSTERED (Id),
        CONSTRAINT CK_AbhaengigkeitSperre_Eine CHECK (Id = 1)
    );
END;

IF NOT EXISTS (SELECT 1 FROM dbo.AbhaengigkeitSperre WHERE Id = 1)
BEGIN
    INSERT INTO dbo.AbhaengigkeitSperre (Id) VALUES (1);
END;
