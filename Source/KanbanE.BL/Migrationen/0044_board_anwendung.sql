-- Anwendungen des Boards (ADR-0083, R00132): eine Zeile je Bindung eines Boards an eine Anwendung des Registers. Die Bindung verweist auf die Id der Anwendung (ADR-0049), nie auf ihr
-- Kürzel: ein Wechsel des Kürzels (I0201) berührt keine Zeile. Keine Kaskade: eine Anwendung mit Zeile ist nicht löschbar (547), und die Datenbank hält damit zu, dass nie eine Bindung
-- auf eine entfernte Anwendung zeigt. Kein Rückfüllen — bestehende Boards sind an keine Anwendung gebunden. Zeilen werden nur angelegt und gelöscht, nie geändert.
CREATE TABLE dbo.BoardAnwendung
(
    BoardId               INT            NOT NULL,
    AnwendungId           INT            NOT NULL,
    GebundenAm            DATETIMEOFFSET NOT NULL,
    GebundenVonBenutzerId INT            NOT NULL,
    CONSTRAINT PK_BoardAnwendung PRIMARY KEY CLUSTERED (BoardId, AnwendungId),
    CONSTRAINT FK_BoardAnwendung_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id),
    CONSTRAINT FK_BoardAnwendung_Anwendung FOREIGN KEY (AnwendungId) REFERENCES dbo.Anwendung (Id),
    CONSTRAINT FK_BoardAnwendung_GebundenVon FOREIGN KEY (GebundenVonBenutzerId) REFERENCES dbo.Benutzer (Id)
);

-- Das Entfernen einer Anwendung zählt ihre Bindungen; der Index trägt die Spalten dieser Frage.
CREATE INDEX IX_BoardAnwendung_Anwendung
    ON dbo.BoardAnwendung (AnwendungId, BoardId);
