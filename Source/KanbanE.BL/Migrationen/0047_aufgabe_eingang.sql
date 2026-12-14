-- Anlagefolge der Aufgabe (R00143, ADR-0097 Entscheidung 3, A00151): Eingang ist die unveränderliche Reihenfolge der Anlage. Jede Zeile bekommt beim Einfügen aus der Folge
-- dbo.AufgabeEingang einen höheren Wert als alle vorigen, über jeden Schreibweg (Anlegen, Ausgliedern, Nachtragen mit weit zurückliegendem AngelegtAm); kein Schreibweg
-- nennt die Spalte, ein Architekturtest wacht darüber. Die Liste der Aufgaben liest absteigend nach Eingang und setzt ihren Cursor auf diese Zahl.
-- Der Bestand bekommt die Zahlen in der Reihenfolge (AngelegtAm, Id); keine Aufgabe geht verloren, keine andere Tabelle wird berührt.
-- Jeder Schritt prüft zuerst, ob er schon getan ist: ein zweiter Lauf dieser Datei ändert nichts (auch die Folge wird nur über den größten Wert hinaus gesetzt).
-- IX_Platz_Aufgabe trägt die Frage „auf welchen Boards liegt die Aufgabe“ der Liste und der Lesewege (bisher ohne Index auf AufgabeId).
-- Ein Batch ohne GO: was die neue Spalte anspricht, läuft über EXEC.
IF OBJECT_ID(N'dbo.AufgabeEingang', N'SO') IS NULL
BEGIN
    CREATE SEQUENCE dbo.AufgabeEingang AS BIGINT START WITH 1 INCREMENT BY 1 CACHE 50;
END;

IF COL_LENGTH(N'dbo.Aufgabe', N'Eingang') IS NULL
BEGIN
    ALTER TABLE dbo.Aufgabe ADD Eingang BIGINT NULL;
END;

-- Nur Zeilen ohne Wert werden gefüllt, hinter dem größten vorhandenen.
EXEC (N'
DECLARE @basis BIGINT = ISNULL((SELECT MAX(Eingang) FROM dbo.Aufgabe), 0);

WITH Offen AS
(
    SELECT Id, ROW_NUMBER() OVER (ORDER BY AngelegtAm, Id) AS Reihe
      FROM dbo.Aufgabe
     WHERE Eingang IS NULL
)
UPDATE a
   SET Eingang = @basis + o.Reihe
  FROM dbo.Aufgabe a
  JOIN Offen       o ON o.Id = a.Id;
');

-- Die Folge beginnt hinter dem größten Wert; RESTART WITH nimmt nur ein Literal.
EXEC (N'
DECLARE @naechste BIGINT = ISNULL((SELECT MAX(Eingang) FROM dbo.Aufgabe), 0) + 1;
DECLARE @neustart NVARCHAR(100) = N''ALTER SEQUENCE dbo.AufgabeEingang RESTART WITH '' + CAST(@naechste AS NVARCHAR(20)) + N'';'';
EXEC (@neustart);
');

IF EXISTS (SELECT 1 FROM sys.columns WHERE object_id = OBJECT_ID(N'dbo.Aufgabe') AND name = N'Eingang' AND is_nullable = 1)
BEGIN
    EXEC (N'ALTER TABLE dbo.Aufgabe ALTER COLUMN Eingang BIGINT NOT NULL;');
END;

IF NOT EXISTS (SELECT 1 FROM sys.default_constraints WHERE parent_object_id = OBJECT_ID(N'dbo.Aufgabe') AND name = N'DF_Aufgabe_Eingang')
BEGIN
    EXEC (N'ALTER TABLE dbo.Aufgabe ADD CONSTRAINT DF_Aufgabe_Eingang DEFAULT (NEXT VALUE FOR dbo.AufgabeEingang) FOR Eingang;');
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Aufgabe') AND name = N'UX_Aufgabe_Eingang')
BEGIN
    EXEC (N'CREATE UNIQUE INDEX UX_Aufgabe_Eingang ON dbo.Aufgabe (Eingang);');
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Platz') AND name = N'IX_Platz_Aufgabe')
BEGIN
    CREATE INDEX IX_Platz_Aufgabe
        ON dbo.Platz (AufgabeId) INCLUDE (BoardId, SpalteId);
END;
