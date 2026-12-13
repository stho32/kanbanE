-- Termine des Boards (ADR-0084, R00129): eine Zeile je Termin mit eigener Id und einem Zähler (Version) gegen verlorene Änderungen. Ein Termin gehört genau einem Board und
-- verweist auf nichts sonst. Kein Rückfüllen — bestehende Boards haben keine Termine. Die Datenbank ist der letzte Riegel der Wertregeln, nicht deren Quelle: die Wege prüfen zuerst
-- in C# (Termineingabepruefung); die Mengen unten stehen auch dort (Farbpalette, Linie, Stärke).
-- Kein UNIQUE auf den Namen: „je Board einmal“ gilt ohne Beachtung der Groß-/Kleinschreibung nach NFC und wird unter der Sperre der Boardzeile in C# geprüft; ein Index in der Kollation der
-- Datenbank setzte „ß“ und „ss“ gleich und machte aus einem zulässigen Namen einen Fehler 2601 (Angriffsmatrix I0079 D7).
-- Name: NVARCHAR(200) fasst 100 Codepunkte auch außerhalb der BMP (je zwei Einheiten). Datum ist ein Kalendertag ohne Uhrzeit und Zone (DATE), Vergangenes ist erlaubt.
-- Die feste Wortmenge steht als binärer Vergleich (BIN2) samt Längenprobe, weil SQL Server beim Vergleichen Leerzeichen am Ende übersieht und die Kollation sonst Groß und Klein gleichsetzt.
CREATE TABLE dbo.BoardTermin
(
    Id                     INT            NOT NULL IDENTITY(1, 1),
    BoardId                INT            NOT NULL,
    Name                   NVARCHAR(200)  NOT NULL,
    Datum                  DATE           NOT NULL,
    Farbe                  VARCHAR(16)    NOT NULL,
    Linie                  VARCHAR(12)    NOT NULL,
    Staerke                VARCHAR(6)     NOT NULL,
    Version                INT            NOT NULL,
    AngelegtAm             DATETIMEOFFSET NOT NULL,
    AngelegtVonBenutzerId  INT            NOT NULL,
    GeaendertAm            DATETIMEOFFSET NOT NULL,
    GeaendertVonBenutzerId INT            NOT NULL,
    CONSTRAINT PK_BoardTermin PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_BoardTermin_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id),
    CONSTRAINT FK_BoardTermin_AngelegtVon FOREIGN KEY (AngelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_BoardTermin_GeaendertVon FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_BoardTermin_Name CHECK (LEN(Name) > 0),
    CONSTRAINT CK_BoardTermin_Datum CHECK (Datum >= '2000-01-01' AND Datum <= '2100-12-31'),
    CONSTRAINT CK_BoardTermin_Farbe CHECK (DATALENGTH(Farbe) = DATALENGTH(RTRIM(Farbe))
        AND Farbe COLLATE Latin1_General_100_BIN2 IN ('yellow', 'amber', 'orange', 'red', 'rose', 'pink', 'magenta', 'violet',
                                                      'indigo', 'blue', 'sky', 'cyan', 'teal', 'green', 'lime', 'grey')),
    CONSTRAINT CK_BoardTermin_Linie CHECK (DATALENGTH(Linie) = DATALENGTH(RTRIM(Linie))
        AND Linie COLLATE Latin1_General_100_BIN2 IN ('durchgezogen', 'gestrichelt', 'gepunktet')),
    CONSTRAINT CK_BoardTermin_Staerke CHECK (DATALENGTH(Staerke) = DATALENGTH(RTRIM(Staerke))
        AND Staerke COLLATE Latin1_General_100_BIN2 IN ('duenn', 'mittel', 'dick')),
    CONSTRAINT CK_BoardTermin_Version CHECK (Version >= 1)
);

-- Die Lesestelle liest ein Board in der Folge Datum, Name (binär), Id; der Index trägt die Spalten der Folge.
CREATE INDEX IX_BoardTermin_Board
    ON dbo.BoardTermin (BoardId, Datum, Id);
