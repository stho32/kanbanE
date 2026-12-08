using KanbanE.BL.Ablage;
using KanbanE.BL.Datenzugriff;
using Serilog;

namespace KanbanE.BL.Instanz;

// Der Zustand von Datenbank, Einrichtung und Ablage fuer den anonymen Weg (ADR-0058): eine Pruefung zugleich,
// ihr Ergebnis gilt 2 s, jeder Aufruf wartet hoechstens 3 s. Die Pruefung hat eine eigene Lebensdauer — ein Aufrufer
// wartet nur, er steuert sie nie (Abbruch eines Aufrufers darf das gemeinsame Ergebnis nicht vergiften).
public sealed class Instanzgesundheit
{
    private static readonly TimeSpan Gedaechtnisdauer = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan Frist = TimeSpan.FromSeconds(3);

    private readonly TimeProvider _uhr;
    private readonly IDatenbankpruefung _datenbank;
    private readonly IEinrichtungsstand _einrichtung;
    private readonly IAblagegesundheit _ablage;
    private readonly ILogger _protokoll;
    private readonly Lock _sperre = new();
    private Pruefung? _laufende;
    private Gesundheit? _gemerkt;
    private long _gemerktSeit;
    private int _generation;
    private bool _datenbankWarOk = true;

    public Instanzgesundheit(string datenbank, Einrichtungsstand einrichtung, Ablageordner ablage)
        : this(TimeProvider.System, new SqlDatenbankpruefung(datenbank), einrichtung, ablage, Log.Logger)
    {
    }

    internal Instanzgesundheit(TimeProvider uhr, IDatenbankpruefung datenbank, IEinrichtungsstand einrichtung, IAblagegesundheit ablage, ILogger protokoll)
    {
        _uhr = uhr;
        _datenbank = datenbank;
        _einrichtung = einrichtung;
        _ablage = ablage;
        _protokoll = protokoll;
    }

    public async Task<Gesundheit> LiesAsync(CancellationToken ct)
    {
        var pruefung = HoleGemerktesOderLaufende(out var gemerkt);
        if (gemerkt is not null)
        {
            return gemerkt;
        }

        var verbleibend = Frist - _uhr.GetElapsedTime(pruefung!.Start);
        if (verbleibend > TimeSpan.Zero)
        {
            try
            {
                return await pruefung.Arbeit.WaitAsync(verbleibend, _uhr, ct);
            }
            catch (TimeoutException)
            {
            }
        }

        return pruefung.Arbeit.IsCompletedSuccessfully ? pruefung.Arbeit.Result : pruefung.Zwischenstand(_einrichtung.IstAbschlussGemerkt);
    }

    // Nach einem Schritt der Einrichtung (Superadmin, Ablage festgelegt) gilt das Gemerkte nicht mehr.
    public void Verwerfe()
    {
        lock (_sperre)
        {
            _generation++;
            _gemerkt = null;
        }
    }

    private Pruefung? HoleGemerktesOderLaufende(out Gesundheit? gemerkt)
    {
        lock (_sperre)
        {
            var istGemerktNochGueltig = _gemerkt is not null && _uhr.GetElapsedTime(_gemerktSeit) < Gedaechtnisdauer;
            if (istGemerktNochGueltig)
            {
                gemerkt = _gemerkt;
                return null;
            }

            gemerkt = null;
            if (_laufende is null)
            {
                var pruefung = new Pruefung(_uhr.GetTimestamp(), _generation);
                _laufende = pruefung;
                pruefung.Arbeit = Task.Run(() => PruefeUndMerkeAsync(pruefung), CancellationToken.None);
            }

            return _laufende;
        }
    }

    private async Task<Gesundheit> PruefeUndMerkeAsync(Pruefung pruefung)
    {
        var gesundheit = await PruefeAsync(pruefung);
        lock (_sperre)
        {
            _laufende = null;
            if (pruefung.Generation == _generation)
            {
                _gemerkt = gesundheit;
                _gemerktSeit = _uhr.GetTimestamp();
            }
        }

        return gesundheit;
    }

    private async Task<Gesundheit> PruefeAsync(Pruefung pruefung)
    {
        using var frist = new CancellationTokenSource(Frist, _uhr);
        try
        {
            return await PruefeInnerhalbDerFristAsync(pruefung, frist.Token);
        }
        catch (Exception fehler)
        {
            _protokoll.Debug("instanz.gesundheit ursache={Typ}", fehler.GetType().Name);
            return pruefung.Zwischenstand(_einrichtung.IstAbschlussGemerkt);
        }
    }

    private async Task<Gesundheit> PruefeInnerhalbDerFristAsync(Pruefung pruefung, CancellationToken ct)
    {
        var einrichtungIstGemerkt = _einrichtung.IstAbschlussGemerkt;
        Einrichtungsschritt einrichtung;
        try
        {
            await _datenbank.PruefeAsync(ct);
            pruefung.MerkeDatenbank(Datenbankgesundheit.Ok);
            einrichtung = await _einrichtung.LiesAsync(ct);
        }
        catch (Exception fehler)
        {
            pruefung.MerkeDatenbank(Datenbankgesundheit.Fehler);
            ProtokolliereDatenbankwechsel(Datenbankgesundheit.Fehler, fehler);
            return pruefung.Zwischenstand(einrichtungIstGemerkt);
        }

        ProtokolliereDatenbankwechsel(Datenbankgesundheit.Ok, null);
        pruefung.MerkeEinrichtung(einrichtung);
        var ablage = await LiesAblageAsync(einrichtung, ct);
        pruefung.MerkeAblage(ablage);
        return new Gesundheit(einrichtung, Datenbankgesundheit.Ok, ablage);
    }

    private async Task<Ablagegesundheit> LiesAblageAsync(Einrichtungsschritt einrichtung, CancellationToken ct)
    {
        if (einrichtung != Einrichtungsschritt.Abgeschlossen)
        {
            return Ablagegesundheit.Offen;
        }

        try
        {
            var ablage = await _ablage.GesundheitAsync(ct);
            // Nach dem Abschluss gibt es immer eine Ablage; eine fehlende Zeile ist ein Fehler, nie „offen“.
            return ablage == Ablagegesundheit.Ok ? Ablagegesundheit.Ok : Ablagegesundheit.Fehler;
        }
        catch (Exception fehler)
        {
            _protokoll.Debug("ablage.gesundheit ursache={Typ}", fehler.GetType().Name);
            return Ablagegesundheit.Fehler;
        }
    }

    private void ProtokolliereDatenbankwechsel(Datenbankgesundheit ist, Exception? fehler)
    {
        bool warOk;
        lock (_sperre)
        {
            warOk = _datenbankWarOk;
            _datenbankWarOk = ist == Datenbankgesundheit.Ok;
        }

        var istWeggefallen = warOk && ist == Datenbankgesundheit.Fehler;
        var istWiedergekommen = !warOk && ist == Datenbankgesundheit.Ok;
        if (istWeggefallen)
        {
            _protokoll.Warning("datenbank.nicht-erreichbar ursache={Typ}", fehler!.GetType().Name);
        }
        if (istWiedergekommen)
        {
            _protokoll.Information("datenbank.wieder-erreichbar");
        }
    }

    private sealed class Pruefung(long start, int generation)
    {
        private readonly Lock _sperre = new();
        private Datenbankgesundheit? _datenbank;
        private Einrichtungsschritt? _einrichtung;
        private Ablagegesundheit? _ablage;

        public long Start { get; } = start;

        public int Generation { get; } = generation;

        public Task<Gesundheit> Arbeit { get; set; } = null!;

        public void MerkeDatenbank(Datenbankgesundheit datenbank)
        {
            lock (_sperre)
            {
                _datenbank = datenbank;
            }
        }

        public void MerkeEinrichtung(Einrichtungsschritt einrichtung)
        {
            lock (_sperre)
            {
                _einrichtung = einrichtung;
            }
        }

        public void MerkeAblage(Ablagegesundheit ablage)
        {
            lock (_sperre)
            {
                _ablage = ablage;
            }
        }

        // Was die Pruefung bis jetzt weiss; der Rest gilt als Fehler, die Einrichtung als gemerkt oder unbekannt.
        public Gesundheit Zwischenstand(bool einrichtungIstGemerkt)
        {
            lock (_sperre)
            {
                var einrichtung = _einrichtung ?? (einrichtungIstGemerkt ? Einrichtungsschritt.Abgeschlossen : null);
                return new Gesundheit(einrichtung, _datenbank ?? Datenbankgesundheit.Fehler, _ablage ?? Ablagegesundheit.Fehler);
            }
        }
    }
}
