ALTER TABLE dbo.Board
  ADD ArchiviertAm DATETIMEOFFSET NULL,
      ArchiviertVonBenutzerId INT NULL;

EXEC (N'
ALTER TABLE dbo.Board
  ADD CONSTRAINT FK_Board_ArchiviertVonBenutzer FOREIGN KEY (ArchiviertVonBenutzerId) REFERENCES dbo.Benutzer (Id),
      CONSTRAINT CK_Board_Archiviert_beides_oder_nichts CHECK
      (
          (ArchiviertAm IS NULL AND ArchiviertVonBenutzerId IS NULL)
          OR (ArchiviertAm IS NOT NULL AND ArchiviertVonBenutzerId IS NOT NULL)
      );
');
