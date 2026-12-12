-- Klassen des Boards (ADR-0082 mit Nachtrag N1 und N2, R00123): ein Board folgt der Vorgabe der Instanz (keine Wahlzeile), führt eigene Klassen
-- (Wahlzeile `eigene` mit Zeilen in dbo.BoardKlasse, auch leer) oder keine (Wahlzeile `keine`). Die Quelle steht als Spalte, nie aus der Zeilenzahl
-- abgeleitet: eine leere eigene Liste und „keine Klassen“ sind verschieden (N1). Kein Rückfüllen — bestehende Boards haben keine Wahlzeile und folgen
-- der Vorgabe wie bisher.
-- Zeilen unter `keine` sind im Schema unmöglich: dbo.BoardKlasse trägt die Konstante `eigene` als persistierte Spalte und verweist mit (BoardId, Quelle)
-- auf die Wahl; die Wahl kann ohne Löschen der Zeilen nicht auf `keine` springen und eine Zeile ohne Wahl gibt es nicht.
-- dbo.Klasse zählt, wer einen neuen Schlüssel eingeführt hat (N2): ErstmalsVonBenutzerId ist NULL bei der Pflege der Vorgabe und im Bestand, gesetzt nur
-- über die Wege der Boards. Benutzer werden nie gelöscht, nur stillgelegt (0016): der Fremdschlüssel bleibt gültig und die Zählung lässt sich nicht
-- durch Löschen und Neuanlegen zurücksetzen.
-- Die Konstante ist Text ohne eigene Kollation: eine persistierte Spalte mit COLLATE gilt unter einer UTF-8-Kollation der Datenbank als nicht deterministisch;
-- die Genauigkeit (nur `eigene` und `keine`, klein, ohne Leerzeichen am Ende, das SQL beim Vergleichen sonst übersieht) sichert der CHECK.
-- Ein Batch ohne GO: was die neue Spalte anspricht, läuft über EXEC, sonst scheitert die Übersetzung.
ALTER TABLE dbo.Klasse
  ADD ErstmalsVonBenutzerId INT NULL;

EXEC (N'
ALTER TABLE dbo.Klasse
  ADD CONSTRAINT FK_Klasse_ErstmalsVonBenutzer FOREIGN KEY (ErstmalsVonBenutzerId) REFERENCES dbo.Benutzer (Id);

CREATE INDEX IX_Klasse_ErstmalsVon
    ON dbo.Klasse (ErstmalsVonBenutzerId);
');

CREATE TABLE dbo.BoardKlassenwahl
(
    BoardId              INT                                              NOT NULL,
    Quelle               VARCHAR(8)                                       NOT NULL,
    GesetztAm            DATETIMEOFFSET                                   NOT NULL,
    GesetztVonBenutzerId INT                                              NOT NULL,
    CONSTRAINT PK_BoardKlassenwahl PRIMARY KEY CLUSTERED (BoardId),
    CONSTRAINT FK_BoardKlassenwahl_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id),
    CONSTRAINT FK_BoardKlassenwahl_Benutzer FOREIGN KEY (GesetztVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_BoardKlassenwahl_Quelle CHECK ((Quelle COLLATE Latin1_General_100_BIN2 = 'eigene' AND DATALENGTH(Quelle) = 6) OR (Quelle COLLATE Latin1_General_100_BIN2 = 'keine' AND DATALENGTH(Quelle) = 5)),
    CONSTRAINT UX_BoardKlassenwahl_Quelle UNIQUE (BoardId, Quelle)
);

CREATE TABLE dbo.BoardKlasse
(
    BoardId                INT                                                 NOT NULL,
    KlasseId               INT                                                 NOT NULL,
    Quelle                 AS CAST(N'eigene' AS VARCHAR(8)) PERSISTED NOT NULL,
    Bezeichnung            NVARCHAR(60) COLLATE Latin1_General_100_CI_AS_SC    NOT NULL,
    Farbe                  VARCHAR(16)                                         NOT NULL,
    Position               INT                                                 NOT NULL,
    AngelegtAm             DATETIMEOFFSET                                      NOT NULL,
    AngelegtVonBenutzerId  INT                                                 NOT NULL,
    GeaendertAm            DATETIMEOFFSET                                      NOT NULL,
    GeaendertVonBenutzerId INT                                                 NOT NULL,
    CONSTRAINT PK_BoardKlasse PRIMARY KEY CLUSTERED (BoardId, KlasseId),
    CONSTRAINT FK_BoardKlasse_Wahl FOREIGN KEY (BoardId, Quelle) REFERENCES dbo.BoardKlassenwahl (BoardId, Quelle),
    CONSTRAINT FK_BoardKlasse_Klasse FOREIGN KEY (KlasseId) REFERENCES dbo.Klasse (Id),
    CONSTRAINT FK_BoardKlasse_AngelegtVon FOREIGN KEY (AngelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_BoardKlasse_GeaendertVon FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT UX_BoardKlasse_Bezeichnung UNIQUE (BoardId, Bezeichnung),
    CONSTRAINT UX_BoardKlasse_Position UNIQUE (BoardId, Position)
);
