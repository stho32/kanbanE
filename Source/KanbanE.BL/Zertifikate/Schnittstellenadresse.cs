using System.Net;

namespace KanbanE.BL.Zertifikate;

public sealed record Schnittstellenadresse(IPAddress Adresse, bool IstAufwaerts);
