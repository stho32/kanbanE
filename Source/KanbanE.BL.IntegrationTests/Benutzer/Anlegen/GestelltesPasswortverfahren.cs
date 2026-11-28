using KanbanE.BL.Benutzer;
using KanbanE.BL.Benutzer.Anmelden;

namespace KanbanE.BL.IntegrationTests.Benutzer.Anlegen;

internal sealed class GestelltesPasswortverfahren : IPasswortverfahren
{
    public static readonly Passworthash FesterHash = new("pbkdf2-sha512$210000$AAECAwQFBgcICQoLDA0ODw==$fGDizGe6ksBQj53v3gtdatSURn6m6vw5vHlxRe6Uq40=");

    private int _anzahlHashes;

    public int AnzahlHashes => _anzahlHashes;

    public Passworthash Hashe(string passwort)
    {
        Interlocked.Increment(ref _anzahlHashes);
        return FesterHash;
    }

    public bool Stimmt(Passworthash abgelegt, string passwort)
    {
        throw new NotSupportedException("Das Anlegen prüft kein Passwort.");
    }

    public bool BrauchtNeuHash(Passworthash abgelegt)
    {
        throw new NotSupportedException("Das Anlegen prüft keine Runden.");
    }
}
