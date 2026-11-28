# ADR-0012: Anmelden und Abmelden — Scheinhash, neue Sitzung je Anmeldung, Anmeldepflicht als Vorgabe, Herkunftsprüfung für jede schreibende Anfrage

**Status**: Akzeptiert
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber, Karte #14)
**Kontext-Anforderung**: — (Vision Leitplanken 6, 7, 15, Nicht-Ziel „keine E-Mails“; WBS I0014, I0015, I0018; Lastprofil Anmeldung p95 < 300 ms)
**Erprobt durch**: — (Richtungsentscheidung auf gemessener Grundlage von [ADR-0010](0010-superadmin-einrichtung-passwort-und-sitzung.md): 166 ms je Hash bei 210 000 Runden; die Festlegungen werden mit I0014 durch die genannten Tests belegt)

## Kontext

ADR-0010 hat Passwort-Hash, serverseitige Sitzung und Cookie entschieden und I0014 „Anmelden/Abmelden auf demselben Baustein“ überlassen. Beim Bau von I0014 bleiben vier Stellen, an denen eine Lücke entsteht, wenn man sie dem Entwickler überlässt, und die I0015, I0016, I0018 und I0028 erben:

1. **Benutzer-Aufzählung.** Das Kriterium verlangt dieselbe Meldung für falsches Passwort und unbekannten Namen. Antwortet der unbekannte Name ohne Hash-Prüfung, ist er an der Zeit erkennbar (< 5 ms gegen rund 166 ms) — die Meldung ist gleich, der Hinweis steckt trotzdem in der Antwortzeit.
2. **Sitzung bei der Anmeldung.** Was geschieht mit einem mitgesendeten Cookie, und beendet Abmelden die Sitzung wirklich?
3. **Wer führt zur Anmeldung zurück?** Der Server (Weiterleitung) oder die Oberfläche; und wie bleibt „jede Seite“ wirklich jede, auch eine neue Route, die ein Entwickler später anlegt?
4. **Herkunftsprüfung.** ADR-0010 sichert „schreibende Anfragen mit Cookie-Sitzung“ gegen CSRF. Die Anmeldung selbst kommt ohne Cookie und fiele durch: ein fremder Ort könnte den Browser per Formular als Angreifer anmelden (Login-CSRF), der Browser nähme das `Set-Cookie` der Antwort an.

## Optionen

### Gleiche Zeit bei unbekanntem Namen

**A: Scheinhash** — bei unbekanntem Namen wird gegen einen Hash geprüft, der beim Start mit den aktuellen Runden erzeugt wird; das Ergebnis wird verworfen. Vorteile: gleicher Rechenaufwand ohne Schlafen; folgt automatisch einer Erhöhung der Runden; keine Konstante im Code, die mit dem Format auseinanderläuft. Nachteil: ein Hash je Fehlversuch, auch für Namen, die es nicht gibt (CPU-Last, siehe I0015).
**B: feste Mindestdauer** (Antwort nicht vor 250 ms). Vorteil: einfach. Nachteil: schläft auf einem Rechner, dessen Hash langsamer ist, zu kurz, auf einem schnellen unnötig; gegen die Schranke 300 ms schlecht abgestimmt; Streuung der Rechenzeit bleibt messbar.
**C: Hinweis in Kauf nehmen** (LAN, Namen sind nicht geheim). Nachteil: widerspricht dem Kriterium „ohne Hinweis“; mit I0015 wird die Aufzählung zudem durch die Wartezeit-Meldung erleichtert.

### Zurück zur Anmeldung

**A: Anmeldepflicht als Vorgabe an der API, die Oberfläche folgt der Antwort.** Jeder Weg unter `/api/` verlangt eine gültige Sitzung oder einen Key, wenn er nicht ausdrücklich als anonym gekennzeichnet ist; fehlt sie, kommt 401 `{fehler: "anmeldung.erforderlich"}`. Die Oberfläche zeigt bei 401 die Anmeldeseite. Vorteile: die Oberfläche besteht aus einer Datei und Adressen nach `#`, die der Server nie sieht — eine serverseitige Weiterleitung wäre wirkungslos; Agenten und Oberfläche sehen dieselbe Antwort (Leitplanke 3); „vergessen“ ist unmöglich, weil Anonym die Ausnahme ist. Nachteil: die Dateien der Oberfläche sind ohne Anmeldung abrufbar (wie in ADR-0010 schon im Einrichtungsmodus; sie enthalten keine Daten).
**B: Middleware leitet HTML-Anfragen ohne Sitzung auf `/anmelden` um (302).** Vorteil: die Shell wäre geschützt. Nachteil: es gibt nur eine Seite; Adressen mit `#` erreichen den Server nicht; die Anmeldeseite und das Stammzertifikat (I0018) bräuchten eine zweite Dateiliste; eine zweite Wahrheit neben der API.
**C: je Endpunkt prüfen.** Dieselbe Begründung wie ADR-0007 B — der vergessene Endpunkt.

### Sitzung bei Anmeldung und Abmeldung

Es gibt vor der Anmeldung keine Sitzung, deren Kennung man „übernehmen“ könnte; Session Fixation entsteht nur, wenn man einen mitgesendeten Wert wiederverwendet. **A: Jede Anmeldung stellt einen frischen Zufallswert aus** (ADR-0010) und übernimmt nie einen mitgesendeten; **B: eine bestehende Sitzung des Browsers wird weiterverwendet**. B ist ohne Vorteil (keine Zustände nötig) und bringt das Fixationsrisiko; gewählt A.

## Entscheidung

**Gewählt: Scheinhash A, Anmeldepflicht als Vorgabe A, neue Sitzung je Anmeldung A, Herkunftsprüfung für jede schreibende Anfrage.**

Der Scheinhash hält die Antwortzeit an das gemessene Maß gebunden, ohne eine Zeit zu erfinden; die Anmeldepflicht als Vorgabe ist die einzige Form, die bei 166 Interactions und späteren Wegen nicht auf Disziplin beruht; die Sitzungsfestlegungen folgen ADR-0010 und schließen die Lücken beim Wechsel.

Bewusst in Kauf genommen: jede Anmeldung, auch eine mit unbekanntem Namen, kostet einen Hash (rund 166 ms Rechenzeit) — ein Angreifer ohne Wissen kann Rechenzeit verbrauchen; das trägt I0015 (siehe Richtung unten). Die Dateien der Oberfläche liegen ohne Anmeldung offen.

## Konsequenzen

**Festlegungen, die dazugehören:**

*Wege.* `POST /api/sitzung` mit JSON `{anmeldename, passwort}` meldet an: 200 mit `Set-Cookie` (Attribute wie ADR-0010) und dem aufgelösten Benutzer (`{anmeldename, …}` wie `GET /api/wer`), sonst 401 `{fehler: "anmeldung.fehlgeschlagen"}` — **dieselbe** Antwort ohne `Set-Cookie` für unbekannten Namen und falsches Passwort (Rumpf und Köpfe gleich, auch die Länge). Kein anderes Merkmal der Antwort darf den Fall verraten. `DELETE /api/sitzung` meldet ab (siehe unten). Nicht JSON → 415, fehlende Felder → 400 `{fehler}`. Das Passwort steht nie in Protokoll, Antwort oder Fehler; das Protokoll nennt nur Erfolg oder „fehlgeschlagen“, nie den eingegebenen Namen mit dem Grund.

*Scheinhash.* Im Baustein `Passwort` ([A00021](../Architektur/A00021-benutzer.md)) entsteht beim Start ein Scheinhash aus einem Zufallspasswort mit den aktuellen Runden und frischem Salz. Das Anmelden prüft **genau einmal** einen Hash: den des Benutzers, bei unbekanntem Namen den Scheinhash; die Prüfung läuft in beiden Fällen vor jeder Datenbankschreibung und vor einer Transaktion. Das Ergebnis des Scheinhashs wird verworfen. Ein Benutzer ohne Passworthash gibt es nicht. Test: eine Naht („Hash prüfen“) zählt Aufrufe — beide Fälle genau einer; zusätzlich ein Zeittest mit weiter Toleranz (Verhältnis < 2) als Rauchprobe, nicht als Beweis. Hat das Passwort mit alten Runden gestimmt, entsteht der neue Hash vor der Transaktion und ersetzt den alten in einer Anweisung `WHERE PasswortHash = <alter Wert>` (ADR-0010: Neu-Hash beim nächsten Anmelden).

*Neue Sitzung je Anmeldung.* Die Anmeldung stellt einen frischen Wert aus (`Sitzung`, ADR-0010) und liest nie den Wert des mitgesendeten Cookies als neuen. Kommt ein Cookie mit, wird dessen Sitzung in derselben Transaktion gelöscht (kein Schatten einer alten Anmeldung im selben Browser); Sitzungen anderer Geräte desselben Benutzers bleiben bestehen. Die Anmeldung räumt abgelaufene Sitzungen auf (ADR-0010).

*Abmelden.* `DELETE /api/sitzung` löscht die Zeile der Cookie-Sitzung (nach IdHash) und antwortet 204 mit einem `Set-Cookie` gleichen Namens und gleicher Attribute, abgelaufen (`Max-Age=0`). Ohne oder mit ungültigem Cookie ebenfalls 204 (idempotent, kein Zustandshinweis). Es beendet nur diese Sitzung; „alle Sitzungen beenden“ ist hier nicht verlangt. Danach antwortet jeder Aufruf mit dem alten Wert 401 `anmeldung.erforderlich` — Test: nach dem Abmelden mit dem alten Cookie `GET /api/wer` → 401 (das Cookie muss tatsächlich serverseitig tot sein, nicht nur im Browser gelöscht). Offene Ströme der Sitzung (`GET /api/ereignisse`, ADR-0007) schließt der Server beim Abmelden und prüft die Sitzung bei jedem Herzschlag und jedem Senden; Bau mit I0070.

*Anmeldepflicht als Vorgabe.* Die Authentifizierung im Host ([A00022](../Architektur/A00022-einrichtungssperre-und-sitzung-im-host.md)) verlangt für alle Wege unter `/api/` eine aufgelöste Sitzung oder einen Key; anonym ist nur, was am Endpunkt ausdrücklich als anonym gekennzeichnet ist: `POST /api/sitzung`, `DELETE /api/sitzung` (idempotent, ohne Daten; ohne Sitzung 204), `GET /api/instanz`, API-Beschreibung (`/api`, `/api/endpunkte`, `/api/openapi.json`), der Download des Stammzertifikats (I0018) und im Modus „offen“ `POST /api/einrichtung/superadmin`. Nach abgeschlossener Einrichtung ist `POST /api/einrichtung/superadmin` nicht mehr anonym (401 ohne Sitzung, 409 mit Sitzung; PO-Entscheidung, `AI-Team/po-entscheidungen.md`). Reihenfolge der Abweisungen bleibt 409 `einrichtung.offen` (Einrichtungsmodus) → 401 → 403 (ADR-0007, ADR-0010). Dateien der Oberfläche bleiben anonym. Alle Antworten unter `/api/`, die eine Sitzung voraussetzen, tragen `Cache-Control: no-store`; die Oberfläche verwirft beim Abmelden ihren Zustand und zeigt die Anmeldeseite. Test (Makro, Durchsetzung): ein Test tastet **alle** Endpunkte des Hosts ohne Sitzung ab (aus der Endpunktliste, nicht aus einer festen Pfadliste); 401 überall außer an den gekennzeichneten Wegen — wer einen Weg anonym macht, ändert die Liste im Test sichtbar.

*Oberfläche.* Bei einem 401 `anmeldung.erforderlich` (auch beim Ereignisstrom) zeigt die Oberfläche die Anmeldeseite mit Anmeldename und Passwort und der Verweisung „Stammzertifikat herunterladen“ (I0018); nach der Anmeldung kehrt sie zur zuletzt geöffneten Adresse (`#…`) zurück, ohne dass der Server sie kennt. Es gibt keine Weiterleitung durch den Server und keine zweite Seite.

*Herkunftsprüfung.* Sie gilt für **jede** schreibende Methode (POST, PUT, PATCH, DELETE) unter `/api/`, die **nicht** mit Key kommt — auch die Anmeldung und die Einrichtung, ob ein Cookie mitkommt oder nicht (präzisiert und erweitert ADR-0010, das nur Anfragen „mit Cookie-Sitzung“ nannte). Regel: ist `Origin` vorhanden und stimmt sein Schema, Host und Port nicht mit dem der Anfrage überein, 403 `{fehler: "herkunft.unzulaessig"}`; fehlt `Origin`, wird abgewiesen, wenn `Sec-Fetch-Site` `cross-site` oder `same-site` nennt; fehlen beide (kein Browser), wird zugelassen — ein Angreifer im Browser kann diese Köpfe nicht entfernen, ein Treiber oder `curl` braucht sie nicht. Die Prüfung steht in der Middleware vor der Anmeldepflicht. Test: Anmeldung mit fremdem `Origin` → 403 ohne `Set-Cookie`; mit passendem → 200.

**Richtung für I0015 (hier nicht gebaut):** die Fehlversuchsbremse zählt Versuche je Anmeldename **einschließlich unbekannter Namen**, und die Meldung „Wartezeit“ erscheint für bekannte wie unbekannte Namen gleich — sonst wird die Bremse zur Aufzählung. Dazu eine Obergrenze gleichzeitiger Passwortprüfungen (Größenordnung halbe Kernzahl; weitere warten kurz, sonst 503 mit `Retry-After`), damit eine Flut unbekannter Namen die Antwortzeit der Angemeldeten nicht über die Schranke treibt. Die Zahlen legt I0015 fest — festgelegt in [ADR-0019](0019-fehlversuche-bremsen-zaehler-je-benutzer-im-speicher-und-obergrenze-der-hashpruefungen.md).

**Positiv:**
- Kein Zeit- und kein Meldungsunterschied zwischen unbekanntem Namen und falschem Passwort; Anmeldung bleibt bei einem Hash je Versuch (≈ 166 ms, Schranke 300 ms).
- Eine vergessene Anmeldepflicht ist nicht möglich; neue Wege sind geschützt, bis jemand sie sichtbar öffnet.
- Kein Fixationsrisiko, keine Login-CSRF.

**Negativ / Inkauf zu nehmen:**
- Rechenlast je Fehlversuch (→ I0015); die Oberfläche ist ohne Anmeldung als Dateien sichtbar; `Sec-Fetch-Site` setzt einen Browser neuerer Bauart voraus (ältere senden `Origin` bei POST ohnehin).

## Quellen / Bezuege

- Vision Leitplanken 3, 6, 7, 15; WBS I0014, I0015, I0018, I0070; Lastprofil (Anmeldung p95 < 300 ms)
- Verwandt: [ADR-0003](0003-oberflaeche-eingebettet.md), [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md), [ADR-0010](0010-superadmin-einrichtung-passwort-und-sitzung.md), Aspekt [X00003](../Architektur/Aspekte/X00003-authentifizierung-und-sitzung.md)
