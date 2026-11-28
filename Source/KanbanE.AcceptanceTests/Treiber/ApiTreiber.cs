using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using KanbanE.BL.Instanz;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed class ApiTreiber
{
    private readonly string? _stammzertifikatPfad;

    private ApiTreiber(string? stammzertifikatPfad)
    {
        _stammzertifikatPfad = stammzertifikatPfad;
    }

    public string? LetzterSchluesselPin { get; private set; }

    public static ApiTreiber MitStammzertifikat(string stammzertifikatPfad)
    {
        return new ApiTreiber(stammzertifikatPfad);
    }

    public static ApiTreiber OhneStammzertifikat()
    {
        return new ApiTreiber(null);
    }

    public async Task<Instanzauskunft> RufeInstanzAsync(string adresse)
    {
        var antwort = await RufeAsync(adresse, "/api/instanz");
        if (antwort.Status != 200)
        {
            throw new InvalidOperationException($"GET /api/instanz antwortete {antwort.Status}.");
        }

        var gelesen = JsonSerializer.Deserialize<Instanzantwort>(antwort.Inhalt, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
        if (gelesen?.Adresse is null || gelesen.Version is null)
        {
            throw new InvalidOperationException("GET /api/instanz lieferte keine Adresse und Version.");
        }

        return new Instanzauskunft(gelesen.Adresse, gelesen.Version);
    }

    public async Task<Apiantwort> RufeAsync(string adresse, string pfad)
    {
        using var client = ErzeugeClient();
        using var antwort = await client.GetAsync($"{adresse}{pfad}");
        var inhalt = await antwort.Content.ReadAsStringAsync();
        return new Apiantwort((int)antwort.StatusCode, inhalt);
    }

    public async Task<Tlsversuch> VersucheInstanzAsync(string adresse)
    {
        try
        {
            var auskunft = await RufeInstanzAsync(adresse);
            return Tlsversuch.Bestanden(auskunft);
        }
        catch (HttpRequestException fehler)
        {
            if (fehler.InnerException is not AuthenticationException tlsFehler)
            {
                throw;
            }

            return Tlsversuch.Gescheitert(tlsFehler.Message);
        }
    }

    private HttpClient ErzeugeClient()
    {
        var handler = new SocketsHttpHandler { PooledConnectionLifetime = TimeSpan.Zero };
        var stammzertifikatPfad = _stammzertifikatPfad;
        if (stammzertifikatPfad is not null)
        {
            var stammzertifikat = X509Certificate2.CreateFromPem(File.ReadAllText(stammzertifikatPfad));
            handler.SslOptions.RemoteCertificateValidationCallback =
                (_, zertifikat, _, fehler) => PruefeGegenStammzertifikat(stammzertifikat, zertifikat, fehler);
        }

        return new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(20) };
    }

    private bool PruefeGegenStammzertifikat(X509Certificate2 stammzertifikat, X509Certificate? zertifikat, SslPolicyErrors fehler)
    {
        if (zertifikat is null)
        {
            return false;
        }

        var serverzertifikat = new X509Certificate2(zertifikat);
        LetzterSchluesselPin = BildeSchluesselPin(serverzertifikat);

        var nameStehtNichtImZertifikat = fehler.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch);
        if (nameStehtNichtImZertifikat)
        {
            return false;
        }

        using var kette = new X509Chain();
        kette.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        kette.ChainPolicy.CustomTrustStore.Add(stammzertifikat);
        kette.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        return kette.Build(serverzertifikat);
    }

    private static string BildeSchluesselPin(X509Certificate2 serverzertifikat)
    {
        var schluesselinfo = serverzertifikat.PublicKey.ExportSubjectPublicKeyInfo();
        return Convert.ToBase64String(SHA256.HashData(schluesselinfo));
    }

    private sealed record Instanzantwort(string? Adresse, string? Version);
}

internal sealed record Apiantwort(int Status, string Inhalt);
