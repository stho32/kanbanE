---
id: R00039
status: Neu
datum: 2026-12-02
---

# R00039: Vergebenes Passwort bei der Anmeldung ersetzen

## Beschreibung

Hat der Superadmin einem Benutzer ein Passwort vergeben (Anlegen über die Maske oder `POST /api/benutzer`, später auch „Passwort neu setzen“), gilt für diesen Benutzer die **Passwortpflicht**: Nach der Anmeldung mit dem vergebenen Passwort erlaubt kanbanE nur noch zwei Dinge — sich selbst nennen (`GET /api/wer`) und das Passwort ersetzen (`PUT /api/wer/passwort`). Jeder andere Weg unter `/api/` ist mit Sitzung wie mit API-Key gesperrt (403 `passwort.wechsel-erforderlich`), auch ein Weg, der erst später entsteht. Im Browser erscheint statt jeder Seite die Seite „Neues Passwort festlegen“ im Rahmen der Anmeldung. Das neue Passwort darf nicht das vergebene sein; nach dem Wechsel gilt nur das neue, andere Sitzungen enden, und dieselbe Sitzung arbeitet bei der nächsten Anfrage ohne Einschränkung weiter.

Diese Anforderung deckt Karte #17 ab (I0017, ADR-0045). „Passwort neu setzen“ (I0020, Karte #20) setzt dieselbe Pflicht später und bringt seinen Weg selbst mit; **diese Anforderung enthält keine Migration** (die Spalte `MussPasswortAendern` besteht seit R00012).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Benutzer mit Rechten je Board; API-Keys erben die Rechte ihres Benutzers und nie mehr), Leitplanke 6 (ein Agent darf nie mehr als sein Benutzer — ein Key darf unter der Pflicht nicht mehr als die Sitzung), 7 (jede schreibende Aktion eine Transaktion), 11 (nie Passwörter im Protokoll) und 15 (nur HTTPS); dazu der Auftrag „Anmeldung → Benutzer“ (das vergebene Passwort ersetzt der Benutzer bei der ersten Anmeldung).

### Domänenbezug
- [Erstpasswort](../Dokumentation/Domaenenwissen/D00043-erstpasswort.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Weg (API)](../Dokumentation/Domaenenwissen/D00052-weg-api.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Fehlversuch](../Dokumentation/Domaenenwissen/D00029-fehlversuch.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` und Ablageordner festgelegt (zentrale Hilfe der Testsprache). `jb` „Jonas Bauer“ legt der Superadmin über die Anwendung an (`POST /api/benutzer` bzw. die Maske) mit dem Passwort „Startpasswort-2026“ (18 Zeichen) — damit besteht die Pflicht. `mi` ist ein Benutzer ohne Pflicht (Testumgebung, wie in R00008); wo die Pflicht an einem bestehenden Benutzer gebraucht wird (Stand nach „Passwort neu setzen“, I0020), stellt sie die Testumgebung her, bis dieser Weg besteht.

### US-1

**Jonas ersetzt das vergebene Passwort bei der ersten Anmeldung**

Als neuer Mitarbeiter `jb`, dem der Superadmin ein Passwort gegeben hat, möchte ich bei der ersten Anmeldung ein eigenes Passwort festlegen, damit der Superadmin, der mein Startpasswort kennt, nicht weiter in meinem Namen arbeiten kann.

**Szenario: Erste Anmeldung mit dem Startpasswort**
- **Gegeben** der Superadmin hat `jb` „Jonas Bauer“ mit „Startpasswort-2026“ angelegt, und `jb` ist in einem zweiten Browser mit demselben Startpasswort angemeldet (Sitzung W2)
- **Wenn** ich mich im ersten Browser als `jb` mit „Startpasswort-2026“ anmelde und auf der angezeigten Seite „Startpasswort-2026“ als bisheriges und zweimal „jb-eigenes-passwort-4711“ als neues Passwort sende
- **Dann** sagt die Seite „Passwort geändert.“, ich bin angemeldet und sehe meine Startseite, W2 ist abgemeldet, und nach dem Abmelden komme ich nur noch mit „jb-eigenes-passwort-4711“ hinein, mit „Startpasswort-2026“ erscheint „Anmeldung fehlgeschlagen.“
- **Und** der Superadmin sieht `jb` in der Liste der Benutzer als „aktiv“ statt „muss Passwort ändern“

### US-2

**Das vergebene Passwort öffnet nichts außer dem Wechsel**

Als Superadmin `sa`, der `jb` ein Passwort vergeben hat und es deshalb kennt, möchte ich, dass `jb` mit diesem Passwort nichts tun kann außer es zu ersetzen, damit meine Kenntnis nicht zu einem Zugang auf seine Boards wird.

**Szenario: Alle Wege gesperrt, zwei frei**
- **Gegeben** `jb` hat sich mit „Startpasswort-2026“ angemeldet, und es gibt das Board „Entwicklung“
- **Wenn** `jb` mit seiner Sitzung `GET /api/boards`, `POST /api/boards`, `POST /api/wer/keys`, `GET /api/benutzer-suche?q=j`, `GET /api/ereignisse?board=entwicklung` oder irgendeinen anderen Weg unter `/api/` ruft
- **Dann** antwortet kanbanE jedes Mal mit 403 `passwort.wechsel-erforderlich`, es entsteht kein Board und kein Key, und nur `GET /api/wer` (mit `mussPasswortAendern` wahr) und `PUT /api/wer/passwort` antworten anders
- **Und** `mi` ohne Pflicht erhält an denselben Wegen dieselben Antworten wie bisher

### US-3

**Das neue Passwort muss ein anderes sein**

Als `jb` möchte ich gesagt bekommen, dass mein neues Passwort nicht das vergebene sein darf, damit ich nicht aus Versehen weiter ein Passwort benutze, das der Superadmin kennt.

**Szenario: Dasselbe Passwort noch einmal**
- **Gegeben** `jb` hat sich mit „Startpasswort-2026“ angemeldet und sieht die Seite „Neues Passwort festlegen“
- **Wenn** `jb` als bisheriges und als neues Passwort jeweils „Startpasswort-2026“ sendet
- **Dann** steht am neuen Passwort „Wähle ein anderes Passwort als das vergebene.“, die Eingaben bleiben stehen, und die Pflicht besteht weiter
- **Und** mit „jb-eigenes-passwort-4711“ als neuem Passwort gelingt der Wechsel ohne erneute Eingabe des bisherigen

### US-4

**Der Key pausiert, bis ein Mensch das Passwort gewechselt hat**

Als Betreiberin des Agenten `mi` (Key „factory“) möchte ich, dass der Key nach einem Passwort-Neusetzen durch den Superadmin pausiert und ich den Grund am Antwortcode lese, damit ein Agent nicht mit einem Konto arbeitet, dessen Passwort kein Mensch selbst gewählt hat.

**Szenario: Key unter der Pflicht**
- **Gegeben** `mi` hat den Key „factory“ angelegt, und der Superadmin hat `mi` das Passwort neu gesetzt (Testumgebung: Pflicht gesetzt, Sitzungen beendet)
- **Wenn** der Agent mit dem Key `GET /api/wer` und `GET /api/benutzer-suche?q=j` ruft
- **Dann** nennt `GET /api/wer` `mussPasswortAendern` wahr, die Suche antwortet 403 `passwort.wechsel-erforderlich`, und der Key bleibt in der Liste der Keys von `mi`
- **Und** nachdem `mi` sich angemeldet und das Passwort ersetzt hat, antwortet dieselbe Suche mit demselben Key 200

### US-5

**Jonas vertippt sich auf der Pflichtseite**

Als `jb` möchte ich bei einem Fehler lesen, was ich ändern muss, und meine Eingaben behalten, damit ich nicht von vorn beginne und nicht auf einer leeren Seite lande.

**Szenario: Fehler auf der Seite**
- **Gegeben** `jb` steht nach der Anmeldung auf der Seite „Neues Passwort festlegen“
- **Wenn** ich als bisheriges Passwort „Startpasswort-2027“ (vertippt), als neues „kurz-pw-011“ (11 Zeichen) bzw. eine abweichende Wiederholung eingebe, oder die Verbindung beim Senden abbricht
- **Dann** steht jeweils eine Meldung in Worten am betroffenen Feld bzw. „nicht geklappt“, alle Eingaben bleiben stehen, die Seite bleibt, und es erscheint weder die Anmeldeseite noch ein Board
- **Und** nachdem ich das Falsche korrigiert habe, gelingt der Wechsel

### US-6

**Neuladen und Zurück führen nicht an der Pflicht vorbei**

Als `jb` möchte ich nach dem Neuladen, mit „Zurück“ oder mit einer von Hand eingegebenen Adresse wieder bei der Pflichtseite landen, damit ich nie ein Fehlerbild eines gesperrten Weges sehe.

**Szenario: Wechsel der Adresse unter der Pflicht**
- **Gegeben** `jb` hat sich mit „Startpasswort-2026“ angemeldet und die Adresse `#/board/entwicklung` aufgerufen
- **Wenn** ich neu lade, „Zurück“ wähle oder `#/konto/passwort` eingebe
- **Dann** sehe ich jedes Mal die Seite „Neues Passwort festlegen“ ohne Board-Umschalter und ohne Navigation, und bis zum Wechsel geht keine Anfrage an einen gesperrten Weg
- **Und** nach dem Wechsel zeigt die Oberfläche die zuletzt aufgerufene Adresse `#/board/entwicklung`

## Funktionale Anforderungen

- Das Merkmal `MussPasswortAendern` wird bei **jeder** Auflösung des Ausweises gelesen (Sitzung und Key), nie zwischengespeichert; der Wechsel wirkt bei der nächsten Anfrage derselben Sitzung.
- Solange das Merkmal gilt, antworten alle Wege unter `/api/` außer den anonymen, `GET /api/wer` und `PUT /api/wer/passwort` mit 403 `{fehler: "passwort.wechsel-erforderlich"}` — mit Sitzung wie mit Key, vor dem Lesen des Körpers, ohne etwas zu schreiben. Ein Weg ist **zu, bis er gekennzeichnet ist** (Metadatum `.AuchBeiPasswortpflicht()`); ein neuer Weg ist ohne Zutun gesperrt, der Fallback `/api/{**rest}` ergibt unter der Pflicht 403 statt 404.
- Reihenfolge der Abweisungen jedes Weges: 409 Einrichtung, 403 `herkunft.unzulaessig`, 401 `anmeldung.erforderlich`, 403 `anmeldung.sitzung-erforderlich` (Key an einem Weg ohne Key-Freigabe), 403 `passwort.wechsel-erforderlich`, 403 `recht.fehlt`, 415, 413, 400.
- `GET /api/wer` nennt zusätzlich `mussPasswortAendern` (wahr oder falsch), auch für Keys; die API-Beschreibung nennt 403 `passwort.wechsel-erforderlich` an jedem Weg, der weder anonym noch frei ist.
- Der Wechsel (`PUT /api/wer/passwort`, nur mit Sitzung) setzt Passwort und Pflicht in einer Anweisung zurück, beendet die anderen Sitzungen des Benutzers (wie R00008) und schreibt in derselben Transaktion eine Zeile `benutzer.passwort-ersetzt` in die Historie der Benutzer (Handelnder und Benutzer: `jb`, ohne Hash und Wert). Die aufrufende Sitzung bleibt, es gibt kein `Set-Cookie`.
- **Unter der Pflicht** ist ein neues Passwort, das dem bisherigen gleicht, 400 `passwort.unveraendert` — entschieden nach der Passwortregel (12 bis 128 Zeichen) und vor Fehlversuchszähler und Hash; die Antwort hängt nur von der Anfrage, nie vom gespeicherten Passwort. Ohne Pflicht gilt R00008 unverändert (dasselbe Passwort ist erlaubt).
- Die Pflicht entsteht beim Anlegen (R00012) und später beim Neusetzen (I0020) und endet **nur** durch einen vollständigen Wechsel; kein Körperfeld und kein anderer Weg schreibt sie. Wird sie gesetzt, werden in derselben Transaktion alle Sitzungen des Benutzers gelöscht (Anlegen: es gibt noch keine).
- `GET /api/ereignisse` ist kein freier Weg: unter der Pflicht 403 vor den Köpfen des Stroms (kein `200`, kein `text/event-stream`, kein Herzschlag); nach dem Wechsel öffnet die Oberfläche den Strom wie nach einer Anmeldung. Der Herzschlag eines offenen Stroms liest das Merkmal mit (Tiefenverteidigung).
- Oberfläche: Wer nach der Anmeldung (Antwort von `GET /api/wer`) oder auf irgendeinen Aufruf (403 `passwort.wechsel-erforderlich`) die Pflicht hört, sieht anstelle jeder Route die Seite „Neues Passwort festlegen“ im Rahmen der Anmeldung — Seitenzustand, keine eigene Adresse; die Adresse bleibt unberührt. Kopf: Marke, Anmeldename und „Abmelden“; kein Board-Umschalter, keine Navigation, im Kontomenü kein „Passwort ändern“. Hinweis „Dein Passwort hat der Superadmin vergeben. Ändere es jetzt.“; Felder bisheriges, neues und Wiederholung (Wiederholung wird im Browser verglichen); Fehlertexte wie R00008 und dazu `passwort.unveraendert` am Feld „Neues“ mit „Wähle ein anderes Passwort als das vergebene.“ (PO 2026-12-02). Erfolg: kein Erfolgsbildschirm, Ansage „Passwort geändert.“, die zuletzt gewählte Adresse erscheint, Fokus auf deren Hauptfläche; ist die gewählte Adresse `#/konto/passwort`, zeigt sich deren Erfolgszustand aus R00008. Die Seite aus R00008 trägt weiter keinen Hinweis auf ein vergebenes Passwort.
- Protokoll: `passwort.geaendert … pflicht=<ja|nein>`, `passwort.aenderung-abgewiesen grund=unveraendert`; jede Sperre ist eine Abweisung mit Weg und Code (nie Körper, nie Passwort).

## Nicht-funktionale Anforderungen

- Sicherheit: **Neue Zugriffsgrenze** — der Zustand des Ausweises entscheidet über den Zugang, an derselben Stelle wie die Zugangsart. Die Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0017.md` entsteht vor dem Bau (security-reviewer; Kandidaten im Bericht der Architektur `.factory/laeufe/17-architekt-1.md`: Pfadvarianten und Methodenwechsel, Mischung Cookie und Key, Körper über der Grenze, Massenzuweisung, Wettläufe, Zwischenspeicher, Markenwort im Protokoll). Offenes Fenster, bewusst angenommen: wer das vergebene Passwort kennt, kann den Wechsel vor dem Berechtigten ausführen; die Bremse (R00011) gilt, der Berechtigte merkt es an der fehlgeschlagenen Anmeldung, die Liste zeigt „aktiv“, Gegenmittel ist das Neusetzen.
- Arbeit begrenzt: Die Sperre kostet keine zusätzliche Abfrage (das Merkmal kommt mit der ohnehin gelesenen Zeile), der Wechsel unverändert einen Hash für das bisherige und einen für das neue Passwort (R00008, Leitplanke 12); unter der Pflicht kostet „ungleich dem vergebenen“ keinen Hash.
- Anfragekörper: kein neuer Weg liest einen Körper; `PUT /api/wer/passwort` bleibt bei 16 KiB und 413 `anfrage.zu-gross`, alle gesperrten Wege antworten 403, ohne zu lesen.
- Datenschutz im Protokoll: Passwörter nie im Protokoll, in Antwort, Adresse, Verlauf oder Historie (Leitplanke 11); `benutzer.passwort-ersetzt` trägt weder Hash noch Wert.
- Barrierefreiheit und Darstellung nach D0003 (Artboard, Abschnitt „Passwortpflicht“): vollständig per Tastatur bedienbar, hell, dunkel, ab 360 px; Fehlermeldungen als `role=alert` am Feld, Erfolg als Ansage (`role=status`).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. Wo „Browser“ steht, ist es Browser-Eigenes (Seitenzustand, Fokus, Fehlerpfade durch die Oberfläche, Adresse und Verlauf); der Wechsel einer Erstanmeldung im Browser ist als Erstweg jedes neuen Benutzers ein Hot-Path-Kandidat (Entscheidung des entwicklers im Bericht). Alle Kriterien sind heute rot: das Merkmal wird für Sitzungen nicht gelesen, es gibt keine Sperre und keine Pflichtseite. Wortlaute der Meldungen und der Seite stammen aus dem vom product-owner freigegebenen Artboard D0003 (Abschnitt „Passwortpflicht“) und aus I0016; fest sind nur die in den Anforderungen oben wörtlich genannten. Der entwickler trägt sie aus dem Artboard in den Test, die Kriterien halten nur fest, **wo** eine Meldung erscheint. Die Pflicht an einem bestehenden Benutzer (Keys, Wettlauf) stellt die Testumgebung her, bis I0020 den Weg bietet.

### Sperre

- [ ] Gegeben `jb` (vom Superadmin mit „Startpasswort-2026“ angelegt) hat sich mit Sitzung W1 angemeldet, wenn er `GET /api/wer` ruft, dann ist die Antwort 200 mit `mussPasswortAendern` wahr (für `mi` falsch); jeder andere nicht anonyme Weg aus `GET /api/endpunkte` (Untergrenze 20 Wege als Positivkontrolle — gezählt: 43 Zeilen mit `Map…(` im Web-Projekt auf `karte/17`, davon einige anonym; darunter `GET /api/boards`, `POST /api/boards`, `POST /api/wer/keys`, `GET /api/benutzer-suche`, `GET /api/ereignisse?board=…` und ein unbekannter Pfad unter `/api/`) antwortet mit W1 403 `passwort.wechsel-erforderlich`, ohne dass ein Board, ein Key oder eine Historienzeile entsteht, und frei sind genau `GET /api/wer`, `PUT /api/wer/passwort` und die anonymen Wege; ein Körper von 20 KiB und einer von 16 KiB + 1 Byte (mit `Content-Length` und gestückelt) an einem gesperrten Weg ergibt 403, nie 413 (Lesezähler 0), am Wechselweg 413; `GET /api/ereignisse` antwortet 403 ohne `200` und ohne `text/event-stream`; ohne Sitzung ist jeder gesperrte Weg 401 `anmeldung.erforderlich`; die API-Beschreibung nennt 403 `passwort.wechsel-erforderlich` an jedem gesperrten Weg und an keinem freien; `mi` erhält an allen Wegen dieselben Antworten wie vorher. (Akzeptanztest über den API-Treiber als Abtastung der Wegeliste; Lesezähler und Strom-Zähler als Integrationstest)

### Wechsel

- [ ] Gegeben `jb` mit Sitzung W1 und einer zweiten Sitzung W2 sowie die Pflicht, wenn W1 `PUT /api/wer/passwort` mit bisherigem „Startpasswort-2026“ und neuem „jb-eigenes-passwort-4711“ sendet, dann ist die Antwort 204 ohne Körper und ohne `Set-Cookie`; W1 öffnet danach `GET /api/boards` (200) und `GET /api/ereignisse` (200 `text/event-stream`), W2 antwortet 401, die Anmeldung mit „Startpasswort-2026“ 401 `anmeldung.fehlgeschlagen`, die mit „jb-eigenes-passwort-4711“ 200, und `GET /api/wer` nennt `mussPasswortAendern` falsch; die Liste des Superadmin zeigt `jb` als `aktiv`; die Historie von `jb` enthält genau eine Zeile `benutzer.passwort-ersetzt` ohne Passwort und Hash. Mit bisherigem und neuem „Startpasswort-2026“ — auch mit einem falschen bisherigen, das dem neuen gleicht — ist die Antwort 400 `passwort.unveraendert`, die Pflicht und W2 bestehen, der Zähler der Fehlversuche (R00011) bleibt unverändert und es wird kein Hash geprüft; „startpasswort-2026“ (kleingeschrieben) ist ein anderes Passwort; mit genau 12 Zeichen („zwoelf-zei12“) gelingt der Wechsel, mit 11 Zeichen 400 `passwort.zu-kurz`; `mi` ohne Pflicht darf sein Passwort auf dasselbe „ändern“ (204, keine Historienzeile); ein Körperfeld `mussPasswortAendern: false` an `POST /api/benutzer` und am Wechsel ändert nichts. (Akzeptanztest über den API-Treiber; Hash-Zähler und Historie als Integrationstest)

### Keys

- [ ] Gegeben `mi` hat den Key „factory“ angelegt und die Pflicht gilt für `mi` (Testumgebung), wenn der Key `GET /api/benutzer-suche?q=j` ruft, dann ist die Antwort 403 `passwort.wechsel-erforderlich`, `GET /api/wer` mit dem Key 200 mit `mussPasswortAendern` wahr und `zugang` „key“, und der Key steht weiter in der Liste von `mi`; ein neuer Key lässt sich unter der Pflicht nicht anlegen (`POST /api/wer/keys` mit Sitzung 403, die Zahl der Keys von `mi` bleibt 1; dasselbe für `jb` nach dem Anlegen); der Key an `PUT /api/wer/passwort` ist 403 `anmeldung.sitzung-erforderlich` (vor der Pflicht); nach dem Wechsel mit Sitzung antwortet dieselbe Suche mit demselben Key 200. (Akzeptanztest über den API-Treiber)

### Unteilbar

- [ ] Gegeben `jb` unter der Pflicht, wenn zwischen dem Lesen des gespeicherten Passworts und dem Schreiben des Wechsels eine andere Anfrage das Passwort neu setzt (Haken: neuer Hash, Pflicht 1, Sitzungen gelöscht), dann endet der Wechsel mit `passwort.bisheriges-falsch`, die Pflicht bleibt 1 und der Hash ist der des Neusetzens; zwei Wechsel von `jb` mit Haken zwischen Lesen und Schreiben des zweiten ergeben genau einen Gewinner (204) und `passwort.bisheriges-falsch` für den anderen; scheitert das Schreiben der Historienzeile, sind Passwort, Pflicht und Sitzungen unverändert; in den SQL-Texten steht `MussPasswortAendern = 1` nur im Anlegen (und später im Neusetzen, dort mit dem Löschen aller Sitzungen in derselben Transaktion) und `MussPasswortAendern = 0` nur im Wechsel. (Integrationstest gegen `Passwortaenderung` und das Repository auf echter Test-Datenbank, Haken deterministisch und nicht über Threads; Abtasttest über die SQL-Texte als Unit)

### Pflichtseite

- [ ] Gegeben `jb` meldet sich im Browser mit „Startpasswort-2026“ an, dann erscheint ohne Umweg die Seite „Neues Passwort festlegen“ mit dem Hinweis „Dein Passwort hat der Superadmin vergeben. Ändere es jetzt.“, im Kopf nur Anmeldename und „Abmelden“ (kein Board-Umschalter, keine Navigation, im Kontomenü kein „Passwort ändern“), und vor dem Wechsel geht keine Anfrage an einen gesperrten Weg (Netzwerkzähler 0; Positivkontrolle: bei `mi` ohne Pflicht entstehen solche Anfragen); sendet `jb` ein falsches bisheriges Passwort („Startpasswort-2027“), ein neues mit 11 bzw. 129 Zeichen, eine abweichende Wiederholung (es geht keine Anfrage an den Server), bisheriges und neues gleich („Wähle ein anderes Passwort als das vergebene.“ am neuen Passwort) oder bricht die Verbindung ab bzw. antwortet der Server 503 oder 429, dann steht die Meldung in Worten am betroffenen Feld bzw. „nicht geklappt“, alle Eingaben bleiben stehen, `jb` bleibt auf der Seite (nie die Anmeldeseite, nie ein Board), und nach der Korrektur gelingt der Wechsel; abgetastet über alle Fehlercodes der API-Beschreibung von `PUT /api/wer/passwort` und über hell, dunkel und 360 px; während des Sendens ist „Passwort ändern“ gesperrt (Doppelklick und doppeltes Enter bei verzögertem Server senden genau eine Anfrage); `mi` ohne Pflicht öffnet „Passwort ändern“ im Kontomenü und sieht keinen Hinweis auf ein vergebenes Passwort. (Browser mit verzögertem Server und festgelegten Antworten je Code; Fehlerpfad durch die Oberfläche)

### Eintritt und Austritt

- [ ] Gegeben `jb` steht nach der Anmeldung auf der Pflichtseite und hat zuvor `#/board/entwicklung` aufgerufen, wenn er neu lädt, mit „Zurück“ geht oder `#/konto/passwort` bzw. `#/` eingibt, dann zeigt jede Position wieder die Pflichtseite (nie ein Fehlerbild eines gesperrten Weges) und die Adresse bleibt unverändert; nach dem Wechsel gibt es keinen Erfolgsbildschirm, die Ansage „Passwort geändert.“ erscheint, die zuletzt aufgerufene Adresse `#/board/entwicklung` zeigt sich mit Kopf, Umschalter, Navigation und dem Kontomenü mit „Passwort ändern“, der Fokus liegt auf deren Hauptfläche, und mit der Adresse `#/konto/passwort` zeigt sich deren Erfolgszustand; „Abmelden“ auf der Pflichtseite beendet die Sitzung und führt zur Anmeldeseite, und die erneute Anmeldung mit dem vergebenen Passwort zeigt wieder die Pflichtseite; läuft die Sitzung ab (401), erscheint die Anmeldeseite mit „Deine Sitzung ist abgelaufen.“; glaubt die Oberfläche, es gebe keine Pflicht (Test: `GET /api/wer` mit `mussPasswortAendern` falsch beantwortet, der Server sperrt), und ein Aufruf bekommt 403 `passwort.wechsel-erforderlich`, erscheint dieselbe Pflichtseite statt eines Fehlerbildes. (Browser; Neuladen an jeder Position, zwei Tabs mit derselben Sitzung)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0045 und A00022, A00041:

- Topic `Benutzer`: `Source/KanbanE.BL/Benutzer/` — Auflösung der Sitzung liest das Merkmal (`BenutzerRepository`, `GespeicherteSitzung`, `Sitzung`); `Aendern/` (`Passwortaenderung`, `Passwortaenderungsausgang`, `BenutzerRepository.Passwortaenderung`) kennt Pflicht, `Unveraendert` und die Historienzeile (Schreiber bleibt `Ereignisse/BenutzerEreignisRepository`).
- Host: `Source/KanbanE.Web/Anmeldung/` — neu `Passwortpflicht.cs` (Metadatum, Prüfung), `Anmeldepflicht.cs` (eine Prüfung), `Anmeldeendpunkt.cs`, `Werantwort.cs`, `Passwortendpunkt.cs`; `Api/Wegtransformer.cs` (403-Code der Beschreibung); `Strom/EreignisstromEndpunkt.cs` (Herzschlag).
- Oberfläche: `Source/KanbanE.Web/wwwroot/` — `seite.js` (Haken in `frage`), `anmeldung.js` (Seitenzustand), `passwort-aendern.js` (Formular), `index.html` und Stil.
- Tests: `Source/KanbanE.BL.IntegrationTests/Benutzer/` (Auflösung, Wechsel mit Haken, SQL-Abtastung), `Source/KanbanE.AcceptanceTests/Testfaelle/Benutzer/` samt Testsprache und Treibern (`BenutzerAnlegen`, `Anmeldeseite`).
- Wireframe: [D0003](../Dokumentation/Wireframes/D0003.dc.html), neuer Abschnitt „Passwortpflicht“ (der gestalter zeichnet ihn vor dem Bau von B0438; Freigabe des PO); Vorlage `Dokumentation/Auftrag/Wireframes/Anmelden.html`, Abschnitt „Neues Passwort festlegen“.

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0433–B0439); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Ausweis auflösen** (B0433)
   - 1.1 `LiesSitzungNachIdHash` liest `MussPasswortAendern` in derselben Zeile mit, `Sitzung` baut `AngemeldeterBenutzer` damit; die Key-Auflösung tut es schon
2. **Sperre** (B0434, B0435, B0437)
   - 2.1 `Anmeldepflicht`: nach Auflösung und Key-Test `MussPasswortAendern && !Passwortpflicht.GiltFuer(endpunkt)` → 403 `passwort.wechsel-erforderlich` über `WeiseAbAsync`, vor dem Körper
   - 2.2 Kennzeichnung `.AuchBeiPasswortpflicht()` an `GET /api/wer` und `PUT /api/wer/passwort`; Abtasttest über die Wegeliste
   - 2.3 `Werantwort` nennt `mussPasswortAendern`; `Wegtransformer` nennt den Code an jedem nicht anonymen, nicht freien Weg
   - 2.4 Strom: 403 vor den Köpfen; Herzschlag liest das Merkmal mit
3. **Wechsel** (B0436)
   - 3.1 Passwortregel auf `neues`; unter der Pflicht `neues == bisheriges` → `Unveraendert` (vor Bremse und Hash)
   - 3.2 Bremse, Hash lesen, `Stimmt`, neuen Hash bilden — wie R00008
   - 3.3 eine Transaktion: `UPDATE … SET PasswortHash = @neu, MussPasswortAendern = 0 WHERE Id = @id AND PasswortHash = @alt`, Ereigniszeile `benutzer.passwort-ersetzt`, `DELETE` der anderen Sitzungen
4. **Pflichtseite** (B0438): `GET /api/wer` nach Start und Anmeldung bzw. 403 an irgendeinem Aufruf (ein Haken in `seite.frage`) → Seitenzustand vor jeder Route; Formular wie I0016, dazu `passwort.unveraendert`; Erfolg → Ansage und gewählte Adresse
5. **Treiber und Testfälle** (B0439)

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Anmeldepflicht.Setze` (eine neue Bedingung); Kennzeichnung der zwei freien Wege in `Anmeldeendpunkt` und `Passwortendpunkt`; `Passwortaenderung.AendernAsync` (neuer Parameter); `seite.frage` und `anmeldung.zeigeAngemeldet` (Oberfläche).

- `Passwortpflicht` (statische Hilfe im Web-Projekt, Form von `Keyfreigabe`) — Metadatum und Frage, ob ein Weg unter der Pflicht frei ist.
  - `static bool GiltFuer(Endpoint? endpunkt)`; Erweiterung `TBuilder AuchBeiPasswortpflicht<TBuilder>(this TBuilder builder)`
- `AngemeldeterBenutzer` (DTO, immutable) — trägt `MussPasswortAendern` schon; wird jetzt auch für Sitzungen gefüllt.
- `Passwortaenderung` (Interactor) — bekommt die Pflicht der aufrufenden Sitzung als Eingabe.
  - `Task<Passwortaenderungsergebnis> AendernAsync(int benutzerId, string aktuellerIdHash, string bisheriges, string neues, bool mussWechseln, CancellationToken ct)`
- `Passwortaenderungsausgang` (Enumeration) — neu: `Unveraendert`.
- `IPasswortaenderungsrepository` / `BenutzerRepository` (Operation, Ressourcenzugriff, wirft) — das Ersetzen setzt `MussPasswortAendern = 0` und schreibt die Ereigniszeile nur, wenn die Pflicht galt.
- `Werantwort` (DTO, immutable) — neu `bool MussPasswortAendern`.

### Änderungen an bestehenden Klassen

- `BenutzerRepository.LiesSitzungNachIdHash`, `GespeicherteSitzung`, `Sitzung`: das Merkmal wird mitgelesen und durchgereicht.
- `Anmeldepflicht`: eine Prüfung; `Anmeldeendpunkt`, `Passwortendpunkt`: Kennzeichnung bzw. Ausgang `Unveraendert` → 400 `passwort.unveraendert`, Protokoll `pflicht=`.
- `Wegtransformer.ErgaenzeAbweisungen`: 403 `passwort.wechsel-erforderlich` je Weg.
- `EreignisstromEndpunkt`: Herzschlag nutzt das Merkmal aus `PruefeOhneVermerkAsync`.
- `seite.js`, `anmeldung.js`, `passwort-aendern.js`, `index.html`: Pflichtseite.

### Bauhinweise für den entwickler

- **Rebase**: `karte/17` enthält `main` (Stand `d97ed7c` mit #188, I0185–I0187); `BenutzerAnlegenTests`, `BenutzerverwaltungBrowserTests` und der Treiber `Anmeldeseite` sind da. Gelesen, nicht gefahren: nach der Anmeldung von `jb` rufen die Bestandsfälle nur Anmeldung und `GET /api/wer` — sie bleiben grün; der Baustein „meldet sich an und ersetzt das vergebene Passwort“ kommt in B0439 und wird dort benutzt, wo ein Fall nach der Anmeldung einen anderen Weg ruft. Fälle mit Fixtures über `Benutzeranlage` (SQL, `MussPasswortAendern = 0`) bleiben unberührt.
- **Test zuerst**, in dieser Reihenfolge: Auflösung (B0433, Integration) → Abtastung der Sperre mit Positivkontrolle und Lesezähler (B0434, rot vor der Prüfung) → `Wer` und Beschreibung (B0435) → Wechsel mit Haken (B0436) → Strom (B0437) → Oberfläche (B0438, nach Artboard und Freigabe) → Treiber (B0439) wächst mit jedem Teil; jeder neue Test war einmal rot.
- **Abtasttest über die Routentabelle**: die freie Menge ist ein fester Diff {`GET /api/wer`, `PUT /api/wer/passwort`} neben den anonymen Wegen; schaltet jemand die Prüfung ab oder kennzeichnet einen Weg, wird der Test rot (Mutantenprobe „Prüfung abgeschaltet“ am Ende ist Sache des entwicklers, nicht Teil der Anforderung). Wegeliste aus `GET /api/endpunkte`, nicht aus einer festen Liste im Test.
- **Wettlauf mit Haken**, nicht mit Threads (Gelerntes „Prüfen-dann-Handeln“): der Haken sitzt zwischen dem Lesen des Hashs und dem `UPDATE` im Repository; dazwischen setzt der Test das Neusetzen (Testumgebung: neuer Hash, Pflicht 1, Sitzungen gelöscht).
- **Pflicht an einem bestehenden Benutzer**: die Testumgebung setzt `MussPasswortAendern = 1` und löscht die Sitzungen des Benutzers (Stand nach „Neusetzen“); `jb` entsteht über `POST /api/benutzer` bzw. die Maske. Kein Test setzt die Pflicht bei einem Benutzer mit offener Sitzung (die Invariante „Merkmal nur zusammen mit Löschen aller Sitzungen“ verbietet es).
- **Reihenfolge `unveraendert`**: Passwortregel, dann `unveraendert`, dann Bremse (ADR-0045 sagt „vor Bremse und Hash“; die Stellung zur Passwortregel ist Empfehlung des planer, siehe „Offene Fragen“). Kriterien verwenden nur gültig lange gleiche Paare.
- **Oberfläche**: ein Seitenzustand ohne neue Adresse, Vorrang vor `zeigeKontoroute`; der Haken für 403 sitzt **einmal** in `seite.frage`, nicht je Aufrufer; nach dem Wechsel öffnet die Oberfläche den Strom wie nach der Anmeldung. Fokus beim ersten Anzeigen auf Touch ohne Ring (Muster D0003). Browser-Tests mit verzögertem Server (nicht mit einem Fake, der sofort antwortet), Neuladen an jeder Position und mit zwei Tabs; Testdaten ohne fremde Suchbegriffe.
- **Eingaben im Log**: Probe mit Markenpasswort (z. B. „Marke-7f3a-Passwort“ als neues Passwort), Protokoll und Historie durchsuchen; Positivkontrolle: die Marke steht im gesendeten Körper.
- **Body-Grenze**: keine neue Körperlesung; Grenzprobe (16 KiB + 1 Byte) an einem gesperrten Weg → 403, am Wechselweg → 413.
- **Texte**: die Wortlaute aus dem freigegebenen Artboard (nicht aus dem Code geraten); `passwort.unveraendert` am Feld „Neues“ wörtlich „Wähle ein anderes Passwort als das vergebene.“.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- Die Entscheidung „Weg frei unter der Pflicht“ (`Passwortpflicht.GiltFuer`) und die Abtastung der SQL-Texte (Pflicht gesetzt nur beim Anlegen und Neusetzen, zurückgesetzt nur im Wechsel).
- Die Regel „neues gleich bisheriges nur unter der Pflicht“ (Groß-/Kleinschreibung, gültige Länge).

**Integration:** Auflösung mit Merkmal und Abfragezähler (B0433); `Passwortaenderung` und Repository auf SQL Server mit Haken (Neusetzen dazwischen, zwei Wechsel, Rollback der Historienzeile) und zählender Naht für Hashes und Bremse; Strom mit Herzschlag.
**E2E:** API-Akzeptanz für die Wege (Abtastung der Wegeliste, Statuscodes, Beschreibung, Keys); Browser nur für Browser-Eigenes (Seitenzustand, Fehlerzustände, Fokus, Adresse, Neuladen, zwei Tabs, Netzwerkzähler) und den Erstweg des Wechsels.

## Abhängigkeiten

- Abhängig von: R00012 Benutzer anlegen (I0019, grün: die Pflicht entsteht dort), R00008 Eigenes Passwort ändern (I0016, grün: Wechselweg und Formular), R00005 Anmelden und abmelden (I0014: Sitzung, Anmeldepflicht), R00011 Fehlversuche bremsen (I0015), R00034 API-Key anlegen (I0028, Weg und Auflösung auf `main`; die Seite „Eigene API-Keys“ B0391 ist nicht nötig), R00035 (die Liste zeigt „aktiv“ bzw. „muss Passwort ändern“); ADR-0045, ADR-0018, ADR-0020, ADR-0042, ADR-0043, A00021, A00022, A00041, A00081, A00091, A00092, X00003; **vor dem Bau**: Artboard D0003 Abschnitt „Passwortpflicht“ mit Freigabe des PO (für B0438) und die Angriffsmatrix `Angriffsmatrix-I0017.md`.
- Berührt parallel: Karte #20 (I0020 „Passwort neu setzen“ setzt dieselbe Pflicht und löscht dabei alle Sitzungen; der SQL-Abtasttest „Pflicht gesetzt nur im Anlegen und im Neusetzen“ wird dort erweitert); Karte #28 (API-Keys, B0391 Seite) und Karte #189 (`wwwroot/maske-bausteine.js`, nicht berührt).
- Blockiert: nichts hart; I0020 sollte I0017 in `Braucht` aufnehmen, damit „muss es bei der nächsten Anmeldung ersetzen“ eine Durchsetzung hat (Empfehlung an den Director).

## Offene Fragen

Keine blockierenden; vorläufig gilt jeweils die Empfehlung (planer, Karte #17):

- **Reihenfolge Passwortregel und „ungleich dem vergebenen Passwort“** (architekt): ADR-0045 entscheidet „vor Bremse und Hash“, nicht „vor oder nach der Passwortregel“. Empfehlung und Stand dieser Anforderung: nach der Regel; die Kriterien nutzen nur gültig lange gleiche Paare, ADR-Text ergänzen.
- **Pflicht an einem bestehenden Benutzer** (Director/Karte #20): in der Anwendung entsteht sie heute nur beim Anlegen. Empfehlung: die Testumgebung stellt sie her; I0020 ersetzt den Aufbau durch den echten Weg und ergänzt den SQL-Abtasttest.
- **Hinweis in der Maske „Passwort neu setzen“** (gestalter, Karte #20): die Maske sagt dem Superadmin, dass die Keys des Benutzers bis zum Wechsel pausieren (PO 2026-12-02). Gehört zu #20, nicht zu dieser Anforderung.
- **Glossar** (fachspezialist): „Passwortpflicht“ als Name der Pflicht aus D00043 „Erstpasswort“; D00043 beschreibt I0017 noch als künftig. Nach dem Bau nachziehen, kein neuer Eintrag.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine. (Zur Betriebsregel: wer ein vergebenes Passwort kennt, kann den Wechsel vor dem Berechtigten ausführen; Gegenmittel ist „Passwort neu setzen“, I0020.)

## Warum löst diese Anforderung das Problem?

Auslöser: seit #188 legt der Superadmin Benutzer im Browser an und vergibt ein Passwort, aber `jb` kommt nach der Anmeldung ohne Wechsel an Startseite und `GET /api/boards` — die Spalte `MussPasswortAendern` wird nur geschrieben, nie gelesen, und auch das eigene Ändern setzt sie nie zurück. Prüft kanbanE den Zustand des Ausweises an der einen Stelle der Anmeldepflicht und sperrt jeden Weg, der nicht ausdrücklich frei ist, dann kann ein Benutzer mit vergebenem Passwort nichts tun außer es zu ersetzen, und zwar mit Sitzung wie mit Key; weil der Wechsel Passwort und Pflicht in derselben Anweisung zurücksetzt und das neue Passwort nicht das vergebene sein darf, kennt der Superadmin danach kein Geheimnis des Benutzers mehr. Die Pflichtseite im Browser macht aus der Sperre eine Handlung statt einer Reihe von Fehlerbildern: der Mensch sieht gleich nach der Anmeldung, was zu tun ist, und landet mit „Zurück“ oder Neuladen nie an einem gesperrten Weg. Dass die Sperre am Weg gekennzeichnet werden muss statt in einer Liste zu stehen, schützt vor dem Fehler, den diese Karte beheben soll: ein neuer Weg, den niemand bedacht hat, ist ohne Zutun zu.

## Missing-Docs

- Keine.

## Notizen

**Optionen des Schnitts** (Skill `optionen-vor-entscheidung`; die technischen Optionen — Ort der Sperre, Statuscode, Oberfläche, Keys — stehen mit Begründung in ADR-0045):

| | A: eine Interaction „Vergebenes Passwort ersetzen“ (gewählt) | B: erst Sperre und Wechsel (API), dann Pflichtseite | C: erst Pflichtseite, dann Sperre |
|---|---|---|---|
| Nutzbar nach dem ersten Slice | `jb` kann sich anmelden und das Passwort wechseln | API-Nutzer ja; im Browser ein Ladefehler statt Anleitung | nur ein Hinweis, die Pflicht gilt nicht |
| Parallel baubar | Bubbles B0433 bis B0437 und B0438 nach dem Artboard | nein: ohne Seite wäre die Instanz im Browser unbenutzbar | nein |
| Größe | 7 Bubbles, unter der Faustregel 8 | 5 und 2 Bubbles | 2 und 5 Bubbles |
| Risiko | gering; die Seite wartet auf das Artboard, der Rest nicht | Betreiber sieht zwischendurch einen gesperrten Browser | Pflicht ohne Durchsetzung ist wirkungslos |

Empfehlung und Entscheidung: A — Sperre und Pflichtseite sind zwei Hälften derselben Handlung („Notiz: Ein Ablauf, zwei Wege“); die Sperre allein sperrt den Menschen aus, die Seite allein ist ein Hinweis. B wäre zulässig, wenn der Browser bis zum Artboard bewusst gesperrt bliebe — das würde die Instanz zwischendurch unbenutzbar machen.

**Verworfene Alternativen:**
- Eine Zeile je Weg in einer Pfadliste statt Metadatum (ADR-0045, Frage 1 B): zweite Stelle, vergessene Pfade offen.
- 409 oder 401 statt 403 (ADR-0045, Frage 2): 401 zerstörte die Pflichtseite, 409 meint bei diesem Projekt den Zustand der Instanz.
- Pflichtdialog oder Weiterleitung auf `#/konto/passwort` (ADR-0045, Frage 3): Zielverlust und Zurück-Schleife.
- Keys unter der Pflicht widerrufen oder unberührt lassen (PO 2026-12-02): pausieren hält „Keys bleiben“ und die Pflicht zugleich.
- Ein Kriterium je Fehlercode der Pflichtseite: zusammengelegt zu einem abgetasteten Kriterium (Gelerntes „Allquantor-Kriterien abtasten“), damit es bei sechs Kriterien bleibt.

**Außerhalb dieser Anforderung:** Passwort neu setzen und seine Maske (I0020), Verlaufsanzeige „Vergebenes Passwort ersetzt“ (I0020), Seite „Eigene API-Keys“ (I0028, B0391), Einladen und Rechte (I0087), Anmeldeantwort mit der Pflicht (die Oberfläche fragt `GET /api/wer`), Ablauf des vergebenen Passworts nach einer Frist (nicht vorgesehen), Hinweis in der Maske „Passwort neu setzen“, dass Keys pausieren (I0020).

**Umfang** (`/planung zaehlen`, gezählt aus der Hypothesen-Zählung der Untergrenzen, ungemessen): I0017 = 7 Bubbles: 3 Standard (~2 h), 4 unklar (2–4 h). Rest: 6 h klar + 8–16 h unklar = 14–22 h (3 × 2 + 4 × 2–4) · Richtwerte (ungemessen). Nicht bis Bubble geplant: nichts — I0017 ist bis Bubble verfeinert.
