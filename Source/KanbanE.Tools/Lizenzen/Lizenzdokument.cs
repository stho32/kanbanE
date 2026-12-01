namespace KanbanE.Tools.Lizenzen;

internal sealed record Lizenzdokument(string Titel, string Text);
internal sealed record Paketangaben(NuGetPaket Paket, string? Urheber, Lizenzdokument Lizenz, Lizenzdokument[] Hinweise);
internal sealed record Laufzeitangaben(NuGetPaket Paket, Lizenzdokument[] Hinweise);
