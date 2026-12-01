namespace KanbanE.BL.Ablage;

internal interface IAblagedateisystem
{
    string LoeseVerweiseAuf(string pfad);
    Ablageort Art(string pfad);
    bool Schreibprobe(string ordner, CancellationToken frist);
}

internal enum Ablageort
{
    Fehlt,
    Datei,
    Ordner
}
