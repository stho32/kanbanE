namespace KanbanE.BL.Zertifikate;

public sealed record AusgegebenesStammzertifikat(string Pfad, string Fingerabdruck, DateTimeOffset Ablauf);
