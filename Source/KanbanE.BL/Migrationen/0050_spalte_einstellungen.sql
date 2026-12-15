-- Einstellungen einer Spalte (ADR-0103, R00149): fünf Eigenschaften der Spaltenzeile, kein Verweis auf die Spalte — darum kein Eintrag im Register der Spaltenverweise
-- und kein Hindernis beim Entfernen. Die Datenbank ist der letzte Riegel der Wertregeln, nicht deren Quelle: die Wege prüfen zuerst in C# (Spalteneinstellungspruefung).
-- Kein Rückfüllen: bestehende Spalten tragen keine Grenze, keine Notiz, keine Farbe, keinen Eigentümer und keine Trenner (NULL, bei Datumstrenner 0).
-- WipGrenze: 1 bis 9999; auch unter der heutigen Kartenzahl erlaubt (sie wirkt nur auf das, was danach hineinkommt).
-- Notiz: NVARCHAR(400) fasst 200 Codepunkte auch außerhalb der BMP (je zwei Einheiten); „nicht leer“ ist die einzige Regel der Datenbank, die Zeile und die Zeichenklassen prüft C#.
-- Farbe und Eigentuemer: feste Wortmengen als binärer Vergleich (BIN2) samt Längenprobe, weil SQL Server beim Vergleichen Leerzeichen am Ende übersieht und die Kollation sonst Groß
-- und Klein gleichsetzt (Muster CK_BoardTermin_Farbe). Die Menge der Farben steht auch in C# (Farbpalette); ein weiterer Eigentümer ist eine Migration und eine Zeile der Wertemenge.
ALTER TABLE dbo.Spalte ADD
    WipGrenze     INT           NULL CONSTRAINT CK_Spalte_WipGrenze CHECK (WipGrenze BETWEEN 1 AND 9999),
    Notiz         NVARCHAR(400) NULL CONSTRAINT CK_Spalte_Notiz CHECK (LEN(Notiz) > 0),
    Farbe         VARCHAR(16)   NULL CONSTRAINT CK_Spalte_Farbe CHECK (DATALENGTH(Farbe) = DATALENGTH(RTRIM(Farbe))
        AND Farbe COLLATE Latin1_General_100_BIN2 IN ('yellow', 'amber', 'orange', 'red', 'rose', 'pink', 'magenta', 'violet',
                                                      'indigo', 'blue', 'sky', 'cyan', 'teal', 'green', 'lime', 'grey')),
    Eigentuemer   VARCHAR(16)   NULL CONSTRAINT CK_Spalte_Eigentuemer CHECK (DATALENGTH(Eigentuemer) = DATALENGTH(RTRIM(Eigentuemer))
        AND Eigentuemer COLLATE Latin1_General_100_BIN2 = 'human'),
    Datumstrenner BIT           NOT NULL CONSTRAINT DF_Spalte_Datumstrenner DEFAULT 0;
