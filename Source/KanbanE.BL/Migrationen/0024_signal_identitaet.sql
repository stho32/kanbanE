-- Signal per Identität (ADR-0048 Festlegung 5, ADR-0049 Festlegung 4, R00050): der Schlüssel steht nur noch an dbo.Signal, die
-- Einrichtung und die Aufgabe zeigen per Primärschlüssel darauf; Entfernen löscht nur die Einrichtung, die Identität bleibt.
-- Zuordnung über den Schlüssel (BIN2), nie über die Position (Angriffsmatrix I0110 M1); ein Batch ohne GO, Neues über EXEC.
EXEC sp_rename N'dbo.Signal', N'SignalVorIdentitaet';
EXEC sp_rename N'dbo.PK_Signal', N'PK_SignalVorIdentitaet', N'OBJECT';
EXEC sp_rename N'dbo.FK_Signal_Benutzer', N'FK_SignalVorIdentitaet_Benutzer', N'OBJECT';
EXEC sp_rename N'dbo.CK_Signal_BezeichnungNichtFaellig', N'CK_SignalVorIdentitaet_BezeichnungNichtFaellig', N'OBJECT';

-- due und any sind eingebaut bzw. reserviert und bekommen nie eine Identität (zweite Schranke neben der Wertregel, Angriffsmatrix E6).
CREATE TABLE dbo.Signal
(
    Id         INT         IDENTITY(1, 1)                  NOT NULL,
    Schluessel VARCHAR(24) COLLATE Latin1_General_100_BIN2 NOT NULL,
    CONSTRAINT PK_Signal PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UX_Signal_Schluessel UNIQUE (Schluessel),
    CONSTRAINT CK_Signal_NichtReserviert CHECK (Schluessel NOT IN ('due', 'any'))
);

EXEC (N'
INSERT INTO dbo.Signal (Schluessel)
     SELECT Schluessel
       FROM dbo.SignalVorIdentitaet
      ORDER BY Position;

CREATE TABLE dbo.Signaleinrichtung
(
    SignalId                INT                                                NOT NULL,
    Bezeichnung             NVARCHAR(60)   COLLATE Latin1_General_100_CI_AS_SC  NOT NULL,
    Farbe                   VARCHAR(16)                                        NOT NULL,
    Position                INT            IDENTITY(1, 1)                      NOT NULL,
    GeaendertAm             DATETIMEOFFSET                                     NOT NULL,
    GeaendertVonBenutzerId  INT                                                NOT NULL,
    CONSTRAINT PK_Signaleinrichtung PRIMARY KEY CLUSTERED (SignalId),
    CONSTRAINT FK_Signaleinrichtung_Signal FOREIGN KEY (SignalId) REFERENCES dbo.Signal (Id),
    CONSTRAINT FK_Signaleinrichtung_Benutzer FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_Signaleinrichtung_BezeichnungNichtFaellig CHECK (Bezeichnung <> N''Fällig'')
);

SET IDENTITY_INSERT dbo.Signaleinrichtung ON;

INSERT INTO dbo.Signaleinrichtung (SignalId, Bezeichnung, Farbe, Position, GeaendertAm, GeaendertVonBenutzerId)
     SELECT s.Id, v.Bezeichnung, v.Farbe, v.Position, v.GeaendertAm, v.GeaendertVonBenutzerId
       FROM dbo.SignalVorIdentitaet v
       JOIN dbo.Signal              s ON s.Schluessel = v.Schluessel;

SET IDENTITY_INSERT dbo.Signaleinrichtung OFF;

DROP TABLE dbo.SignalVorIdentitaet;

CREATE UNIQUE INDEX UX_Signaleinrichtung_Bezeichnung ON dbo.Signaleinrichtung (Bezeichnung);
');

-- Signale der Aufgabe (R00050): beide Verweise per Primärschlüssel, ohne Kaskade — eine getragene Identität verschwindet nie (M3).
-- Der Index trägt später den Filter signal: (I0067) und die Zahl im Spaltenkopf (I0069).
CREATE TABLE dbo.AufgabeSignal
(
    AufgabeId UNIQUEIDENTIFIER NOT NULL,
    SignalId  INT              NOT NULL,
    CONSTRAINT PK_AufgabeSignal PRIMARY KEY CLUSTERED (AufgabeId, SignalId),
    CONSTRAINT FK_AufgabeSignal_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
    CONSTRAINT FK_AufgabeSignal_Signal FOREIGN KEY (SignalId) REFERENCES dbo.Signal (Id)
);

CREATE INDEX IX_AufgabeSignal_Signal
    ON dbo.AufgabeSignal (SignalId, AufgabeId);
