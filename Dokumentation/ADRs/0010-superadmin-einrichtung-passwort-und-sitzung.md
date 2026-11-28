# ADR-0010: Einrichtung der Instanz, Passwort-Hash und serverseitige Sitzung

**Status**: Akzeptiert (Herkunftsprüfung präzisiert durch [ADR-0012](0012-anmelden-und-abmelden.md))
**Datum**: 2026-11-28
**Entscheider**: Claude (autonom, architekt, Auftrag Betreiber, Karte #12)
**Kontext-Anforderung**: — (Vision Leitplanken 6, 7, 15, Nicht-Ziel „keine E-Mails“; WBS I0012, I0014)
**Erprobt durch**: Probe 2026-11-28 (PBKDF2-HMAC-SHA512 mit `Rfc2898DeriveBytes.Pbkdf2`, .NET 10, 5 Läufe je Zahl): 100 000 Runden 79 ms, 210 000 Runden 166 ms, 600 000 Runden 475 ms je Hash auf dem Entwicklungsrechner. Die Wettlauf- und Sperrenpunkte sind Richtung und werden mit I0012 durch Integrationstests belegt.

## Kontext

Auf einer leeren Datenbank gibt es keinen Benutzer. I0012 verlangt: die Oberfläche fragt nur nach dem Passwort des Superadmins, weist alles andere außer API-Beschreibung und Instanz ab, meldet den Superadmin nach dem Setzen an und weist ein zweites Setzen ab. Damit fallen vier Fragen an, die I0014 (Anmelden), I0010 (Neusetzen auf dem Server), I0016, I0019, I0020 und I0028 erben: wie ein Passwort abgelegt wird, wo der Zustand „noch kein Superadmin“ gilt und gesperrt wird, wie zwei gleichzeitige Setz-Anfragen ausgehen, und was nach dem Setzen als Sitzung besteht (Aspekt X00003 war „ungeklärt“).

Maßstäbe aus der Vision: Leitplanke 7 (jede Schreibaktion eine Transaktion), Leitplanke 15 (nur HTTPS, `Secure`-Cookie), Nicht-Ziel „kein Passwort-Reset per E-Mail“; Lastprofil: Hashen darf eine Anmeldung nicht über etwa 300 ms treiben. ADR-0009: die BL kennt weder Web noch ASP.NET Core.

## Optionen

### Passwort-Hash

**A: PBKDF2-HMAC-SHA512 aus der .NET-Klassenbibliothek** (`Rfc2898DeriveBytes.Pbkdf2`), 210 000 Runden, 16 Byte Salz, 32 Byte Hash, abgelegt als eine Zeichenkette `pbkdf2-sha512$210000$<salz>$<hash>`.
- Vorteile: keine Abhängigkeit; von OWASP für diese Kombination mit 210 000 Runden empfohlen; Parameter stehen im Wert, eine spätere Erhöhung hasht beim nächsten Anmelden neu; BL bleibt ohne ASP.NET Core; gemessen 166 ms.
- Nachteile: nicht speicherhart, GPU-Angriffe sind billiger als gegen Argon2id; die Marge zu 300 ms beträgt auf dem Entwicklungsrechner den Faktor 1,8 — ein schwächerer Server (z. B. Einplatinenrechner) kann darüber liegen.

**B: ASP.NET Core `PasswordHasher<T>`** (Paket `Microsoft.Extensions.Identity.Core`).
- Vorteile: Format mit Versionskennung und Neu-Hash-Hinweis fertig.
- Nachteile: Fremdpaket mit Benutzertyp-Bindung für eine Zeile Kryptografie; Parameter und Wandel mit Framework-Versionen liegen nicht in unserer Hand.

**C: Argon2id** (Fremdpaket, z. B. Konscious oder Isopoh).
- Vorteile: speicherhart, Stand der Technik.
- Nachteile: Fremdabhängigkeit mit nativen oder verwalteten Eigenheiten; Speicherbedarf je gleichzeitiger Anmeldung (Parameter müssten gegen den Server abgestimmt werden); eine Probe der Paketwahl wäre nötig. Für ein Netz im LAN mit Fehlversuchsbremse (I0015) ist der Zugewinn gering.

### Sitzung im Browser

**A: Serverseitige Sitzung hinter einem zufälligen Cookie-Wert.** Tabelle `Sitzung`, der Cookie trägt 32 zufällige Byte (base64url); abgelegt wird nur der SHA-256 des Werts.
- Vorteile: Abmelden, Passwortwechsel (I0016), Löschen des Benutzers (I0021) und Neusetzen auf dem Server (I0010) machen Sitzungen sofort ungültig; keine Schlüsselverwaltung; die BL bleibt frei von ASP.NET Core; ein Treffer je Anfrage in der Datenbank ist gegen die Schranken (grobe Zeitziele) billig.
- Nachteile: eine Abfrage je Anfrage; Ablauf und Aufräumen sind eigener Code.

**B: Verschlüsseltes Cookie des Frameworks** (Cookie-Authentifizierung mit Data Protection).
- Vorteile: kein Datenbankzugriff je Anfrage, wenig eigener Code.
- Nachteile: der Schlüsselring muss einen Neustart überleben, und der Ablageordner ist erst nach I0013 festgelegt — die Sitzung nach I0012 hätte keinen sicheren Ort; Widerruf einzelner Sitzungen braucht doch eine Tabelle; zieht ASP.NET Core in die Benutzerlogik.

**C: Bearer-Token im Speicher der Seite (z. B. JWT).**
- Vorteile: kein Cookie, kein CSRF-Thema.
- Nachteile: Neuladen verliert die Anmeldung oder verlangt einen Speicher im Browser, aus dem Skript das Token lesen kann; Widerruf braucht trotzdem eine Sperrliste.

### Sperre des Einrichtungsmodus

**A: Eine Middleware im Host**, die vor dem Routing den Zustand aus der BL fragt. **B: je Endpunkt prüfen** — 166 Interactions, die eine Prüfung vergessen kann; dieselbe Begründung wie ADR-0007 B. **C: den Port erst nach der Einrichtung öffnen** (Einrichtung auf der Konsole) — widerspricht dem Auftrag („fragt im Browser“) und läge am Anmelden vorbei. Gewählt A.

## Entscheidung

**Gewählt: Hash A, Sitzung A, Sperre A.**

PBKDF2-SHA512 aus der Klassenbibliothek hält die BL klein und ohne Fremdpaket, und die gemessenen 166 ms liegen unter der Schranke. Argon2id (C) bleibt die Rückfallebene: weil Parameter und Verfahren im gespeicherten Wert stehen, kann ein späterer Wechsel beim nächsten Anmelden stattfinden, ohne Migration. Die serverseitige Sitzung ist die einzige Form, die ohne Schlüsselablage startet und Widerruf von vornherein kann — beides verlangen I0010, I0016 und I0021.

Bewusst in Kauf genommen: PBKDF2 ist gegen GPU-Angriffe schwächer als Argon2id; die Fehlversuchsbremse (I0015) und das LAN-Umfeld tragen das. Auf einem sehr schwachen Server kann ein Hash 300 ms überschreiten; dann senkt eine Konstante die Runden (mindestens 100 000, 79 ms), das Format macht das folgenlos.

## Konsequenzen

**Festlegungen, die dazugehören:**

*Ablage und Datenhoheit.* Topic `Benutzer` in `KanbanE.BL` (ADR-0009) besitzt Tabelle `dbo.Benutzer` (Id, Anmeldename, Kuerzel, Name, PasswortHash, IstSuperadmin, MussPasswortAendern, AngelegtAm) und `dbo.Sitzung` (IdHash `CHAR(64)` Primärschlüssel, BenutzerId, Beginn, ZuletztGesehen, Ablauf). Kein anderes Topic schreibt dort; andere lesen über den Einstieg des Topics. „Genau ein Superadmin“ erzwingt die Datenbank: gefilterter Unique-Index `UNIQUE (IstSuperadmin) WHERE IstSuperadmin = 1`. Der Superadmin hat festen Anmeldenamen `superadmin` und Kürzel `sa`; die Einrichtung fragt nur das Passwort (offene Frage unten).

*Passwort.* Baustein `Passwort` im Topic `Benutzer` (Hash, Prüfung, Neu-Hash-Bedarf; Zeit und Zufall über Provider). Vergleich mit `CryptographicOperations.FixedTimeEquals`. Hashen **vor** der Transaktion. Mindestanforderung als Richtung: mindestens 12 und höchstens 128 Zeichen, kein Zwang zu Zeichenklassen; eine Regel `Passwortregel`, die I0012, I0016, I0019, I0020 und I0010 teilen. Eingabe zweimal ist Sache der Oberfläche. Das Passwort steht nie in Protokoll, Fehlermeldung oder Historie.

*Einrichtungsmodus.* Zustand „Instanz ohne Superadmin“ = keine Zeile mit `IstSuperadmin = 1`; kein gespeichertes Flag, das mit der Zeile auseinanderlaufen kann. Der Einstieg `Einrichtung.Zustand()` im Topic `Benutzer` liefert ihn; ein positives Ergebnis wird im Prozess gemerkt (ein Superadmin verschwindet nie), ein negatives jedes Mal gefragt. Die Middleware im Host (`KanbanE.Web/Einrichtung/`) steht **vor** Authentifizierung und Rechten und lässt im Modus „offen“ nur durch: `GET /api/instanz`, die API-Beschreibung, `POST /api/einrichtung/superadmin` und die eingebetteten Dateien der Oberfläche. Alles andere unter `/api/` erhält 409 mit dem Fehlercode `einrichtung.offen`. Die Dateien der Oberfläche enthalten keine Daten und müssen gelangen, damit die Einrichtungsseite erscheint; die Seite zeigt nur das Einrichtungsformular, solange `GET /api/instanz` `einrichtung: "offen"` meldet (dafür wächst die Antwort des Instanz-Topics um dieses Feld). Nach der Einrichtung antwortet `POST /api/einrichtung/superadmin` mit 409 `einrichtung.abgeschlossen`.

*Wettlauf (Leitplanke 7).* Das Festlegen ist **eine** Transaktion: `INSERT` des Benutzers nur `WHERE NOT EXISTS (… IstSuperadmin = 1)` unter `UPDLOCK, HOLDLOCK`, danach die Sitzung (`INSERT` in `Sitzung`), dann Commit. Der gefilterte Unique-Index ist die zweite Linie: eine Verletzung (Fehler 2601 oder 2627) wird als 409 `einrichtung.abgeschlossen` übersetzt, nie als 500. Von zwei gleichzeitigen Anfragen gewinnt genau eine, die andere erhält denselben 409 wie ein spätes zweites Setzen. Test: zwei parallele Anfragen gegen eine Testdatenbank → eine Antwort 200, eine 409, eine Zeile.

*Sitzung (entscheidet X00003).* Ausgestellt von einem Baustein `Sitzung` im Topic `Benutzer`; I0012 stellt die erste aus, I0014 baut Anmelden/Abmelden auf demselben Baustein. Cookie `__Host-kanbanE-sitzung` (`Secure`, `Path=/`, kein `Domain` — das Präfix erzwingt es), `HttpOnly`, `SameSite=Lax`. Gültigkeit: 12 Stunden Leerlauf (gleitend, `ZuletztGesehen` wird höchstens alle 5 Minuten geschrieben), absolute Obergrenze 7 Tage. Gegen CSRF: zusätzlich zu `SameSite=Lax` weist die Grenze schreibende Anfragen mit Cookie-Sitzung ab, deren `Origin` nicht zum Host passt. Abgelaufene Sitzungen räumt ein Aufräumschritt beim Start und bei der nächsten Ausstellung auf. Neusetzen des Passworts (I0010, I0016, I0020) und Löschen des Benutzers (I0021) löschen seine Sitzungen in derselben Transaktion. API-Keys sind eine eigene Form (I0028), kein Cookie.

*Auflösung an der Grenze.* Die Authentifizierung im Host liest das Cookie, fragt die BL, und liefert `(benutzer, person, key)` an die Rechte (ADR-0007). Der Superadmin erscheint dort als Benutzer mit dem Recht `superadmin`.

**Negativ / Inkauf zu nehmen:**
- Eine Datenbankabfrage je angemeldeter Anfrage; die Schranke ist grob, der Treffer ein Primärschlüssel.
- Der Einrichtungsmodus lässt die statischen Dateien der Oberfläche durch; wer die Adresse kennt, sieht die Shell der Seite, nie Daten.
- Wer eine frische Instanz zuerst erreicht, setzt das Passwort. Das ist die Natur der Einrichtung im Browser (Auftrag); das Netz ist ein LAN mit HTTPS, die Anmeldung des Superadmins liegt beim Menschen, der die Instanz startet.

## Quellen / Bezuege

- Auftrag `Dokumentation/Auftrag/kanbanE-auftrag.md` (Superadmin, Erster Start); Vision Leitplanken 6, 7, 15; WBS I0010, I0012, I0013, I0014, I0016, I0020, I0021
- Verwandt: [ADR-0002](0002-datenzugriff-und-migrationen.md), [ADR-0007](0007-rechtepruefung-und-ereignisstrom.md), [ADR-0009](0009-solution-nach-hausvorlage-bl-nach-topics.md), Aspekte [X00003](../Architektur/Aspekte/X00003-authentifizierung-und-sitzung.md), [X00007](../Architektur/Aspekte/X00007-transaktionen-und-nebenlaeufigkeit.md)
