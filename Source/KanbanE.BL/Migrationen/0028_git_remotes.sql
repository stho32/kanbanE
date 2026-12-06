-- Git-Remotes (R00056, R00057, ADR-0050): das Register der Instanz und die Zuordnung je Anwendung. Verweise nur per Primärschlüssel
-- (ADR-0049); das Kürzel eines Remotes ist ein änderbares Attribut. Die Adresse einer Zuordnung wird nie gespeichert: sie entsteht beim
-- Lesen aus Basis und Pfad. Basis und Pfad sind VARCHAR mit BIN2: nur ASCII, binärer Vergleich; die Regel lebt im Code, die Prüfung
-- gegen Leerraum und Steuerzeichen ist nur das Sicherheitsnetz.
CREATE TABLE dbo.GitRemote
(
    Id                     INT                                                 NOT NULL IDENTITY(1, 1),
    Kuerzel                VARCHAR(8)     COLLATE Latin1_General_100_BIN2     NOT NULL,
    Name                   NVARCHAR(120)  COLLATE Latin1_General_100_CI_AS_SC NOT NULL,
    Basis                  VARCHAR(500)   COLLATE Latin1_General_100_BIN2     NOT NULL,
    GeaendertAm            DATETIMEOFFSET                                      NOT NULL,
    GeaendertVonBenutzerId INT                                                 NOT NULL,
    CONSTRAINT PK_GitRemote PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_GitRemote_Kuerzel UNIQUE (Kuerzel),
    CONSTRAINT FK_GitRemote_Benutzer FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_GitRemote_Basis CHECK (LEN(Basis) BETWEEN 1 AND 500 AND Basis NOT LIKE '%[^!-~]%')
);

CREATE UNIQUE INDEX UX_GitRemote_Name ON dbo.GitRemote (Name);

CREATE TABLE dbo.AnwendungRemote
(
    AnwendungId INT                                  NOT NULL,
    RemoteId    INT                                  NOT NULL,
    Pfad        VARCHAR(200) COLLATE Latin1_General_100_BIN2 NOT NULL,
    KlonenVon   BIT                                  NOT NULL,
    CONSTRAINT PK_AnwendungRemote PRIMARY KEY CLUSTERED (AnwendungId, RemoteId),
    CONSTRAINT FK_AnwendungRemote_Anwendung FOREIGN KEY (AnwendungId) REFERENCES dbo.Anwendung (Id),
    CONSTRAINT FK_AnwendungRemote_GitRemote FOREIGN KEY (RemoteId) REFERENCES dbo.GitRemote (Id),
    CONSTRAINT CK_AnwendungRemote_Pfad CHECK (LEN(Pfad) BETWEEN 1 AND 200 AND Pfad NOT LIKE '%[^!-~]%')
);

-- Höchstens eine Klonquelle je Anwendung, auch gegen einen Fehler im Schreibweg (2601 an diesem Index ist nie „Name vergeben“).
CREATE UNIQUE INDEX UX_AnwendungRemote_Klon
    ON dbo.AnwendungRemote (AnwendungId)
 WHERE KlonenVon = 1;

-- Trägt das Zählen beim Entfernen eines Remotes und die Zahl der Anwendungen je Remote.
CREATE INDEX IX_AnwendungRemote_Remote
    ON dbo.AnwendungRemote (RemoteId, AnwendungId);
