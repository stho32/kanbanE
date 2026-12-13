-- Verweisregel (ADR-0049 Festlegung 4): ein Fremdschlüssel zeigt auf einen Primärschlüssel. 0039 ließ FK_BoardKlasse_Wahl auf die Eindeutigkeit (BoardId, Quelle) zeigen
-- und verletzte damit die Schemaregel. Die Zusicherung bleibt (ADR-0082 N1): eine Zeile in dbo.BoardKlasse gibt es nur unter der Wahl `eigene`.
-- Der Weg: die Wahl trägt ihre Quelle als Schlüsselnummer (persistierte, deterministische Spalte aus dem Text, den der CHECK auf zwei Werte begrenzt), der Primärschlüssel
-- der Wahl ist (BoardId, QuelleNr) und die Zeilen der Klassen tragen die Konstante 1 für `eigene`. Eine Wahl je Board sichert weiter ein Eindeutigkeitsschlüssel auf BoardId.
-- Kein Datenverlust: die Spalte Quelle und alle Zeilen bleiben; nichts wird zurückgefüllt, die Berechnung gilt für Bestand und Neues gleich.
-- Ein Batch ohne GO: was die neuen Spalten anspricht, läuft über EXEC, sonst scheitert die Übersetzung.
ALTER TABLE dbo.BoardKlasse
  DROP CONSTRAINT FK_BoardKlasse_Wahl;

ALTER TABLE dbo.BoardKlassenwahl
  DROP CONSTRAINT UX_BoardKlassenwahl_Quelle;

ALTER TABLE dbo.BoardKlassenwahl
  DROP CONSTRAINT PK_BoardKlassenwahl;

ALTER TABLE dbo.BoardKlassenwahl
  ADD QuelleNr AS CAST(CASE WHEN DATALENGTH(Quelle) = 6 THEN 1 ELSE 2 END AS TINYINT) PERSISTED NOT NULL;

ALTER TABLE dbo.BoardKlasse
  ADD QuelleNr AS CAST(1 AS TINYINT) PERSISTED NOT NULL;

EXEC (N'
ALTER TABLE dbo.BoardKlassenwahl
  ADD CONSTRAINT PK_BoardKlassenwahl PRIMARY KEY CLUSTERED (BoardId, QuelleNr);

ALTER TABLE dbo.BoardKlassenwahl
  ADD CONSTRAINT UX_BoardKlassenwahl_Board UNIQUE (BoardId);

ALTER TABLE dbo.BoardKlasse
  ADD CONSTRAINT FK_BoardKlasse_Wahl FOREIGN KEY (BoardId, QuelleNr) REFERENCES dbo.BoardKlassenwahl (BoardId, QuelleNr);
');
