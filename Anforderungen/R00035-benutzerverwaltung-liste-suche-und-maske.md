---
id: R00035
status: Neu
datum: 2026-12-01
---

# R00035: Benutzerverwaltung — Benutzer auflisten, suchen und in der Maske anlegen

## Beschreibung

Der Superadmin sieht die Benutzer der Instanz in den Einstellungen der Instanz unter „Benutzer“ als Liste, grenzt sie mit einem Suchtext ein und legt einen neuen Benutzer in einem Dialog an — ohne API-Aufruf. Daneben kann jeder angemeldete Benutzer über `GET /api/benutzer-suche` einen Kollegen nach Kürzel oder Name finden (Kürzel und Name, höchstens 20 Treffer), damit ein Board-Administrator später jemanden einladen kann (I0087, Karte #87). Die Liste (`GET /api/benutzer`) bleibt dem Superadmin vorbehalten und nennt auch den Anmeldenamen und den Zustand des Benutzers.

Diese Anforderung deckt Karte #188 ab. Passwort neu setzen (I0020, Karte #20) und Benutzer löschen (I0021, Karte #21) setzen auf Liste und Dialograhmen auf und bringen ihre Wege selbst mit; **diese Anforderung enthält keine Migration** (siehe „Außerhalb“).

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Benutzer mit Rechten je Board, ein Superadmin für die Instanz; Board-Administratoren vergeben die Rechte), Nutzer und Nutzen („Der Superadmin betreibt die Instanz: Benutzer …“), Leitplanke 3 (Oberfläche spricht nur über die REST-API; Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 11 (nie Passwörter im Protokoll) und 15 (nur HTTPS); dazu der Auftrag des Betreibers „vollständige und nutzbare GUI“ und seine Frage vom 2026-12-01 („Als Superadmin sollte man das doch können, oder?“).

### Domänenbezug
- [Superadmin](../Dokumentation/Domaenenwissen/D00008-superadmin.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Anmeldename](../Dokumentation/Domaenenwissen/D00014-anmeldename.md)
- [Instanzrecht](../Dokumentation/Domaenenwissen/D00044-instanzrecht.md)
- [Erstpasswort](../Dokumentation/Domaenenwissen/D00043-erstpasswort.md) (der Zustand „muss Passwort ändern“)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` („Superadmin“) und Ablageordner festgelegt (zentrale Hilfe der Testsprache); `mi` ist ein angemeldeter Benutzer ohne Superadmin-Recht. Bestände wie „45 Benutzer“ stellt die Testumgebung her (`Benutzeranlage`), wie die 1000 Boards in R00013; ein einzelner Benutzer entsteht über die Anwendung (`POST /api/benutzer` bzw. die Maske).

### US-1

**Der Superadmin sieht alle Benutzer und findet einen**

Als Superadmin, der die Instanz für ein Team im LAN betreibt, möchte ich unter „Benutzer“ sehen, wer einen Zugang hat und in welchem Zustand, und einen Benutzer per Suchtext finden, damit ich weiß, wem ich ein Passwort setzen oder einen Zugang nehmen muss, ohne die Datenbank zu öffnen.

**Szenario: Zwei Seiten und Suchtext**
- **Gegeben** `sa`, der soeben angelegte `jb` „Jonas Bauer“ und 43 weitere Benutzer „Nutzer 01“ bis „Nutzer 43“ (45 Benutzer)
- **Wenn** ich als Superadmin „Benutzer“ in den Einstellungen der Instanz öffne
- **Dann** zeigt die Liste 40 Benutzer nach Name sortiert — „Jonas Bauer“, „Nutzer 01“ bis „Nutzer 39“ — mit Name, Kürzel, Anmeldename, Zustand und Anlegedatum; `jb` trägt „muss Passwort ändern“, `sa` „aktiv“
- **Und** die zweite Seite zeigt „Nutzer 40“ bis „Nutzer 43“ und „Superadmin“ (45 = 40 + 5)
- **Und** gebe ich „bauer“ in das Suchfeld ein, bleibt nur „Jonas Bauer“; der Suchtext „zzz“ zeigt „keine Benutzer gefunden“

### US-2

**Ein Board-Administrator findet einen Kollegen zum Einladen**

Als Administrator des Boards „Entwicklung“ (`mi`) möchte ich einen Kollegen nach Kürzel oder Name finden, damit ich ihn mit seinem Kürzel einladen kann, ohne die Liste aller Benutzer zu sehen.

**Szenario: Suche nach „j“ und „ma“**
- **Gegeben** `sa`, `jb` „Jonas Bauer“, `jk` „Julia Kern“, `ma` „Maja Roth“ und `am` „Amara Hoff“; ich bin als `mi` angemeldet
- **Wenn** ich nach „j“ suche
- **Dann** nennt die Antwort „Jonas Bauer“ (`jb`), „Julia Kern“ (`jk`) und „Maja Roth“ (`ma`: der Name enthält ein „j“), nur Kürzel und Name, nie einen Anmeldenamen
- **Und** suche ich nach „ma“, steht `ma` „Maja Roth“ vor `am` „Amara Hoff“, weil das Kürzel gleich ist, obwohl „Amara Hoff“ im Alphabet vor „Maja Roth“ liegt

### US-3

**Der Superadmin legt Jonas Bauer in der Maske an**

Als Superadmin möchte ich einen neuen Kollegen in einem Dialog anlegen, damit er sich anmelden kann, ohne dass ich einen API-Aufruf von Hand baue.

**Szenario: Anlegen im Dialog**
- **Gegeben** ich bin als Superadmin angemeldet und öffne „Benutzer“; es gibt noch keinen `jb`
- **Wenn** ich „Benutzer anlegen“ wähle, den Hinweis „Kürzel nicht änderbar“ lese und Anmeldename `jb`, Kürzel `jb`, Name „Jonas Bauer“ und das Passwort „Startpasswort-2026“ sende
- **Dann** schließt der Dialog, „Jonas Bauer“ steht in der Liste mit „muss Passwort ändern“, und `jb` meldet sich mit „Startpasswort-2026“ an
- **Und** öffne ich den Dialog erneut, ist das Passwortfeld leer

### US-4

**Wer kein Superadmin ist, sieht und ändert nichts**

Als Benutzer `mi` ohne Superadmin-Recht möchte ich keine Benutzerverwaltung angeboten bekommen, damit niemand das Verzeichnis aller Anmeldenamen durchblättert.

**Szenario: Kein Recht**
- **Gegeben** `mi` ist angemeldet
- **Wenn** `mi` sein Kontomenü betrachtet und die Adresse der Benutzerliste direkt aufruft
- **Dann** gibt es für `mi` weder einen Weg zu den Einstellungen der Instanz noch einen Eintrag „Benutzer“, und die Adresse zeigt „Nur der Superadmin darf Benutzer verwalten.“
- **Und** `GET /api/benutzer` antwortet `mi` mit 403, ohne Sitzung mit 401

### US-5

**Die Maske sagt in Worten, was nicht geht**

Als Superadmin möchte ich bei einem Fehler am Feld lesen, was ich ändern muss, und die übrigen Eingaben behalten, damit ich nicht von vorn beginne.

**Szenario: Kürzel vergeben, Passwort zu kurz**
- **Gegeben** es gibt `jb`
- **Wenn** ich `jonas`, Kürzel `jb`, Name „Jonas Berger“ und das Passwort „Startpasswort-2026“ sende
- **Dann** steht am Kürzelfeld in Worten, dass das Kürzel vergeben ist (mit dem Hinweis „auch gelöschte Namen bleiben vergeben“), Anmeldename, Kürzel und Name stehen weiter im Dialog, das Passwortfeld ist leer, und es gibt weiterhin genau einen Benutzer `jb`
- **Und** sende ich ein Passwort aus 11 Zeichen, steht am Passwortfeld in Worten, dass es zu kurz ist, und das Passwort bleibt stehen

### US-6

**Doppelter Klick und kein Geheimnis**

Als Superadmin möchte ich, dass ein Doppelklick auf „Anlegen“ nur einen Benutzer erzeugt und mein vergebenes Passwort nirgends hängen bleibt, damit nichts doppelt oder offen herumliegt.

**Szenario: Doppelklick bei langsamem Server**
- **Gegeben** der Server antwortet erst nach 2 s; ich habe `jb` ausgefüllt
- **Wenn** ich zweimal schnell auf „Anlegen“ klicke und das Passwort „Marke-7f3a-Passwort“ vergeben habe
- **Dann** gibt es genau einen Benutzer `jb`, es erscheint keine Fehlermeldung, und „Marke-7f3a-Passwort“ steht in keiner Protokollzeile, nicht in der Adresse und nicht im Speicher des Browsers

## Funktionale Anforderungen

- `GET /api/benutzer` ist dem Superadmin mit Sitzung vorbehalten; die Antwort ist `{eintraege, seite, proSeite, gesamt}`, jeder Eintrag hat genau `kuerzel`, `name`, `anmeldename`, `zustand` und `angelegtAm`, nie einen Hash, ein Passwort, eine Id oder eine Sitzung.
- `zustand` ist `aktiv` oder `muss-passwort-aendern`; die Oberfläche zeigt „aktiv“ bzw. „muss Passwort ändern“, und einen unbekannten Zustand als Text.
- Reihenfolge der Liste: Name, bei Gleichstand Kürzel. `seite` ab 1 (Vorgabe 1), `proSeite` 1 bis 100 (Vorgabe 40); eine Seite hinter der letzten ist 200 mit leerer Liste.
- Der Suchtext der Liste (`q`, nach dem Trimmen des Rand-Leerraums einschließlich Tab und Zeilenwechsel 0 bis 64 UTF-16-Einheiten, ohne Steuerzeichen; leer heißt „alle“) trifft Teilzeichenketten in Name, Kürzel und Anmeldename ohne Unterschied von Groß- und Kleinschreibung und Akzenten (`muller` findet „Jana Müller“; PO #196 2026-12-03, ADR-0053, R00068, R00070); `%`, `_` und `[` werden wörtlich gesucht; ein Benutzer erscheint höchstens einmal.
- `GET /api/benutzer-suche?q=` steht jedem angemeldeten Benutzer offen; `q` ist Pflicht, nach dem Trimmen 1 bis 64 UTF-16-Einheiten (ein leerer Suchtext ist 400, es gibt kein „alle auflisten“); ein Treffer ist ein Benutzer, dessen Kürzel mit `q` beginnt oder dessen Name `q` enthält, beides ohne Unterschied von Groß- und Kleinschreibung (`q=JB` findet `jb`), der Name auch ohne Unterschied von Akzenten (`q=muller` findet „Jana Müller“, R00070); zuerst der mit gleichem Kürzel, dann nach Name; Antwort `{treffer: [{kuerzel, name}], mehr}` mit höchstens 20 Treffern, `mehr` wahr ab dem 21. Treffer.
- Fehlercodes von Liste und Suche wie `GET /api/boards`: `lesen.suche-ungueltig`, `lesen.seite-ungueltig`, `lesen.pro-seite-ungueltig` (Entscheidung des planer, siehe „Offene Fragen“).
- Reihenfolge der Abweisungen der Liste: 401 `anmeldung.erforderlich`, 403 `recht.fehlt` (`Instanzrecht.DarfBenutzerVerwalten`, vor Form und Abfrage), 400 (Form); die Suche kennt nur 401 und 400.
- Die Oberfläche liegt unter `#/instanz/benutzer`; der bisher ausgegraute Eintrag „Benutzer“ in der Navigation der Einstellungen der Instanz und in der Auswahl für schmale Fenster wird für den Superadmin zum Link und fehlt für andere. Seite und Suchtext stehen in der Adresse (Neuladen und Zurück zeigen dieselbe Ansicht).
- Der Dialog „Benutzer anlegen“ hat vier Felder (Anmeldename, Kürzel, Name, Passwort) und trägt vor dem Absenden den Hinweis „Kürzel nicht änderbar“; jeder Fehlercode des Weges `POST /api/benutzer` wird zu einer Meldung am Feld bzw. zu einer allgemeinen Meldung; nach Erfolg und nach jedem Fehler außer 400 ist das Passwortfeld leer; während des Sendens ist „Anlegen“ gesperrt.
- **Passwort-Vorschlag** (PO-Entscheidung 2026-12-01, `AI-Team/po-entscheidungen.md`): neben dem Passwortfeld des Dialogs „Benutzer anlegen“ steht „Vorschlag erzeugen“; es erzeugt 20 Zeichen aus einem Vorrat ohne 0, O, 1, l und I, Zufall aus `crypto.getRandomValues`, ohne Serveranfrage und ohne Speichern, trägt sie ins Feld ein und zeigt sie als Klartext in Festbreitenschrift; „Kopieren“ legt den Wert in die Zwischenablage und meldet „Kopiert.“ (`role=status`); das Feld bleibt überschreibbar und unterliegt der Länge 12 bis 128. Im Ruhezustand ist das Feld `type=password`; nach Absenden und nach Schließen ist es leer und wieder verdeckt; der Wert steht nie in der Adresse, im Browser-Speicher, im Protokoll oder im Verlauf. Der gleiche Feldbaustein dient „Passwort neu setzen“ (I0020, Karte #20).
- Das Anlegen schreibt in derselben Transaktion eine Zeile `benutzer.angelegt` in die Historie der Benutzer (Handelnder: der Superadmin, Wert: das Kürzel); angezeigt wird sie erst mit I0020.
- Fremder Text (Name, Kürzel, Anmeldename) erscheint in der Oberfläche nur als Text, nie als Markup.

## Nicht-funktionale Anforderungen

- Sicherheit: Die Liste ist ein Verzeichnis aller Anmeldenamen und deshalb nur dem Superadmin offen; die Suche gibt nur Kürzel und Name heraus, nie den Anmeldenamen, höchstens 21 Zeilen gelesen. Neue Zugriffsgrenze: Suche für jeden Angemeldeten (PO-Entscheidung 2026-12-01) — die Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0019-I0021.md` entsteht vor dem Bau.
- Arbeit begrenzt: Die Liste kostet je Aufruf höchstens zwei Abfragen (Seite und Gesamtzahl) unabhängig von der Seitengröße, die Suche liest höchstens 21 Zeilen, beides gezählt an der einen Lesestelle — keine Wanduhrgrenze im Gate.
- Protokoll: `benutzer.verwaltung-abgewiesen grund=<kein-recht|ungueltig>` je Abweisung von Liste und Suche; nie der Suchtext, nie ein Anmeldename, nie das Passwort (Leitplanke 11); der Suchtext ist Benutzereingabe und steht nie im Wortlaut im Protokoll.
- Barrierefreiheit und Darstellung nach D0004 (Artboard): vollständig per Tastatur bedienbar, hell, dunkel, ab 360 px.
- Anfragekörper: die Liste und die Suche lesen keinen Körper; `POST /api/benutzer` bleibt unverändert (16 KiB, R00012).

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. Wo „Browser“ steht, ist es Browser-Eigenes (Darstellung, Tastatur, Fehlerpfad durch die Oberfläche), kein Hot Path. Alle Kriterien sind heute rot: die Wege und die Oberfläche gibt es nicht. Wortlaute der Meldungen stammen aus dem vom product-owner freigegebenen Artboard D0004 (Abschnitt „Benutzer“); der entwickler trägt sie von dort in den Test, die Kriterien halten nur fest, **wo** eine Meldung erscheint.

### Benutzer auflisten

- [ ] Gegeben `sa`, der frisch angelegte `jb` „Jonas Bauer“ und die Benutzer „Nutzer 01“ bis „Nutzer 43“ (45), wenn der Superadmin `GET /api/benutzer?proSeite=40` ruft, dann ist die Antwort 200 mit `seite` 1, `proSeite` 40, `gesamt` 45 und 40 Einträgen („Jonas Bauer“, „Nutzer 01“ bis „Nutzer 39“); `seite=2` liefert 5 Einträge („Nutzer 40“ bis „Nutzer 43“, „Superadmin“), `seite=3` 200 mit leerer Liste; jeder Eintrag hat genau `kuerzel`, `name`, `anmeldename`, `zustand`, `angelegtAm` (kein `passwort`, `hash`, `id`), `jb` den Zustand `muss-passwort-aendern`, `sa` den Zustand `aktiv`; bei 1, 40 und 100 Einträgen je Seite kostet der Aufruf gleich viele Abfragen (höchstens zwei), nicht eine je Zeile. (Akzeptanztest über den API-Treiber; Zähler als Integrationstest am Lesepunkt)
- [ ] Gegeben die Benutzer `jb` „Jonas Bauer“, `pc` „50 % Rabatt“, `ul` „Anna_Berg“ und `kl` „Max [Test]“, wenn der Superadmin mit `q=BAUER`, `q=JB`, `q=%`, `q=_` bzw. `q=[` liest, dann liefert jeder Aufruf genau den einen Benutzer (`jb`, `jb`, `pc`, `ul`, `kl`), und `jb` erscheint bei `q=JB` einmal, obwohl Kürzel und Anmeldename treffen; mit `q=%` finden Platzhalter keine anderen Benutzer. (Integrationstest gegen SQL Server)
- [ ] Gegeben eine eingerichtete Instanz mit `mi`, wenn `GET /api/benutzer` ohne Sitzung, als `mi` und als `mi` mit `seite=0` gerufen wird, dann antwortet kanbanE 401 `anmeldung.erforderlich`, 403 `recht.fehlt` bzw. ebenfalls 403 `recht.fehlt` (das Recht kommt vor der Form), und in den beiden letzten Fällen liest die Datenbank nichts (Lesezähler 0); als Superadmin sind `q` mit 65 Einheiten, `seite=0` und `proSeite=101` je 400 mit `lesen.suche-ungueltig`, `lesen.seite-ungueltig` bzw. `lesen.pro-seite-ungueltig` ohne Lesen; `q` mit 64 Einheiten und `proSeite=100` sind gültig; das Protokoll enthält je Abweisung `benutzer.verwaltung-abgewiesen grund=kein-recht` bzw. `grund=ungueltig` und nie den Suchtext (Markenwort als `q`; Positivkontrolle: die Marke steht in der gesendeten Anfrage). (Akzeptanztest über den API-Treiber; Unit für die Formregeln mit allen Grenzen)
- [ ] Gegeben die 45 Benutzer, wenn der Superadmin „Benutzer“ in den Einstellungen der Instanz öffnet, dann ist der Eintrag in der Navigation und in der Auswahl für schmale Fenster ein Link auf `#/instanz/benutzer` (für `mi` gibt es weder die Einstellungen der Instanz noch den Eintrag), die Liste zeigt 40 Zeilen mit Name, Kürzel, Anmeldename, Zustand und Anlegedatum, der Wechsel auf Seite 2 zeigt 5, „bauer“ im Suchfeld lässt nur „Jonas Bauer“ übrig, und nach Neuladen sowie nach „Zurück“ steht dieselbe Seite mit demselben Suchtext da. (Browser)
- [ ] Gegeben der Superadmin auf der Liste, wenn der Server langsam antwortet, mit 500 antwortet, die Sitzung abgelaufen ist (401) bzw. der Suchtext „zzz“ nichts findet, dann zeigt die Ansicht beim Laden „lädt“ (nie „leer“ und nie die alte Liste), bei 500 eine Meldung mit „Erneut laden“ (nie „leer“), bei 401 die Anmeldeseite und bei „zzz“ „keine Benutzer gefunden“; `mi`, der die Adresse direkt aufruft, liest „Nur der Superadmin darf Benutzer verwalten.“ und sieht keine Zeile. Ein Neuladen mitten im Laden führt zur selben Liste. (Browser, mit verzögertem Server)
- [ ] Gegeben ein Benutzer mit Name `<img src=x onerror="window.__x=1">` (Marke `__x`), ein Name aus 200 Einheiten und ein Anmeldename aus 64 Zeichen, wenn der Superadmin die Liste öffnet, dann erscheinen Name, Kürzel und Anmeldename jeder Zeile als Text (kein Element `img` in der Liste, `window.__x` bleibt ungesetzt), und lange Werte brechen um, ohne die Seite bei 360 px waagerecht scrollbar zu machen; abgetastet über alle Zeilen und alle drei Felder. (Browser)

### Benutzer suchen

- [ ] Gegeben `sa`, `jb` „Jonas Bauer“, `jk` „Julia Kern“, `ma` „Maja Roth“ und `am` „Amara Hoff“, wenn `mi` `GET /api/benutzer-suche?q=j` ruft, dann ist die Antwort 200 `{treffer, mehr}` mit „Jonas Bauer“ (`jb`), „Julia Kern“ (`jk`), „Maja Roth“ (`ma`) in dieser Reihenfolge und `mehr` falsch; `q=JB` nennt `jb` (Kürzel-Treffer ohne Unterschied von Groß- und Kleinschreibung von `q`); `q=ma` und `q=MA` nennen `ma` vor `am` (gleiches Kürzel zuerst, obwohl „Amara Hoff“ alphabetisch vorn liegt); jeder Treffer hat genau `kuerzel` und `name`. (Integrationstest gegen die Suche; Akzeptanztest über den API-Treiber)
- [ ] Gegeben 19, 20 bzw. 21 passende Benutzer „Suchtest 01“ und folgende, wenn `q=Suchtest` gesucht wird, dann sind es 19, 20 bzw. 20 Treffer und `mehr` falsch, falsch bzw. wahr; bei 25 passenden sind es 20 Treffer und `mehr` wahr. (Integrationstest)
- [ ] Gegeben 1, 10 und 300 passende Benutzer, wenn `q` sucht, dann liest die Suche an der einen Lesestelle höchstens 21 Zeilen (1, 10 bzw. 21), nie 300. (Integrationstest mit Zähler)
- [ ] Gegeben eine eingerichtete Instanz, wenn `mi` (kein Superadmin) und der Superadmin suchen, dann antwortet jeder mit 200; ohne Sitzung ist es 401 `anmeldung.erforderlich`. (Akzeptanztest über den API-Treiber; die Key-Seite — ein Key an der Suche 200, ein Key an der Liste 403 — ist heute nicht prüfbar, siehe „Offene Fragen“)
- [ ] Gegeben eine eingerichtete Instanz, wenn `q` fehlt, leer ist, nur aus Leerraum besteht oder 65 Einheiten hat, dann antwortet kanbanE 400 `lesen.suche-ungueltig` und liest nichts (Lesezähler 0); 64 Einheiten und „ j “ (getrimmt „j“) sind gültig; das Protokoll nennt `benutzer.verwaltung-abgewiesen grund=ungueltig` ohne den Suchtext. (Akzeptanztest über den API-Treiber; Unit für die Regel)
- [ ] Gegeben der Benutzer `gh` mit Anmeldename „geheim.login“ und Name „Gerda Hanse“ sowie die Namen „50 % Rabatt“, „Anna_Berg“ und „Max [Test]“, wenn gesucht wird nach `geheim`, `%`, `_` bzw. `[`, dann liefert `geheim` keinen Treffer, `%`, `_` und `[` je genau den einen Benutzer, und in keiner Antwort kommt ein Feld `anmeldename` oder der Text „geheim.login“ vor. (Integrationstest; Akzeptanztest für die Antwortform)

### Benutzer in der Maske anlegen

- [ ] Gegeben der Superadmin auf der Liste und kein `jb`, wenn er „Benutzer anlegen“ wählt, dann öffnet der Dialog mit vier Feldern, dem Hinweis „Kürzel nicht änderbar“ vor dem Absenden und dem Fokus im ersten Feld; sendet er `jb`, `jb`, „Jonas Bauer“ und „Startpasswort-2026“, so schließt der Dialog, „Jonas Bauer“ steht mit „muss Passwort ändern“ in der Liste (neben `sa` und „Nutzer 01“ bis „Nutzer 43“ an erster Stelle von Seite 1, weil „Jonas Bauer“ vor „Nutzer 01“ sortiert), der Fokus liegt wieder auf „Benutzer anlegen“, das Passwortfeld ist beim nächsten Öffnen leer, und `jb` meldet sich mit „Startpasswort-2026“ an (200). (Browser; Anmeldung über den API-Treiber)
- [ ] Gegeben der Dialog, wenn der Server der Reihe nach jeden Fehlercode des Weges zurückgibt — `anmeldename.ungueltig` (`müller`), `kuerzel.ungueltig` (`JB`), `name.ungueltig` (nur Leerzeichen), `passwort.zu-kurz` (11 Zeichen), `passwort.zu-lang` (129 Zeichen), `benutzer.kuerzel-vergeben`, `benutzer.anmeldename-vergeben`, `recht.fehlt` und ein unbekannter Code —, dann erscheint die Meldung in Worten am zugehörigen Feld (Anmeldename, Kürzel, Name, Passwort, Kürzel bzw. Anmeldename, Dialog), „vergeben“ trägt den Hinweis „auch gelöschte Namen bleiben vergeben“, ein unbekannter Code erscheint als allgemeine Meldung mit dem Code (nie leer), die Eingaben bleiben stehen, und das Passwortfeld ist nach `benutzer.kuerzel-vergeben`, `benutzer.anmeldename-vergeben`, `recht.fehlt` und dem unbekannten Code leer, nach den vier 400 bleibt es stehen; abgetastet über alle Codes aus der API-Beschreibung des Weges. (Browser mit festgelegten Antworten je Code; echte Fehler `kuerzel-vergeben` und `anmeldename-vergeben` über den echten Server)
- [ ] Gegeben ein Server, der erst nach 2 s antwortet, wenn der Superadmin zweimal schnell „Anlegen“ klickt bzw. zweimal Enter drückt, dann sendet die Maske genau eine Anfrage (während des Sendens ist „Anlegen“ gesperrt), es gibt genau einen Benutzer `jb`, und es erscheint keine Fehlermeldung „vergeben“; bricht die Verbindung ab, steht „fehlgeschlagen“ im Dialog, die Eingaben bleiben, und ein erneutes Senden gelingt; im offenen Dialog schließt Esc ohne Anlegen (der Fokus liegt auf „Benutzer anlegen“), Tab und Umschalt+Tab verlassen den Dialog nicht, und Enter im letzten Feld sendet. (Browser mit verzögertem Server; Tastatur)
- [ ] Gegeben der Superadmin legt `jb` an, wenn die Historie der Benutzer gelesen wird, dann gibt es genau eine Zeile `benutzer.angelegt` mit dem Superadmin als Handelndem und dem Kürzel `jb`, ohne Passwort und Hash; legt er `jb` ein zweites Mal an (409) oder scheitert die Transaktion, entsteht keine zweite Zeile und keine Person. (Integrationstest gegen `BenutzerAnlegen` auf SQL Server)
- [ ] Gegeben der Superadmin legt `jb` mit dem Passwort „Marke-7f3a-Passwort“ in der Maske an und danach noch einmal (409), dann steht die Marke in keiner Protokollzeile, nicht in der Adresse, nicht in `localStorage` und `sessionStorage`; das Passwortfeld ist im Ruhezustand `type=password` mit `autocomplete=new-password` und nach Absenden und nach Schließen des Dialogs leer und wieder verdeckt; Positivkontrolle: die Marke steht im gesendeten Körper. (Browser; Protokoll lesen über die Testumgebung)
- [ ] Gegeben der offene Dialog „Benutzer anlegen“, wenn der Superadmin „Vorschlag erzeugen“ wählt (mehrfach, mit `crypto.getRandomValues` als Zufall), dann trägt das Passwortfeld jedes Mal genau 20 Zeichen aus dem Vorrat ohne 0, O, 1, l und I ein (abgetastet über 200 Vorschläge: Länge, nur erlaubte Zeichen, nicht alle gleich), zeigt sie als Klartext in Festbreitenschrift mit dem Hilfetext „20 Zeichen erzeugt. Gib das Passwort dem Benutzer weiter; es wird danach nicht mehr angezeigt.“, es gibt dabei keine Serveranfrage; „Kopieren“ legt den Wert in die Zwischenablage und meldet „Kopiert.“ (`role=status`); ein von Hand überschriebener Wert gilt wie jedes Passwort (11 Zeichen `passwort.zu-kurz`); nach Absenden und nach Schließen ist das Feld leer und wieder `type=password`; mit der Marke als erzeugtem Wert (Zufall im Test festgelegt) steht sie nicht im Protokoll, nicht in der Adresse, nicht in `localStorage`, `sessionStorage` und Verlauf, und `jb` meldet sich mit dem erzeugten Wert an (200). (Browser; Anmeldung über den API-Treiber)

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0043 und A00092/A00093:

- Topic `Benutzerverwaltung` (neu): `Source/KanbanE.BL/Benutzerverwaltung/` — `Benutzerlistenform` und Suchtextregel (pur), `BenutzerAuflisten`, `Benutzersuche` (Interactors), Lesefrage in `Source/KanbanE.BL/Benutzer/` (Eigner von `dbo.Benutzer`).
- Topic `Benutzer`: `BenutzerAnlegen` bekommt das Ereignis `benutzer.angelegt`.
- Host: `Source/KanbanE.Web/Benutzerverwaltung/` — Adapter für `GET /api/benutzer` und `GET /api/benutzer-suche`; `Benutzerendpunkt` (nur Anlegen) bleibt.
- Oberfläche: `Source/KanbanE.Web/wwwroot/benutzer.js` und `benutzer.css`, Eintrag in `index.html` (zwei Stellen mit dem ausgegrauten „Benutzer“).
- Tests: `Source/KanbanE.BL.Tests/Benutzerverwaltung/`, `Source/KanbanE.BL.IntegrationTests/Benutzerverwaltung/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Benutzerverwaltung/` samt Testsprache und Treibern.
- Wireframe: [D0004](../Dokumentation/Wireframes/D0004.dc.html), Abschnitt „Benutzer“ (der gestalter zeichnet ihn für #188, #20 und #21 gemeinsam; Freigabe PO vor dem Bau der Oberfläche).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0392–B0401, I0185, I0186, I0187); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler.

1. **Liste lesen** (I0185)
   - 1.1 Wertregeln `Benutzerlistenform`: `q`, `seite`, `proSeite`, Zustand aus `MussPasswortAendern` (B0392)
   - 1.2 Lesefrage: eine Seite plus Gesamtzahl, Reihenfolge Name/Kürzel, Suchtext ohne Platzhalter (B0393)
   - 1.3 `BenutzerAuflisten`: Recht, Form, Lesen (B0394) — billig vor teuer
   - 1.4 Adapter `GET /api/benutzer` (B0395)
   - 1.5 Maske: Route, Link, Liste, Zustände, Adresse (B0396)
2. **Suche** (I0186)
   - 2.1 `Benutzersuche`: Form 1–64, `TOP 21` lesen, `mehr` (B0397)
   - 2.2 Adapter `GET /api/benutzer-suche` (B0398)
3. **Anlegen in der Maske** (I0187)
   - 3.1 `BenutzerAnlegen` schreibt `benutzer.angelegt` in die Anlegetransaktion (B0399)
   - 3.2 Dialog: Hinweis, Fehlercode → Feldmeldung, Sperre beim Senden, Passwortfeld (B0400)
4. **Treiber und Testfälle** (B0401), geteilt mit allen drei Interactions

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** Bindung der beiden Adapter in `Webanwendung.cs` neben `Benutzerendpunkt`; Navigation und Auswahl in `index.html`; Route in `wwwroot` nach dem Muster von `signale.js` und `klassen.js`.

- `Benutzerlistenform` (DTO, immutable) — geprüfter Suchtext, Seite, Seitengröße; `Benutzerlistenformergebnis` mit Abweisungsgrund (`Leseformgrund`-Muster der Boards).
- `Benutzerseite` (DTO, immutable) und `Benutzereintrag` — Kürzel, Name, Anmeldename, Zustand, AngelegtAm; `gesamt`.
- `BenutzerAuflisten` (Integration, Interactor) — `Task<Auflistungsergebnis> AuflistenAsync(AngemeldeterBenutzer aufrufer, string? q, string? seite, string? proSeite, CancellationToken ct)`; Ausgänge `Gelesen`, `KeinRecht`, `Ungueltig(grund)`.
- `Benutzersuche` (Integration, Interactor) — `Task<Suchergebnis> SucheAsync(AngemeldeterBenutzer aufrufer, string? q, CancellationToken ct)`; Ausgänge `Gefunden(treffer, mehr)`, `Ungueltig`.
- Lesefragen (Operation, Ressourcenzugriff, wirft) im Eigner `Benutzer`: eine Seite samt Gesamtzahl; die Suche mit `TOP 21`.
- `Instanzrecht.DarfBenutzerVerwalten` — unverändert wiederverwendet.

### Änderungen an bestehenden Klassen

- `BenutzerAnlegen` (Interactor): schreibt das Ereignis in der Anlegetransaktion; `Ereignisse` bleibt einziger Schreiber der Historie.
- `index.html`: der ausgegraute Eintrag „Benutzer“ wird in Navigation und Auswahl zum Link; Sichtbarkeit wie der Eintrag „Einstellungen der Instanz“.
- `Beschreibungspruefung` und API-Beschreibung: die zwei neuen Wege samt Fehlern (kein Pflichtfeld nötig, beide ohne Körper).

### Bauhinweise für den entwickler

- **Test zuerst**, in dieser Reihenfolge: Wertregeln (Unit) → Lesefragen (Integration gegen SQL Server mit Zählern: Abfragen je Aufruf, gelesene Zeilen) → Interactors (Recht vor Form vor Lesen, Lesezähler 0 bei Abweisung) → Adapter (Akzeptanz) → Ereignis → Oberfläche (Browser); der Treiber (B0401) wächst mit jedem Teil, jeder neue Test war einmal rot.
- **Keine Migration**: `GeloeschtAm`, `CK_Benutzer_Superadmin_nicht_geloescht`, der Zustand „gelöscht“, die Reihenfolge „aktive zuerst“ und der Filter `GeloeschtAm IS NULL` an Auflösung, Anmeldung und Suche kommen mit I0021 (Karte #21); #21 erweitert dann „Felder genau …“ um `geloeschtAm`. Bau so, dass das rein additiv ist: `zustand` als erweiterbare Menge, die Oberfläche zeigt einen unbekannten Zustand als Text.
- **Wegekollision**: die Suche liegt bewusst unter `/api/benutzer-suche`, nicht unter `/api/benutzer/suche` — „suche“ ist ein gültiges Kürzel, und #20 und #21 binden `/api/benutzer/{kuerzel}/…`.
- **Key an der Suche**: API-Keys (I0028, I0031) liegen nicht auf `main`. Ohne sie nur Sitzung; liegen sie nach einem Rebase vor, `.AuchMitKey()` an der Suche und Eintrag in die Key-Wege (der Abtasttest „Key-Wege genau {`GET /api/wer`}“ in B0388 wird dann angepasst; wer als Zweiter merged, übernimmt es).
- **Erst zeichnen, dann bauen**: B0396 und B0400 erst nach dem Artboard D0004 Abschnitt „Benutzer“ und der Freigabe des PO; Fehlertexte kommen aus dem Artboard.
- **Browser-Tests**: Neuladen mitten im Laden, Doppelklick und Netzabbruch mit verzögertem Server (nicht mit einem Fake, der sofort antwortet); Testdaten ohne fremde Suchbegriffe — „j“, „ma“, „%“, „_“, „[“ stehen in keinem Namen anderer Proben als Teilzeichenkette.
- **Eingaben im Log**: der Suchtext erscheint nie im Protokoll, auch nicht gekürzt; Probe: Markenwort als `q`, Protokoll durchsuchen.
- **Passwort-Vorschlag**: vom PO mit dem Artboard freigegeben (Zustand `#benutzer-passwort-vorschlag-erzeugt`, Wortlaute dort) und als eigenes Kriterium oben aufgenommen. Ein Feldbaustein für „Anlegen“ und „Passwort neu setzen“ (#20); Vorrat ohne 0, O, 1, l, I; Zufall nur aus `crypto.getRandomValues`, nie `Math.random`; Gleichverteilung ohne Modulo-Verzerrung (Werte oberhalb des größten Vielfachen der Vorratslänge verwerfen).
- **Adresse**: `#/instanz/benutzer?q=bauer&seite=2`; ein Seitenwechsel legt einen Verlaufseintrag an, Tippen im Suchfeld ersetzt den Eintrag (kein Eintrag je Zeichen); ungültige Werte (Seite 0 oder keine Zahl, Text über 64 Einheiten) fallen auf Seite 1 bzw. leeren Suchtext zurück, keine Fehlerseite; der Teil nach `#` geht nie an den Server; nie ein Passwort in der Adresse.
- **Gemeinsame Bausteine**: `wwwroot/maske-bausteine.js` (Seitenwähler, Dialograhmen, Fehlerabbildung) teilt sich diese Karte mit #189 (ADR-0044); wer zuerst baut, legt die Datei an, der andere übernimmt sie, statt eine zweite zu schreiben.
- **Fehlercodes**: die Maske und die Tests verwenden `lesen.suche-ungueltig`, `lesen.seite-ungueltig`, `lesen.pro-seite-ungueltig`, nicht `suche.ungueltig` aus dem Wortlaut von ADR-0043; das Angleichen des ADR-Textes ist Sache des architekt, nicht des entwicklers.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Benutzerlistenform` und die Suchtextregel: alle Grenzen (64/65 Einheiten, `seite` 0/1, `proSeite` 1/100/101, Steuerzeichen, Trimmen) und die Aufbereitung von `%`, `_`, `[`.
- Abbildung `Zustand` aus dem Kennzeichen.

**Integration:** Lesefragen gegen SQL Server mit Zählern (Abfragen je Aufruf, gelesene Zeilen bei 1, 10, 300), Reihenfolge, Suchtext ohne Platzhalter; `BenutzerAuflisten` und `Benutzersuche` mit Recht-vor-Form-vor-Lesen; Ereignis in der Anlegetransaktion mit Rollback.
**E2E:** API-Akzeptanz für die Wege (Statuscodes, Felder, Protokoll); Browser nur für Browser-Eigenes (Zustände der Ansicht, Text statt Markup, Tastatur und Fokus, Doppelklick, Passwort nirgends).

## Abhängigkeiten

- Abhängig von: R00012 Benutzer anlegen (I0019, auf `main`: `POST /api/benutzer`, Person, `Instanzrecht`); R00005 Anmelden und abmelden (I0014: Sitzung, Anmeldepflicht); R00030 Signale der Instanz pflegen (I0022: Rahmen der Einstellungen der Instanz, `signale.js` als Vorbild); ADR-0043, ADR-0020, A00092, A00093, A00051; **vor dem Bau**: Artboard D0004 Abschnitt „Benutzer“ mit Freigabe des PO und die Angriffsmatrix `Angriffsmatrix-I0019-I0021.md`.
- Berührt parallel: Karte #20 (I0020 Passwort neu setzen, Verlauf) und Karte #21 (I0021 Benutzer löschen, mit Migration) — beide nehmen Liste und Dialograhmen aus dieser Anforderung; Karte #28 (API-Keys, I0028/I0031) für den Key-Weg der Suche.
- Blockiert: I0087 Rechte vergeben und entziehen (Braucht I0186); I0020 und I0021 setzen auf Liste und Dialograhmen auf.

## Offene Fragen

Keine blockierenden; vorläufig gilt jeweils die Empfehlung (planer, Karte #188):

- **Fehlercodes** (architekt): ADR-0043 nennt `suche.ungueltig`, verweist aber auf die Codes von `GET /api/boards` (`lesen.suche-ungueltig` …). Empfehlung und Stand dieser Anforderung: die `lesen.*`-Codes; ADR-Text angleichen.
- **Key an der Suche** (Director/Karte #28): heute nicht prüfbar; I0031 trägt `benutzer-suche` in die Key-Wege ein und bringt das Kriterium mit.
- **Passwort-Vorschlag**: entschieden (PO 2026-12-01, mit der Freigabe des Artboards): ja, 20 Zeichen, sichtbar mit „Kopieren“; als eigenes Kriterium aufgenommen.
- **Seite und Suchtext in der Adresse**: entschieden (PO 2026-12-01): ja, Verlaufsverhalten als Bauhinweis „Adresse“.
- **Datenschutz**: ob Name und Anmeldename eines gelöschten Benutzers später entfernt oder anonymisiert werden, ist nicht entschieden und gehört auf die Sammelkarte „Ohne Mensch nicht lösbar“ (PO-Entscheidung 2026-12-01); diese Anforderung zeigt nur den Hinweis „auch gelöschte Namen bleiben vergeben“.
- **Glossar** (fachspezialist): „Benutzerverwaltung“ und der Zustand „muss Passwort ändern“ stehen noch nicht als eigene Einträge (D00043 „Erstpasswort“ trägt den Zustand).

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem?

Auslöser: der Betreiber fragte am 2026-12-01, ob der Superadmin Benutzer anlegen kann — kann er, aber nur über einen API-Aufruf von Hand (`POST /api/benutzer`), und in der Navigation der Einstellungen steht „Benutzer“ ausgegraut; die Maske wurde bei I0019 vertagt und bekam keine Karte. Öffnet der Superadmin unter „Benutzer“ eine Liste, sieht er, wer einen Zugang hat und in welchem Zustand; legt er jemanden im Dialog an, steht der Neue sofort in der Liste, und jede Fehlermeldung steht am Feld — dann braucht niemand mehr einen Aufruf von Hand, und die Benutzerverwaltung ist ein Bildschirm statt Wissen über die Schnittstelle. Weil die Liste nur dem Superadmin offen ist und die Suche nur Kürzel und Name (höchstens 20) herausgibt, ist das Verzeichnis aller Anmeldenamen geschützt, und doch kann ein Board-Administrator später Kollegen einladen (I0087), ohne selbst Superadmin zu sein. Weil jeder Teil seine eigene Karte-Größe hat (sehen, suchen, anlegen) und die Migration erst mit dem Löschen kommt, ist jede Stufe für sich nutzbar und prüfbar; #20 und #21 bauen auf Liste und Dialograhmen auf, statt sie zu erfinden.

## Missing-Docs

- Keine.

## Notizen

**Optionen des Schnitts** (Skill `optionen-vor-entscheidung`; die technischen Optionen — Lesestelle, Löschen, Wohnort, Passwort — stehen mit Begründung in ADR-0043):

| | A: eine Interaction „Benutzerverwaltung im Browser“ | B: erst alle Wege, am Ende die Maske | C: drei Slices Liste, Suche, Anlegen in der Maske (gewählt) |
|---|---|---|---|
| Nutzbar nach dem ersten Slice | erst nach allem | nichts im Browser bis zum Schluss | Liste sofort; Suche für #87 unabhängig |
| Parallel baubar | nein | Wege ja, Maske nein | Liste und Suche ja; Anlegen nach der Liste |
| Größe | 10 Bubbles und #20/#21 gebunden | gemischt | 6 / 2 / 2 Bubbles |
| Risiko | Maske wird wieder vertagt | Maske wird wieder vertagt (wie bei I0019) | Treiber B0401 wird geteilt |

Empfehlung und Entscheidung: C — die Maske war schon einmal „nach dem Artboard“ vertagt worden und bekam keine Karte.

**Verworfene Alternativen:**
- Maske-Anlegen als Bubbles unter I0019: I0019 ist als API abgenommen, und `Braucht` I0185 für die Liste, die selbst I0019 braucht, wäre ein Zyklus; „Ein Ablauf, zwei Wege“ (WBS) gilt hier ohne Zyklus als eigene Interaction mit Verweis auf R00012.
- Einen eigenen Treiber je Interaction: 12 statt 10 Bubbles, die reservierten Nummern B0392–B0401 reichten nicht; die Kosten sind eine geteilte Testsprache.
- `suche.ungueltig` als Fehlercode (ADR-0043 Wortlaut): ein zweiter Code für dasselbe wie `lesen.suche-ungueltig`; verworfen, siehe „Offene Fragen“.
- Zustand „gelöscht“ und `geloeschtAm` schon hier: bräuchte die Migration von I0021 und Spalten, die niemand schreiben kann.

**Außerhalb dieser Anforderung:** Passwort neu setzen und Verlauf anzeigen (I0020, R-neu), Benutzer löschen mit Stilllegen, Spalten „Boards“ und „API-Keys“ in der Liste (I0021, I0087, I0028), Suche mit API-Key (I0031), Passwort beim ersten Anmelden ersetzen (I0017), Einladen über die Suche (I0087), Namen entfernen oder anonymisieren (Datenschutz, Sammelkarte), Anmeldename oder Kürzel ändern (nicht vorgesehen, R00012).

**Umfang** (`/planung zaehlen`, gezählt aus der Hypothesen-Zählung der Untergrenzen, ungemessen): I0185 6 Bubbles, I0186 2, I0187 2 — zusammen 10 Bubbles, davon 4 Standardmuster (2 h) und 6 unklar (2–4 h): 20–32 h (4 × 2 + 6 × 2–4 = 8 + 12–24). Richtwerte, keine gemessene Dauer; I0185 liegt mit 6 Bubbles unter der Faustregel von 8. Nicht bis Bubble geplant: nichts — alle drei Interactions sind bis Bubble verfeinert; #20 und #21 planen ihre Teile selbst.
