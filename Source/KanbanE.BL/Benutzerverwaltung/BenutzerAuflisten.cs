using KanbanE.BL.Abfragen;
using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Verzeichnis;

namespace KanbanE.BL.Benutzerverwaltung;

public sealed class BenutzerAuflisten(IBenutzerverzeichnis verzeichnis, IVerwaisteBoardsLeser verwaiste)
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
        var verwaisteJeBenutzer = await LiesVerwaisteDerGeloeschtenAsync(seiteDesVerzeichnisses, ct);
        return new Auflistungsergebnis.Aufgelistet(BildeListe(seiteDesVerzeichnisses, verwaisteJeBenutzer), form);
    }

    private async Task<VerwaisteBoardsJeBenutzer> LiesVerwaisteDerGeloeschtenAsync(Benutzerverzeichnisseite seite, CancellationToken ct)
    {
        var geloeschte = new List<int>();
        foreach (var zeile in seite)
        {
            if (zeile.GeloeschtAm is not null)
            {
                geloeschte.Add(zeile.BenutzerId);
            }
        }

        if (geloeschte.Count == 0)
        {
            return VerwaisteBoardsJeBenutzer.Keine;
        }

        return await verwaiste.LiesAsync(geloeschte, ct);
    }

    private static Benutzerliste BildeListe(Benutzerverzeichnisseite seite, VerwaisteBoardsJeBenutzer verwaisteJeBenutzer)
    {
        var eintraege = new List<Benutzereintrag>(seite.Zeilenanzahl);
        foreach (var zeile in seite)
        {
            eintraege.Add(BildeEintrag(zeile, verwaisteJeBenutzer));
        }

        return new Benutzerliste(eintraege, seite.Gesamt, seite.Lesemass);
    }

    private static Benutzereintrag BildeEintrag(Verzeichniszeile zeile, VerwaisteBoardsJeBenutzer verwaisteJeBenutzer)
    {
        var istGeloescht = zeile.GeloeschtAm is not null;
        var zustand = Benutzerzustand.Aus(zeile.MussPasswortAendern, istGeloescht);
        if (!istGeloescht)
        {
            return new Benutzereintrag(zeile.Kuerzel, zeile.Name, zeile.Anmeldename, zustand, zeile.AngelegtAm, zeile.IstSuperadmin);
        }

        return new Benutzereintrag(zeile.Kuerzel, zeile.Name, zeile.Anmeldename, zustand, zeile.AngelegtAm, zeile.IstSuperadmin, zeile.GeloeschtAm,
            verwaisteJeBenutzer.Von(zeile.BenutzerId));
    }
}
