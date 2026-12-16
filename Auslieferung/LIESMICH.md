# kanbanE starten

Jedes Paket ist für genau eine Plattform bestimmt: Windows x64 oder Linux x64.
Unter Linux braucht kanbanE glibc, `libicu` und OpenSSL. Auf beiden Plattformen
braucht es einen erreichbaren SQL Server und einen Datenbankzugang, der die
Migrationen ausführen darf. .NET muss nicht installiert sein.

1. Lade das Paket für dein Betriebssystem und `SHA256SUMS.txt` aus demselben Release.
   Prüfe das Paket vor dem Entpacken. Unter Linux meldet
   `sha256sum -c --ignore-missing SHA256SUMS.txt` für das Paket `OK`. Unter Windows
   vergleiche `Get-FileHash -Algorithm SHA256 <Paketdatei>` mit der zugehörigen Zeile.
2. Entpacke das Paket. Kopiere `kanbanE.beispiel.json` neben die Programmdatei als
   `kanbanE.json`. Ersetze die Platzhalter für SQL Server und Zugang. Setze die
   gewünschte Adresse und einen freien Port. `127.0.0.1` ist nur vom selben
   Rechner erreichbar. Schütze die Konfigurationsdatei vor fremdem Lesezugriff.
3. Richte das Vertrauen ins Zertifikat des SQL Servers ein, **bevor** du kanbanE
   startest. kanbanE verschlüsselt die Verbindung zum SQL Server (`Encrypt=True`)
   und prüft dessen Zertifikat. Der Rechner, auf dem kanbanE läuft, muss diesem
   Zertifikat vertrauen, und der Servername unter `Server=` muss zum Namen im
   Zertifikat passen. Sonst endet der Start mit Exit 5 und der Meldung
   „Datenbank nicht erreichbar“ beim Handshake vor der Anmeldung.
   - Ist das Zertifikat auf diesem Rechner bereits vertraut, zum Beispiel weil
     eine öffentliche oder die Firmen-CA es ausgestellt hat, ist nichts zu tun.
   - Sonst besorge beim Betreiber des SQL Servers das öffentliche Zertifikat des
     SQL Servers (oder seiner CA) als Datei, nie den privaten Schlüssel, und
     richte es auf dem kanbanE-Rechner als vertrauenswürdig ein.
     Unter Linux (Debian, Ubuntu): Datei als `sql-server.crt` nach
     `/usr/local/share/ca-certificates/` kopieren, dann
     `sudo update-ca-certificates`. Unter Fedora und RHEL: nach
     `/etc/pki/ca-trust/source/anchors/` kopieren, dann `sudo update-ca-trust`.
     Ohne Administratorrechte setze vor dem Start `SSL_CERT_FILE` auf die
     PEM-Datei; das gilt dann nur für diesen Start und ersetzt dort die
     Systemzertifikate.
     Unter Windows, PowerShell als Administrator:
     `Import-Certificate -FilePath .\sql-server.cer -CertStoreLocation Cert:\LocalMachine\Root`
   - Das Zertifikat, das ein SQL Server ohne eigene Einrichtung selbst erzeugt,
     trägt den Namen `SSL_Self_Signed_Fallback` und passt zu keinem Servernamen.
     Besser ist ein eigenes Zertifikat auf dem SQL Server; sonst ergänze in
     `datenbank` den Namen: `HostNameInCertificate=SSL_Self_Signed_Fallback`.
   - Schalte die Prüfung nicht ab: `Encrypt=True` bleibt in `datenbank` stehen,
     und `TrustServerCertificate=True` gehört dort nicht hinein.
4. Starte kanbanE **von Hand** im Terminal: unter Linux mit `./kanbanE`, unter
   Windows mit `.\kanbanE.exe`. kanbanE ist **kein Dienst** und öffnet keinen
   Browser. Windows-SmartScreen kann vor dem unsignierten Programm warnen.
   Wenn der Entpackordner im temporären Verzeichnis gesperrt ist, setze vor dem
   Start `DOTNET_BUNDLE_EXTRACT_BASE_DIR` auf einen eigenen beschreibbaren Ordner.
5. Beim ersten Start entstehen die Zertifikate neben der Konfiguration. Vertraue
   auf den vorgesehenen Clients dem Stammzertifikat `zertifikate/ca.pem` aus
   dieser Instanz. Gib niemals den zugehörigen privaten Schlüssel weiter.
   Öffne die in der Startzeile genannte HTTPS-Adresse und richte den Superadmin
   ein. `GET /api/instanz` nennt die Version des laufenden Programms.

## Grenzen gegen Überlastung (optional)

Drei Einstellungen begrenzen, wie stark ein einzelner API-Key die Instanz belasten
kann. Sie stehen in `kanbanE.json` (oder als Umgebungsvariable `KANBANE_<name>` bzw.
Befehlszeile `--<name>=<wert>`) und wirken nur nach einem Neustart. Ohne Angabe
gelten die Standardwerte; der Start nennt die geltenden Werte in der Zeile
`flut.grenzen`.

| Einstellung | Standard | Bereich | Bedeutung |
|---|---|---|---|
| `key-anfragen-je-sekunde` | 20 | 1–1000 | Anfragen je Key in einer gleitenden Sekunde |
| `benutzer-stroeme` | 10 | 1–100 | offene Ereignisströme je Benutzer, Sitzung und Keys zusammen |
| `benutzer-key-stroeme` | 7 | 1–100 | davon höchstens so viele über Keys; die übrigen bleiben der Sitzung |

`benutzer-key-stroeme` darf `benutzer-stroeme` nicht übersteigen. Eine ungültige Zahl
(null, Text, Kommazahl, außerhalb des Bereichs) oder die verletzte Kopplung beendet den
Start mit Exit 2 und nennt den Schlüssel. Wird die Grenze überschritten, antwortet
kanbanE mit `503` und `Retry-After`: `anfrage.zu-viele` (Takt) bzw. `strom.zu-viele`
(Ströme); der Client wartet und versucht es erneut.
