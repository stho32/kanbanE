-- Commit-Verweise einer Aufgabe (R00138, ADR-0092, A00147): Verweis per Primärschlüssel auf Aufgabe und Anwendung, nie per Kürzel (ADR-0049); keine Kaskade,
-- eine Anwendung mit Commit-Verweis bleibt im Register (547). Nr ist die Reihenfolge der Aufnahme je Aufgabe (Lücken erlaubt, angezeigt wird nach Nr).
-- Der Hash wird binär verglichen und gespeichert, wie er kam: nur 0-9 und a-f, 7 bis 64 Zeichen; Großbuchstaben, Leerraum und Zeilenende lehnt der CHECK ab
-- (dieselbe Menge wie Commitverweis.Pruefe, Angriffsmatrix I0122 F1, F6). Kein Rückfüllen.
CREATE TABLE dbo.AufgabeCommit
(
    AufgabeId   UNIQUEIDENTIFIER                    NOT NULL,
    Nr          INT                                 NOT NULL,
    AnwendungId INT                                 NOT NULL,
    Hash        VARCHAR(64) COLLATE Latin1_General_100_BIN2 NOT NULL,
    CONSTRAINT PK_AufgabeCommit PRIMARY KEY CLUSTERED (AufgabeId, Nr),
    CONSTRAINT FK_AufgabeCommit_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
    CONSTRAINT FK_AufgabeCommit_Anwendung FOREIGN KEY (AnwendungId) REFERENCES dbo.Anwendung (Id),
    CONSTRAINT UQ_AufgabeCommit_Verweis UNIQUE (AufgabeId, AnwendungId, Hash),
    CONSTRAINT CK_AufgabeCommit_Hash CHECK (DATALENGTH(Hash) BETWEEN 7 AND 64 AND Hash NOT LIKE '%[^0-9a-f]%')
);

-- Trägt die Zählung beim Entfernen einer Anwendung (B1406).
CREATE INDEX IX_AufgabeCommit_Anwendung
    ON dbo.AufgabeCommit (AnwendungId, AufgabeId);
