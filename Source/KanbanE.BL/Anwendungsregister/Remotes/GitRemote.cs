namespace KanbanE.BL.Anwendungsregister.Remotes;

// Die Leseform eines Remotes für jeden Angemeldeten, auch für einen Key: genau diese vier Felder, keine Ids, keine Zeitstempel (Angriffsmatrix I0202 L1).
public sealed record GitRemote(string Kuerzel, string Name, string Basis, int Anwendungen = 0);

// Geschrieben wird ein Remote ohne die Zahl der Anwendungen: sie ist keine Eingabe, sondern wird beim Lesen gezählt.
public sealed record GitRemoteeingabe(string Kuerzel, string Name, string Basis);

public enum Remoteausgang { Erfolg, Unbekannt, KuerzelVergeben, NameVergeben, ZuViele, Verwendet }

internal sealed record Remoteentfernausgang(Remoteausgang Ausgang, int Anwendungen);

internal sealed record Gesperrterremote(int Id, string Name, string Basis);
