---
id: R00036
status: Neu
datum: 2026-12-02
---

# R00036: Passwort eines Benutzers neu setzen — Wirkung, Verlauf und Maske

## Beschreibung

Hat `jb` sein Passwort vergessen, setzt der Superadmin ihm in den Einstellungen der Instanz unter „Benutzer“ ein neues — im Dialog „Passwort neu setzen“, auf Wunsch mit einem erzeugten Vorschlag zum Kopieren. Danach gilt nur noch das neue Passwort: alle Sitzungen von `jb` enden, die Anmeldebremse für `jb` ist zurückgesetzt, und `jb` muss das vergebene Passwort bei der nächsten Anmeldung ersetzen (Passwortpflicht, R00039). Die API-Keys von `jb` bleiben bestehen, pausieren aber bis zum Wechsel; der Dialog sagt das dem Superadmin vorher. Der Verlauf eines Benutzers zeigt, wann und durch wen sein Passwort gesetzt wurde — auch ein Notweg am Server.

Diese Anforderung deckt Karte #20 ab (I0020, ADR-0043 Frage 4 A, ADR-0045). Sie setzt auf Liste und Dialograhmen aus R00035 auf (Karte #188) und auf die Passwortpflicht aus R00039 (Karte #17); „Benutzer löschen“ (I0021, Karte #21) bleibt außerhalb. **Diese Anforderung enthält keine Migration** (`MussPasswortAendern` und `dbo.BenutzerEreignis` bestehen).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Benutzer mit Rechten je Board, ein Superadmin für die Instanz), Nutzer und Nutzen („Der Superadmin betreibt die Instanz: Benutzer …“), Leitplanke 3 (Oberfläche spricht nur über die REST-API; Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt: Keys bleiben Identitäten), 7 (eine schreibende Aktion, eine Transaktion), 11 (nie Passwörter im Protokoll) und 15 (nur HTTPS); dazu der Auftrag des Betreibers „vollständige und nutzbare GUI“ (2026-12-01).

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md)
- [Erstpasswort](../Dokumentation/Domaenenwissen/D00043-erstpasswort.md) (die Pflicht zum Ersetzen; hier auch nach dem Neusetzen)
- [Sitzung](../Dokumentation/Domaenenwissen/D00013-sitzung.md)
- [API-Key](../Dokumentation/Domaenenwissen/D00019-api-key.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` („Superadmin“) und Ablageordner festgelegt (zentrale Hilfe der Testsprache); `mi` ist ein angemeldeter Benutzer ohne Superadmin-Recht. `jb` „Jonas Bauer“ legt der Superadmin über die Anwendung an (Maske oder `POST /api/benutzer`) mit „Startpasswort-2026“ und `jb` ersetzt es durch „jb-eigenes-passwort-4711“ (R00039) — damit ist `jb` `aktiv`, kann Sitzungen öffnen und einen Key „skript“ anlegen (R00034). Die Sperre durch fünf falsche Anmeldungen erzeugt der Test über die Anmeldung (R00011).

### US-1

**Der Superadmin setzt `jb` ein neues Passwort**

Als Superadmin, der die Instanz für ein Team im LAN betreibt, möchte ich Jonas Bauer, der sein Passwort vergessen hat, in der Liste der Benutzer ein neues Passwort setzen — notfalls mit einem erzeugten Vorschlag, den ich ihm weitergebe —, damit er wieder arbeiten kann, ohne dass ich die Datenbank öffne oder ein zweites Konto für ihn anlege.

**Szenario: Passwort mit Vorschlag setzen**
- **Gegeben** `sa` ist angemeldet und öffnet „Benutzer“; „Jonas Bauer“ steht als `aktiv` in der Liste, bei `sa` selbst gibt es kein „Passwort setzen“
- **Wenn** ich bei „Jonas Bauer“ „Passwort setzen“ wähle, den Hinweis lese, „Vorschlag erzeugen“ wähle, „Kopieren“ wähle („Kopiert.“) und sende
- **Dann** schließt der Dialog, die Zeile zeigt „muss Passwort ändern“, und `jb` meldet sich mit dem erzeugten Wert an, gefolgt von der Pflicht, ihn zu ersetzen
- **Und** der Hinweis vor dem Senden nennt, dass `jb` das neue Passwort bei der nächsten Anmeldung ersetzen muss, dass alle seine Sitzungen enden und dass seine API-Keys pausieren, bis er es ersetzt hat

### US-2

**Der alte Zugang endet, das neue Passwort gilt sofort**

Als Jonas Bauer, der sich mit seinem alten Passwort auf mehreren Geräten angemeldet hatte und es nun vergessen hat, möchte ich, dass nach dem Neusetzen durch den Superadmin nur noch das neue Passwort gilt und ich es sofort benutzen kann, auch wenn ich mich vorher mehrfach vertippt hatte, damit mir niemand mit dem alten Passwort oder einer alten Sitzung folgt und ich nicht warten muss.

**Szenario: Sitzungen, Sperre und Pflicht**
- **Gegeben** `jb` hat „jb-eigenes-passwort-4711“, zwei offene Sitzungen, den Key „skript“ und ist nach fünf falschen Anmeldungen gesperrt
- **Wenn** der Superadmin ihm „Neues-Passwort-2026“ setzt
- **Dann** liefern beide Sitzungen 401, die Anmeldung mit „jb-eigenes-passwort-4711“ scheitert, die mit „Neues-Passwort-2026“ gelingt sofort und verlangt zuerst ein neues Passwort
- **Und** der Key „skript“ ist nicht widerrufen, liefert aber bis zum Wechsel 403 `passwort.wechsel-erforderlich` an jedem Weg, den ein Key sonst erreichen dürfte, außer `GET /api/wer`; an Wegen nur mit Sitzung (zum Beispiel `GET /api/wer/keys`, `GET /api/benutzer/jb/verlauf`) antwortet er weiter 403 `anmeldung.sitzung-erforderlich`, die Grenze gilt vorher und bleibt

### US-3

**Der Superadmin sieht, wer wann ein Passwort gesetzt hat**

Als Superadmin möchte ich im Verlauf eines Benutzers lesen, wann sein Passwort gesetzt wurde und durch wen — auch durch den Notweg am Server —, damit ich bei einem Streit „Wer hat mein Passwort geändert?“ eine Antwort habe.

**Szenario: Verlauf von `jb` und von `sa`**
- **Gegeben** `sa` hat `jb` um 09:10 angelegt und um 10:14 ein neues Passwort gesetzt; `jb` hat es danach ersetzt; der Notweg am Server hat das Passwort von `sa` neu gesetzt
- **Wenn** ich in der Liste bei „Jonas Bauer“ „Verlauf“ wähle
- **Dann** stehen drei Zeilen, die neueste zuerst: „Vergebenes Passwort ersetzt“ durch „Jonas Bauer (jb)“, „Passwort neu gesetzt“ durch „Superadmin (sa)“, „Benutzer angelegt“ durch „Superadmin (sa)“, je mit Datum und Uhrzeit
- **Und** der Verlauf von `sa` zeigt „Passwort neu gesetzt“ durch „Notweg am Server“, und nirgends steht ein Passwort oder ein Hash

### US-4

**Wer kein Superadmin ist, setzt kein Passwort — auch nicht das eigene über diesen Weg**

Als Benutzer `mi` ohne Superadmin-Recht möchte ich kein Passwort anderer setzen können, und das des Superadmin lässt sich nur am Server oder von ihm selbst über „Passwort ändern“ ändern, damit ein gestohlenes Cookie oder ein falscher Aufruf kein Passwort ohne das bisherige ersetzt.

**Szenario: Kein Recht, Superadmin als Ziel**
- **Gegeben** `mi` ist angemeldet; `sa` ist angemeldet
- **Wenn** `mi` das Passwort von `jb` oder von sich selbst setzen will bzw. `sa` das Passwort von `sa`
- **Dann** antwortet kanbanE `mi` mit 403 `recht.fehlt` (auch für das eigene Kürzel, ohne etwas zu lesen oder zu ändern), und `sa` für `sa` mit 409 `benutzer.superadmin-nur-notweg`; jeweils bleiben Passwort und Sitzungen unverändert

## Funktionale Anforderungen

- `PUT /api/benutzer/{kuerzel}/passwort` mit `{neues}` ist dem Superadmin mit Sitzung vorbehalten; Antwort 204 ohne Körper, `Cache-Control: no-store`, kein `Set-Cookie`. Das Kürzel kommt allein aus dem Pfad; kein Körperfeld setzt Kürzel, Rolle oder die Pflicht.
- Das neue Passwort folgt der Passwortregel von R00012 (12 bis 128 Zeichen, nicht getrimmt); die Regel wird vor jedem Hash geprüft (`passwort.zu-kurz`, `passwort.zu-lang`).
- Das Neusetzen setzt in **einer** Transaktion das Passwort (bedingungslos, kein Vergleich auf den alten Wert), `MussPasswortAendern = 1`, löscht **alle** Sitzungen des Ziels und schreibt genau eine Zeile `benutzer.passwort-gesetzt` mit dem Superadmin als Handelndem und nur der Zahl der beendeten Sitzungen; nach dem Commit sind die Fehlversuche des Ziels zurückgesetzt. Die Keys des Ziels bleiben bestehen (PO 2026-12-02).
- Ziel `sa` ist 409 `benutzer.superadmin-nur-notweg` (kein Hash gerechnet), ein unbekanntes Kürzel 404 `benutzer.unbekannt`; ein Kürzel `suche` trifft nie die Benutzersuche.
- Reihenfolge der Abweisungen: 401 `anmeldung.erforderlich` → 403 `anmeldung.sitzung-erforderlich` (Key) → 403 `recht.fehlt` (vor Körper, Form und Datenbank) → 415 `anfrage.kein-json` → 413 `anfrage.zu-gross` → 400 `anfrage.ungueltig` bzw. die Passwortregel → 404 → 409.
- `GET /api/benutzer/{kuerzel}/verlauf?limit=` ist dem Superadmin mit Sitzung vorbehalten; Antwort `{eintraege: [{zeitpunkt, art, durch, zusatz}]}`, neueste zuerst, `limit` 1 bis 100 (Vorgabe 20; sonst 400 `lesen.limit-ungueltig`); `art` ist der Ereignisname (`benutzer.angelegt`, `benutzer.passwort-gesetzt`, `benutzer.passwort-ersetzt`, `benutzer.passwort-notweg`), `durch` ist `{kuerzel, name}` des Handelnden oder `null` für den Notweg am Server, `zusatz` enthält nur Zahlen — nie Hash, Passwort oder Anmeldename.
- Die Liste (R00035) zeigt nach dem Neusetzen den Zustand `muss-passwort-aendern`; die Oberfläche bietet „Passwort setzen“ nur bei Benutzern, die nicht Superadmin sind, und „Verlauf“ bei jedem Benutzer.
- Die Oberfläche zeigt den Verlauf mit den Namen der Arten („Benutzer angelegt“, „Passwort neu gesetzt“, „Vergebenes Passwort ersetzt“) und eine unbekannte Art als Text.

## Nicht-funktionale Anforderungen

- Sicherheit: **Neue Zugriffsgrenze** (Zugang entziehen und Pflicht setzen für fremde Benutzer). Die Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0019-I0021.md` Zeilen H1–H17 (vorgemerkt für diese Karte) und die Zeilen F7, H1, H4 und E3 der Matrix zu R00039 werden mit dem Bau aktiviert; jede Muss-Zeile ist ein Test zuerst. Nach dem Commit entsteht aus dem alten Passwort keine Sitzung mehr (deterministischer Haken, keine Threads).
- Arbeit begrenzt: Ein Neusetzen berechnet **einen** Hash und nur nach bestandener Form-, Ziel- und Superadmin-Prüfung; der Verlauf liest höchstens `limit` Zeilen, gezählt an der einen Lesestelle — keine Wanduhrgrenze im Gate (Zeitkriterien: Mechanismus und Endzustand, nicht die Dauer).
- Protokoll: `benutzer.passwort-gesetzt kuerzel=<k>` je Erfolg, `benutzer.verwaltung-abgewiesen grund=<kein-recht|ungueltig|unbekannt|superadmin|kein-json|zu-gross>` je Abweisung; nie das Passwort, nie ein Hash, nie der Anmeldename (Leitplanke 11).
- Körpergrenze: nur `PUT …/passwort` liest einen Körper — Bestand `Jsonanfrage.HoechstgroesseInByte` (16 KiB); `GET` liest keinen.
- Barrierefreiheit und Darstellung nach D0004 (Artboard): vollständig per Tastatur bedienbar, hell, dunkel, ab 360 px; Dialog modal mit Fokusführung wie „Benutzer anlegen“.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. Wo „Browser“ steht, ist es Browser-Eigenes (Darstellung, Tastatur, Fokus, Fehlerpfad durch die Oberfläche, Passwort nirgends), kein Hot Path. Alle Kriterien sind heute rot: die Wege und die Dialoge gibt es nicht. Wortlaute der Meldungen und Hinweise stammen aus dem vom product-owner freigegebenen Artboard D0004 (Abschnitt „Benutzer“, Zustände `#benutzer-passwort-setzen`, `-passwort-zu-kurz`, `-passwort-zu-lang`, `-passwort-vorschlag-erzeugt`, `#benutzer-verlauf`, `#benutzer-verlauf-benutzer`); die Kriterien halten fest, **wo** eine Meldung erscheint. **Ausnahme:** der Hinweis zu den Keys steht dort heute als „Vorhandene API-Keys bleiben gültig.“ und ist nach PO 2026-12-02 überholt (siehe „Offene Fragen“); der Test prüft den nachgezeichneten Wortlaut und nie den alten Satz.

### Passwort neu setzen (Wirkung und Grenzen)

- [ ] Gegeben `jb` mit „jb-eigenes-passwort-4711“, zwei offenen Sitzungen, dem Key „skript“ und nach fünf falschen Anmeldungen gesperrt, `sa` und `mi` mit eigener Sitzung, wenn der Superadmin `PUT /api/benutzer/jb/passwort` mit „Neues-Passwort-2026“ sendet, dann gilt in allen drei Teilen:
  - **Wirkung**: kanbanE antwortet 204; beide Sitzungen von `jb` liefern bei der nächsten Anfrage 401, die Sitzung von `mi` bleibt gültig; die Anmeldung mit „jb-eigenes-passwort-4711“ scheitert mit 401, die mit „Neues-Passwort-2026“ gelingt sofort trotz der Sperre, und `GET /api/wer` nennt `mussPasswortAendern` wahr; die Liste zeigt `jb` mit `muss-passwort-aendern`; der Key „skript“ ist nicht widerrufen (`GET /api/wer` mit Key 200), liefert aber an jedem anderen Weg, den ein Key sonst erreichen dürfte, 403 `passwort.wechsel-erforderlich`, an Wegen nur mit Sitzung (`GET /api/wer/keys`, `GET /api/benutzer/jb/verlauf`) weiter 403 `anmeldung.sitzung-erforderlich` (Reihenfolge wie R00039); es gibt genau eine Verlaufszeile `benutzer.passwort-gesetzt` mit `sa` als Handelndem und der Zahl 2; mit der Marke „Marke-7f3a-Passwort“ als neuem Passwort steht sie in keiner Protokollzeile, nicht in der Antwort und nicht in der Verlaufszeile (Positivkontrolle: die Marke steht im gesendeten Körper), das Protokoll nennt `benutzer.passwort-gesetzt kuerzel=jb`.
  - **Unteilbar**: läuft eine Anmeldung von `jb` mit dem alten Passwort so, dass die Passwortprüfung vor dem Neusetzen endet und die Sitzung erst danach angelegt würde (Haken), entsteht keine Sitzung; scheitert das Löschen der Sitzungen oder das Schreiben der Verlaufszeile, sind Passwort, Pflicht, Sitzungen, Verlauf und Fehlversuche unverändert; 20 gleichzeitige Neusetzungen enden alle mit 204, es gilt das zuletzt geschriebene Passwort, es gibt 20 Verlaufszeilen und weder 500 noch eine Verklemmung; setzt ein Neusetzen dazwischen, nachdem `jb` unter der Pflicht sein Passwort für den Wechsel gelesen hat und bevor der Wechsel schreibt (Haken), endet der Wechsel mit `passwort.bisheriges-falsch`, die Pflicht bleibt, und die gelöschten Sitzungen bleiben gelöscht.
  - **Durchsetzung**: in den SQL-Texten steht `MussPasswortAendern = 1` nur im Anlegen und im Neusetzen (dort mit dem Löschen aller Sitzungen in derselben Transaktion), `= 0` nur im Wechsel.
  (Akzeptanztest über den API-Treiber; Integrationstest gegen SQL Server mit Haken und Zählern; Quelltext-Abtastung)
- [ ] Gegeben `sa`, `mi` und `jb` wie im ersten Kriterium, wenn `PUT /api/benutzer/jb/passwort` ohne Sitzung gerufen wird, dann ist es 401 `anmeldung.erforderlich`; `mi` bekommt für `jb` und für sich selbst mit 1 MiB gestückeltem Körper, mit `text/plain` und mit ungültigem JSON jeweils 403 `recht.fehlt` (nie 413, 415 oder 400), ein Key von `sa` oder `mi` 403 `anmeldung.sitzung-erforderlich`, und in allen drei Fällen bleiben Passwort, Pflicht und Sitzungen von `jb` und `mi` unverändert, ohne dass ein Hash berechnet wird; als Superadmin ergibt `sa` als Ziel 409 `benutzer.superadmin-nur-notweg` (auch mit `SA` oder `%73a` im Pfad: nie ein Hash, nie eine Änderung), ein unbekanntes Kürzel `zz` und das Kürzel `suche` 404 `benutzer.unbekannt`, ein Passwort mit 11 bzw. 129 Zeichen 400 `passwort.zu-kurz` bzw. `passwort.zu-lang`, ein fehlendes oder falsch typisiertes `neues` (Zahl, Array, `null`, doppelt) 400 `anfrage.ungueltig`, ein Körper von 16 385 Byte (mit Länge und gestückelt) 413 `anfrage.zu-gross` ohne Speicherwachstum um die Körpergröße, `text/plain` 415 `anfrage.kein-json`; 12 und 128 Zeichen sowie ein Passwort mit Randleerzeichen gelten unverändert (204), und ein Körper `{"neues":"…","kuerzel":"sa","mussPasswortAendern":false}` ändert nur `jb` und lässt dessen Pflicht gesetzt; Pfadvarianten (`JB`, `jb/`, `%6Ab`, `jb%00`, `../sa`) treffen nie einen anderen Benutzer als den benannten, abgetastet über die Hashes aller Benutzer; bei jeder Abweisung steht `benutzer.verwaltung-abgewiesen grund=…` im Protokoll, ohne Passwort; ein `PUT` mit fremdem `Origin` ist 403 `herkunft.unzulaessig`. (Akzeptanztest über den API-Treiber und die rohe Verbindung für Körper- und Pfadvarianten; Unit für die Passwortregel mit allen Grenzen)

### Verlauf

- [ ] Gegeben `sa` hat `jb` angelegt und ihm ein Passwort gesetzt, `jb` hat es ersetzt, und der Notweg am Server hat das Passwort von `sa` neu gesetzt, wenn der Superadmin `GET /api/benutzer/jb/verlauf` ruft, dann sind es 200 mit drei Einträgen, neueste zuerst (`benutzer.passwort-ersetzt` durch `jb`, `benutzer.passwort-gesetzt` durch `sa`, `benutzer.angelegt` durch `sa`), je Eintrag genau `zeitpunkt`, `art`, `durch` (`{kuerzel, name}`) und `zusatz` (beim Neusetzen nur `{beendeteSitzungen: 2}`), der Verlauf von `sa` nennt `benutzer.passwort-notweg` mit `durch` gleich `null`; bei 25 Verlaufszeilen von `jb` sind es ohne `limit` 20 Einträge, mit `limit=100` alle 25 und mit `limit=0` oder `limit=101` 400 `lesen.limit-ungueltig` (ohne Lesen); der Aufruf liest höchstens `limit` Zeilen, gezählt an der einen Lesestelle; ohne Sitzung 401, `mi` auch für das eigene Kürzel 403 `recht.fehlt` ohne Lesen, ein Key 403 `anmeldung.sitzung-erforderlich`, ein unbekanntes Kürzel 404; nirgends steht ein Hash, ein Passwort oder ein Anmeldename. In der Liste öffnet „Verlauf“ bei „Jonas Bauer“ den Dialog „Verlauf · Jonas Bauer (jb)“ mit den Spalten Zeit, Art, Durch und denselben Zeilen mit „Notweg am Server“ bei `null`; lädt der Server langsam, steht „lädt“ (nie „leer“), bei 500 eine Meldung mit „Erneut laden“, und ein Name mit dem Wortlaut `<img src=x onerror="window.__x=1">` (Marke `__x`) erscheint als Text, `window.__x` bleibt ungesetzt; Esc schließt und gibt den Fokus an „Verlauf“ zurück. (Akzeptanztest über den API-Treiber; Integrationstest mit Zähler; Browser mit verzögertem Server)

### Passwort neu setzen in der Maske

- [ ] Gegeben der Superadmin auf der Liste mit `sa` und `jb` „Jonas Bauer“ (aktiv), wenn er bei „Jonas Bauer“ „Passwort setzen“ wählt, dann öffnet der modale Dialog „Passwort neu setzen · Jonas Bauer (jb)“ mit dem Fokus im Passwortfeld und dem Hinweis, dass `jb` das neue Passwort bei der nächsten Anmeldung ersetzen muss, dass alle seine Sitzungen enden und dass seine API-Keys pausieren, bis er es ersetzt hat (nie der alte Satz „bleiben gültig“); bei `sa` gibt es kein „Passwort setzen“; sendet er „Neues-Passwort-2026“, schließt der Dialog, die Zeile zeigt „muss Passwort ändern“, der Fokus liegt auf „Passwort setzen“ der Zeile, eine Ansage nennt den Erfolg, und `jb` meldet sich mit „Neues-Passwort-2026“ an (200, Pflicht gesetzt); wählt er „Vorschlag erzeugen“ (mehrfach, mit `crypto.getRandomValues` als Zufall), stehen genau 20 Zeichen ohne 0, O, 1, l und I als Klartext im Feld (derselbe Feldbaustein wie „Benutzer anlegen“, abgetastet über 200 Vorschläge), ohne dass eine Serveranfrage entsteht, „Kopieren“ meldet „Kopiert.“ (`role=status`), und `jb` meldet sich mit dem erzeugten Wert an; nach Absenden und nach Schließen ist das Feld leer und wieder `type=password` mit `autocomplete=new-password`, und die Marke „Marke-7f3a-Passwort“ steht nicht in der Adresse, nicht in `localStorage` und `sessionStorage`, nicht im Protokoll und nicht im Verlauf (Positivkontrolle: die Marke steht im gesendeten Körper). (Browser; Anmeldung über den API-Treiber)
- [ ] Gegeben der Dialog „Passwort neu setzen“ bei `jb`, wenn der Server der Reihe nach jeden Fehlercode des Weges zurückgibt — `passwort.zu-kurz` (11 Zeichen), `passwort.zu-lang` (129 Zeichen), `anfrage.ungueltig`, `benutzer.unbekannt`, `benutzer.superadmin-nur-notweg`, `recht.fehlt` und ein unbekannter Code —, dann erscheint die Meldung in Worten am Passwortfeld bzw. als allgemeine Meldung im Dialog (ein unbekannter Code mit dem Code, nie leer; bei `benutzer.unbekannt` zusätzlich die neu geladene Liste), der Dialogtitel nennt weiter „Jonas Bauer (jb)“, das Passwortfeld bleibt nur nach den 400 stehen und ist nach 404, 409, 403 und dem unbekannten Code leer; abgetastet über alle Codes aus der API-Beschreibung des Weges; ein Server, der erst nach 2 s antwortet, bekommt bei zweimaligem schnellem „Passwort setzen“ bzw. zweimaligem Enter genau eine Anfrage (während des Sendens ist „Passwort setzen“ gesperrt) und `jb` hat danach genau ein neues Passwort; bricht die Verbindung ab, steht „fehlgeschlagen“ im Dialog, die Eingabe bleibt, und ein erneutes Senden gelingt; Esc schließt ohne Neusetzen (Fokus auf „Passwort setzen“ der Zeile), Tab und Umschalt+Tab verlassen den Dialog nicht, Enter im Passwortfeld sendet; ein Name mit Markup (Marke `__x`) im Dialogtitel erscheint als Text. (Browser mit verzögertem Server und festgelegten Antworten je Code; echte Fehler 400 und 404 über den echten Server; Tastatur)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0043 und A00092/A00093:

- Topic `Benutzerverwaltung` (nur ergänzt): `Source/KanbanE.BL/Benutzerverwaltung/` — Interactors `PasswortSetzen` und `BenutzerVerlaufLesen`, Wertregel der Verlaufsgrenze (pur), DTOs und benannte Collection für den Verlauf; die Passwortregel bleibt in `Source/KanbanE.BL/Benutzer/Passwortregel.cs`.
- Topic `Benutzer`: Operationen der Eigner mit übergebener Transaktion — Passwort und Pflicht setzen (`BenutzerRepository`), alle Sitzungen löschen (`Sitzung`), Fehlversuche zurücksetzen (`Bremse/Fehlversuchsbremse.cs`).
- Topic `Ereignisse`: `BenutzerEreignisRepository` bleibt einziger Schreiber; eine Lesefrage für den Verlauf kommt dazu.
- Host: `Source/KanbanE.Web/Benutzerverwaltung/` — Adapter für `PUT …/passwort` und `GET …/verlauf` (Metadatum „nur Sitzung“); die Wege tragen weder `.AuchMitKey()` noch das Metadatum für die Passwortpflicht.
- Oberfläche: `Source/KanbanE.Web/wwwroot/benutzer.js` und `benutzer.css` (Dialoge „Passwort neu setzen“ und „Verlauf“, Zeilenaktionen), `maske-bausteine.js` (Vorschlagsfeld und Dialograhmen aus R00035 werden wiederverwendet, nicht neu geschrieben).
- Tests: `Source/KanbanE.BL.Tests/Benutzerverwaltung/`, `Source/KanbanE.BL.IntegrationTests/Benutzerverwaltung/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Benutzerverwaltung/` samt Testsprache und Treibern (B0401 aus R00035 wird ergänzt).
- Wireframe: [D0004](../Dokumentation/Wireframes/D0004.dc.html), Abschnitt „Benutzer“ (`#benutzer-passwort-aktionen`, `-passwort-setzen`, `-passwort-zu-kurz`, `-passwort-zu-lang`, `-passwort-vorschlag-erzeugt`, `-verlauf`, `-verlauf-benutzer`, Notiz `#benutzer-notiz`); der Hinweis zu den Keys und die Zeile „Vergebenes Passwort ersetzt“ werden vor dem Bau der Oberfläche nachgezeichnet und vom product-owner freigegeben.

## Technische Überlegungen

### Ablauf

Vorplanung nach der WBS (I0020, B0402–B0406 und B0440); welche Bubbles es am Ende werden, entscheidet der entwickler beim Bauen.

1. **Neusetzen** (`PUT /api/benutzer/{kuerzel}/passwort`, B0402, B0403)
   - 1.1 Adapter: Anmeldepflicht (nur Sitzung) → Recht `Instanzrecht.DarfBenutzerVerwalten` → Körper mit `Jsonanfrage.LiesBegrenztAsync` → Form
   - 1.2 Interactor `PasswortSetzen`: Passwortregel → Ziel lesen (404; Superadmin ⇒ 409) → **ein** Hash → Transaktion
   - 1.3 Transaktion: Zeile des Ziels sperren (`UPDLOCK`), Hash ersetzen (bedingungslos), `MussPasswortAendern = 1`, alle Sitzungen des Ziels löschen (zählt `n`), `BenutzerEreignis` `benutzer.passwort-gesetzt` (`NeuerWert {"beendeteSitzungen":n}`) → Commit
   - 1.4 Nach dem Commit: Fehlversuche des Anmeldeschlüssels des Ziels zurücksetzen
2. **Verlauf** (`GET /api/benutzer/{kuerzel}/verlauf`, B0404): Recht → `limit` prüfen → Ziel lesen (404) → `BenutzerEreignis` des Ziels, neueste zuerst, höchstens `limit` Zeilen, `durch` über Person des Handelnden (`NULL` = Notweg), `zusatz` nur Zahlen aus `NeuerWert`
3. **Maske** (`benutzer.js`, B0405, B0406): Zeilenaktionen → Dialog „Passwort neu setzen“ (Feldbaustein mit Vorschlag und Kopieren) → `PUT` → Liste neu laden; Dialog „Verlauf“ → `GET` → Zeilen als Text

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Zeilenaktionen der Liste in `benutzer.js` (neben „Benutzer anlegen“); `Benutzerverwaltungsendpunkt` (Wege `MapPut` und `MapGet` neben Liste und Suche); `Anmeldepflicht` (Weg bleibt zu unter der Passwortpflicht und ohne Key).

- `PasswortSetzen` (Interactor, Integration, fängt Ausnahmen der Operationen nicht, wirft auf Fehler)
  - `Task<Passwortsetzausgang> SetzeAsync(string kuerzel, string neues, int handelnderBenutzerId, CancellationToken ct)`
- `Passwortsetzausgang` (DTO, immutable) — Ausgang `Gesetzt` (mit Zahl beendeter Sitzungen), `Unbekannt`, `SuperadminNurNotweg`, `PasswortZuKurz`, `PasswortZuLang`
- `BenutzerVerlaufLesen` (Interactor) — liest den Verlauf eines Benutzers
  - `Task<Verlaufsergebnis> LiesAsync(string kuerzel, string? limit, CancellationToken ct)`
- `Verlaufsgrenze` (Wertregel, pur) — `limit` 1–100, Vorgabe 20; liefert Wert oder Grund `lesen.limit-ungueltig`
- `Verlaufseintrag` (DTO, immutable) — `Zeitpunkt`, `Art`, `Durch` (Kürzel und Name oder `null`), `Zusatz` (Zahlen)
- `Verlaufseintraege` (benannte Collection) — `Verlaufseintraege NeuesteZuerst()`
- `Fehlversuchsbremse` (Bestand) — öffentlicher Weg zum Zurücksetzen des Eintrags eines `Zaehlschluessel`
- `BenutzerRepository` (Operation/Ressourcenzugriff, Bestand) — `SetzePasswort(tx, benutzerId, hash)` mit `UPDLOCK`; `Sitzung`-Seite `BeendeAlle(tx, benutzerId)` liefert die Zahl

### Änderungen an bestehenden Klassen

- `Benutzerverwaltungsendpunkt`: zwei Wege, Beschreibung mit allen Statuscodes, Protokollgründe (`kein-recht`, `ungueltig`, `unbekannt`, `superadmin`, `kein-json`, `zu-gross`).
- `Fehlversuchsbremse`: öffentliches Zurücksetzen (heute nur `LoescheEintrag` intern).
- `BenutzerRepository` und `Sitzung`: Neusetzen, Löschen aller Sitzungen, jeweils mit übergebener Transaktion.
- `benutzer.js`: Zeilenaktionen, zwei Dialoge; `maske-bausteine.js` unverändert genutzt.
- `Beschreibungspruefung` und API-Beschreibung: beide Wege samt Fehlern.
- Testumgebung: der Aufbau „Pflicht an einem bestehenden Benutzer“ aus R00039 (setzt `MussPasswortAendern` und löscht die Sitzungen) wird durch den echten Weg ersetzt, wo der Test ohnehin über die Anwendung geht.

### Bauhinweise für den entwickler

- **Nach I0017 bauen** (Karte #17: B0433–B0436 — Sitzungsauflösung liest die Pflicht, Sperre, Wechsel setzt zurück). Ohne sie bleibt „muss es ersetzen“ ein Kennzeichen; der Wettlauf „Wechsel gegen Neusetzen“ ist erst mit beiden prüfbar.
- **Test zuerst**, in dieser Reihenfolge: Passwortregel und Verlaufsgrenze (Unit) → Neusetzen mit Haken und Zählern (Integration gegen SQL Server) → Verlauf (Integration mit Zähler) → Adapter (Akzeptanz, rohe Verbindung für Körper und Pfade) → Oberfläche (Browser); der Treiber (B0440) wächst mit jedem Teil, jeder neue Test war einmal rot (Mutantenprobe je Wächter: Recht nach Form, Sitzungen nicht gelöscht, Pflicht nicht gesetzt, Bremse nicht zurückgesetzt, Superadmin-Prüfung entfernt, `GeloeschtAm`-lose Abfrage unberührt).
- **Matrixzeilen aktivieren**: `Angriffsmatrix-I0019-I0021.md` H1–H17 werden Tests, Zuordnung — Kriterium „Wirkung und Grenzen“, Teil Wirkung und Unteilbar: H1, H9, H10, H11, H16 sowie F7, E3 und H1 der Matrix zu R00039; zweites Kriterium (Abweisungen): H2, H3, H4, H5, H6, H7, H8, H13; Verlauf: H12, H14, H15; Maske: H17 und H12 (Passwort nirgends), K7 der Matrix zu R00039 (zwei Tabs); H4 der Matrix zu R00039 (Key anlegen während Neusetzen) ist **Sollte**, die Eingabe über eine bedingte `INSERT`-Anweisung ist eine Empfehlung der Matrix. Die Matrix selbst ändert der security-reviewer, nicht der planer.
- **Körperfeld heißt `neues`** (ADR-0043); das Beispiel in H8 der Matrix nennt `passwort` — gilt das Feld der ADR.
- **Wegekollision**: `/api/benutzer/{kuerzel}/…` darf nie die Suche (`/api/benutzer-suche`) treffen; ein Benutzer mit dem Kürzel `suche` ist gültig und trifft nur sein eigenes Ziel.
- **Zugang nach dem Commit**: kein Zwischenspeicher der Auflösung (ADR-0043, ADR-0045); der Haken sitzt zwischen Passwortprüfung und Sitzungsanlage der Anmeldung, nicht in Threads (Gelerntes „Prüfen-dann-Handeln“).
- **Offenes Fenster, benannt**: eine vor dem Neusetzen begonnene Anfrage endet normal; ein offener Ereignisstrom endet am nächsten Herzschlag (≤ 20 s, A00081).
- **Abtasttest erweitern** (R00039): die SQL-Abtastung „`MussPasswortAendern = 1` nur im Anlegen und im Neusetzen“ bekommt den zweiten Fundort samt `DELETE FROM dbo.Sitzung` in derselben Transaktion; Positivkontrolle: die Abtastung findet beide Stellen.
- **Erst nachzeichnen, dann bauen**: B0405 und B0406 erst nach dem nachgezeichneten Artboard (Hinweis „API-Keys pausieren …“, Verlaufsart „Vergebenes Passwort ersetzt“) und der Freigabe des PO; die Liste, der Dialograhmen und das Vorschlagsfeld aus R00035 bestehen auf `main`.
- **Browser-Tests**: Neuladen mitten im Laden, Doppelklick und Netzabbruch mit verzögertem Server; Testdaten ohne fremde Suchbegriffe.
- **Gelöscht**: der Benutzerzustand „gelöscht“ (409 `benutzer.geloescht`) und der Filter `GeloeschtAm IS NULL` kommen mit I0021 (Karte #21); dann erweitert #21 das Neusetzen um die Prüfung unter der Zeilensperre.
- **Keine Migration**; die Nummern der Bubbles stehen in der WBS (B0402–B0406, B0440).

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- Passwortregel (12/128, 11/129, Randleerzeichen, Unicode-Länge) wie R00012 — wird nicht neu geschrieben, nur mit dem Neusetzen als zweitem Aufrufer geprüft.
- `Verlaufsgrenze` (1, 20, 100, 0, 101, Text, leer) und die Abbildung von `NeuerWert` auf `zusatz`.

**Integration:** `PasswortSetzen` gegen SQL Server mit Haken (Löschen der Sitzungen wirft; Anmeldung zwischen Prüfung und Sitzungsanlage; Wechsel zwischen Lesen und Schreiben), Zählern (Hashes, Abfragen) und 20 gleichzeitigen Aufrufen; `BenutzerVerlaufLesen` mit Zeilenzähler (limit) und Handelndem `NULL`; SQL-Abtastung.
**E2E:** API-Akzeptanz für beide Wege (Statuscodes, Reihenfolge, Protokoll, Key-Weg); Browser nur für Browser-Eigenes (Dialoge, Hinweis, Vorschlag, Fehlerpfade, Fokus, Passwort nirgends, Verlauf als Text). Hot-Path-Kandidat ist keiner: das Neusetzen ist ein seltener Betriebsweg.

## Abhängigkeiten

- Abhängig von: R00012 Benutzer anlegen (I0019, `main`: Person, Benutzer, `Instanzrecht`); R00035 Benutzerverwaltung (I0185, `main`: Liste, Dialograhmen `benutzer.js`, `maske-bausteine.js` mit Vorschlagsfeld, `benutzer.angelegt`); R00039 Vergebenes Passwort ersetzen (I0017, Karte #17, `karte/17`, noch nicht auf `main`: Pflicht in der Sitzungsauflösung, Sperre, Wechsel); R00008 Eigenes Passwort ändern (I0016, Wechselweg); R00011 Fehlversuche bremsen; R00034 API-Key anlegen (Keys für die Probe); ADR-0043, ADR-0045, A00021, A00092, A00093; **vor dem Bau der Oberfläche**: nachgezeichnetes und freigegebenes Artboard D0004.
- Berührt parallel: Karte #21 (I0021 Benutzer löschen — dieselbe Zeilenaktion, die Zeile „gelöscht“ und die Prüfung „nicht gelöscht“ unter der Zeilensperre des Neusetzens; Verlauf zeigt dort `benutzer.geloescht`), Karte #17 (Pflicht; Tests, die sie an einem bestehenden Benutzer brauchen, setzen sie dort über die Testumgebung bis zu dieser Karte).
- Blockiert: nichts hart; I0021 baut auf demselben Dialograhmen.

## Offene Fragen

Keine blockierenden für die Wege (B0402–B0404); vorläufig gilt jeweils die Empfehlung (planer, Karte #20):

- **Artboard D0004 zeigt „Vorhandene API-Keys bleiben gültig.“** (gestalter, product-owner): PO 2026-12-02 (Karten #17 und #188) legt fest, dass die Keys bis zum Wechsel pausieren; der Dialog muss das sagen („Keys pausieren bis zum Wechsel“). Empfehlung: Zeichenauftrag an den gestalter für den Hinweis in `#benutzer-passwort-setzen`, `-passwort-vorschlag-erzeugt`-Variante „neu setzen“ und `-passwort-zu-kurz|zu-lang`, dazu die Verlaufszeile „Vergebenes Passwort ersetzt“ (`benutzer.passwort-ersetzt`, R00039) in `#benutzer-verlauf-benutzer`; Freigabe PO vor B0405 und B0406. **Blockiert die Oberfläche, nicht die Wege.**
- **Fehlercode des Verlaufslimits**: ADR-0043 nennt keinen. Empfehlung: `lesen.limit-ungueltig` (Bestand in `GET /api/boards/{slug}/…`, A00028), damit ein Client einen Code für alle Lesewege hat. Frage an den architekt (ADR-0043 ergänzen).
- **Lesewort „durch“ für den Notweg**: ADR-0043 setzt `durch` auf `null`; das Artboard zeigt „Notweg am Server“. Empfehlung: die Oberfläche übersetzt `null` so; kein Feld `notweg` in der API.
- **Glossar** (fachspezialist): „Passwortpflicht“ (Pflicht zum Ersetzen, D00043), „Neues Passwort setzen“ (Gegenstück zum eigenen Ändern) und „Verlauf eines Benutzers“ stehen nicht als Einträge.
- **Datenschutz** des Verlaufs (wer wann welches Passwort setzte): nicht entschieden; gehört auf die Sammelkarte „Ohne Mensch nicht lösbar“ (PO-Entscheidung 2026-12-01), diese Anforderung zeigt den Verlauf nur dem Superadmin.

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem?

Auslöser: wer sein Passwort vergisst, kann sich heute nicht mehr anmelden, und der Superadmin hat keinen Weg, ihm ein neues zu setzen — er kennt nur den Notweg für sein eigenes Passwort und `POST /api/benutzer`, das ein zweites Konto unter neuem Namen anlegt und Zuständigkeiten und Spuren von `jb` verliert (Kürzel und Anmeldename bleiben vergeben). Setzt der Superadmin `jb` im Dialog ein Passwort, endet jeder alte Zugang (Sitzungen weg, altes Passwort ungültig, Sperre aufgehoben), und weil dasselbe Neusetzen die Passwortpflicht setzt, kennt am Ende nur `jb` sein Passwort, nicht der Superadmin; dass die Keys bis dahin pausieren, schützt davor, dass ein Agent mit einem Konto arbeitet, dessen Passwort kein Mensch gewählt hat. Der Verlauf macht die Spur sichtbar, sodass „wer hat mein Passwort geändert?“ ohne Datenbank beantwortbar ist. Weil der Weg nur für den Superadmin mit Sitzung gilt und das eigene Passwort des Superadmin ausdrücklich ausnimmt, entsteht kein neuer Weg, über den ein gestohlenes Cookie ein Passwort ohne das bisherige ersetzen kann.

## Missing-Docs

- Keine.

## Notizen

**Optionen des Schnitts** (Skill `optionen-vor-entscheidung`; die technischen Optionen — Lesestelle, Wohnort, Passwort erzeugen oder wählen — stehen mit Begründung in ADR-0043 und ADR-0045):

| | A: eine Interaction mit Verlauf (gewählt) | B: Verlauf als eigene Interaction I0188 | C: erst die API, die Maske später |
|---|---|---|---|
| Nutzbar nach dem ersten Slice | Neusetzen und Spur im Browser | Neusetzen im Browser, Spur erst danach | nichts im Browser |
| Parallel baubar | Wege ja, Dialoge nach dem Artboard | Verlauf unabhängig | Wege ja, Maske nein |
| Größe | 6 Bubbles | 4 und 2 Bubbles, ein Treiber geteilt | 3 und 3 Bubbles |
| Risiko | Verlauf zeigt vor `benutzer.passwort-gesetzt` nur „angelegt“ und „ersetzt“ | Neusetzen ohne sichtbare Spur; eine Karte mehr für zwei Zeilen im Dialog | die Maske wird wie bei R00012 wieder vertagt |

Empfehlung und Entscheidung: A — der Verlauf zeigt vor allem die Spur dieses Neusetzens (`benutzer.passwort-gesetzt`), die Architektur (ADR-0043, „Schnitt in Karten“) ordnet ihn dieser Karte zu, und mit 6 Bubbles liegt der Slice unter der Faustregel von 8; B bliebe möglich, falls die Oberfläche am Artboard hängt (dann I0188 abspalten).

**Präzisierung 2026-12-02 (PO, Karte #20):** „an jedem Weg außer `GET /api/wer`“ meinte jeden Weg, den der Zugang sonst erreichen dürfte. Ein Key erreicht Wege nur mit Sitzung nie; dort bleibt `anmeldung.sitzung-erforderlich`, weil diese Abweisung in der Reihenfolge von R00039 vor `passwort.wechsel-erforderlich` steht. Das Programm bleibt unverändert; Entwicklertest 20-entwicklertester-1 (US-2) hatte den Wortlaut rot bewertet.

**Verworfene Alternativen:**
- Server erzeugt das Passwort und zeigt es einmal an: Klartext in einer Antwort (ADR-0043 Frage 4 B); der Vorschlag im Browser (R00035) deckt den Bedarf ohne Serverweg.
- Ein Weg für eigenes und fremdes Passwort (ADR-0018 Variante B): zwei Rechtefragen auf einer Adresse; der Superadmin könnte über seine eigene Sitzung sein Passwort ohne das bisherige setzen.
- Keys beim Neusetzen widerrufen: „vergessen“ ist keine Kompromittierung, Keys sind Identitäten von Automatisierungen (PO 2026-12-02); wer Verdacht hat, widerruft einzeln (I0029) oder löscht den Benutzer (I0021).
- Verlauf auch für das eigene Kürzel eines gewöhnlichen Benutzers: der Verlauf nennt Handelnde; ein eigener Verlauf wäre eine spätere Karte (Matrix E8).

**Außerhalb dieser Anforderung:** Benutzer löschen mit Stilllegen, der Zustand „gelöscht“ und 409 `benutzer.geloescht` (I0021, Karte #21); Passwort beim ersten Anmelden ersetzen und die Pflichtseite (I0017, R00039); Widerruf einzelner Keys und die Seite „Eigene API-Keys“ (I0029, I0028); eigenes Passwort ändern (I0016); Passwort des Superadmin über den Notweg (I0010, R00027); Entfernen oder Anonymisieren von Namen (Datenschutz, Sammelkarte); Verlauf mit Filter oder Blättern über 100 Einträge hinaus (nicht vorgesehen).

**Umfang** (`/planung zaehlen I0020`, gezählt aus der Hypothesen-Zählung der Untergrenzen, ungemessen): I0020 6 Bubbles (B0402, B0403, B0404, B0405, B0406, B0440), davon 3 Standardmuster (2 h: B0403, B0404, B0406) und 3 unklar (2–4 h: B0402 Hakenstellen, B0405 Dialog mit Fehlerabtastung, B0440 Treiber und Testfälle): 12–18 h (3 × 2 + 3 × 2–4 = 6 + 6–12). Richtwerte, keine gemessene Dauer; 6 Bubbles liegen unter der Faustregel von 8. Nicht bis Bubble geplant: nichts — I0020 ist bis Bubble verfeinert.
