namespace KanbanE.BL.Start;

public sealed class SonderlaufAuswahl(string? stammzertifikatziel, bool istSuperadminNotweg, string[] startargumente)
{
    private readonly string[] _startargumente = [.. startargumente];

    public string? Stammzertifikatziel { get; } = stammzertifikatziel;
    public bool IstSuperadminNotweg { get; } = istSuperadminNotweg;
    public string[] Startargumente => [.. _startargumente];
}
