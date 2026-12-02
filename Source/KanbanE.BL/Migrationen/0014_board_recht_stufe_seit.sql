-- „Seit“ in der Rechteliste heißt „seit dieser Stufe“; Rechte aus der Zeit davor beginnen mit der Anlage ihres Boards.
-- Ein Batch ohne GO: was die neue Spalte anspricht, läuft über EXEC, sonst scheitert die Übersetzung.
ALTER TABLE dbo.BoardRecht
  ADD StufeSeit DATETIMEOFFSET NULL;

EXEC (N'
UPDATE r
   SET StufeSeit = b.AngelegtAm
  FROM dbo.BoardRecht r
  JOIN dbo.Board      b ON b.Id = r.BoardId;

ALTER TABLE dbo.BoardRecht
ALTER COLUMN StufeSeit DATETIMEOFFSET NOT NULL;
');
