namespace KanbanE.Tools.Lizenzen;

internal static class Lizenztext
{
    public static string Standarddatei(NuGetPaket paket, string ausdruck) => ausdruck switch
    {
        "MIT" => "MIT.txt",
        "Apache-2.0" => "Apache-2.0.txt",
        _ => throw new InvalidDataException($"NuGet-Paket {paket}: unbekannter Lizenzausdruck [{ausdruck}].")
    };
}
