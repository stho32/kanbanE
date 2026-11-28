using KanbanE.BL.Instanz;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed record Tlsversuch(bool PruefungBestanden, Instanzauskunft? Auskunft, string Grund)
{
    public static Tlsversuch Bestanden(Instanzauskunft auskunft)
    {
        return new Tlsversuch(true, auskunft, "");
    }

    public static Tlsversuch Gescheitert(string grund)
    {
        return new Tlsversuch(false, null, grund);
    }
}
