-- Herkunft einer Aufgabe (R00047, ADR-0049): Verweis per Primärschlüssel auf Aufgabe und Anwendung, nie per Kürzel; keine Kaskade,
-- eine Anwendung in Gebrauch bleibt (PO #108). Der Verweis wird binär verglichen: die Projekt-Kollation (CI, AS) setzte I0007 und i0007,
-- Straße und STRASSE gleich (Angriffsmatrix I0108 E6, E7). 100 Codepunkte außerhalb der Grundebene sind 200 UTF-16-Einheiten.
CREATE TABLE dbo.AufgabeHerkunft
(
    AufgabeId   UNIQUEIDENTIFIER                         NOT NULL,
    AnwendungId INT                                      NOT NULL,
    Verweis     NVARCHAR(200) COLLATE Latin1_General_100_BIN2 NOT NULL,
    CONSTRAINT PK_AufgabeHerkunft PRIMARY KEY CLUSTERED (AufgabeId, AnwendungId, Verweis),
    CONSTRAINT FK_AufgabeHerkunft_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
    CONSTRAINT FK_AufgabeHerkunft_Anwendung FOREIGN KEY (AnwendungId) REFERENCES dbo.Anwendung (Id),
    CONSTRAINT CK_AufgabeHerkunft_Verweis CHECK (LEN(Verweis) BETWEEN 1 AND 200)
);

-- Trägt die Zählung beim Entfernen einer Anwendung (B0539) und später den Filter origin: (I0066).
CREATE INDEX IX_AufgabeHerkunft_Anwendung
    ON dbo.AufgabeHerkunft (AnwendungId, Verweis, AufgabeId);
