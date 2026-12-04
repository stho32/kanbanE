-- Teilaufgaben einer Aufgabe (R00051, ADR-0048 Festlegung 4, ADR-0049): eigene Ressource mit eigener Kennung und eigenem Stand; sie ändert
-- Stand und „zuletzt geändert“ der Aufgabe nicht. Aufgabe, Benutzer und Person per Primärschlüssel, nie per Kürzel.
-- Der Text ist NVARCHAR(1000): 500 Codepunkte außerhalb der Grundebene sind 1 000 Zeichen (NVARCHAR(500) wiese sie mit 2628 ab,
-- Angriffsmatrix I0104 T3); die Grenze von 500 Codepunkten hält zusätzlich der CHECK (LEN zählt in der Projekt-Kollation Codepunkte).
-- Die Reihenfolge ist die Spalte Position, je Aufgabe lückenlos 1…n und eindeutig; kein Vorgängerverweis (E7).
CREATE TABLE dbo.AufgabeTeilaufgabe
(
    Id                     UNIQUEIDENTIFIER NOT NULL,
    AufgabeId              UNIQUEIDENTIFIER NOT NULL,
    Position               INT              NOT NULL,
    Text                   NVARCHAR(1000)   NOT NULL,
    Erledigt               BIT              NOT NULL CONSTRAINT DF_AufgabeTeilaufgabe_Erledigt DEFAULT 0,
    Version                INT              NOT NULL CONSTRAINT DF_AufgabeTeilaufgabe_Version DEFAULT 1,
    AngelegtAm             DATETIMEOFFSET(7) NOT NULL,
    AngelegtVonBenutzerId  INT              NOT NULL,
    AngelegtVonPersonId    INT              NOT NULL,
    GeaendertAm            DATETIMEOFFSET(7) NOT NULL,
    GeaendertVonBenutzerId INT              NOT NULL,
    GeaendertVonPersonId   INT              NOT NULL,
    CONSTRAINT PK_AufgabeTeilaufgabe PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT FK_AufgabeTeilaufgabe_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
    CONSTRAINT FK_AufgabeTeilaufgabe_AngelegtBenutzer FOREIGN KEY (AngelegtVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_AufgabeTeilaufgabe_AngelegtPerson FOREIGN KEY (AngelegtVonPersonId) REFERENCES dbo.Person (Id),
    CONSTRAINT FK_AufgabeTeilaufgabe_GeaendertBenutzer FOREIGN KEY (GeaendertVonBenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_AufgabeTeilaufgabe_GeaendertPerson FOREIGN KEY (GeaendertVonPersonId) REFERENCES dbo.Person (Id),
    CONSTRAINT UQ_AufgabeTeilaufgabe_Position UNIQUE (AufgabeId, Position),
    CONSTRAINT CK_AufgabeTeilaufgabe_Position CHECK (Position >= 1),
    CONSTRAINT CK_AufgabeTeilaufgabe_Version CHECK (Version >= 1),
    CONSTRAINT CK_AufgabeTeilaufgabe_Text CHECK (LEN(Text) BETWEEN 1 AND 500)
);
