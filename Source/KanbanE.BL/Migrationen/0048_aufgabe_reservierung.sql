-- Reservierung einer Aufgabe (R00145, ADR-0099, A00154): höchstens ein Schloss je Aufgabe (Primärschlüssel = Wettlauf-Linie der Datenbank).
-- Besitzer ist das Paar (BenutzerId, Instanz); Person und Benutzer per Primärschlüssel, nie per Kürzel (ADR-0049), keine Kaskade.
-- Die Instanz wird binär verglichen und gespeichert, wie sie kam: nur A-Z a-z 0-9 . _ - und 1 bis 64 Zeichen, kein Falten (Angriffsmatrix I0037 A10, A11).
-- NVARCHAR, damit kein Zeichen über die Codepage zu einem ASCII-Zeichen umgedeutet wird (Vollbreite 7, Kelvin-Zeichen): die Prüfung sieht das Original.
-- Beginn trägt die Frist (24 h, Reservierungsfrist); abgelaufene Zeilen bleiben liegen und gelten als frei.
CREATE TABLE dbo.AufgabeReservierung
(
    AufgabeId  UNIQUEIDENTIFIER                         NOT NULL,
    BenutzerId INT                                      NOT NULL,
    PersonId   INT                                      NOT NULL,
    Instanz    NVARCHAR(64) COLLATE Latin1_General_100_BIN2 NOT NULL,
    Beginn     DATETIMEOFFSET                           NOT NULL,
    CONSTRAINT PK_AufgabeReservierung PRIMARY KEY CLUSTERED (AufgabeId),
    CONSTRAINT FK_AufgabeReservierung_Aufgabe FOREIGN KEY (AufgabeId) REFERENCES dbo.Aufgabe (Id),
    CONSTRAINT FK_AufgabeReservierung_Benutzer FOREIGN KEY (BenutzerId) REFERENCES dbo.Benutzer (Id),
    CONSTRAINT FK_AufgabeReservierung_Person FOREIGN KEY (PersonId) REFERENCES dbo.Person (Id),
    CONSTRAINT CK_AufgabeReservierung_Instanz CHECK (LEN(Instanz) BETWEEN 1 AND 64 AND Instanz NOT LIKE N'%[^-A-Za-z0-9._]%')
);
