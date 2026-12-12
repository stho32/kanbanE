-- Kommentar mit früherem Zeitpunkt nachtragen (R00120, ADR-0080 M1): wie jede Historie trägt der Kommentar jetzt Schreibzeit und Marke.
-- Zeitpunkt bleibt der fachliche Zeitpunkt; GeschriebenAm ist die Uhr beim Schreiben; Nachgetragen ist 1 nur, wenn beide auseinanderliegen.
-- Bestehende Zeilen waren nie nachgetragen: GeschriebenAm = Zeitpunkt. Der Auslöser, der jede Änderung verbietet, ist nur für diese
-- eine Füllung aus und danach wieder an (die Migration läuft in ihrer Transaktion, ein Abbruch lässt ihn an).
ALTER TABLE dbo.AufgabeKommentar ADD
    GeschriebenAm DATETIMEOFFSET(7) NULL,
    Nachgetragen  BIT NOT NULL CONSTRAINT DF_AufgabeKommentar_Nachgetragen DEFAULT 0;

DISABLE TRIGGER dbo.TR_AufgabeKommentar_Unveraenderlich ON dbo.AufgabeKommentar;

-- Die neue Spalte ist erst im nächsten Stapel bekannt: Anweisungen, die sie nennen, laufen dynamisch.
EXEC (N'UPDATE dbo.AufgabeKommentar SET GeschriebenAm = Zeitpunkt;');

ENABLE TRIGGER dbo.TR_AufgabeKommentar_Unveraenderlich ON dbo.AufgabeKommentar;

EXEC (N'ALTER TABLE dbo.AufgabeKommentar ALTER COLUMN GeschriebenAm DATETIMEOFFSET(7) NOT NULL;');

EXEC (N'ALTER TABLE dbo.AufgabeKommentar ADD CONSTRAINT CK_AufgabeKommentar_Zeitpunkt CHECK (Zeitpunkt <= GeschriebenAm);');
