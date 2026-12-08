-- Vorgabe „Transkripte erfassen“ der Instanz und Wert je Board (R00098, ADR-0059): die Vorgabe ist genau eine Zeile mit dem Anfangswert „an“ und ohne Setzer;
-- der Wert eines Boards ist höchstens eine Zeile, fehlt sie, ist der Wert ungesetzt. Verweise nur auf Primärschlüssel, nie auf Slug oder Kürzel.
CREATE TABLE dbo.Transkriptvorgabe
(
    Id                   TINYINT           NOT NULL,
    Erfassen             BIT               NOT NULL,
    GesetztAm            DATETIMEOFFSET(7) NULL,
    GesetztVonBenutzerId INT               NULL,
    CONSTRAINT PK_Transkriptvorgabe PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT CK_Transkriptvorgabe_EineZeile CHECK (Id = 1),
    CONSTRAINT CK_Transkriptvorgabe_Setzung CHECK ((GesetztAm IS NULL AND GesetztVonBenutzerId IS NULL)
                                                    OR (GesetztAm IS NOT NULL AND GesetztVonBenutzerId IS NOT NULL)),
    CONSTRAINT FK_Transkriptvorgabe_Benutzer FOREIGN KEY (GesetztVonBenutzerId) REFERENCES dbo.Benutzer (Id)
);

INSERT INTO dbo.Transkriptvorgabe (Id, Erfassen)
     VALUES (1, 1);

CREATE TABLE dbo.BoardTranskriptwert
(
    BoardId              INT               NOT NULL,
    Erfassen             BIT               NOT NULL,
    GesetztAm            DATETIMEOFFSET(7) NOT NULL,
    GesetztVonBenutzerId INT               NOT NULL,
    CONSTRAINT PK_BoardTranskriptwert PRIMARY KEY CLUSTERED (BoardId),
    CONSTRAINT FK_BoardTranskriptwert_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id) ON DELETE CASCADE,
    CONSTRAINT FK_BoardTranskriptwert_Benutzer FOREIGN KEY (GesetztVonBenutzerId) REFERENCES dbo.Benutzer (Id)
);
