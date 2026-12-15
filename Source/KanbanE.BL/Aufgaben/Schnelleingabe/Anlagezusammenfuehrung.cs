using KanbanE.BL.Aufgaben.Aendern;

namespace KanbanE.BL.Aufgaben.Schnelleingabe;

// Was beim Anlegen entsteht, nachdem Wörter und gesendete Felder zusammengeführt sind (ADR-0104 Entscheidung 5). Vorschau und Anlage führen hier dieselbe Regel aus:
// die Vorschau zeigt, was die Anlage täte, und die Anlage nimmt den ersten Fehler der Liste.
internal sealed record Anlagezusammenfuehrung(string Titel, IReadOnlyList<Kuerzeltreffer> Zustaendige, ErkannteKlasse? Klasse, Labelliste Labels, DateOnly? Faellig,
    IReadOnlyList<ErkannteHerkunft> Herkunft, IReadOnlyList<string> Text, IReadOnlyList<Bildfehler> Fehler)
{
    // Die Fälligkeit als JJJJ-MM-TT, wie Vorschau und Antwort sie nennen.
    public string? FaelligkeitText => Faellig?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);

    // Das Bild kommt aus den Wörtern (bei einer Anlage ohne Schnelleingabe leer), `titel` ist dann der gesendete Titel; mit Schnelleingabe ist es der Resttitel.
    public static Anlagezusammenfuehrung Fuehre(Schnelleingabebild bild, Gesendetefelder gesendet, Nachschlag nachschlag, bool istSchnelleingabe, string? titel)
    {
        var fehler = bild.Fehler.ToList();
        var klasse = bild.Klasse ?? SendeKlasse(gesendet, nachschlag, fehler);
        var labels = FuehreLabels(gesendet, bild, fehler);
        var faellig = bild.Faellig ?? gesendet.Faellig;
        var herkunft = FuehreHerkunft(gesendet, bild, nachschlag, fehler);
        var rohtitel = titel;
        if (istSchnelleingabe)
        {
            rohtitel = bild.Resttitel;
        }

        // Mit einem Kandidatenfehler steht der Titel nicht zur Prüfung: der Fehler der Kandidaten kommt zuerst und ist der einzige.
        var geprueft = Titelregel.Pruefe(rohtitel);
        var hatKandidatenfehler = bild.Fehler.Any(eintrag => eintrag.Code is "zustaendige.ungueltig" or "herkunft.zu-viele");
        var istTitelUngueltig = geprueft is null && !hatKandidatenfehler;
        if (istTitelUngueltig)
        {
            fehler.Add(new Bildfehler("titel", "titel.ungueltig"));
        }

        return new Anlagezusammenfuehrung(geprueft ?? bild.Resttitel, bild.Zustaendige, klasse, labels, faellig, herkunft, bild.Text, fehler);
    }

    private static ErkannteKlasse? SendeKlasse(Gesendetefelder gesendet, Nachschlag nachschlag, List<Bildfehler> fehler)
    {
        var hatKlasse = gesendet.Klasse is not null;
        if (!hatKlasse)
        {
            return null;
        }

        var istBekannt = nachschlag.Klassen.TryGetValue(gesendet.Klasse!, out var klasse);
        if (!istBekannt)
        {
            fehler.Add(new Bildfehler("klasse", "klasse.unbekannt"));
            return null;
        }

        return klasse;
    }

    private static Labelliste FuehreLabels(Gesendetefelder gesendet, Schnelleingabebild bild, List<Bildfehler> fehler)
    {
        var texte = gesendet.Labels.Concat(bild.Labels).ToList();
        var geprueft = Labelregel.Pruefe(texte);
        var hatSchonFehler = fehler.Any(eintrag => eintrag.Code == "labels.ungueltig");
        if (geprueft is null && !hatSchonFehler)
        {
            fehler.Add(new Bildfehler("labels", "labels.ungueltig"));
        }

        return geprueft ?? Labelregel.Pruefe([])!;
    }

    private static List<ErkannteHerkunft> FuehreHerkunft(Gesendetefelder gesendet, Schnelleingabebild bild, Nachschlag nachschlag, List<Bildfehler> fehler)
    {
        var liste = new List<ErkannteHerkunft>();
        var gesehen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var angabe in gesendet.Herkunft)
        {
            var istBekannt = nachschlag.Anwendungen.TryGetValue(angabe.Kuerzel, out var anwendungId);
            if (!istBekannt)
            {
                fehler.Add(new Bildfehler("herkunft", "herkunft.anwendung-unbekannt"));
                return liste;
            }

            var istNeu = gesehen.Add(angabe.Kuerzel + ":" + angabe.Verweis);
            if (istNeu)
            {
                liste.Add(new ErkannteHerkunft(angabe.Kuerzel, anwendungId, angabe.Verweis));
            }
        }

        foreach (var erkannte in bild.Herkunft)
        {
            var istNeu = gesehen.Add(erkannte.Anwendung + ":" + erkannte.Verweis);
            if (istNeu)
            {
                liste.Add(erkannte);
            }
        }

        var sindEsZuViele = liste.Count > Schnelleingabezerlegung.HoechstensJeArt;
        if (sindEsZuViele)
        {
            fehler.Add(new Bildfehler("herkunft", "herkunft.zu-viele"));
        }

        return liste;
    }
}
