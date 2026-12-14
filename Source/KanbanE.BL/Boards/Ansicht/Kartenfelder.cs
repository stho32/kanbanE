namespace KanbanE.BL.Boards.Ansicht;

// Die Felder einer Karte, die aus Teilabfragen über die Aufgabe entstehen — für die Boardsicht und für die Liste der Aufgaben dieselben (eine Karte, eine Gestalt).
// Die Reihenfolge der Spalten ist Teil des Vertrags mit BoardleseRepository.LiesPlatz: Zuständige, Signale, Klasse (Alias kl), Labels, Fälligkeit (Alias a), Herkunft.
internal static class Kartenfelder
{
    public static string Teilabfragen(string aufgabeId) => $$"""
                          (
                              SELECT STRING_AGG(zp.Kuerzel, ',') WITHIN GROUP (ORDER BY zp.Kuerzel)
                                FROM dbo.AufgabeZustaendige z
                                JOIN dbo.Person             zp ON zp.Id = z.PersonId
                               WHERE z.AufgabeId = {{aufgabeId}}
                          ) AS Zustaendige,
                          (
                              SELECT STRING_AGG(sg.Schluessel, ',')
                                     WITHIN GROUP (ORDER BY CASE
                                                                WHEN se.SignalId IS NULL
                                                                THEN 1
                                                                ELSE 0
                                                            END,
                                                            se.Position, sg.Schluessel)
                                FROM dbo.AufgabeSignal          asg
                                JOIN dbo.Signal                 sg ON sg.Id = asg.SignalId
                                LEFT JOIN dbo.Signaleinrichtung se ON se.SignalId = sg.Id
                               WHERE asg.AufgabeId = {{aufgabeId}}
                          ) AS Signale,
                          kl.Schluessel AS Klasse,
                          (
                              SELECT l.Label AS label
                                FROM dbo.AufgabeLabel l
                               WHERE l.AufgabeId = {{aufgabeId}}
                               ORDER BY l.Position
                                 FOR JSON PATH
                          ) AS Labels,
                          a.Faellig,
                          (
                              SELECT an.Kuerzel AS anwendung, h.Verweis AS verweis
                                FROM dbo.AufgabeHerkunft h
                                JOIN dbo.Anwendung       an ON an.Id = h.AnwendungId
                               WHERE h.AufgabeId = {{aufgabeId}}
                               ORDER BY an.Kuerzel, h.Verweis
                                 FOR JSON PATH
                          ) AS Herkunft,
        """;
}
