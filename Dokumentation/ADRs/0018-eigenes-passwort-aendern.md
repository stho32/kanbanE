# ADR-0018: Eigenes Passwort ändern — Weg `PUT /api/wer/passwort`, andere Sitzungen enden, nur mit Cookie-Sitzung, Bremse über I0015

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber, Karte #16)
**Kontext-Anforderung**: — (WBS I0016; Vision Leitplanken 6, 7, 15; Lastprofil API p95 < 300 ms)
**Erprobt durch**: — (keine neue Messgröße: ein Hash je Änderung, 166 ms nach [ADR-0010](0010-superadmin-einrichtung-passwort-und-sitzung.md))

## Kontext

I0016 baut auf [ADR-0010](0010-superadmin-einrichtung-passwort-und-sitzung.md) (Hash, Sitzungen; „Ändern des Passworts beendet dessen Sitzungen in derselben Transaktion“) und [ADR-0012](0012-anmelden-und-abmelden.md). Offen sind fünf Stellen, an denen ein Entwickler raten müsste: Weg und Adressierung, Schicksal der Sitzungen, falsches bisheriges Passwort (die Oberfläche folgt jedem 401 auf die Anmeldeseite), Zugang mit Key, Raten des bisherigen Passworts.

## Optionen

### Weg und Adressierung

**A: `PUT /api/wer/passwort` mit `{bisheriges, neues}`** — der Benutzer ergibt sich nur aus der Sitzung. Vorteil: keine Benutzer-ID in der Adresse, also kein fremder Benutzer erreichbar; getrennt vom Zurücksetzen durch einen Admin (I0019/I0020: ohne bisheriges Passwort, mit Recht). Nachteil: zwei Wege, die Passwortregel und Hash teilen.
**B: `PUT /api/benutzer/{id}/passwort`** für beide. Vorteil: ein Weg. Nachteil: eine Adresse mit zwei Rechtefragen (selbst mit bisherigem Passwort / fremd mit Recht); ein Fehler in der Verzweigung ist ein fremdes Passwort.
**C: `PATCH /api/wer`** (Profil teilen). Nachteil: das Passwort mit Anzeigename o. Ä. in einem Körper; Teilfehler.

### Andere Sitzungen

**A: alle anderen Sitzungen desselben Benutzers enden, die aufrufende bleibt** (gleiche Transaktion). Vorteil: ein entwendetes Cookie ist nach der Änderung wertlos (Hauptgrund einer Änderung); der Mensch bleibt angemeldet. Nachteil: andere Geräte desselben Menschen müssen neu anmelden.
**B: alle enden einschließlich der eigenen**, danach neue Anmeldung. Vorteil: einfachste Regel. Nachteil: sofort wieder anmelden, obwohl das Passwort eben geprüft wurde.
**C: keine endet.** Nachteil: das Cookie eines Angreifers überlebt die Gegenmaßnahme des Opfers.

### Falsches bisheriges Passwort

**A: 400 `passwort.bisheriges-falsch`**, nichts geändert. **B: 401** — die Oberfläche (ADR-0012) deutet jedes 401 als „keine Sitzung“ und zeigte die Anmeldeseite; die Eingabe ginge verloren, das Kriterium „Eingabe bleibt stehen“ wäre verletzt. **C: 403** — ist ein Rechtefehler, hier aber ein Eingabefehler. Gewählt A.

### Zugang mit API-Key (I0028)

**A: nur mit Cookie-Sitzung**; mit Key 403 `anmeldung.sitzung-erforderlich`. **B: auch mit Key** — ein Key erbt die Rechte seines Benutzers; er könnte so das Passwort übernehmen und aus „Zugriff auf Aufgaben“ „Besitz des Kontos“ machen. **C: Key darf, wenn das bisherige stimmt** — Nachteil: ein gestohlener Key plus Raten genügt. Gewählt A.

### Raten des bisherigen Passworts

**A: der Zähler von I0015 gilt auch hier** (Richtung unten); I0016 baut keinen eigenen. **B: eigener Zähler in I0016** — zwei Zähler, die auseinanderlaufen, und die Schwellen sind I0015 beschlossen. **C: ungebremst, nur über die Sitzung** — wer ein fremdes Cookie hat, rät offline-frei beliebig oft gegen den Hash; die Sitzung ist aber schon der Zugriff, Gewinn für den Angreifer nur das Passwort selbst (Wiederverwendung auf anderen Systemen).

## Entscheidung

**Gewählt: Weg A, Sitzungen A, falsch = 400 A, Key A, Bremse A (über I0015).**

## Konsequenzen

*Weg.* `PUT /api/wer/passwort`, JSON `{bisheriges, neues}`. Erfolg: 204 ohne Körper und ohne `Set-Cookie`; die aufrufende Sitzung behält ihren Wert. Herkunftsprüfung ([A00027](../Architektur/A00027-herkunft.md)) und Anmeldepflicht gelten wie für jeden Weg unter `/api/`. Nicht JSON → 415, fehlende oder nicht-textliche Felder → 400 `anfrage.ungueltig` (wie ADR-0012).

*Fehler (alle 400 `{fehler}`, außer 413/415; nie 401 für Eingabefehler).* `passwort.zu-kurz`, `passwort.zu-lang` (Regel auf `neues`, [Passwortregel](../Architektur/A00021-benutzer.md), **vor** jedem Hash — eine Folge Eingaben bis 16 KiB kostet keine Rechenzeit), `passwort.bisheriges-falsch`. Reihenfolge: Körper, Regel auf `neues`, dann genau **ein** Hash für das bisherige; ist `bisheriges` länger als die Obergrenze der Regel (128 Zeichen), ist es falsch, ohne zu hashen. `neues` gleich `bisheriges` ist erlaubt (kein Kriterium; Schlank).

*Body-Grenze (Gelerntes „Body-Grenze vor dem Bau“).* Wirksam ist die Grenze von `Jsonanfrage.LiesBegrenztAsync` (Bestand, `Source/KanbanE.Web/Jsonanfrage.cs`): 16 KiB, gesetzt vor dem Puffern über `IHttpMaxRequestBodySizeFeature` und `Content-Length`. Ablehnung: 413 `anfrage.zu-gross`, gleiche Antwort wie `POST /api/sitzung`. Ein legaler Körper hat unter 1 KiB (zwei Felder zu höchstens 128 Zeichen). Grenzprobe fürs Gate: ein Körper von 16 KiB + 1 Byte mit `Content-Length` und einer mit `Transfer-Encoding: chunked` → je 413 und das Passwort unverändert; der Weg verwendet **nur** `Jsonanfrage`, nie `ReadFromJsonAsync`.

*Transaktion.* Eine Transaktion ([X00007](../Architektur/Aspekte/X00007-transaktionen-und-nebenlaeufigkeit.md)): `UPDATE dbo.Benutzer SET PasswortHash = @neu WHERE Id = @id AND PasswortHash = @alt` (der Vergleich auf den gelesenen Hash wie bei `ErsetzePasswortHashAsync`), dann `DELETE dbo.Sitzung WHERE BenutzerId = @id AND IdHash <> @aktuell`. Trifft das `UPDATE` keine Zeile (zwischen Lesen und Schreiben änderte eine andere Anfrage den Hash, z. B. eine zweite Änderung oder das Neu-Hashen einer Anmeldung), ist der Ausgang `passwort.bisheriges-falsch`, nichts wird gelöscht; der Mensch versucht es erneut. Nie ein Zustand „neues Passwort, alte Sitzungen leben“ — Test: Haken zwischen Hash-Prüfung und Schreiben (deterministisch, nicht Threads) und ein Test mit `THROW` nach dem `UPDATE` → beide Zeilen unverändert.

*Sitzungen.* Die aufrufende Sitzung wird über den IdHash des Cookies erkannt; `Sitzung.AufloesenAsync` liefert ihn dazu mit (der Datensatz `AngemeldeterBenutzer` erhält die Id des Benutzers und den IdHash der Sitzung, ohne Passwort). Sitzungen desselben Benutzers auf anderen Geräten enden; Sitzungen anderer Benutzer bleiben unberührt (Probe: zweiter Benutzer).

*Key.* Der Weg verlangt eine Cookie-Sitzung. Sobald I0028 Keys einführt, trägt die Authentifizierung die Art (`Sitzung`/`Key`); der Weg lehnt `Key` mit 403 `anmeldung.sitzung-erforderlich` ab. Bis dahin gibt es nur Sitzungen — I0028 erbt diese Zeile als Kriterium (Test über den Weg).

*Bremse (Richtung für I0015, hier nicht gebaut).* Die Fehlversuchsbremse zählt auch `passwort.bisheriges-falsch` je Anmeldename im selben Zähler wie Anmeldefehler, weist bei Sperre ab, **ohne zu hashen**, mit 429 `{fehler: "passwort.warten", wartezeitSekunden}`, und die Obergrenze gleichzeitiger Passwortprüfungen (ADR-0012) gilt auch hier. Bis I0015 gebaut ist, ist die Änderung ungebremst: bewusst in Kauf genommen, weil der Raten-Angreifer bereits eine Sitzung hat (nur Wiederverwendung des Passworts an anderer Stelle ist sein Gewinn). Ein erfolgreicher Wechsel setzt den Zähler zurück. *Gebaut mit I0015 (R00011, „Passwort ändern“): `Passwortaenderung` bucht vor dem Hash im Zähler der Anmeldung, die Sperre antwortet 429 `passwort.warten`, ohne Platz 503 `passwort.ueberlastet`; ein zu kurzes oder zu langes neues Passwort zählt nicht.*

*Protokoll.* `passwort.geaendert benutzer=<Anmeldename> beendeteSitzungen=<n>` und `passwort.aenderung-abgewiesen grund=<kurz|lang|bisheriges-falsch|zu-gross|…>`; nie ein Passwort (ADR-0010, Probe „Markenwort im Log“). Die Änderung schreibt kein Board-Ereignis.

*Oberfläche (an den Planer).* Dialog D0003: Felder bisheriges, neues, Wiederholung (nur Client-Abgleich); bei `passwort.bisheriges-falsch` bleibt die Eingabe, die Meldung steht am Feld „bisheriges Passwort“; nach 204 Hinweis „Andere Geräte wurden abgemeldet“.

**Positiv:** ein entwendetes Cookie stirbt mit der Änderung; Eingabefehler zerstören die Sitzung nicht; Key-Besitz führt nie zur Kontoübernahme; keine zweite Bremse.
**Negativ / Inkauf:** andere Geräte müssen neu anmelden; bis I0015 kein Bremse für das bisherige Passwort; ein verlorenes Rennen meldet „bisheriges falsch“ obwohl es stimmt (selten, wiederholbar).

## Quellen / Bezuege

- Vision Leitplanken 6, 7, 15; WBS I0014–I0016, I0019, I0028; Lastprofil
- Verwandt: [ADR-0010](0010-superadmin-einrichtung-passwort-und-sitzung.md), [ADR-0012](0012-anmelden-und-abmelden.md), Aspekt [X00003](../Architektur/Aspekte/X00003-authentifizierung-und-sitzung.md), [A00041](../Architektur/A00041-passwort-aendern.md)
- Referenzprodukte (Richtung „andere Sitzungen enden, die eigene bleibt“): übliches Verhalten von Django (`update_session_auth_hash`) und GitHub; nicht nachgeprüft, Abruf entfällt.
