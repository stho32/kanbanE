-- Fever-Einstellungen des Boards (ADR-0086, R00131): sieben Werte, eine Zeile je Board in eigener Tabelle. Die Zeile entsteht erst beim ersten Setzen, kein Rückfüllen: ein Board
-- ohne Zeile liest die Vorgaben (Feverstandard in der Logik, nicht im Schema). NULL heißt bei Perzentil, Wochentage, Zonen und Auflösung „folgt der Vorgabe“, bei Puffer und
-- Zieltermin „nicht gesetzt“; die Zeile bleibt stehen, wenn alles zurückgesetzt ist („Zeile fehlt“ und „Zeile leer“ lesen sich gleich). Die Boardzeile wird nie geschrieben (Sperrfolge
-- ADR-0078). Die Zone ist eine Einheit: je Zone beide Grenzen oder keine. „Gelb nicht über Rot“ prüft der Schreibweg am wirksamen Stand mit Vorgaben — ein CHECK sähe nur gesetzte Zeilen.
-- Kein Verweis auf eine Id des Boards außer dem Board selbst; die Zeile eines weich gelöschten Boards bleibt stehen und ist unwirksam.
CREATE TABLE dbo.BoardFever
(
    BoardId                INT            NOT NULL,
    Puffer                 INT            NULL,
    Perzentil              TINYINT        NULL,
    Wochentage             TINYINT        NULL,
    GelbVon                SMALLINT       NULL,
    GelbBis                SMALLINT       NULL,
    RotVon                 SMALLINT       NULL,
    RotBis                 SMALLINT       NULL,
    Aufloesung             TINYINT        NULL,
    Zieltermin             DATE           NULL,
    AngelegtAm             DATETIMEOFFSET NOT NULL,
    AngelegtVonBenutzerId  INT            NOT NULL,
    GeaendertAm            DATETIMEOFFSET NOT NULL,
    GeaendertVonBenutzerId INT            NOT NULL,
    CONSTRAINT PK_BoardFever PRIMARY KEY CLUSTERED (BoardId),
    CONSTRAINT FK_BoardFever_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id),
    CONSTRAINT FK_BoardFever_AngelegtVon FOREIGN KEY (AngelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_BoardFever_GeaendertVon FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_BoardFever_Puffer CHECK (Puffer IS NULL OR (Puffer >= 1 AND Puffer <= 3650)),
    CONSTRAINT CK_BoardFever_Perzentil CHECK (Perzentil IS NULL OR Perzentil IN (50, 70, 85, 95)),
    CONSTRAINT CK_BoardFever_Wochentage CHECK (Wochentage IS NULL OR Wochentage IN (5, 7)),
    CONSTRAINT CK_BoardFever_Gelb CHECK ((GelbVon IS NULL AND GelbBis IS NULL) OR (GelbVon IS NOT NULL AND GelbBis IS NOT NULL AND GelbVon BETWEEN 0 AND 1000 AND GelbBis BETWEEN 0 AND 1000)),
    CONSTRAINT CK_BoardFever_Rot CHECK ((RotVon IS NULL AND RotBis IS NULL) OR (RotVon IS NOT NULL AND RotBis IS NOT NULL AND RotVon BETWEEN 0 AND 1000 AND RotBis BETWEEN 0 AND 1000)),
    CONSTRAINT CK_BoardFever_Aufloesung CHECK (Aufloesung IS NULL OR Aufloesung IN (1, 7, 30)),
    CONSTRAINT CK_BoardFever_Zieltermin CHECK (Zieltermin IS NULL OR (Zieltermin >= CAST('2000-01-01' AS DATE) AND Zieltermin <= CAST('2100-12-31' AS DATE)))
);
