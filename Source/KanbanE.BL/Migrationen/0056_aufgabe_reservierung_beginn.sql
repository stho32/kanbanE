-- Reservierungen eines Boards lesen (R00165, ADR-0119 Festlegung 8, Angriffsmatrix I0074 C1, C2, E3): die Liste fragt „lebend“ als Bereich auf Beginn.
-- Ohne diesen Index liest sie jede je reservierte Aufgabe (abgelaufene Zeilen bleiben liegen, 5 030 gelesene Zeilen für 30 Treffer); ein Index nur auf (Beginn, AufgabeId)
-- ändert den Plan nicht, weil @Jetzt ein Parameter ist — erst INCLUDE (PersonId, Instanz) macht das Lesen zu einer Suche ohne Schlüsselsuche. Idempotent.
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AufgabeReservierung') AND name = N'IX_AufgabeReservierung_Beginn')
BEGIN
    CREATE INDEX IX_AufgabeReservierung_Beginn
        ON dbo.AufgabeReservierung (Beginn, AufgabeId) INCLUDE (PersonId, Instanz);
END;
