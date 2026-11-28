namespace KanbanE.BL.Zertifikate;

public sealed class Schnittstellenadressen
{
    private readonly Schnittstellenadresse[] _adressen;

    public Schnittstellenadressen(IEnumerable<Schnittstellenadresse> adressen)
    {
        _adressen = adressen.ToArray();
    }

    public bool Enthaelt(Schnittstellenadresse adresse)
    {
        return _adressen.Contains(adresse);
    }

    public IEnumerator<Schnittstellenadresse> GetEnumerator()
    {
        return ((IEnumerable<Schnittstellenadresse>)_adressen).GetEnumerator();
    }

    public override string ToString()
    {
        return string.Join(", ", _adressen.Select(Beschreibe));
    }

    private static string Beschreibe(Schnittstellenadresse adresse)
    {
        if (adresse.IstAufwaerts)
        {
            return $"{adresse.Adresse} (aufwärts)";
        }

        return $"{adresse.Adresse} (abwärts)";
    }
}
