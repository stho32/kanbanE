using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anmelden;

internal class ZaehlendesPasswortverfahren : IPasswortverfahren
{
    private readonly Passwort _echtes = new(new Zufall());
    private readonly List<Passworthash> _gepruefteHashes = [];
    private readonly Lock _sperre = new();
    private int _gebildeteHashes;

    public int AnzahlPruefungen
    {
        get
        {
            lock (_sperre)
            {
                return _gepruefteHashes.Count;
            }
        }
    }

    public int AnzahlGebildeterHashes => Volatile.Read(ref _gebildeteHashes);

    public IReadOnlyList<Passworthash> GepruefteHashes
    {
        get
        {
            lock (_sperre)
            {
                return _gepruefteHashes.ToArray();
            }
        }
    }

    public bool Stimmt(Passworthash abgelegt, string passwort)
    {
        lock (_sperre)
        {
            _gepruefteHashes.Add(abgelegt);
        }

        BeiPruefung();
        return _echtes.Stimmt(abgelegt, passwort);
    }

    public Passworthash Hashe(string passwort)
    {
        Interlocked.Increment(ref _gebildeteHashes);
        return _echtes.Hashe(passwort);
    }

    public bool BrauchtNeuHash(Passworthash abgelegt)
    {
        return _echtes.BrauchtNeuHash(abgelegt);
    }

    protected virtual void BeiPruefung()
    {
    }
}
