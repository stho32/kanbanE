using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung;

public sealed class BenutzerAuflisten(IBenutzerverzeichnis verzeichnis)
{
    public async Task<Auflistungsergebnis> AuflistenAsync(AngemeldeterBenutzer aufrufer, Abfragewert q, Abfragewert seite, Abfragewert proSeite,
        CancellationToken ct)
    {
        var darfBenutzerVerwalten = Instanzrecht.DarfBenutzerVerwalten(aufrufer);
        if (!darfBenutzerVerwalten)
        {
            return new Auflistungsergebnis.OhneVerwaltungsrecht();
        }

        var pruefung = Benutzerlistenpruefung.Pruefe(q, seite, proSeite);
        if (pruefung.Form is null)
        {
            return new Auflistungsergebnis.FormUngueltig(pruefung.Grund!.Value);
        }

        var form = pruefung.Form;
        var seiteDesVerzeichnisses = await verzeichnis.LiesSeiteAsync(form.Suchtext, form.Ueberspringen, form.ProSeite, ct);
        return new Auflistungsergebnis.Aufgelistet(BildeListe(seiteDesVerzeichnisses), form);
    }

    private static Benutzerliste BildeListe(Benutzerverzeichnisseite seite)
    {
        var eintraege = new List<Benutzereintrag>(seite.Zeilenanzahl);
        foreach (var zeile in seite)
        {
            var zustand = Benutzerzustand.Aus(zeile.MussPasswortAendern);
            eintraege.Add(new Benutzereintrag(zeile.Kuerzel, zeile.Name, zeile.Anmeldename, zustand, zeile.AngelegtAm));
        }

        return new Benutzerliste(eintraege, seite.Gesamt, seite.Lesemass);
    }
}
