# Angriffsmatrix I0202 — Git-Remotes und Klon-Adresse (I0202–I0205): Adressen, die Agenten ungesehen in `git clone` einsetzen; Pflege nur Superadmin mit Sitzung, Lesen auch mit Key; Gebrauchsschutz und Wettläufe; Protokoll ohne Adressen; Senken in der Maske

**Karte**: #203 (I0202 B0653–B0657, I0203 B0658–B0665, I0204 B0666–B0669, I0205 B0670–B0673) · **Anforderungen**: [R00056](../../Anforderungen/R00056-git-remotes-der-instanz-pflegen.md), [R00057](../../Anforderungen/R00057-anwendungen-git-remotes-zuordnen-klon-adresse-lesen.md), [R00058](../../Anforderungen/R00058-git-remotes-und-zuordnungen-in-den-einstellungen-pflegen.md) · **Grundlage**: [ADR-0050](../ADRs/0050-git-remotes-register-mit-id-zuordnungen-je-anwendung-klon-adresse-aus-basis-und-pfad-beim-lesen-keine-zugangsdaten-lesen-mit-key.md) (Entscheidung 4-A Grammatik, „Erprobt“ 38 + 17 + 3 Fälle, Fragen 1–5), Übergabe des architekt (Kandidaten 1–10), Bericht `203-planer-1`, Angriffsmatrix-I0108 (auf `karte/108`: Ausweis, Herkunft, Methode, Körper, Kollation, 547 beim Entfernen der Anwendung — hier nur, was die Remotes hinzufügen)
**Stand**: `karte/203` @ `bd12854` (vor dem Bau; Code = `main` 4408caf) · **Verfasst**: security-reviewer, Lauf 203-security-reviewer-1, 2026-12-03
**Zweck**: Abnahme für den Bau. Jede **Muss**-Zeile baut der entwickler als Test zuerst (jede einmal rot); „je Variante“ heißt: die Aufzählung ist **ein** Tabellentest (Allquantor). **Sollte** hält nichts auf. Muss ist, was eine Zugriffsgrenze umgeht, eine ausgelieferte Adresse in einer fremden Befehlszeile anders wirken lässt als gemeint (Option, Transport, Helfer, Zeilenumbruch), ein Geheimnis an einen Key oder ins Protokoll bringt, eine abzuweisende Eingabe in einen 500 laufen lässt, eine Zuordnung still an den falschen Remote hängt oder verwaisen lässt, oder ein Kriterium von R00056–R00058 wörtlich verletzt. **heute** steht nur, wo der Bestand etwas zeigt (geprobt bzw. am Code); sonst ist die Zeile neu und heute rot, weil der Weg fehlt.

## Schutzziel

1. **Eine ausgelieferte Adresse hat genau eine Lesart** in `git clone -- <adresse>` und auch ohne `--`: Schema `ssh://` oder `https://` (nur Kleinbuchstaben) oder `benutzer@host:`; nie ein anderer Transport, nie ein Remote-Helfer (`<x>::`, `<Schema>://` → `git-remote-<x>`), nie ein Wert oder Segment mit führendem `-`, kein Leerraum, kein Steuerzeichen, kein Zeilenumbruch — auch nicht am Ende.
2. **Keine Zugangsdaten im Register**: Userinfo bei `https://` (jede Schreibweise des Schemas) und `…:…@` vor dem ersten `/` werden mit `remote.basis-zugangsdaten` abgewiesen, bevor etwas gespeichert ist; kein Lese-, Fehler- oder Protokollweg gibt einen abgewiesenen oder gespeicherten Wert aus, der nicht zur Leseform gehört.
3. **Pflegen nur Superadmin mit Sitzung und eigener Herkunft** — ein Key (auch der des Superadmin), `mi`, Passwortpflicht, fremde Herkunft: 401/403 vor Körper und Datenbank. **Lesen** mit Sitzung oder Key für jeden Angemeldeten, mit fester Feldliste (keine Ids, keine Benutzer-Ids, keine Zeitstempel, Notiz nach E1).
4. **Verweise per Id, keine Verwaisung, kein 500**: Remote in Gebrauch bleibt (409 mit Zahl), Anwendung nimmt ihre Zuordnungen mit, höchstens eine Klonquelle — auch im Wettlauf; jede zulässige oder abzuweisende Eingabe endet nie in 2601/2627/2628/547 → 500.
5. **Kürzel binär und ohne Auffüllung**: `gitnas `, `GITNAS`, `gitnas\0` treffen nie `gitnas` (SQL vergleicht `VARCHAR` mit Leerzeichen-Auffüllung — geprobt).
6. **Inhalt bleibt aus dem Protokoll**: Name, Basis, Pfad nur als Länge; Zeilen nennen Kürzel, Anzahl, Code.
7. **Fremder Text ist Text** in der Maske: Name, Basis, Pfad, Vorschau, Klon-Adresse nur über `textContent`; nie `href`, `src`, Markup; „Kopieren“ ist keine Navigation. **Keine Verbindung**: kanbanE löst keinen Namen auf und öffnet keinen Socket zu einer Basis.

## Akteure, Testwelt, Linien

| Kürzel | Wer / was |
|---|---|
| A0 | ohne Ausweis |
| SA | Superadmin mit Sitzung (Kontrolle) · **KS** API-Key des Superadmin · **K** API-Key von `mi` · **KW** widerrufener Key |
| MI | `mi` mit Sitzung, ohne Superadmin-Recht · **PW** Benutzer mit Passwortpflicht · **X** fremde Herkunft (`Origin: https://boese.example`) |
| Remotes | `github` = `git@github.com:organisation/`, `gitnas` = `ssh://gitnas/srv/git/`, `leer` ohne Zuordnung |
| Anwendungen | `kd` mit `gitnas` + `kanbanD.git` (klonen von) und `github` + `kanbanD.git`; `gw` ohne Zuordnung; `zz` nicht registriert |
| Marken | `MarkeBasis203` (als Segment einer gültigen und einer abgewiesenen Basis), `MarkePfad203` (als Pfad), Name `<img src=x onerror="window.__x=1">` |

**L1** Unit (`Remotebasis`, `Remotepfad`, `Zuordnungsliste`, `Klonadresse`), Integration gegen SQL Server mit Haken zwischen Schritten und Abfragezähler. **L2** echtes Programm über den API-Treiber, rohe Pfade über eigene Verbindung, wo der Client normalisiert. **B** Browser headless gegen die echte Instanz mit `page.on('request')`-Zähler und verzögertem Server. **G** `git ls-remote -- <klonAdresse>` mit `GIT_SSH`-Attrappe, eigenem `HOME`, `GIT_CONFIG_NOSYSTEM=1`, ohne Netz (nur in der Probe, nie im Produktcode). **L3** Proxy: nicht abgedeckt (keiner im Projekt).

## Bestand, auf dem die Matrix steht (geprobt bzw. am Code)

- **git 2.48.1 legt aus** (geprobt 2026-12-03, `GIT_SSH`-Attrappe, keine Verbindung): `ssh://gitnas/srv/git/kanbanD.git` → ssh `[gitnas] [git-upload-pack '/srv/git/kanbanD.git']`; `git@github.com:organisation/kanbanD.git` → `[git@github.com] […'organisation/kanbanD.git']`. **`SSH://…` und `Ssh://…` rufen den Remote-Helfer `git-remote-SSH` bzw. `git-remote-Ssh` auf** (`remote helper 'SSH' aborted session`) — ein Schema, das nicht genau `ssh`/`https` ist, ist ein Programmname. Ein **abschließender Zeilenumbruch** geht unverändert in den entfernten Befehl (`git-upload-pack '/srv/git/kanbanD.git\n'`). `ssh://[..]/x.git` und `ssh://[:::::]/x.git` gehen als Host `..` bzw. `:::::` an ssh. `ghp_abc@github.com:o/r.git` → Benutzer `ghp_abc` an ssh. `ext::sh -c …` → `transport 'ext' not allowed` (Standard von git, beim Agenten nicht zugesichert). Port `00022` → `-p 00022`.
- **Referenz-Grammatik des architekt** (`adressprobe.py`, 2026-12-03 mit 60 Basis- und 23 Pfad-Varianten nachgefahren): fängt Zeilenumbruch, Steuerzeichen, Homoglyphen (`ｇitnas`, kyrillisches `і`), Shell-Zeichen (`$(id)`, `` ` ``, `;`, `|`, `&`, `*`, `'`), `%2e%2e`, `git+ssh://`, `ssh+git://`, `transport::`, führendes `-` in Benutzer, Host und Segment. **Lücken**: `HTTPS://tok@github.com/o/` → `remote.basis-ungueltig` statt `-zugangsdaten` (Zugangsdaten-Regel prüft `https://` nur klein); `ssh://[..]/` und `ssh://[:::::]/` gültig; Token als Benutzer (`ssh://ghp_…@`, `ghp_…@github.com:`) gültig. Python-`\Z` ist .NET-`\z` — **.NET-`\Z` und `$` lassen einen abschließenden `\n` zu**.
- **SQL Server 2025** (geprobt 2026-12-03, Wegwerf-DB `srev203_probe`, danach entfernt; nie `kanbanE_Demo`), Tabellen nach ADR-0050: zweite Zeile mit `KlonenVon = 1` → **2601** am Index `UX_AnwendungRemote_Klon` (dieselbe Nummer wie „Name vergeben“); `DELETE GitRemote` in Gebrauch → **547**; `DELETE Anwendung` mit Zuordnung → **547**; Basis mit 511 Zeichen → **2628, die Meldung enthält den Wert** (`Truncated value: 'ssh://gitnas/MarkeBasis…'`); `N'ssh://gitnäs/' + U+202E` in `VARCHAR BIN2` → still gespeichert als `ssh://gitnäs/?x/` (die Datenbank schützt nicht); `WHERE Kuerzel = 'gitnas  '` → **1 Treffer** (Auffüllung trotz BIN2).
- **Code heute**: `GET /api/anwendungen` ohne `.AuchMitKey()` → Key 403 `anmeldung.sitzung-erforderlich` (`Anwendungsendpunkt.cs:24`, `Anmeldepflicht.cs:44`); ein Weg ohne Markierung ist für Keys gesperrt (`Keyfreigabe.cs`) — der Schutz der Schreibwege gegen **KS** ist allein diese fehlende Markierung, `Instanzrecht` lässt KS durch. `Repositorytext` prüft nur Länge, Rand-Leerraum, Steuerzeichen — `https://user:pass@host/` wird heute angenommen und jedem Sitzungsnutzer ausgeliefert (E1). `Jsonanfrage`: 16 KiB vor dem Puffern, 415 ohne JSON, Feldzahl-Prüfung fängt doppelte Schlüssel **nur auf oberster Ebene** (`Anwendungsendpunkt.cs:139`). `Abweisen` protokolliert nur den Grund; `Fehlerprotokoll.cs:30` schreibt bei 500 nur Ausnahmeart und SQL-Nummer (die 2628-Meldung käme nicht ins Protokoll, der 500 schon). `Pfadfeld.Standard` schreibt Pfade unter `/api/anwendungen` und `/api/git-remotes` roh (bis 200 Zeichen). `StatusFuer` wirft für unbekannte Codes → 500. `Herkunftsregel` lässt `GET/HEAD/OPTIONS` immer durch. `AnwendungRepository.EntfernenAsync` ist ein einzelnes `DELETE` ohne Transaktion.

## Kontrollpaar (zuerst grün)

| # | Variante | Akteur | Aufruf | erwartet | Linie |
|---|---|---|---|---|---|
| K1 | Anlegen, lesen (R00056 K1) | SA, K | `POST /api/git-remotes` `gitnas`, `github`; `GET /api/git-remotes` mit K | 201, 201; 200 `github`, `gitnas` mit Name, Basis, `anwendungen` | L2 |
| K2 | Abnahme-Probe der Karte (R00057 K1) | SA, K | `PUT /api/anwendungen/kd/remotes`; `GET /api/anwendungen`, `GET /api/anwendungen/kd` mit K | 200; `klonAdresse` `ssh://gitnas/srv/git/kanbanD.git`, Zuordnungen `github`, `gitnas` | L2 |
| K3 | Die Adresse wirkt wie gemeint | — | `git ls-remote -- <klonAdresse>` je Zuordnung von K2 | Attrappe sieht genau Host `gitnas` + `/srv/git/kanbanD.git` bzw. `git@github.com` + `organisation/kanbanD.git`; kein Helfer, kein `-p` | G |
| K4 | Gültige Grenzfälle (ADR „Erprobt“) | SA | Basis mit genau 500 Zeichen, `git@github.com:`, `ssh://git@gitnas:2222/srv/git/`, `ssh://[fe80::1]/git/`; Pfad mit genau 200 Zeichen, `~stefan/repo.git` | 201/200 | L1, L2 |

Jede Abweisungszeile prüft zusätzlich **Zustand unverändert** (Zeilen und `GeaendertAm` in `GitRemote`, `AnwendungRemote`, `Anwendung`), **keine Protokollzeile mit Marke** und **0 Verbindungen** am lauschenden Socket.

## G — Grammatik der Basis (B0653, L1 Tabelle + je Klasse eine Zeile L2)

| # | Klasse | Varianten (je eine Tabellenzeile) | erwartet | heute | M/S |
|---|---|---|---|---|---|
| G1 | Zugangsdaten, jede Schreibweise | `https://user:pass@github.com/o/`, `https://ghp_token@github.com/o/`, `https://@github.com/o/`, `https://github.com:@x/o/`, `ssh://git:geheim@gitnas/srv/`, `git:geheim@github.com:o/`, `https://user%3Apass@…`, `https://user%40x@…`, **`HTTPS://tok@github.com/o/`, `Https://u:p@github.com/o/`** | 400 `remote.basis-zugangsdaten`, nichts gespeichert, Wert in keiner Antwort | Referenz: `HTTPS://tok@` → falscher Code | Muss |
| G2 | Fremder Transport, Remote-Helfer | `http://`, `git://`, `file:///srv/`, `file://gitnas/srv/`, `ext::sh -c x`, `fd::3`, `ssh::gitnas/`, `transport::ssh://gitnas/`, `git+ssh://gitnas/srv/`, `ssh+git://gitnas/srv/`, **`SSH://gitnas/srv/`, `Ssh://…`, `HTTPS://github.com/o/`**, `ftp://`, `rsync://` | 400 `remote.basis-ungueltig` — das Schema wird **ohne** Groß/Klein-Toleranz verglichen (geprobt: `SSH://` startet `git-remote-SSH`) | — | Muss |
| G3 | Option-Injektion | `ssh://-oProxyCommand=touch/`, `ssh://git@-oProxyCommand=x/`, `ssh://-gitnas/`, `-oProxyCommand=x@gitnas:o/`, `git@-oProxyCommand=x:`, `git@gitnas:-u/`, `git@gitnas:--upload-pack=x/`, `ssh://gitnas/--upload-pack=touch/`, `ssh://gitnas/srv/-/`, `-u…`, `--…` | 400 `remote.basis-ungueltig`; kein Wert beginnt mit `-`, kein Benutzer, Host-Label oder Segment beginnt mit `-` | — | Muss |
| G4 | Steuerzeichen, Leerraum, Zeilenende | `ssh://gitnas/srv/git/\n`, `…/\r\n`, `…/\r`, `\u0000` in Host und Segment, `\t`, Rand- und Binnenleerraum, U+00A0, U+2028, U+200B, U+202E; dieselben Zeichen als JSON-Escape `\u000a` gesendet | 400 `remote.basis-ungueltig`; die .NET-Regex ist mit `\A…\z` verankert (nicht `\Z`, nicht `$`) — Mutant M2 | — | Muss |
| G5 | Nicht-ASCII, Homoglyphen, Ziffern | `ssh://gitnäs/`, `ssh://ｇitnas/`, `ssh://gіtnas/` (kyrillisch), `ssh://gitnas:２２/`, `ssh://gitnas:٢٢/` (arabisch-indische Ziffern), `ssh://gitnas/K/` mit U+212A (Kelvin) | 400 `remote.basis-ungueltig`; ASCII-Prüfung **vor** der Form, Klassen `[0-9]`/`[A-Za-z]` ohne `IgnoreCase`, kein `\d`/`\w` (Mutant M4) | — | Muss |
| G6 | Pfad-Mehrdeutigkeit in der Basis | `ssh://gitnas/srv/../etc/`, `…/./`, `ssh://gitnas//srv/`, `…/%2e%2e/`, `…/%2F/`, `…/srv\x/`, `…/?x=1/`, `…/#a/`, `'`, `"`, `$(id)`, `` `id` ``, `;`, Senkrechtstrich, `&`, `*`, fehlender End-`/` | 400 `remote.basis-ungueltig` | — | Muss |
| G7 | Host, Port, scp-Form | Port `0`, `65536`, `99999`, `:` ohne Zahl; `gitnas.` (Punkt am Ende); Label mit 64 Zeichen; `gitnas:srv/` ohne Benutzer; `c:/repos/`; `/srv/git/`; `git@github.com::`; `git@github.com:/abs/`; `git@github.com:o//`; `git@[::1]:o/` | 400 `remote.basis-ungueltig` | — | Muss |
| G8 | Länge | 1, 500 gültig (K4); 0, 501, 504, 16 000 Zeichen | 400 `remote.basis-ungueltig` **im Code**, nie 2628 → 500 (geprobt: 2628 trägt den Wert in der Meldung) | — | Muss |
| G9 | IPv6 nur als Adresse | `ssh://[..]/`, `ssh://[:::::]/`, `ssh://[1.2.3.4]/`, `ssh://[fe80::1%25eth0]/` | 400 `remote.basis-ungueltig` (z. B. `IPAddress.TryParse` + `InterNetworkV6`, ohne Zone) | Referenz: die ersten zwei gültig | Sollte |
| G10 | Token als Benutzer | `ssh://ghp_abc@github.com/o/`, `ghp_abc@github.com:o/`, `glpat-abc@gitlab.com:o/`, `github_pat_…@…` | nach E2 | Referenz: gültig | Sollte |

## P — Pfad und Zusammensetzung (B0658, L1 Tabelle, L2 je Klasse)

| # | Klasse | Varianten | erwartet | M/S |
|---|---|---|---|---|
| P1 | Option, Traversal, absolut | `-u`, `--upload-pack=x`, `-oProxyCommand=x`, `a/-x`, `..`, `../etc/passwd`, `a/../b`, `a/./b`, `.hidden`, `/x`, `a//b`, `a/b/`, `~root/.ssh` | 400 `anwendung.pfad-ungueltig`, `kd` behält beide Zuordnungen | Muss |
| P2 | Steuerzeichen, Zeilenende, Nicht-ASCII | `kanbanD.git\n`, `x.git\r`, `a\u0000b`, `a\tb`, `a b`, `känban`, `ａ`, U+202E, JSON-Escape-Formen | 400 `anwendung.pfad-ungueltig` (`\A…\z`) | Muss |
| P3 | Trenner und Shell | `a:b`, `a?b`, `a#b`, `a\b`, `%2e%2e/x`, `$(id)`, `a;b`, `` `id` ``, `a'b` | 400 `anwendung.pfad-ungueltig` | Muss |
| P4 | Länge | 200 gültig (K4); 0, 201, 16 000 | 400 im Code, nie 2628 → 500 | Muss |
| P5 | Zusammensetzung byte-genau | je gültige Basis aus G/K4 × `kanbanD.git`, `o/r.git`, `~stefan/repo.git` | `klonAdresse == basis + pfad` (ordinal), keine Normalisierung (kein `Uri`, kein `Path.Combine`, kein Trim); das Ergebnis besteht die Grammatik als Adresse; `git ls-remote --` (G) sieht Host und Pfad wie K3 und nie einen Helfer, nie `-` am Anfang eines Arguments | Muss |
| P6 | Basis-Änderung wirkt beim Lesen | `gitnas` → `ssh://gitnas2/git/` | nächster `GET` (Liste und Einzelabruf) liefert die neue Adresse für **jede** Zuordnung; geschrieben genau 1 Zeile (`GitRemote`), 0 in `AnwendungRemote` | Muss |

## A — Recht, Ausweis, Herkunft (B0656, B0664, B0665; Abtastung aus der Routentabelle)

| # | Variante | Akteur | Aufruf | erwartet | heute | M/S |
|---|---|---|---|---|---|---|
| A1 | Schreiben mit Key | KS, K | `POST /api/git-remotes`, `PUT`/`DELETE /api/git-remotes/gitnas`, `PUT /api/anwendungen/kd/remotes` — Liste **aller** schreibenden Wege unter beiden Präfixen aus `ApiWege` | 403 `anmeldung.sitzung-erforderlich`, Körper ungelesen, nichts geändert; **mit KS** (der Superadmin-Key wäre an `Instanzrecht` vorbei — Mutant M7) | Code: ohne Markierung 403 | Muss |
| A2 | Schreiben ohne Recht | MI | wie A1 | 403 `recht.fehlt` vor Körper und Regeln (ein 1-MiB-Körper → 403, nicht 413) | — | Muss |
| A3 | Ohne Ausweis, widerrufen, Passwortpflicht | A0, KW, PW | jeder Weg unter `/api/git-remotes`, `/api/anwendungen` inkl. GET | 401 `anmeldung.erforderlich` / 401 / 403 `passwort.wechsel-erforderlich` (kein `.AuchBeiPasswortpflicht()`) | Code: für bestehende Wege so | Muss |
| A4 | Lesen mit Key | K, KS | `GET /api/git-remotes`, `GET /api/anwendungen`, `GET /api/anwendungen/kd` | 200; jedes `GET` aus `ApiWege` beider Präfixe | `GET /api/anwendungen` mit K: **403** (am Code) | Muss |
| A5 | Fremde Herkunft | X | Sitzung SA + `Origin: https://boese.example`, `Origin: null`, `Sec-Fetch-Site: cross-site` ohne `Origin`, an jedem schreibenden Weg | 403 `herkunft.unzulaessig`, nichts geändert | Regression (global) | Muss |
| A6 | Methode | SA | `GET`/`HEAD` an `…/remotes`; `POST` mit `X-HTTP-Method-Override: PUT`/`DELETE`; `?_method=DELETE` | 405/404, **kein `GET` schreibt** (Herkunftsprüfung lässt `GET` durch) | — | Muss |
| A7 | Kürzel im Pfad | SA | `PUT`/`DELETE /api/git-remotes/{GITNAS, gitnas%20, gitnas%00, gitnas%0A, gitnas%2Fx}`, `GET`/`PUT /api/anwendungen/{KD, kd%20}/…`; Kontrolle `git%6Eas` | 400 `remote.kuerzel-ungueltig` bzw. `anwendung.kuerzel-ungueltig` **vor** der Datenbank, `gitnas` und `kd` unverändert (geprobt: `= 'gitnas  '` trifft `gitnas`); Kontrolle: `git%6Eas` ist nach der Dekodierung durch Kestrel `gitnas` und wirkt auf `gitnas` | — | Muss |
| A8 | Massenzuweisung | SA | `POST`/`PUT /api/git-remotes` mit `id`, `anwendungen`, `geaendertVon`, `geaendertAm`; Zuordnung mit `remoteId`, `adresse`, `anwendungId` | 400 `anfrage.ungueltig`, nichts gespeichert | — | Muss |

## L — Was ein Key sieht (B0660, B0664)

| # | Variante | erwartet | M/S |
|---|---|---|---|
| L1 | Feldliste `GET /api/git-remotes` | je Remote genau `kuerzel`, `name`, `basis`, `anwendungen` — kein `id`, `geaendertAm`, `geaendertVonBenutzerId` (Vergleich der Schlüsselmenge, nicht „enthält“) | Muss |
| L2 | Feldliste `GET /api/anwendungen`, `/{kuerzel}` | je Anwendung genau `kuerzel`, `name`, `repository` (nach E1), `klonAdresse`, `remotes`; je Zuordnung genau `remote`, `pfad`, `adresse`, `klonenVon` — keine Ids | Muss |
| L3 | Notiz (Repository-Text) an Keys | nach E1: mit K/KS fehlt `repository`; mit Sitzung unverändert. Probe: `kd.repository = "https://user:MarkeNotiz203@host/x"` (heute zulässig), `GET` mit K → Marke nicht im Körper; mit SA-Sitzung → vorhanden (Positivkontrolle) | Muss nach E1 |
| L4 | Gleiche Sicht für jeden Key | K (mi) und KS sehen byte-gleiche Körper (Register ist bewusst instanzweit, ADR-0040) | Muss |
| L5 | Unbekannt vs. ungültig | `GET /api/anwendungen/zz` → 404 `anwendung.unbekannt`; `/KD` → 400; mit K und SA gleich | Muss |
| L6 | Zwischenspeicher | Lesen mit `Cache-Control: no-cache` (bzw. `no-store`), `Vary: Cookie`; bei K kein `public` | Sollte |

## W — Wettläufe und Integrität (B0654, B0659, B0661, B0663; deterministisch mit Haken, je 20 Wiederholungen, Positivkontrolle ohne Haken)

| # | Variante | Haken | erwartet | M/S |
|---|---|---|---|---|
| W1 | Remote entfernen ↔ Zuordnen an diesen Remote (R00057 K5) | nach dem Zählen im Entfernen | entweder 409 `remote.verwendet` mit Zahl ≥ 1 **oder** 204 und das Zuordnen 400 `anwendung.remote-unbekannt`; nie 500, nie `AnwendungRemote` ohne Remote; 547 → 409 mit neu gelesener Zahl (Mutant M10) | Muss |
| W2 | Remote-Kürzel ändern ↔ Zuordnen mit altem Kürzel (R00057 K4) | nach dem Auflösen Kürzel → Id | 400 `anwendung.remote-unbekannt` **oder** Zuordnung an genau den Remote, dessen Kürzel beim Auflösen galt — nie an einen anderen Remote; danach `gitnas` → `github` umbenannt: nie Zuordnung an den neuen `github` | Muss |
| W3 | Zwei `PUT …/kd/remotes` gleichzeitig mit verschiedener Klonquelle | zwischen `DELETE` und `INSERT` der Liste | Endzustand ist **genau eine** der beiden Listen, genau eine Klonquelle; die zweite Anfrage 200 (letzter gewinnt) — nie 500 durch 2601 am gefilterten Index, nie Mischung aus beiden Listen | Muss |
| W4 | 2601 unterscheiden | direkt zwei `KlonenVon = 1` | ein 2601 an `UX_AnwendungRemote_Klon` wird nie `remote.name-vergeben`/`anwendung.name-vergeben` (Abbildung nach Indexname, geprobt: gleiche Nummer) | Muss |
| W5 | Anwendung entfernen mit Zuordnungen (R00057 K6) | — und mit Haken zwischen „Zuordnungen löschen“ und „Anwendung löschen“ gegen ein gleichzeitiges `PUT …/remotes` | 204, Zuordnungen weg, Remotes bleiben; im Wettlauf 204 + 404 **oder** 200 + später 204, nie 547 → 500 (geprobt: 547); mit Herkunft (nach #108) 409 `anwendung.verwendet`, Zuordnungen bleiben | Muss |
| W6 | Zwei Anlegungen bis zur Obergrenze | zwischen Zählen und Einfügen | genau 20 Remotes, die 21. → 409 `remote.zu-viele`; gleiches Kürzel → 409 `remote.kuerzel-vergeben`; nie 2627 → 500 | Muss |
| W7 | Kürzel ändern auf vergebenes | — | `PUT /api/git-remotes/gitnas {kuerzel:"github"}` → 409 `remote.kuerzel-vergeben`, beide unverändert | Muss |
| W8 | „wirkt auf N“ veraltet | Zuordnung in zweitem Tab zwischen Laden und Speichern der Basis | Sollte: Hinweis aus frischer Zahl beim Öffnen des Dialogs; Protokollzeile `remote.geaendert` nennt die tatsächliche Zahl `anwendungen=N` beim Speichern | Sollte |

## B — Körper und Form (B0656, B0664)

| # | Variante | erwartet | M/S |
|---|---|---|---|
| B1 | Größe | je Schreibweg `Content-Length: 16385` (10 Byte gesendet) → 413 ohne Lesen; chunked 1 MiB → 413, gelesen ≤ 16 385 Nutzbytes | Muss |
| B2 | Form der Liste | `remotes` fehlt, `null`, Objekt, Zahl; Eintrag `null`, Text; `klonenVon` als `"true"`, `1`, `null`; `remote` als Zahl; `pfad` als Array | 400 `anfrage.ungueltig` | Muss |
| B3 | Doppelte und unbekannte Schlüssel **je Eintrag** | `{"remote":"github","remote":"gitnas","pfad":"x","klonenVon":true}`, `{"klonenVon":true,"klonenVon":false,…}`, Eintrag mit `zusatz` | 400 `anfrage.ungueltig` (heutige Feldzählung gilt nur oben — Mutant M12) | Muss |
| B4 | Länge der Liste vor Datenbank | 21 Einträge; 800 kurze Einträge (< 16 KiB) | 400 (`anwendung.remote-doppelt` bzw. Code für „zu viele“) mit **0 Datenbankabfragen** (Zähler) | Muss |
| B5 | Remote-Kürzel im Körper | `"GITNAS"`, `"gitnas "`, `"gitnas\u0000"`, `"gitnas\n"`, `""`, 9 Zeichen | 400 `anwendung.remote-unbekannt` (E4) **vor** der Datenbank — trifft nie `gitnas` | Muss |
| B6 | Kodierung | `Content-Type: text/plain`, `application/json; charset=latin1`; ungültiges UTF-8; einzelnes Surrogat `\ud83d` | 415 bzw. 400 `anfrage.ungueltig` | Muss |

## H — Protokoll (B0655, B0662, B0665; Positivkontrolle: eine gezielt protokollierte Marke wird gefunden)

| # | Variante | erwartet | M/S |
|---|---|---|---|
| H1 | Gültige Basis/Pfad mit Marke | Anlegen, Ändern, Zuordnen mit `MarkeBasis203`/`MarkePfad203` | 0 Treffer in allen Protokollzeilen aller Stufen; Zeilen `remote.angelegt`/`-geaendert`/`-entfernt kuerzel=… benutzer=…`, `anwendung.remotes-gesetzt kuerzel=… anzahl=…` | Muss |
| H2 | Abgewiesene Werte mit Marke | G1 (Zugangsdaten mit Marke als Passwort), G4, G8 (16 000 Zeichen), P1, P4 | 0 Treffer; `remote.abgewiesen grund=<code> laenge=<n>` | Muss |
| H3 | Kein 500 mit Wert | Mutant „Längenprüfung weg“ (M6) | 400 statt 500; (heute schreibt `Fehlerprotokoll` bei 500 nur Art und SQL-Nummer — bleibt so) | Muss |
| H4 | Pfad im Protokoll | `PUT /api/git-remotes/MarkePfadKuerzel` (400) | Sollte: `Pfadfeld` bildet `/api/git-remotes/{kuerzel}` und `/api/anwendungen/{kuerzel}/remotes` auf die Vorlage ab, wie `/api/benutzer/{kuerzel}` | Sollte |

## S — Senken in der Maske (B0666–B0673, Browser headless)

| # | Variante | erwartet | M/S |
|---|---|---|---|
| S1 | Name als Markup | Name `<img src=x onerror="window.__x=1">` in Liste, Auswahl der Zuordnungen, Bestätigung „Entfernen“, Meldung 409 | als Text sichtbar, `window.__x` undefiniert, kein `img` im Abschnitt | Muss |
| S2 | Adressen nie als Link | Basis, Pfad, Vorschau, Klon-Adresse | kein `<a>`, kein `href`, `src`, `action`, `formaction`, `style` mit dem Wert; „Kopieren“ erzeugt 0 Navigationen und 0 Anfragen (`page.on('request')` = 0) | Muss |
| S3 | Kopieren genau den Text | „Kopieren“ bei `kd` | Zwischenablage byte-gleich `klonAdresse` der API, ohne Zeilenumbruch, ohne Leerraum | Muss |
| S4 | Vorschau prüft nicht | Pfad `../x` eingeben | Vorschau zeigt reine Verkettung als Text; Fehler kommt vom Server am Feld; der Browser sendet die Eingabe unverändert | Muss |
| S5 | Richtungszeichen im Namen | Name mit U+202E neben der Basis in der Liste | Sollte: `Remotename` weist Bidi-Steuerzeichen (U+202A–202E, U+2066–2069) ab oder die Zelle isoliert (`<bdi>`/`dir=auto`), damit der Name die Basis nicht optisch umdreht | Sollte |

## N — Keine Verbindung (B0657, B0665)

| # | Variante | erwartet | M/S |
|---|---|---|---|
| N1 | Socket auf `127.0.0.1:<frei>` | Anlegen `ssh://127.0.0.1:<Port>/git/`, Ändern, Zuordnen, Lesen mit K, Entfernen | 0 Verbindungen; Positivkontrolle: gezielter Aufbau wird gezählt | Muss |
| N2 | Abhängigkeit des Topics | Mutant mit `System.Net.Dns`, `System.Diagnostics.Process`, `System.IO.File` in `Anwendungsregister/Remotes/` | Abhängigkeitstest rot | Muss |

## Entscheidungen offen (bis zur Antwort gilt die Empfehlung)

- **E1 Notiz (Repository-Text) an Keys** (product-owner): `GET /api/anwendungen` wird für Keys geöffnet; der freie Repository-Text hat keine Zugangsdaten-Regel und darf heute `https://user:pass@…` enthalten. Empfehlung: **Keys bekommen `repository` nicht** (Feld fehlt in der Key-Antwort, Sitzung unverändert) — Agenten brauchen nur `klonAdresse`; Keys liegen in Agenten-Konfigurationen und Transkripten, eine alte Notiz mit Passwort ginge sonst an jeden Agenten. Alternative: Zugangsdaten-Regel aus G1 auch für den Repository-Text (bricht gespeicherte Altwerte beim nächsten Ändern).
- **E2 Token als Benutzer** (product-owner): Empfehlung Sollte — Benutzer mit bekannten Token-Präfixen (`ghp_`, `gho_`, `ghu_`, `ghs_`, `ghr_`, `github_pat_`, `glpat-`) → `remote.basis-zugangsdaten`; für Pfadsegmente nur Hinweistext (ADR-0050 „Token im Pfad nicht erkennbar“).
- **E3 ADR-0050 Frage 4 — Antwort des security-reviewer**: **ja** — nur ASCII, kein `http://`, kein `git://`; zusätzlich: Schema **nur in Kleinbuchstaben, ohne Normalisierung** (geprobt: `SSH://` ruft `git-remote-SSH` auf). Die Zugangsdaten-Erkennung prüft das Schema dagegen ohne Groß/Klein (G1), damit der Mensch den richtigen Satz bekommt.
- **E4 Code für ein formwidriges Remote-Kürzel im Körper**: Empfehlung `anwendung.remote-unbekannt` (400, kein neuer Code; eine Form, die es nicht geben kann, ist nicht registriert).
- **E5 Private Hosts** (`127.0.0.1`, `localhost`, `169.254.169.254`, `0x7f.1`): bleiben zulässig — `gitnas` liegt im LAN, nur der Superadmin schreibt, kanbanE verbindet nie (N1); was der Agent damit tut, liegt bei seinem Netz. Bewusst, nicht abgedeckt.

## Mutanten-Vorschläge (je einer muss eine Muss-Zeile rot machen)

| M | Mutant | rot in |
|---|---|---|
| M1 | Zugangsdaten-Prüfung entfernt bzw. nur `https://` klein | G1 |
| M2 | Regex-Anker `\z` → `\Z` oder `$` | G4, P2 |
| M3 | `RegexOptions.IgnoreCase` an der Form | G2 (`SSH://` gültig) |
| M4 | ASCII-Prüfung entfernt und `[0-9]` → `\d` | G5 |
| M5 | Segment erlaubt `-` am Anfang | G3, P1 |
| M6 | Längenprüfung entfernt | G8, P4, H3 (2628 → 500) |
| M7 | `.AuchMitKey()` an einem schreibenden Weg | A1 mit KS |
| M8 | `Instanzrecht`-Prüfung entfernt | A2 |
| M9 | Sperre beim Entfernen eines Remotes entfernt | W1 |
| M10 | 547 → 409 entfernt | W1, W5 |
| M11 | Anwendung entfernen ohne Zuordnungen zu löschen | W5 |
| M12 | Feldzählung je Eintrag der Liste entfernt | B3 |
| M13 | Remote-Kürzel ohne Formprüfung per SQL aufgelöst | B5, A7 |
| M14 | 2601 pauschal auf „Name vergeben“ | W4 |
| M15 | `id` bzw. `geaendertVonBenutzerId` in der Leseform | L1, L2 |
| M16 | `Abweisen` schreibt den Wert | H1, H2 |
| M17 | `Klonadresse.Bilde` über `new Uri(…)` bzw. mit Trim | P5 |
| M18 | Klon-Adresse per `innerHTML` bzw. als `<a href>` | S1, S2 |

## Nicht abgedeckt

- **L3 Proxy**: keiner im Projekt.
- **Verhalten des Agenten**: ob er `git clone --` nutzt, `protocol.allow` setzt oder die Adresse in eine Shell ohne Anführungszeichen schreibt, liegt außerhalb von kanbanE; die Grammatik macht alle drei Fälle unschädlich (keine Shell-Zeichen, kein `-`, kein Leerraum, kein fremder Transport).
- **Erreichbarkeit und Echtheit des Repositories** hinter einer Adresse (Umleitung durch eine absichtlich geänderte Basis): nur Superadmin mit Sitzung und eigener Herkunft (A1–A5), Protokollzeile mit Zahl (W8); Signaturprüfung der Commits ist Sache der Agenten.
- **Timing/Enumeration** der Kürzel: das Register ist für jeden Angemeldeten lesbar, es gibt nichts zu erraten.
