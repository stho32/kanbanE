-- Schlüssel einer Karte auf einem Board (R00146, ADR-0100, A00155): idempotent anlegen über einen Fremdschlüssel (`key`). Eine Zeile je Karte und Board.
-- Die Schemaregel (ADR-0049 Festlegung 4) gilt auch hier: der Primärschlüssel trägt nur Kennungen (BoardId, AufgabeId), jeder Fremdschlüssel zeigt auf einen Primärschlüssel
-- (dbo.Board, dbo.Aufgabe), und der fachliche Schlüssel steht in einer eindeutigen Beschränkung statt im Primärschlüssel. Dass die Karte auf dem Board liegt, hält kein Fremdschlüssel
-- (dbo.Platz wird über eine eindeutige Beschränkung adressiert, nicht über seinen Primärschlüssel): die Suche verbindet über dbo.Platz, und jede Löschung eines Platzes führt
-- den Schlüssel der Karte mit (ein Architekturtest wacht darüber).
-- UQ_AufgabeSchluessel_Schluessel entscheidet gleichzeitige Anlagen (2627); PK_AufgabeSchluessel hält einen Schlüssel je Karte und Board; beide Namen sind unterscheidbar.
-- Der Wert wird binär verglichen und gespeichert, wie ihn die Anwendung als Speicherform (NFC, getrimmt, 1 bis 128 Codepunkte) liefert: Latin1_General_100_BIN2, Groß-/Kleinschreibung zählt.
-- NVARCHAR(256) fasst 128 Codepunkte auch außerhalb der Grundebene (2 UTF-16-Einheiten); der CHECK hält 1 bis 256 Einheiten (DATALENGTH 2 bis 512) und lehnt einen Rohinsert
-- ohne Länge ab. Ein Rückfüllen entfällt (das Feld `key` wurde bisher ignoriert). Jeder Schritt prüft zuerst, ob er schon getan ist: ein zweiter Lauf ändert nichts.
-- Besitzer und einziger Schreiber ist das Topic Aufgaben; IX_AufgabeSchluessel_Schluessel trägt später den Filter `schluessel` (I0035) ohne Board.
IF OBJECT_ID(N'dbo.AufgabeSchluessel', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AufgabeSchluessel
    (
        BoardId    INT                                                  NOT NULL,
        AufgabeId  UNIQUEIDENTIFIER                                     NOT NULL,
        Schluessel NVARCHAR(256) COLLATE Latin1_General_100_BIN2        NOT NULL,
        CONSTRAINT PK_AufgabeSchluessel PRIMARY KEY CLUSTERED (BoardId, AufgabeId),
        CONSTRAINT UQ_AufgabeSchluessel_Schluessel UNIQUE (BoardId, Schluessel),
        CONSTRAINT FK_AufgabeSchluessel_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id),
        CONSTRAINT FK_AufgabeSchluessel_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
        CONSTRAINT CK_AufgabeSchluessel_Laenge CHECK (DATALENGTH(Schluessel) BETWEEN 2 AND 512)
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AufgabeSchluessel') AND name = N'IX_AufgabeSchluessel_Schluessel')
BEGIN
    CREATE INDEX IX_AufgabeSchluessel_Schluessel
        ON dbo.AufgabeSchluessel (Schluessel) INCLUDE (BoardId, AufgabeId);
END;
