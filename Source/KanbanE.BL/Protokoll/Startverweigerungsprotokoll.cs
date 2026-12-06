using KanbanE.BL.Start;
using Serilog;

namespace KanbanE.BL.Protokoll;

public static class Startverweigerungsprotokoll
{
    public static void Schreibe(ILogger logger, Startausgang ausgang)
    {
        var mitDiagnose = MitPortdiagnose(logger, ausgang);
        mitDiagnose.Error("start.verweigert code={Code} ursache={Ursache}", (int)ausgang.Code, ausgang.Ursache);
    }

    private static ILogger MitPortdiagnose(ILogger logger, Startausgang ausgang)
    {
        var istAndererStartfehler = ausgang.Code != Startcode.PortBelegt;
        if (istAndererStartfehler)
        {
            return logger;
        }

        if (ausgang.Portdiagnose is not { } diagnose)
        {
            return logger;
        }

        var quelle = BezeichnePortquelle(diagnose.Quelle);
        var mitQuelle = logger.ForContext("Quelle", quelle);
        if (diagnose is { Socketfehler: { } socketfehler, Fehlernummer: { } nummer })
        {
            return mitQuelle.ForContext("Socketfehler", socketfehler.ToString())
                .ForContext("Fehlernummer", nummer);
        }

        return mitQuelle;
    }

    private static string BezeichnePortquelle(Portquelle quelle)
    {
        return quelle switch
        {
            Portquelle.Vorprobe => "vorprobe",
            Portquelle.Kestrel => "kestrel",
            _ => throw new ArgumentOutOfRangeException(nameof(quelle), "Unbekannte Quelle des Bindefehlers.")
        };
    }
}
