using System.Threading.Channels;
using KanbanE.BL.Ereignisse;

namespace KanbanE.Web.Strom;

internal sealed class Ereignisverteiler : IEreignisverteiler
{
    private const int MeldungenJeAbo = 32;
    private readonly Dictionary<int, HashSet<Abo>> _abosJeBoard = [];
    private readonly Lock _sperre = new();

    public Abo Abonniere(int boardId)
    {
        lock (_sperre)
        {
            if (!_abosJeBoard.TryGetValue(boardId, out var abos))
            {
                abos = [];
                _abosJeBoard.Add(boardId, abos);
            }

            var abo = new Abo(this, boardId);
            abos.Add(abo);
            return abo;
        }
    }

    public Task MeldenAsync(GeschriebenesEreignis ereignis)
    {
        lock (_sperre)
        {
            if (_abosJeBoard.TryGetValue(ereignis.BoardId, out var abos))
            {
                foreach (var abo in abos)
                {
                    if (!abo.Kanal.Writer.TryWrite(ereignis))
                    {
                        abo.Ueberlauf.Cancel();
                        abos.Remove(abo);
                    }
                }

                EntferneLeereMenge(ereignis.BoardId, abos);
            }
        }

        return Task.CompletedTask;
    }

    private void MeldeAb(Abo abo)
    {
        lock (_sperre)
        {
            if (_abosJeBoard.TryGetValue(abo.BoardId, out var abos))
            {
                abos.Remove(abo);
                EntferneLeereMenge(abo.BoardId, abos);
            }

            abo.Kanal.Writer.TryComplete();
            abo.Ueberlauf.Dispose();
        }
    }

    private void EntferneLeereMenge(int boardId, HashSet<Abo> abos)
    {
        if (abos.Count == 0)
        {
            _abosJeBoard.Remove(boardId);
        }
    }

    internal sealed class Abo(Ereignisverteiler verteiler, int boardId) : IDisposable
    {
        internal int BoardId { get; } = boardId;
        internal CancellationTokenSource Ueberlauf { get; } = new();
        internal Channel<GeschriebenesEreignis> Kanal { get; } = Channel.CreateBounded<GeschriebenesEreignis>(
            new BoundedChannelOptions(MeldungenJeAbo) { SingleReader = true, SingleWriter = true });

        public ChannelReader<GeschriebenesEreignis> Meldungen => Kanal.Reader;
        public CancellationToken IstUebergelaufen => Ueberlauf.Token;

        public void Dispose() => verteiler.MeldeAb(this);
    }
}
