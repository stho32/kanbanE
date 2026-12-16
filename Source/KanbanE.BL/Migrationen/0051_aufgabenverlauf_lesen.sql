-- Aufgabenverlauf (I0113, ADR-0121 „Messung beim Bau“): die Messung bei 10 000 Ereignissen einer Aufgabe lag bei 22 000 logischen Lesezugriffen (Schwelle 5 000), weil jede Zeile
-- samt Schlüsselsuche in die Tabelle gelesen wurde. Je Historientabelle ein abdeckender Index in der Reihenfolge der Anzeige (neueste zuerst): Sicht, Faltung und Zählung lesen nur ihn,
-- die JSON-Werte (NeuerWert, AlterWert) nur die Zeilen der angezeigten Seite. Keine Änderung der Schnittstelle, kein Rückfüllen; Nr (Primärschlüssel) steht im Schlüssel.
CREATE INDEX IX_AufgabeEreignis_Aufgabe_Verlauf
    ON dbo.AufgabeEreignis (AufgabeId, Zeitpunkt DESC, Nr DESC)
    INCLUDE (GeschriebenAm, Nachgetragen, BenutzerId, PersonId, Art, BoardId);

CREATE INDEX IX_Spaltenwechsel_Aufgabe_Verlauf
    ON dbo.Spaltenwechsel (AufgabeId, Zeitpunkt DESC, Nr DESC)
    INCLUDE (GeschriebenAm, Nachgetragen, BenutzerId, PersonId, BoardId, VonSpalteId, NachSpalteId);
