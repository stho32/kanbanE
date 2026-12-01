namespace KanbanE.BL.Zertifikate;

public sealed record SichergestellteZertifikate(
    Serverzertifikat Server, Ausstellart Ausgestellt, string Grund,
    DateTimeOffset? AlterServerablauf, DateTimeOffset Serverablauf, DateTimeOffset CaAblauf, int SanAnzahl);
