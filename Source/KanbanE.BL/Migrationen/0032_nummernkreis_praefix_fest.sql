-- Boardübergreifende Nummernkreise (R00100, ADR-0061): die Form eines globalen Präfixes und seine Unveränderlichkeit gelten auch gegen direktes SQL.
-- Der Vergleich ist ordinal (BIN2, UTF-8 wie die Spalte) und misst Bytes mit DATALENGTH: LEN ignoriert Leerzeichen am Ende, die Kollation der Datenbank
-- (CI, PAD SPACE) hielte NUM, num und NUM mit Leerzeichen für dieselbe Kennung. Eigene Kreise (Art = 'eigen') tragen den Slug und bleiben unberührt.
ALTER TABLE dbo.Nummernkreis
  ADD CONSTRAINT CK_Nummernkreis_Praefix CHECK
  (
      Art <> 'global'
      OR
      (
          DATALENGTH(Kennung) BETWEEN 2 AND 8
          AND Kennung COLLATE Latin1_General_100_BIN2_UTF8 NOT LIKE '%[^A-Z0-9]%'
          AND Kennung COLLATE Latin1_General_100_BIN2_UTF8 LIKE '[A-Z]%'
      )
  );

-- AFTER statt INSTEAD OF, damit UPDATE ... OUTPUT INSERTED.Letzte INTO der Vergabe unberührt bleibt; mengenbasiert, wirft nur bei echter Änderung von Art
-- oder Kennung (Byte-Vergleich), ein Werkzeug, das Vollzeilen mit gleichem Wert schreibt, bricht die Vergabe nicht.
EXEC(N'CREATE TRIGGER dbo.TR_Nummernkreis_Kennung_Fest
ON dbo.Nummernkreis
AFTER UPDATE
AS
BEGIN
    IF EXISTS
       (
           SELECT 1
             FROM inserted i
             JOIN deleted  d ON d.Id = i.Id
            WHERE CAST(i.Art AS VARBINARY(6)) <> CAST(d.Art AS VARBINARY(6))
               OR CAST(i.Kennung AS VARBINARY(40)) <> CAST(d.Kennung AS VARBINARY(40))
       )
    BEGIN
        THROW 50002, N''Art und Kennung eines Nummernkreises sind nicht änderbar.'', 1;
    END;
END;');

-- Ein globales Präfix wird nie wieder frei: es gibt kein Löschen eines Kreises, auch nicht mit direktem SQL.
EXEC(N'CREATE TRIGGER dbo.TR_Nummernkreis_Global_Bleibt
ON dbo.Nummernkreis
AFTER DELETE
AS
BEGIN
    IF EXISTS (SELECT 1 FROM deleted d WHERE d.Art = ''global'')
    BEGIN
        THROW 50003, N''Ein globaler Nummernkreis wird nie gelöscht und sein Präfix nie wieder vergeben.'', 1;
    END;
END;');
