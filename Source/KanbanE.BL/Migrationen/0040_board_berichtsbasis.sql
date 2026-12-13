-- Berichtsbasis des Boards (ADR-0085, R00130): „Rechnen ab“ (ein Kalendertag) und „Erledigt heißt“ (eine Spalte per Id), eine Zeile je Board in eigener Tabelle.
-- Die Zeile entsteht erst beim ersten Setzen, kein Rückfüllen: ein Board ohne Zeile rechnet wie vorher — von Anfang an und bis zur Abschlussspalte (NULL heißt in
-- beiden Spalten „keine Wahl“). Die Boardzeile wird nie geschrieben (Sperrfolge ADR-0078); der Fremdschlüssel auf dbo.Spalte hält die Identität der Spalte, dass sie
-- zu demselben Board gehört, prüft der Schreibweg unter der Sperre (ein Fremdschlüssel kann es nicht sagen).
-- Eine Spalte, auf die ErledigtSpalteId zeigt, lässt sich nicht entfernen (Register Spaltenverweise, B1325); die Zeile eines weich gelöschten Boards bleibt stehen und ist unwirksam.
CREATE TABLE dbo.BoardBerichtsbasis
(
    BoardId                INT            NOT NULL,
    RechnenAb              DATE           NULL,
    ErledigtSpalteId       INT            NULL,
    AngelegtAm             DATETIMEOFFSET NOT NULL,
    AngelegtVonBenutzerId  INT            NOT NULL,
    GeaendertAm            DATETIMEOFFSET NOT NULL,
    GeaendertVonBenutzerId INT            NOT NULL,
    CONSTRAINT PK_BoardBerichtsbasis PRIMARY KEY CLUSTERED (BoardId),
    CONSTRAINT FK_BoardBerichtsbasis_Board FOREIGN KEY (BoardId) REFERENCES dbo.Board (Id),
    CONSTRAINT FK_BoardBerichtsbasis_Spalte FOREIGN KEY (ErledigtSpalteId) REFERENCES dbo.Spalte (Id),
    CONSTRAINT FK_BoardBerichtsbasis_AngelegtVon FOREIGN KEY (AngelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_BoardBerichtsbasis_GeaendertVon FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT CK_BoardBerichtsbasis_RechnenAb CHECK (RechnenAb IS NULL OR (RechnenAb >= CAST('2000-01-01' AS DATE) AND RechnenAb <= CAST('2100-12-31' AS DATE)))
);

-- Die Zählung beim Entfernen einer Spalte und die Prüfung des Fremdschlüssels suchen über ErledigtSpalteId.
CREATE INDEX IX_BoardBerichtsbasis_Spalte
    ON dbo.BoardBerichtsbasis (ErledigtSpalteId)
 WHERE ErledigtSpalteId IS NOT NULL;
