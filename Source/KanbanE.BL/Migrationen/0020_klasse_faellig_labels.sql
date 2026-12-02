-- Klasse per Identität (ADR-0048 Festlegung 5, ADR-0049): der Schlüssel steht nur noch an dbo.Klasse, die Vorgabe und die Aufgabe
-- zeigen per Primärschlüssel darauf; eine Identität bleibt, wenn die Vorgabe den Schlüssel nicht mehr führt.
-- Labels: die Gleichheit entscheidet die Anwendung über den Faltschlüssel, die Datenbank vergleicht ihn nur nach Bytes (Angriffsmatrix
-- I0101 F2-A) — so wird eine Liste, die die Anwendung annimmt, nie an der Kollation zu einem Fehler 2627.
-- Ein Batch ohne GO: was umbenannte oder neue Spalten anspricht, läuft über EXEC, sonst scheitert die Übersetzung.
CREATE TABLE dbo.Klasse
(
    Id         INT         IDENTITY(1, 1)                 NOT NULL,
    Schluessel VARCHAR(24) COLLATE Latin1_General_100_BIN2 NOT NULL,
    CONSTRAINT PK_Klasse PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UX_Klasse_Schluessel UNIQUE (Schluessel)
);

EXEC (N'
INSERT INTO dbo.Klasse (Schluessel)
     SELECT Schluessel
       FROM dbo.Klassenvorgabe
      ORDER BY Position;
');

EXEC sp_rename N'dbo.Klassenvorgabe', N'KlassenvorgabeVorKlasse';
EXEC sp_rename N'dbo.PK_Klassenvorgabe', N'PK_KlassenvorgabeVorKlasse', N'OBJECT';
EXEC sp_rename N'dbo.FK_Klassenvorgabe_Benutzer', N'FK_KlassenvorgabeVorKlasse_Benutzer', N'OBJECT';

EXEC (N'
CREATE TABLE dbo.Klassenvorgabe
(
    KlasseId                INT                                                NOT NULL,
    Bezeichnung             NVARCHAR(60)   COLLATE Latin1_General_100_CI_AS_SC  NOT NULL,
    Farbe                   VARCHAR(16)                                        NOT NULL,
    Position                INT            IDENTITY(1, 1)                      NOT NULL,
    GeaendertAm             DATETIMEOFFSET                                     NOT NULL,
    GeaendertVonBenutzerId  INT                                                NOT NULL,
    CONSTRAINT PK_Klassenvorgabe PRIMARY KEY CLUSTERED (KlasseId),
    CONSTRAINT FK_Klassenvorgabe_Klasse FOREIGN KEY (KlasseId) REFERENCES dbo.Klasse (Id),
    CONSTRAINT FK_Klassenvorgabe_Benutzer FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id)
);

SET IDENTITY_INSERT dbo.Klassenvorgabe ON;

INSERT INTO dbo.Klassenvorgabe (KlasseId, Bezeichnung, Farbe, Position, GeaendertAm, GeaendertVonBenutzerId)
     SELECT k.Id, v.Bezeichnung, v.Farbe, v.Position, v.GeaendertAm, v.GeaendertVonBenutzerId
       FROM dbo.KlassenvorgabeVorKlasse v
       JOIN dbo.Klasse                  k ON k.Schluessel = v.Schluessel;

SET IDENTITY_INSERT dbo.Klassenvorgabe OFF;

DROP TABLE dbo.KlassenvorgabeVorKlasse;

CREATE UNIQUE INDEX UX_Klassenvorgabe_Bezeichnung ON dbo.Klassenvorgabe (Bezeichnung);
');

ALTER TABLE dbo.Aufgabe
  ADD KlasseId INT  NULL CONSTRAINT FK_Aufgabe_Klasse FOREIGN KEY REFERENCES dbo.Klasse (Id),
      Faellig  DATE NULL;

-- 50 Codepunkte außerhalb der Grundebene brauchen 100 UTF-16-Einheiten; die Großschreibung des Faltschlüssels ändert die Länge nicht.
-- Primärschlüssel ist die Position, nicht der Faltschlüssel (ADR-0049 Festlegung 4): der Faltschlüssel ist nur eindeutig je Aufgabe.
CREATE TABLE dbo.AufgabeLabel
(
    AufgabeId      UNIQUEIDENTIFIER                               NOT NULL,
    Position       TINYINT                                        NOT NULL,
    Label          NVARCHAR(100)                                  NOT NULL,
    Faltschluessel NVARCHAR(100)    COLLATE Latin1_General_100_BIN2 NOT NULL,
    CONSTRAINT PK_AufgabeLabel PRIMARY KEY CLUSTERED (AufgabeId, Position),
    CONSTRAINT UX_AufgabeLabel_Faltschluessel UNIQUE (AufgabeId, Faltschluessel),
    CONSTRAINT FK_AufgabeLabel_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id)
);

CREATE INDEX IX_AufgabeLabel_Faltschluessel
    ON dbo.AufgabeLabel (Faltschluessel, AufgabeId);
