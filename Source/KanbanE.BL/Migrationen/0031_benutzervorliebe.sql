-- Anzeige-Vorlieben je Benutzer (R00099, ADR-0060 Entscheidung 1): eine Zeile je Benutzer mit typisierten Spalten, keine Zeile heißt Vorgabe.
-- Der Verweis geht auf den Primärschlüssel des Benutzers, ohne Kaskade: Benutzer werden nur stillgelegt, die Zeile bleibt. Eine weitere
-- Vorliebe ist eine weitere Spalte mit Vorgabe (I0069 ergänzt „Signale oben“), nie ein offener Schlüsselraum.
-- Das Thema steht binär verglichen im CHECK: „Hell“ oder „HELL“ sind keine Themen, auch nicht an der Anwendung vorbei.
CREATE TABLE dbo.Benutzervorliebe
(
    BenutzerId   INT            NOT NULL,
    Thema        NVARCHAR(8) COLLATE Latin1_General_100_BIN2 NOT NULL
                 CONSTRAINT DF_Benutzervorliebe_Thema DEFAULT N'system',
    GeaendertAm  DATETIMEOFFSET NOT NULL,
    CONSTRAINT PK_Benutzervorliebe PRIMARY KEY CLUSTERED (BenutzerId),
    CONSTRAINT FK_Benutzervorliebe_Benutzer FOREIGN KEY (BenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_Benutzervorliebe_Thema CHECK (Thema IN (N'system', N'hell', N'dunkel'))
);
