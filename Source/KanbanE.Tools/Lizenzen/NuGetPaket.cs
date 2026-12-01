namespace KanbanE.Tools.Lizenzen;

internal sealed record NuGetPaket(string Name, string Version)
{
    public override string ToString() => $"{Name} {Version}";
}
