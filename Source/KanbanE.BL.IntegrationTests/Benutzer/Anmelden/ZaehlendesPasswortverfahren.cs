using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anmelden;

internal sealed class ZaehlendesPasswortverfahren : IPasswortverfahren
{
    private readonly Passwort _echtes = new(new Zufall());
    private readonly List<Passworthash> _gepruefteHashes = [];

    public int AnzahlPruefungen => _gepruefteHashes.Count;

    public int AnzahlGebildeterHashes { get; private set; }

    public IReadOnlyList<Passworthash> GepruefteHashes => _gepruefteHashes.ToArray();

    public bool Stimmt(Passworthash abgelegt, string passwort)
    {
        _gepruefteHashes.Add(abgelegt);
        return _echtes.Stimmt(abgelegt, passwort);
    }

    public Passworthash Hashe(string passwort)
    {
        AnzahlGebildeterHashes++;
        return _echtes.Hashe(passwort);
    }

    public bool BrauchtNeuHash(Passworthash abgelegt)
    {
        return _echtes.BrauchtNeuHash(abgelegt);
    }
}
