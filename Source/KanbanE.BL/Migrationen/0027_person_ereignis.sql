-- Zustandswechsel einer Person (R00054, I0134): jedes Stilllegen und Zurückholen hängt ein Ereignis per Id an, nie mit Kürzel
-- oder Name (ADR-0049, Angriffsmatrix I0134 H1). Wie die übrigen Historientabellen nur anhängend (H2); Nr kommt aus der gemeinsamen Folge.
-- Ein Batch ohne GO: der Auslöser läuft über EXEC, sonst scheitert die Übersetzung an der neuen Tabelle.
CREATE TABLE dbo.PersonEreignis
(
    Nr         BIGINT         NOT NULL CONSTRAINT DF_PersonEreignis_Nr DEFAULT NEXT VALUE FOR dbo.EreignisNr,
    PersonId   INT            NOT NULL,
    Art        VARCHAR(32)    NOT NULL,
    Zeitpunkt  DATETIMEOFFSET NOT NULL,
    BenutzerId INT            NOT NULL,
    CONSTRAINT PK_PersonEreignis PRIMARY KEY (Nr),
    CONSTRAINT FK_PersonEreignis_Person FOREIGN KEY (PersonId) REFERENCES dbo.Person (Id),
    CONSTRAINT FK_PersonEreignis_Benutzer FOREIGN KEY (BenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_PersonEreignis_Art CHECK (Art IN ('person.stillgelegt', 'person.zurueckgeholt'))
);

CREATE INDEX IX_PersonEreignis_Person
    ON dbo.PersonEreignis (PersonId, Nr);

EXEC(N'CREATE TRIGGER dbo.TR_PersonEreignis_Unveraenderlich
ON dbo.PersonEreignis
INSTEAD OF UPDATE, DELETE
AS
BEGIN
    THROW 50001, N''Die Personenhistorie kann nur ergänzt werden.'', 1;
END;');
