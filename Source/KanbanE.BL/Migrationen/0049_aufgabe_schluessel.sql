-- Schlüssel einer Karte auf einem Board (R00146, ADR-0100, A00155): idempotent anlegen über einen Fremdschlüssel (`key`). Der Schlüssel gilt, solange die Karte auf dem
-- Board liegt: der Fremdschlüssel (BoardId, AufgabeId) zeigt auf dbo.Platz (UQ_Platz_Board_Aufgabe), ohne Kaskade — wer eine Platzzeile löscht, löscht vorher den Schlüssel
-- derselben Karte in derselben Transaktion, sonst 547 (fail-fast, ein Architekturtest wacht darüber).
-- PK_AufgabeSchluessel entscheidet gleichzeitige Anlagen (2627); UQ_AufgabeSchluessel_Karte hält einen Schlüssel je Karte und Board; beide Namen sind unterscheidbar.
-- Der Wert wird binär verglichen und gespeichert, wie ihn die Anwendung als Speicherform (NFC, getrimmt, 1 bis 128 Codepunkte) liefert: Latin1_General_100_BIN2, Groß-/Kleinschreibung zählt.
-- NVARCHAR(256) fasst 128 Codepunkte auch außerhalb der Grundebene (2 UTF-16-Einheiten); der CHECK hält 1 bis 256 Einheiten (DATALENGTH 2 bis 512) und lehnt einen Rohinsert
-- ohne Länge ab. Ein Rückfüllen entfällt (das Feld `key` wurde bisher ignoriert). Jeder Schritt prüft zuerst, ob er schon getan ist: ein zweiter Lauf ändert nichts.
-- Besitzer und einziger Schreiber ist das Topic Aufgaben; IX_AufgabeSchluessel_Schluessel trägt später den Filter `schluessel` (I0035) ohne Board.
IF OBJECT_ID(N'dbo.AufgabeSchluessel', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.AufgabeSchluessel
    (
        BoardId    INT                                                  NOT NULL,
        Schluessel NVARCHAR(256) COLLATE Latin1_General_100_BIN2        NOT NULL,
        AufgabeId  UNIQUEIDENTIFIER                                     NOT NULL,
        CONSTRAINT PK_AufgabeSchluessel PRIMARY KEY CLUSTERED (BoardId, Schluessel),
        CONSTRAINT UQ_AufgabeSchluessel_Karte UNIQUE (BoardId, AufgabeId),
        CONSTRAINT FK_AufgabeSchluessel_Platz FOREIGN KEY (BoardId, AufgabeId) REFERENCES dbo.Platz (BoardId, AufgabeId),
        CONSTRAINT CK_AufgabeSchluessel_Laenge CHECK (DATALENGTH(Schluessel) BETWEEN 2 AND 512)
    );
END;

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.AufgabeSchluessel') AND name = N'IX_AufgabeSchluessel_Schluessel')
BEGIN
    CREATE INDEX IX_AufgabeSchluessel_Schluessel
        ON dbo.AufgabeSchluessel (Schluessel) INCLUDE (BoardId, AufgabeId);
END;
