using KanbanE.AcceptanceTests.Testsprache.Benutzer;
using KanbanE.AcceptanceTests.Treiber;

namespace KanbanE.AcceptanceTests.Testsprache.Aufgaben;

// Bausteine „Ansichten des Fensters“ (B0553): die zweite Sitzung ist der Superadmin in einem eigenen Browser-Kontext.
internal sealed partial class AufgabeLesen
{
    public Task<Anmeldeseite> GegebenDerSuperadminImFensterAsync(Guid aufgabe) =>
        ImBrowserAsync(BenutzerAnlegen.Superadmin, SuperadminFestlegen.Beispielpasswort, Fensteradresse(aufgabe), "board");

    public Task<Anmeldeseite> GegebenMiImBrowserAsync(Darstellung darstellung) =>
        ImBrowserAsync(AnmeldenUndAbmelden.Mi, AnmeldenUndAbmelden.PasswortVonMi, Brett, "board", darstellung);
}
