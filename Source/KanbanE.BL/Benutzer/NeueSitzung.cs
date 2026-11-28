namespace KanbanE.BL.Benutzer;

public sealed record NeueSitzung(string Wert, string IdHash, DateTimeOffset Beginn, DateTimeOffset Leerlaufende, DateTimeOffset Ablauf);
