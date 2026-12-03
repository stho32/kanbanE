---
id: R00038
status: Neu
datum: 2026-12-01
---

# R00038: Personen im Browser — Liste, Suche und Maske „+ Person“

## Beschreibung

Jeder angemeldete Benutzer sieht die Personen der Instanz auf der Seite „Personen“ als Liste (Name, Kürzel, Chip „Mensch“, „Agent“ oder „abgebildet“), grenzt sie nach Art und Suchtext ein, blättert seitenweise und legt eine neue Person in einem Dialog „+ Person“ an — ohne API-Aufruf. Die Seite erreicht er über den Eintrag „Personen“ im Kontomenü. Daneben kann jeder Angemeldete über `GET /api/personen-suche` eine Person nach Kürzel oder Name finden (Kürzel, Name, Art und `mitBenutzer`, höchstens 20 Treffer); diese Suche ist die Grundlage der Auswahl in I0106 (Zuständige setzen) und I0193 (Zuständige im Dialog wählen). Beides gilt für die ganze Instanz: kein Superadmin-Recht, kein 403.

**Die Oberfläche ist ausdrücklich Teil dieser Anforderung** (Liste, Seite, Dialog). R00033 (Person anlegen) hat die Maske auf „das Artboard D0015“ vertagt und das Lesen auf „I0094/I0135“, die keinen Eigner dafür stellten; diese Anforderung löst beides ein. Sie enthält **keine Migration** und ändert `POST /api/personen` nicht.

Diese Anforderung deckt Karte #189 ab. Person stilllegen (I0134) und Personenübersicht mit Tagesleiste (I0135) setzen auf Seite, Liste und Suche auf und ergänzen sie nur additiv.

Zahlt ein auf: [Vision](R00000-vision.md) — Zielbild 2 (Rollen und Zuständigkeit), Leitplanke 3 (Oberfläche spricht nur über die REST-API; Gestaltung vor dem Bau freigegeben), 6 (Mensch und Agent gleichberechtigt), 11 (nie Eingaben im Wortlaut im Protokoll) und 12 (Mengengerüst); dazu der Auftrag des Betreibers „vollständige und nutzbare GUI“.

### Domänenbezug
- [Person](../Dokumentation/Domaenenwissen/D00040-person.md)
- [Kürzel](../Dokumentation/Domaenenwissen/D00041-kuerzel.md)
- [Agent](../Dokumentation/Domaenenwissen/D00018-agent.md)
- [Benutzer](../Dokumentation/Domaenenwissen/D00042-benutzer.md)
- [Abweisung](../Dokumentation/Domaenenwissen/D00028-abweisung.md)
- [Protokollzeile](../Dokumentation/Domaenenwissen/D00024-protokollzeile.md)

## User Stories

„Eingerichtete Instanz“ heißt: Superadmin `sa` („Superadmin“) und Ablageordner festgelegt (zentrale Hilfe der Testsprache); `mi` („Mira Imhof“) ist ein angemeldeter Benutzer ohne Superadmin-Recht. „Abgebildet“ heißt: Person der Art Mensch ohne eigenen Benutzer. Bestände wie „45 Personen“ stellt die Testumgebung her (`Personenanlage`); eine einzelne Person entsteht über die Anwendung (`POST /api/personen` bzw. die Maske).

### US-1

**Jeder sieht, wer in der Instanz mitarbeitet**

Als Mitarbeiterin `mi`, die eine Aufgabe jemandem zuordnen will, möchte ich auf der Seite „Personen“ sehen, welche Menschen und Agenten es gibt und ob jemand nur abgebildet ist, damit ich das richtige Kürzel kenne, ohne jemanden zu fragen.

**Szenario: Zwei Seiten, Filter und Suchtext**
- **Gegeben** die 45 Personen `sa` „Superadmin“, `mi` „Mira Imhof“, die Agenten `arch` „Architekt“, `entw` „Entwickler“ und `plan` „Planer“ sowie 40 abgebildete Menschen „Person 01“ bis „Person 40“
- **Wenn** `mi` im Kontomenü „Personen“ wählt
- **Dann** zeigt die Liste 40 Personen nach Name sortiert — „Architekt“, „Entwickler“, „Mira Imhof“, „Person 01“ bis „Person 37“ — mit Name, Kürzel und Chip; „Person 01“ trägt „abgebildet“, „Entwickler“ „Agent“, „Mira Imhof“ „Mensch“
- **Und** die zweite Seite zeigt „Person 38“ bis „Person 40“, „Planer“ und „Superadmin“ (45 = 40 + 5)
- **Und** der Filter „Agenten“ lässt drei Zeilen übrig, der Suchtext „imhof“ nur „Mira Imhof“, der Suchtext „zzz“ zeigt „keine Personen gefunden“

### US-2

**Die Auswahl findet Personen, statt alle zu zeigen**

Als Entwicklerin von I0106, deren Auswahl bei 300 Personen nicht alle zeigen darf, möchte ich nach Kürzel oder Name suchen und höchstens 20 Treffer bekommen, damit die Auswahl schnell und klein bleibt.

**Szenario: Suche nach „j“ und „ma“**
- **Gegeben** `sa`, `jb` „Jonas Bauer“, `jk` „Julia Kern“, `ma` „Maja Roth“ und `am` „Amara Hoff“; ich bin als `mi` angemeldet
- **Wenn** ich nach „j“ suche
- **Dann** nennt die Antwort „Jonas Bauer“ (`jb`), „Julia Kern“ (`jk`) und „Maja Roth“ (`ma`: der Name enthält ein „j“), je mit Kürzel, Name, Art und dem Merkmal, ob die Person einen Benutzer hat (daraus zeigt die Auswahl „abgebildet“; berichtigt PO #194, 2026-12-05), nie mit einem Anmeldenamen
- **Und** suche ich nach „ma“, steht `ma` „Maja Roth“ vor `am` „Amara Hoff“, weil das Kürzel gleich ist, obwohl „Amara Hoff“ im Alphabet vor „Maja Roth“ liegt
- **Und** suche ich nach „JB“, finde ich `jb`, obwohl Kürzel klein geschrieben sind

### US-3

**Mira legt den Agenten „Entwickler“ in der Maske an**

Als Mitarbeiterin `mi` möchte ich einen neuen Agenten in einem Dialog anlegen, damit ich ihm Aufgaben zuordnen kann, ohne einen API-Aufruf von Hand zu bauen.

**Szenario: Anlegen im Dialog**
- **Gegeben** `mi` ist angemeldet und öffnet „Personen“; es gibt noch keinen `entw`
- **Wenn** sie „+ Person“ wählt, den Hinweis „Kürzel nicht änderbar und nie wieder frei“ liest und das Kürzel `entw`, den Namen „Entwickler“ und die Art „Agent“ sendet
- **Dann** schließt der Dialog, „Entwickler“ steht mit dem Chip „Agent“ in der Liste, die Statuszeile nennt „Entwickler“ und `entw`, und der Fokus liegt wieder auf „+ Person“
- **Und** wählt sie stattdessen „Mensch (ohne Anmeldung)“, steht die Person mit dem Chip „abgebildet“ in der Liste

### US-4

**Die Maske sagt in Worten, was nicht geht**

Als Mitarbeiterin möchte ich bei einem Fehler am Feld lesen, was ich ändern muss, und die übrigen Eingaben behalten, damit ich nicht von vorn beginne.

**Szenario: Kürzel ungültig, Kürzel vergeben**
- **Gegeben** es gibt `entw`
- **Wenn** ich das Kürzel `Entwickler1` sende
- **Dann** steht am Kürzelfeld die Regel „1 bis 8 Kleinbuchstaben oder Ziffern“, Name und Art stehen weiter im Dialog
- **Und** sende ich `entw` noch einmal, steht am Kürzelfeld in Worten, dass es vergeben ist (auch Kürzel von Benutzern und stillgelegten Personen bleiben vergeben), und es gibt weiterhin genau eine Person `entw`

### US-5

**Fremder Name kann nichts ausführen**

Als Superadmin, der Namen liest, die andere angelegt haben, möchte ich, dass ein Name als Markup nur als Text erscheint, damit niemand über einen Personennamen Skript in meinem Konto ausführt.

**Szenario: Name als Markup**
- **Gegeben** `mi` legt eine Person mit dem Namen `<img src=x onerror="window.__x=1">` an
- **Wenn** der Superadmin die Seite „Personen“ öffnet
- **Dann** steht der Name als Text in der Zeile, es gibt kein Bildelement in der Liste, und `window.__x` bleibt ungesetzt; ebenso in der Statuszeile und in der Fehlermeldung bei `mi`

### US-6

**Doppelter Klick legt nur eine Person an**

Als Mitarbeiterin möchte ich, dass ein Doppelklick auf „Anlegen“ nur eine Person erzeugt und mich nicht mit „vergeben“ erschreckt, damit ich bei langsamem Netz nicht unsicher bin.

**Szenario: Doppelklick bei langsamem Server**
- **Gegeben** der Server antwortet erst nach 2 s; ich habe `entw`, „Entwickler“ und „Agent“ ausgefüllt
- **Wenn** ich zweimal schnell auf „Anlegen“ klicke
- **Dann** gibt es genau eine Person `entw` und keine Fehlermeldung

## Funktionale Anforderungen

- `GET /api/personen` steht jedem angemeldeten Benutzer offen (Sitzung oder API-Key, `.AuchMitKey()`); kein Superadmin-Recht, nie 403 an diesem Weg (ein Key an `POST /api/personen` ist 403 `anmeldung.sitzung-erforderlich`). Die Antwort ist `{eintraege, seite, proSeite, gesamt}`, jeder Eintrag hat genau `kuerzel`, `name`, `art` (`human` oder `agent`) und `mitBenutzer` (wahr, wenn die Person einen Benutzer hat; `sa` und `mi` wahr); nie eine Id, ein Anmeldename oder die anlegende Person.
- Reihenfolge der Liste: Name, bei Gleichstand Kürzel. `seite` 1 bis 2147483647 (Vorgabe 1; bis PO #196 2026-12-03 1 bis 1000, R00067), `proSeite` 1 bis 100 (Vorgabe 40); eine Seite hinter der letzten ist 200 mit leerer Liste und unverändertem `gesamt`. `art` fehlt (beide), `human` oder `agent`.
- Der Suchtext der Liste (`q`, nach dem Trimmen des Rand-Leerraums einschließlich Tab und Zeilenwechsel 0 bis 64 UTF-16-Einheiten, ohne Steuerzeichen; leer heißt „alle“, `q=%0A` also 200 mit allen) trifft Teilzeichenketten in Name und Kürzel ohne Unterschied von Groß- und Kleinschreibung und Akzenten (`muller` findet „Jana Müller“; PO #196 2026-12-03, ADR-0053, R00068, R00070); `%`, `_` und `[` werden wörtlich gesucht; eine Person erscheint höchstens einmal.
- `GET /api/personen-suche?q=` steht jedem angemeldeten Benutzer offen; `q` ist Pflicht, nach dem Trimmen 1 bis 64 UTF-16-Einheiten (leer ist 400, es gibt kein „alle auflisten“); ein Treffer ist eine Person, deren Kürzel mit `q` beginnt oder deren Name `q` enthält (der Name ohne Unterschied von Groß- und Kleinschreibung und Akzenten, R00070); **der Kürzel-Vergleich ist unabhängig von der Groß-/Kleinschreibung von `q`** (`q=JB` findet `jb`, ohne kulturabhängigen Vergleich); Reihenfolge: Kürzel gleich `q`, dann Kürzel beginnt mit `q`, dann Name; Antwort `{treffer: [{kuerzel, name, art, mitBenutzer}], mehr}` mit höchstens 20 Treffern, `mehr` wahr ab dem 21. Treffer; `mitBenutzer` mit Bedeutung und Name wie in `GET /api/personen` (wahr, wenn die Person einen Benutzer hat); nie eine Id, ein `anmeldename` oder der Anmeldetext (berichtigt PO #194, 2026-12-05).
- Fehlercodes beider Lesewege: `lesen.suche-ungueltig`, `lesen.art-ungueltig`, `lesen.seite-ungueltig`, `lesen.pro-seite-ungueltig` (die ersten und letzten beiden wie `GET /api/boards`); Reihenfolge der Abweisungen 401 `anmeldung.erforderlich`, dann 400 (Suchtext, Art, Seite, Seitengröße); beide Wege lesen keinen Körper.
- Die Seite liegt unter `#/personen`; der Eintrag „Personen“ im Kontomenü (neben „Passwort ändern“) ist für jeden Angemeldeten ein Link darauf, **genau ein** Eintrag; I0161 verlegt ihn ins Menü „Mehr“. Seite, Filter und Suchtext stehen in der Adresse (`#/personen?art=agent&q=imhof&seite=2`): ein Seitenwechsel ist ein Verlaufseintrag, Tippen im Suchfeld ersetzt den Eintrag, ungültige Werte fallen auf Seite 1, „Alle“ bzw. leeren Suchtext zurück (keine Fehlerseite); der Teil nach `#` geht nie an den Server.
- Die Seite zeigt je Zeile Name, Kürzel und einen Chip („Mensch“ für einen Menschen mit Benutzer, „abgebildet“ für einen Menschen ohne, „Agent“); die Zustände lädt, Liste, leer (nur bei Filter oder Suchtext ohne Treffer — ungefiltert steht immer mindestens `sa` da) und Ladefehler mit „Erneut laden“ sind unterscheidbar; ein unbekannter Wert von `art` erscheint als Text.
- Der Dialog „Person anlegen“ hat Kürzel, Name und Art als Auswahl „Mensch (ohne Anmeldung)“ / „Agent“ und trägt vor dem Absenden den Hinweis „Kürzel nicht änderbar und nie wieder frei“; jeder Fehlercode von `POST /api/personen` wird zu einer Meldung am Feld bzw. zu einer allgemeinen Meldung; während des Sendens ist „Anlegen“ gesperrt; nach Erfolg lädt die Liste neu, die Statuszeile (`role=status`) nennt Name und Kürzel, der Fokus liegt auf „+ Person“.
- Fremder Text (Name, Kürzel) erscheint in der Oberfläche nur als Text, nie als Markup.
- Beide Lesewege setzen keinen eigenen `Cache-Control`-Kopf; es gilt `no-store` aus der Kette für alle `/api` (ADR-0044, berichtigt 2026-12-01).

## Nicht-funktionale Anforderungen

- Sicherheit: Neue Zugriffsgrenze — Lesen für jeden Angemeldeten (PO-Entscheidung 2026-12-01: auch das Merkmal „abgebildet“ in der Liste). Das Verzeichnis ist bewusst offen; es gibt nur vier Felder (Liste und Suche dieselben: `kuerzel`, `name`, `art`, `mitBenutzer`), nie eine Id, einen Anmeldenamen, den Anmeldetext oder den Anleger, `proSeite` höchstens 100, die Suche höchstens 20 und nie „alle“. Die Angriffsmatrix `Dokumentation/Sicherheit/Angriffsmatrix-I0190.md` entsteht vor dem Bau (security-reviewer).
- Arbeit begrenzt: Die Liste kostet je Aufruf höchstens zwei Abfragen (Seite samt Merkmal und Gesamtzahl) unabhängig von der Seitengröße, die Suche liest höchstens 21 Zeilen, beides gezählt an der einen Lesestelle — keine Wanduhrgrenze im Gate (Antwortzeit der Leitplanke 8 wird in der Lastmessung abgenommen).
- Protokoll: je Lesen `personen.gelesen seite=<n> proSeite=<n> art=<…>` bzw. `personen.gesucht treffer=<n>`, je Abweisung `anfrage.abgewiesen grund=lesen.…`; nie der Suchtext, nie ein Name (Leitplanke 11).
- Darstellung: vollständig per Tastatur bedienbar, hell, dunkel, 360 und 320 px ohne waagerechtes Scrollen, Zielgrößen und Kontrast nach Querschnitt A0001; Wortlaute der Meldungen stammen aus dem freigegebenen Artboard.
- Anfragekörper: Liste und Suche lesen keinen Körper; `POST /api/personen` bleibt unverändert.

## Akzeptanzkriterien

In Klammern steht die vorgeschlagene Testebene je Kriterium; die endgültige nennt der entwickler im Bericht. Wo „Browser“ steht, ist es Browser-Eigenes (Darstellung, Tastatur, Fehlerpfad durch die Oberfläche), kein Hot Path. Ausgangslage vor dem Bau: die Wege und die Oberfläche gibt es nicht. Wortlaute der Meldungen stammen aus dem vom product-owner freigegebenen Artboard D0015; der entwickler trägt sie von dort in den Test, die Kriterien halten nur fest, **wo** eine Meldung erscheint.

### Personen auflisten (I0190)

- [ ] Gegeben die 45 Personen aus US-1, wenn `mi` (kein Superadmin) `GET /api/personen?proSeite=40` ruft, dann ist die Antwort 200 mit `seite` 1, `proSeite` 40, `gesamt` 45 und 40 Einträgen („Architekt“, „Entwickler“, „Mira Imhof“, „Person 01“ bis „Person 37“); `seite=2` liefert 5 Einträge („Person 38“ bis „Person 40“, „Planer“, „Superadmin“), `seite=3` 200 mit leerer Liste und `gesamt` 45; jeder Eintrag hat genau `kuerzel`, `name`, `art`, `mitBenutzer` (nie `id`, `anmeldename`, Anleger), `mitBenutzer` ist wahr für `sa` und `mi` und falsch für die übrigen 43; bei 1, 40 und 100 Einträgen je Seite kostet der Aufruf gleich viele Abfragen (höchstens zwei), nicht eine je Zeile. (Akzeptanztest über den API-Treiber; Zähler als Integrationstest am Lesepunkt)
- [x] Gegeben dieselben Personen sowie `pc` „50 % Rabatt“ und `ul` „Anna_Berg“ (47 Personen), wenn `art=agent`, `art=human`, `q=IMHOF`, `q=PLAN`, `q=%` bzw. `q=_` gesendet wird, dann liefert `art=agent` genau die 3 Agenten (`gesamt` 3), `art=human` die übrigen 44 (`gesamt` 44), `q=IMHOF` genau `mi`, `q=PLAN` genau `plan` einmal (Kürzel „plan“ und Name „Planer“ treffen beide, ergeben aber eine Zeile), `q=%` genau `pc` und `q=_` genau `ul` (kein Zeichen steht als Platzhalter für beliebige andere). (Integrationstest gegen SQL Server)
- [x] Gegeben eine eingerichtete Instanz, wenn `GET /api/personen` ohne Sitzung gerufen wird, dann antwortet kanbanE 401 `anmeldung.erforderlich`; als `mi` ist die Antwort 200 und nie 403; ein API-Key ist an `GET /api/personen` 200, an `POST /api/personen` 403 `anmeldung.sitzung-erforderlich`, und die Antwort trägt `Cache-Control: no-store`; `art=Human`, `seite=0`, `seite=1001`, `seite=abc`, `seite=2147483647`, `proSeite=0`, `proSeite=101`, ein `q` mit 65 Einheiten oder mit Steuerzeichen sind je 400 mit `lesen.art-ungueltig`, `lesen.seite-ungueltig`, `lesen.pro-seite-ungueltig` bzw. `lesen.suche-ungueltig` und die Datenbank liest nichts (Lesezähler 0); `seite=1000`, `proSeite=100` und ein `q` mit 64 Einheiten sind gültig; das Protokoll nennt `personen.gelesen …` und die Abweisungen, aber nie den Suchtext und nie einen Namen (Markenwort als `q`; Positivkontrolle: die Marke steht in der gesendeten Anfrage). (Akzeptanztest über den API-Treiber; Unit für die Formregeln mit allen Grenzen)
- [ ] Gegeben die 45 Personen, wenn `mi` im Kontomenü „Personen“ wählt, dann ist der Eintrag ein Link auf `#/personen` (genau ein Eintrag), die Liste zeigt 40 Zeilen mit Name, Kürzel und Chip „Mensch“, „Agent“ bzw. „abgebildet“ je nach Person, der Wechsel auf Seite 2 zeigt 5, der Filter „Agenten“ zeigt 3, „imhof“ im Suchfeld lässt nur „Mira Imhof“ übrig, und nach Neuladen sowie nach „Zurück“ steht dieselbe Seite mit demselben Filter und Suchtext da; eine Adresse mit `seite=0`, `art=xyz` oder einem Suchtext über 64 Einheiten zeigt Seite 1, „Alle“ bzw. den Suchtext leer. (Browser)
- [x] Gegeben `mi` auf der Seite, wenn der Server langsam antwortet, mit 500 antwortet, die Sitzung abgelaufen ist (401) bzw. der Suchtext „zzz“ nichts findet, dann zeigt die Ansicht beim Laden „lädt“ (nie „leer“ und nie die alte Liste), bei 500 eine Meldung mit „Erneut laden“ (nie „leer“), bei 401 die Anmeldeseite und bei „zzz“ „keine Personen gefunden“; ein Neuladen mitten im Laden führt zur selben Liste. (Browser, mit verzögertem Server)
- [x] Gegeben eine Person mit Name `<img src=x onerror="window.__x=1">` (Marke `__x`) und eine mit 200 Einheiten, wenn `mi` die Liste öffnet, dann erscheinen Name und Kürzel jeder Zeile als Text (kein Element `img` in der Liste, `window.__x` bleibt ungesetzt), und der lange Name bricht um, ohne die Seite bei 360 und 320 px waagerecht scrollbar zu machen; abgetastet über alle Zeilen und beide Felder. (Browser)

### Personen suchen (I0191)

- [x] Gegeben `sa`, `jb` „Jonas Bauer“, `jk` „Julia Kern“, `ma` „Maja Roth“ und `am` „Amara Hoff“, wenn `mi` `GET /api/personen-suche?q=j` ruft, dann ist die Antwort 200 `{treffer, mehr}` mit „Jonas Bauer“ (`jb`), „Julia Kern“ (`jk`), „Maja Roth“ (`ma`) in dieser Reihenfolge und `mehr` falsch; jeder Treffer hat genau `kuerzel`, `name`, `art`, `mitBenutzer`. (Integrationstest gegen die Suche; Akzeptanztest über den API-Treiber)
- [x] Gegeben dieselben Personen, wenn `q=ma`, `q=MA`, `q=JB` und `q=jb` gesendet werden, dann nennen `ma` und `MA` `ma` vor `am` (Kürzel gleich zuerst, obwohl „Amara Hoff“ alphabetisch vorn liegt) und `JB` und `jb` dieselbe Antwort mit `jb` (Kürzel-Treffer unabhängig von der Groß-/Kleinschreibung von `q`). (Integrationstest gegen SQL Server)
- [x] Gegeben 19, 20 bzw. 21 passende Personen „Suchtest 01“ und folgende, wenn `q=Suchtest` gesucht wird, dann sind es 19, 20 bzw. 20 Treffer und `mehr` falsch, falsch bzw. wahr; bei 25 passenden sind es 20 Treffer und `mehr` wahr. (Integrationstest)
- [x] Gegeben 1, 10 und 300 passende Personen (Bestand bis 1000), wenn `q` sucht, dann liest die Suche an der einen Lesestelle höchstens 21 Zeilen (1, 10 bzw. 21), nie 300. (Integrationstest mit Zähler)
- [x] Gegeben eine eingerichtete Instanz, wenn `mi` (kein Superadmin) und der Superadmin suchen, dann antwortet jeder mit 200, ebenso ein API-Key (der Abtasttest „Key-Wege genau …“ nennt `personen` und `personen-suche`), ohne Sitzung ist es 401 `anmeldung.erforderlich`; `q` fehlend, leer, nur Leerraum oder 65 Einheiten ist 400 `lesen.suche-ungueltig` mit Lesezähler 0, 64 Einheiten und „ J “ (getrimmt „J“) sind gültig; die Person `suche` ist über `GET /api/personen-suche?q=suche` auffindbar (nie 405); das Protokoll nennt `personen.gesucht treffer=<n>` bzw. die Abweisung, nie den Suchtext. (Akzeptanztest über den API-Treiber; Unit für die Regel)
- [x] Gegeben der Benutzer `gh` mit Anmeldename „geheim.login“, Kürzel `gh` und Name „Gerda Hanse“ sowie die Namen „50 % Rabatt“, „Anna_Berg“ und „Max [Test]“, wenn gesucht wird nach `geheim`, `%`, `_` bzw. `[`, dann liefert `geheim` keinen Treffer, `%`, `_` und `[` je genau die eine Person mit `mitBenutzer` falsch, `q=Gerda` liefert `gh` mit `mitBenutzer` wahr, und in keiner Antwort kommt ein Feld `anmeldename` oder der Text „geheim.login“ vor (berichtigt PO #194, 2026-12-05: `mitBenutzer` gehört zur Antwort, verboten bleiben genau Anmeldename und Anmeldetext). (Integrationstest; Akzeptanztest für die Antwortform)

### Person in der Maske anlegen (I0192)

- [ ] Gegeben `mi` auf der Seite „Personen“ und kein `entw`, wenn sie „+ Person“ wählt, dann öffnet der Dialog mit Kürzel, Name und der Auswahl „Mensch (ohne Anmeldung)“ / „Agent“, dem Hinweis „Kürzel nicht änderbar und nie wieder frei“ vor dem Absenden und dem Fokus im ersten Feld; sendet sie `entw`, „Entwickler“ und „Agent“, so schließt der Dialog, „Entwickler“ steht mit dem Chip „Agent“ in der Liste, die Statuszeile (`role=status`) nennt Name und Kürzel, der Fokus liegt wieder auf „+ Person“, und nach Neuladen steht die Person weiter da; die Art „Mensch (ohne Anmeldung)“ ergibt den Chip „abgebildet“. (Browser)
- [ ] Gegeben der Dialog, wenn der Server der Reihe nach jeden Fehlercode des Weges zurückgibt — `kuerzel.ungueltig` (`Entwickler1`), `name.ungueltig` (nur Leerzeichen), `art.ungueltig`, `anfrage.ungueltig`, `person.kuerzel-vergeben`, `person.zu-viele`, `anfrage.zu-gross`, `anfrage.kein-json` und ein unbekannter Code —, dann erscheint die Meldung in Worten am zugehörigen Feld (Kürzel, Name, Art) bzw. im Dialog, `kuerzel.ungueltig` nennt die Regel „1 bis 8 Kleinbuchstaben oder Ziffern“, `person.kuerzel-vergeben` den Satz „auch Kürzel von Benutzern und stillgelegten Personen bleiben vergeben“, ein unbekannter Code erscheint als allgemeine Meldung mit dem Code (nie leer), und die Eingaben bleiben stehen; 401 führt zur Anmeldeseite; abgetastet über alle Codes aus der API-Beschreibung von `POST /api/personen`. (Browser mit festgelegten Antworten je Code; echte Fehler `kuerzel-vergeben` über den echten Server mit Positivkontrolle)
- [x] Gegeben ein Server, der erst nach 2 s antwortet, wenn `mi` zweimal schnell „Anlegen“ klickt bzw. zweimal Enter drückt, dann sendet die Maske genau eine Anfrage (während des Sendens ist „Anlegen“ gesperrt), es gibt genau eine Person `entw`, und es erscheint keine Meldung „vergeben“; bricht die Verbindung ab, steht „fehlgeschlagen“ im Dialog, die Eingaben bleiben, und ein erneutes Senden gelingt. (Browser mit verzögertem Server)
- [ ] Gegeben der offene Dialog, wenn `mi` per Tastatur arbeitet, dann schließt Esc ohne Anlegen (der Fokus liegt auf „+ Person“), Tab und Umschalt+Tab verlassen den Dialog nicht, Enter im letzten Feld sendet; hell, dunkel, 360 und 320 px zeigen den Dialog ohne waagerechtes Scrollen. (Browser; Tastatur)
- [x] Gegeben eine Person mit Name `<img src=x onerror="window.__x=1">` (Marke `__x`), die `mi` über die Maske anlegt, wenn die Liste neu lädt, die Statuszeile die Person nennt und ein zweites Anlegen mit demselben Kürzel die Fehlermeldung zeigt, dann steht der Name in Liste, Statuszeile und Meldung als Text (kein Element `img`, `window.__x` ungesetzt); Positivkontrolle: die Marke steht im gesendeten Körper. (Browser)
- [x] Gegeben `mi` (kein Superadmin), wenn sie eine Person anlegt, dann gelingt es ohne Superadmin-Recht (201, nie 403), und der Dialog ist ohne Anmeldung nicht erreichbar (die Adresse `#/personen` führt zur Anmeldeseite). (Browser; der Weg `POST /api/personen` bleibt im Akzeptanztest von R00033)

## Abschlussnachweis #225

Testquellen auf `main` geprüft (`be40b967`), nicht ausgeführt. **13 von 18 Kriterien belegt.** Ohne vollständigen Beleg bleibt das Kriterium offen. Die ursprünglichen Kriterien bleiben unverändert formuliert.

Die Nummern ohne `K` zählen die Kriterien der jeweiligen Gruppe von oben nach unten.

**I0190.1 — Offen: Die Liste für `mi` hat additiv `zustand` (fünf statt genau vier Felder); für den Superadmin mit Sitzung gilt zusätzlich R00093. Seitengrößen und Abfragebudget sind belegt.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs:15`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs#L15) — `Wenn_mi_die_45_personen_zu_40_liest_dann_zwei_seiten_nach_name_mit_genau_fuenf_feldern_und_mitBenutzer_nur_fuer_sa_und_mi`
- [`Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonenverzeichnisRepositoryTests.cs:249`](../Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonenverzeichnisRepositoryTests.cs#L249) — `Wenn_eine_seite_gelesen_wird_dann_kostet_sie_genau_zwei_abfragen_unabhaengig_von_der_seitengroesse`

**I0190.2 — Belegt: Artfilter, Suche ohne Beachtung der Großschreibung, keine Dubletten und Platzhalter als Text.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs:52`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs#L52) — `Wenn_nach_art_und_suchtext_gefiltert_wird_dann_genau_die_passenden_personen_einmal_und_platzhalter_woertlich`
- [`Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonenverzeichnisRepositoryTests.cs:158`](../Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonenverzeichnisRepositoryTests.cs#L158) — `Wenn_nach_der_art_gefiltert_wird_dann_kommen_nur_personen_dieser_art`
- [`Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonenverzeichnisRepositoryTests.cs:179`](../Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonenverzeichnisRepositoryTests.cs#L179) — `Wenn_der_suchtext_name_oder_kuerzel_trifft_dann_genau_diese_person_einmal`

**I0190.3 — Belegt: Sitzungs- und Key-Grenze, `no-store`, Formgrenzen, Abweisung vor der Lesestelle und Protokoll ohne Suchtext.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs:15`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs#L15) — `Wenn_mi_die_45_personen_zu_40_liest_dann_zwei_seiten_nach_name_mit_genau_fuenf_feldern_und_mitBenutzer_nur_fuer_sa_und_mi`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs:86`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs#L86) — `Wenn_die_form_ungueltig_ist_dann_400_mit_dem_code_des_parameters_ohne_lesen_und_ohne_suchtext_im_protokoll`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs:147`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs#L147) — `Wenn_ohne_gueltigen_ausweis_gelesen_wird_dann_401_byte_gleich_vor_jeder_form_und_ohne_eintraege`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs:171`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs#L171) — `Wenn_ein_key_liest_dann_wie_die_sitzung_ein_falscher_key_faellt_nie_aufs_cookie_und_ein_key_legt_nie_an`
- [`Source/KanbanE.BL.Tests/Personen/Verzeichnis/PersonenLesenTests.cs:29`](../Source/KanbanE.BL.Tests/Personen/Verzeichnis/PersonenLesenTests.cs#L29) — `Wenn_die_form_ungueltig_ist_dann_liest_das_verzeichnis_nichts`
- [`Source/KanbanE.BL.Tests/Personen/Verzeichnis/PersonenLesenTests.cs:66`](../Source/KanbanE.BL.Tests/Personen/Verzeichnis/PersonenLesenTests.cs#L66) — `Wenn_der_suchtext_zu_lang_ist_dann_liest_das_verzeichnis_nichts`

**I0190.4 — Offen: Das heutige Kontomenü führt zu „Benutzer“ (`#/benutzer`, R00093); der Suchtext wird nicht mehr in der Adresse gehalten und ist nach Neuladen leer.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:17`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L17) — `Wenn_mi_die_personen_ueber_das_kontomenue_oeffnet_blaettert_filtert_sucht_und_neu_laedt_dann_folgt_die_liste_der_adresse`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:94`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L94) — `Wenn_waehrend_der_eingabepause_im_suchfeld_zurueck_gedrueckt_wird_dann_bleiben_adresse_feld_und_liste_auf_dem_wiederhergestellten_stand`

**I0190.5 — Belegt: Ladezustand auch beim Neuladen, Wiederholen nach 500, Abmeldung nach 401 und leerer Trefferbestand.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:17`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L17) — `Wenn_mi_die_personen_ueber_das_kontomenue_oeffnet_blaettert_filtert_sucht_und_neu_laedt_dann_folgt_die_liste_der_adresse`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:227`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L227) — `Wenn_der_server_langsam_ist_scheitert_oder_die_sitzung_endet_dann_laedt_fehler_mit_erneut_laden_und_anmeldeseite_ohne_eintraege`

**I0190.6 — Belegt: Markup als sichtbarer Text, isolierte Namen/Kürzel in der Liste, keine Elemente aus den Daten und kein Überlauf bei 360/320 px.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:180`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L180) — `Wenn_namen_markup_bidi_oder_sehr_lang_sind_dann_stehen_sie_ueberall_als_isolierter_text_ohne_waagerechtes_scrollen`

**I0191.1 — Belegt: Treffer für `j` in Reihenfolge, Antwortform und genau vier Felder je Treffer.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs:13`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs#L13) — `Wenn_mi_oder_der_superadmin_nach_j_ma_und_JB_suchen_dann_kuerzel_gleich_kuerzel_anfang_name_mit_genau_vier_feldern`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs:41`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs#L41) — `Wenn_nach_jedem_buchstaben_und_jeder_ziffer_gesucht_wird_dann_liefert_jeder_Treffer_genau_vier_Felder_ohne_Anmeldename_und_Id_und_es_sind_hoechstens_20`

**I0191.2 — Belegt: exaktes Kürzel zuerst; Groß- und Kleinschreibung für `ma` und `jb`.**

- [`Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonensucheIntegrationTests.cs:11`](../Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonensucheIntegrationTests.cs#L11) — `Wenn_nach_j_ma_und_grossgeschrieben_gesucht_wird_dann_kuerzel_gleich_kuerzel_anfang_dann_name`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs:13`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs#L13) — `Wenn_mi_oder_der_superadmin_nach_j_ma_und_JB_suchen_dann_kuerzel_gleich_kuerzel_anfang_name_mit_genau_vier_feldern`

**I0191.3 — Belegt: 19/20/21/25 im Grenztest und reales Suchlimit im SQL-Test mit 300 sowie im API-Test mit 25 passenden Personen.**

- [`Source/KanbanE.BL.Tests/Personen/Verzeichnis/PersonensucheTests.cs:15`](../Source/KanbanE.BL.Tests/Personen/Verzeichnis/PersonensucheTests.cs#L15) — `Wenn_n_personen_passen_dann_hoechstens_20_treffer_und_mehr_ab_dem_21`
- [`Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonensucheIntegrationTests.cs:96`](../Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonensucheIntegrationTests.cs#L96) — `Wenn_n_personen_passen_dann_liest_die_suche_hoechstens_21_zeilen_in_einer_abfrage`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs:41`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs#L41) — `Wenn_nach_jedem_buchstaben_und_jeder_ziffer_gesucht_wird_dann_liefert_jeder_Treffer_genau_vier_Felder_ohne_Anmeldename_und_Id_und_es_sind_hoechstens_20`

**I0191.4 — Belegt: Messung an der Lesestelle mit 1/10/300 passenden Personen ergibt 1/10/21 gelesene Zeilen.**

- [`Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonensucheIntegrationTests.cs:96`](../Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonensucheIntegrationTests.cs#L96) — `Wenn_n_personen_passen_dann_liest_die_suche_hoechstens_21_zeilen_in_einer_abfrage`

**I0191.5 — Belegt: Sitzungen, Key, anonyme Abweisung, Formgrenzen vor dem Lesen, Kürzel `suche`, getrimmte Anfrage und Protokoll.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs:13`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs#L13) — `Wenn_mi_oder_der_superadmin_nach_j_ma_und_JB_suchen_dann_kuerzel_gleich_kuerzel_anfang_name_mit_genau_vier_feldern`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs:85`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs#L85) — `Wenn_der_suchtext_fehlt_leer_leerraum_doppelt_steuerzeichen_oder_zu_lang_ist_dann_400_ohne_lesen_und_ohne_suchtext_im_protokoll`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs:147`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs#L147) — `Wenn_ohne_gueltigen_ausweis_gelesen_wird_dann_401_byte_gleich_vor_jeder_form_und_ohne_eintraege`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs:171`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs#L171) — `Wenn_ein_key_liest_dann_wie_die_sitzung_ein_falscher_key_faellt_nie_aufs_cookie_und_ein_key_legt_nie_an`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs:218`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenAuflistenApiTests.cs#L218) — `Wenn_methoden_pfade_oder_fremde_herkunft_probiert_werden_dann_nie_eintraege_ohne_ausweis_und_kein_anderer_weg`
- [`Source/KanbanE.BL.Tests/Personen/Verzeichnis/PersonensucheTests.cs:59`](../Source/KanbanE.BL.Tests/Personen/Verzeichnis/PersonensucheTests.cs#L59) — `Wenn_der_suchtext_fehlt_leer_leerraum_oder_steuerzeichen_ist_dann_abgewiesen_ohne_lesen`
- [`Source/KanbanE.BL.Tests/Personen/Verzeichnis/PersonensucheTests.cs:70`](../Source/KanbanE.BL.Tests/Personen/Verzeichnis/PersonensucheTests.cs#L70) — `Wenn_der_suchtext_65_einheiten_hat_oder_mehrfach_kommt_dann_abgewiesen_ohne_lesen`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Keys/ApiKeyAnlegenTests.cs:47`](../Source/KanbanE.AcceptanceTests/Testfaelle/Keys/ApiKeyAnlegenTests.cs#L47) — `Wenn_alle_registrierten_Api_Wege_abgetastet_werden_dann_erlauben_nur_der_Wer_Weg_und_die_Lesewege_fuer_Personen_und_Benutzer_einen_Key`

**I0191.6 — Belegt: nur wörtliche Platzhaltertreffer, `mitBenutzer` nach Art des Bestands und kein Suchtreffer bzw. Antwortfeld mit Anmeldenamen.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs:41`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs#L41) — `Wenn_nach_jedem_buchstaben_und_jeder_ziffer_gesucht_wird_dann_liefert_jeder_Treffer_genau_vier_Felder_ohne_Anmeldename_und_Id_und_es_sind_hoechstens_20`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs:128`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenSuchenApiTests.cs#L128) — `Wenn_platzhalter_sql_oder_kaputtes_utf8_gesucht_wird_dann_nie_500_nie_alle_und_genau_der_woertliche_treffer`
- [`Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonensucheIntegrationTests.cs:55`](../Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonensucheIntegrationTests.cs#L55) — `Wenn_der_suchtext_mitten_im_kuerzel_oder_nur_im_anmeldenamen_steht_dann_trifft_er_nicht`
- [`Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonensucheIntegrationTests.cs:79`](../Source/KanbanE.BL.IntegrationTests/Personen/Verzeichnis/PersonensucheIntegrationTests.cs#L79) — `Wenn_ein_platzhalterzeichen_gesucht_wird_dann_trifft_es_woertlich`

**I0192.1 — Offen: Nach der Kürzelwechsel-Funktion lautet der Hinweis anders; die heutige Maske fokussiert die Artwahl und zeigt für den Menschen ohne Anmeldung „Mensch“ statt „abgebildet“. Erfolg, Statusansage, Fokus-Rückkehr und Persistenz sind belegt.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:271`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L271) — `Wenn_mi_einen_agenten_und_einen_abgebildeten_menschen_in_der_maske_anlegt_dann_stehen_sie_mit_chip_in_der_liste_und_der_fokus_kehrt_zurueck`

**I0192.2 — Offen: Die API-Codes einschließlich unbekanntem Code und 401 sind abgetastet; die heutige Meldung zu vergebenen Kürzeln lautet „Auch frühere Kürzel bleiben vergeben.“ statt des verlangten Satzes.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:340`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L340) — `Wenn_der_server_jeden_fehlercode_des_anlegens_liefert_dann_steht_eine_meldung_in_worten_am_feld_oder_im_dialog_und_die_eingaben_bleiben`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:424`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L424) — `Wenn_das_kuerzel_echt_vergeben_ist_dann_meldet_die_maske_es_am_feld_und_ein_freies_kuerzel_gelingt`

**I0192.3 — Belegt: verzögertes Senden per Doppelklick und Enter, genau eine Anlage sowie Fehler mit erhaltenem Entwurf und erfolgreichem erneutem Senden.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:447`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L447) — `Wenn_mi_bei_langsamem_server_doppelt_sendet_oder_die_verbindung_abbricht_dann_genau_eine_anfrage_eine_person_und_keine_meldung_vergeben`

**I0192.4 — Offen: Fokusfalle in beide Richtungen, Esc ohne Schreiben, Enter und zwei Darstellungsvarianten sind belegt; in dieser Probe fehlt 360 px (sie verwendet 1120 und 320 px).**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:485`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L485) — `Wenn_der_dialog_offen_ist_dann_bleibt_der_fokus_im_dialog_esc_schliesst_ohne_anlegen_und_enter_im_letzten_feld_sendet`

**I0192.5 — Belegt: derselbe Markenname in Liste, Status und echter Duplikatmeldung, keine Ausführung, Positivkontrolle des gesendeten Werts.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:307`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L307) — `Wenn_mi_einen_markennamen_anlegt_und_doppelt_sendet_dann_steht_er_in_liste_status_und_meldung_als_text`

**I0192.6 — Belegt: Anlegen als `mi` über den Browser und API-Erfolg für Nicht-Superadmins; Aufruf ohne Sitzung führt zur Anmeldung. Die Browserroute heißt inzwischen `#/benutzer` (R00093); alter Link wird dorthin umgeleitet.**

- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:271`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L271) — `Wenn_mi_einen_agenten_und_einen_abgebildeten_menschen_in_der_maske_anlegt_dann_stehen_sie_mit_chip_in_der_liste_und_der_fokus_kehrt_zurueck`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs:522`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonenImBrowserTests.cs#L522) — `Wenn_jemand_ohne_anmeldung_die_adresse_der_personen_oeffnet_dann_sieht_er_die_anmeldeseite_und_keinen_eintrag`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonAnlegenTests.cs:10`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/PersonAnlegenTests.cs#L10) — `Wenn_Mi_und_Jb_Personen_anlegen_dann_entstehen_ein_Agent_und_ein_Mensch_ohne_Benutzer`
- [`Source/KanbanE.AcceptanceTests/Testfaelle/Personen/EineSeiteBenutzerImBrowserTests.cs:110`](../Source/KanbanE.AcceptanceTests/Testfaelle/Personen/EineSeiteBenutzerImBrowserTests.cs#L110) — `Wenn_mi_ein_altes_lesezeichen_oeffnet_dann_fuehrt_es_ohne_neuen_verlaufseintrag_auf_die_seite_benutzer_mit_dem_passenden_filter`

## Betroffene Verzeichnisstruktur

Schnitt nach ADR-0044 und A00094/A00095:

- Topic `Personen` (Eigner von `dbo.Person`): `Source/KanbanE.BL/Personen/` — `Personenlistenform` und Suchtextregel (pur), `PersonenLesen`, `Personensuche` (Interactors), Lesefragen im `PersonenRepository` (Merkmal `mitBenutzer` per `LEFT JOIN dbo.Benutzer`).
- Host: `Source/KanbanE.Web/Personen/Personenendpunkt.cs` — `MapGet` für `GET /api/personen` und `GET /api/personen-suche` neben `MapPost` (Adapter, keine Logik).
- Oberfläche: `Source/KanbanE.Web/wwwroot/personen.js`, `personen.css`, **gemeinsame Bausteine `wwwroot/maske-bausteine.js`** (Seitenwähler, Dialograhmen, Fehlerabbildung; teilt sich diese Anforderung mit R00035), Eintrag in `index.html` neben `#passwort-aendern-link`.
- Tests: `Source/KanbanE.BL.Tests/Personen/`, `Source/KanbanE.BL.IntegrationTests/Personen/`, `Source/KanbanE.AcceptanceTests/Testfaelle/Personen/` samt Testsprache und Treibern (`PersonenApi`, `Personenmaske`).
- Wireframe: [D0015](../Dokumentation/Wireframes/D0015.dc.html) (neu; der gestalter zeichnet es für #189, Freigabe PO vor dem Bau der Oberfläche).
- Sicherheit: `Dokumentation/Sicherheit/Angriffsmatrix-I0190.md` (vor dem Bau).

## Technische Überlegungen

### Ablauf

Vorplanung aus der WBS (B0421–B0431, I0190, I0191, I0192); welche Bubbles es beim Bauen wirklich werden, entscheidet der entwickler. B0432 bleibt als Reserve frei.

1. **Liste lesen** (I0190)
   - 1.1 Wertregeln `Personenlistenform`: `q`, `art`, `seite`, `proSeite` (B0421)
   - 1.2 Lesefrage: eine Seite samt `mitBenutzer` plus Gesamtzahl, Reihenfolge Name/Kürzel, Suchtext ohne Platzhalter (B0422)
   - 1.3 `PersonenLesen`: Form, Lesen (B0423)
   - 1.4 Adapter `GET /api/personen` (B0424)
   - 1.5 Maskenbausteine (B0431) und Seite: Route, Kontomenü, Liste, Filter, Zustände, Adresse (B0425)
2. **Suche** (I0191)
   - 2.1 `Personensuche`: Form 1–64, `TOP 21` lesen, `mehr` (B0427)
   - 2.2 Adapter `GET /api/personen-suche` (B0428)
3. **Anlegen in der Maske** (I0192)
   - 3.1 Dialog: Hinweis, Sperre beim Senden, Fokus (B0429)
   - 3.2 Fehlercode → Meldung je Feld (B0430)
4. **Treiber und Testfälle** (B0426), geteilt mit allen drei Interactions

### Grobentwurf (Klassen-Entwurf ohne Implementierungen)

**Wichtige Einstiegsstellen:** `Personenendpunkt.cs` (Bindung der zwei `GET`-Wege neben `MapPost`); Kontomenü und Seite in `index.html`; Route in `wwwroot` nach dem Muster von `signale.js` und `klassen.js`; `Beschreibungspruefung` und API-Beschreibung.

- `Personenlistenform` (DTO, immutable) — geprüfter Suchtext, Art, Seite, Seitengröße; Abweisungsgrund nach `Leseformgrund`-Muster der Boards.
- `Personenseite` und `Personeneintrag` (DTO, immutable) — Kürzel, Name, Art, `mitBenutzer`; `gesamt`.
- `PersonenLesen` (Integration, Interactor) — `AusfuehrenAsync(form, ct)` → `Gelesen(seite)` | `Ungueltig(grund)`.
- `Personensuche` (Integration, Interactor) — `AusfuehrenAsync(q, ct)` → `Treffer(treffer, mehr)` | `Ungueltig`; ein Treffer trägt Kürzel, Name, Art und `mitBenutzer` (seit PO #194, 2026-12-05).
- Lesefragen (Operation, Ressourcenzugriff) im `PersonenRepository`: eine Seite samt Gesamtzahl; die Suche mit `TOP 21`, samt Merkmal `mitBenutzer` wie die Liste.

### Änderungen an bestehenden Klassen

- `Personenendpunkt`: zwei zusätzliche `MapGet`; `POST` bleibt.
- `index.html`: ein Eintrag „Personen“ im Kontomenü; Seitenkörper der Oberfläche.
- `Beschreibungspruefung` und API-Beschreibung: die zwei neuen Wege samt Fehlern (beide ohne Körper).

### Bauhinweise für den entwickler

- **Test zuerst**, in dieser Reihenfolge: Wertregeln (Unit) → Lesefragen (Integration gegen SQL Server mit Zählern: Abfragen je Aufruf, gelesene Zeilen) → Interactors (Lesezähler 0 bei Abweisung) → Adapter (Akzeptanz) → Oberfläche (Browser); der Treiber (B0426) wächst mit jedem Teil, jeder neue Test war einmal rot (Zähler und Abwesenheit mit Positivkontrolle).
- **Keine Migration**: kein neuer Index (≤ 1000 Zeilen, `UQ_Person_Kuerzel` trägt den Kürzelvergleich); `zustand`, der Filter „nicht stillgelegt“ und `StillgelegtAm` kommen mit I0134 (Migration dort). Bau so, dass das rein additiv ist: der Test „Felder genau …“ wird dort um `zustand` erweitert, die Oberfläche zeigt einen unbekannten Wert als Text.
- **Gemeinsame `wwwroot/maske-bausteine.js`** mit Karte #188 (R00035 „Gemeinsame Bausteine“): wer zuerst baut, legt die Datei an (Seitenwähler, Dialograhmen, Fehlerabbildung), der andere übernimmt sie, statt eine zweite zu schreiben; beim Zusammenführen mit `karte/188` liegen in A00003, A00004, A00006 und A00052 Zeilen nebeneinander — beide behalten.
- **Wegekollision**: die Suche liegt bewusst unter `/api/personen-suche`, nicht unter `/api/personen/suche` — „suche“ ist ein gültiges Kürzel, und I0134 bindet `/api/personen/{kuerzel}/…`.
- **Kürzel-Vergleich**: Kürzel sind klein; `q` wird für den Kürzelvergleich invariant kleingeschrieben (nie kulturabhängig, Türkisch: `I` → `ı`); Probe `q=JB` findet `jb`. Der Namensvergleich folgt der Kollation der Datenbank.
- **Vor B0427/B0428 den Zweig auf `main` rebasen** (#28 Keys liegen dort; ohne Rebase ignoriert der Zweig `Authorization`, die Key-Proben sind nicht prüfbar; Hinweis 1 der Angriffsmatrix). `.AuchMitKey()` an `GET /api/personen` und `GET /api/personen-suche`, **nicht** an `POST /api/personen`; Abtasttest B0388 „Key-Wege genau …“ um beide Wege erweitern (wer als Zweiter merged, übernimmt es).
- **Cache-Control**: kein eigener Kopf am Weg; `no-store` kommt aus der Kette.
- **Erst zeichnen, dann bauen**: B0425, B0429 und B0430 erst nach dem Artboard D0015 und der Freigabe des PO; die API-Teile (B0421–B0424, B0427, B0428) laufen davor.
- **Browser-Tests**: Neuladen mitten im Laden, Doppelklick und Netzabbruch mit verzögertem Server (nicht mit einem Fake, der sofort antwortet); Testdaten ohne fremde Suchbegriffe — „j“, „ma“, „%“, „_“, „[“ stehen in keinem Namen anderer Proben als Teilzeichenkette.
- **Eingaben im Log**: der Suchtext erscheint nie im Protokoll, auch nicht gekürzt; Probe: Markenwort als `q`, Protokoll durchsuchen.
- **Adresse**: `#/personen?art=agent&q=imhof&seite=2`; ein Seitenwechsel legt einen Verlaufseintrag an, Tippen im Suchfeld ersetzt den Eintrag (kein Eintrag je Zeichen); ungültige Werte fallen auf die Vorgabe zurück, keine Fehlerseite.
- **Fehlercodes**: `lesen.art-ungueltig` kommt zu den drei Codes von `GET /api/boards` dazu; ein Fehlercode der API-Beschreibung ohne Meldung in der Maske lässt den Abtasttest rot werden.
- **Hinweise für den gestalter (Artboard D0015)**: neue Datei `Dokumentation/Wireframes/D0015.dc.html` nach der Vorlage `Personen.html`, **ohne** Zeitleiste und ohne „woran gerade“; zu zeigen sind die Seite (Kopf mit Filter Alle/Menschen/Agenten, Suchfeld, „+ Person“, Zeilen mit Avatar, Name, Kürzel und Chip Mensch/Agent/abgebildet, Seitenwähler, rechts freier Platz je Zeile für Stilllegen und die Tagesleiste, den das Artboard nicht vorlegt); Zustände der Ansicht lädt, Liste, leer (Filter oder Suche ohne Treffer), Ladefehler mit „Erneut laden“; der Dialog „Person anlegen“ (Kürzel, Name, Art als Auswahl „Mensch (ohne Anmeldung)“ / „Agent“, Hinweis „Kürzel nicht änderbar und nie wieder frei“) mit bereit, sendet, Fehler 400 je Feld, 409 vergeben (Satz „auch Kürzel von Benutzern und stillgelegten Personen bleiben vergeben“), 409 zu viele, fehlgeschlagen, erledigt (Statuszeile, Fokus zurück); das Kontomenü mit dem Eintrag „Personen“; hell und dunkel, breit sowie 360 und 320 px; den Namen als Text (Markenname `<img …>` im Beispiel). Gleiche Bauteile wie D0004 Abschnitt „Benutzer“ (#188): Seitenwähler, Dialograhmen, Fehlermeldungen. Freigabe durch den product-owner vor dem Bau der Oberfläche.

## Tests

Nach Skill `test-pyramide` und der Regel „Interactor je Interaction, E2E nur für den Hot Path“.

**Kandidaten für Unit Tests (pure Logik nach IOSP):**
- `Personenlistenform` und die Suchtextregel: alle Grenzen (64/65 Einheiten, `seite` 0/1/2147483647/2147483648 (bis PO #196: 1000/1001), `proSeite` 1/100/101, `art`, Steuerzeichen, Trimmen) und die Aufbereitung von `%`, `_`, `[`.
- Abbildung `Personenart` ↔ `human`/`agent` und Chip aus Art und `mitBenutzer`.

**Integration:** Lesefragen gegen SQL Server mit Zählern (Abfragen je Aufruf, gelesene Zeilen bei 1, 10, 300), Reihenfolge, Suchtext ohne Platzhalter, Kürzelvergleich; `PersonenLesen` und `Personensuche` mit Form vor Lesen und Lesezähler 0 bei Abweisung.
**E2E:** API-Akzeptanz für die Wege (Statuscodes, Felder, Protokoll); Browser nur für Browser-Eigenes (Zustände der Ansicht, Text statt Markup, Tastatur und Fokus, Doppelklick, Adresse).

## Abhängigkeiten

- Abhängig von: R00033 Person anlegen (I0133, auf `main`: `POST /api/personen`, `dbo.Person`, `PersonenRepository`); R00005 Anmelden und abmelden (I0014: Sitzung, Anmeldepflicht); R00035 Benutzerverwaltung (Karte #188) nur für die gemeinsame Datei `maske-bausteine.js` — kein harter Block, wer zuerst baut, legt sie an; ADR-0044, ADR-0041, A00094, A00095, A00090; **vor dem Bau der Oberfläche**: Artboard D0015 mit Freigabe des PO; **vor dem Bau der Wege**: die Angriffsmatrix `Angriffsmatrix-I0190.md`.
- Berührt parallel: Karte #188 (`maske-bausteine.js`), #134 (I0134 ergänzt `zustand`, Aktion in der Zeile, Migration `StillgelegtAm`) und #135 (I0135 setzt auf Seite und Zeilen, eigener Weg `GET /api/personen/uebersicht`); Karte #28 (API-Keys) für den Key-Weg.
- Blockiert: I0106 Zuständige setzen (Braucht I0191); I0193 Zuständige im Dialog wählen (Braucht I0191, eigene Anforderung); I0192 braucht I0190; I0134 und I0135 setzen auf I0190 auf.

## Offene Fragen

Keine blockierenden Fragen aus der Planung. Die folgenden Entscheidungen sind bereits in die Kriterien eingeflossen; Abweichungen durch Folgeanforderungen stehen im Abschlussnachweis.

- **Key an Liste und Suche**: entschieden (Director, nach Angriffsmatrix E1, 2026-12-01): Key an beiden GET-Wegen 200, an POST 403; Kriterien oben, Bauhinweis zum Rebase.
- **Name ohne Format- und Bidi-Zeichen** (Unicode-Kategorie Cf): vom PO entschieden (2026-12-01): eine Regel für Person und Benutzer, kleine Anforderung, Sollte; **nicht Teil dieser Anforderung**, eigene Karte auf dem Board; bis dahin zeigt die Oberfläche den Namen als Text (US-5), und der Name gilt nie als Recht. Umgesetzt mit R00061 (Karten #193/#207): Cf bleibt verboten, mit der einen Ausnahme ZWJ/ZWNJ (U+200D/U+200C) unmittelbar zwischen zwei Zeichen, die weder Leerzeichen noch verboten noch selbst ZWJ/ZWNJ sind — für persische und indische Namen und Emoji-Folgen; am Rand, doppelt oder neben Leerzeichen bleibt es `name.ungueltig` (PO 2026-12-03, verfeinert die Entscheidung vom 2026-12-01).
- **Chip „abgebildet“ für jeden Angemeldeten**: vom PO entschieden (2026-12-01): ja, nur in der Liste, nie in der Suche, nie mit Anmeldename oder Id. **Teilweise abgelöst** (PO #194, 2026-12-05, `AI-Team/po-entscheidungen.md` Zeile „Art „abgebildet“ in der Personenauswahl“): auch die Suche liefert `mitBenutzer`; nie Anmeldename, Anmeldetext oder Id gilt weiter.
- **Kontomenü bis I0161**: vom PO entschieden: ja, genau ein Eintrag, später im Menü „Mehr“.
- **Seite, Filter und Suchtext in der Adresse**: vom PO entschieden: ja.
- **Glossar** (fachspezialist): „abgebildet“ (Mensch ohne Benutzer) und „Personenverzeichnis“ stehen noch nicht als eigene Einträge (D00040 „Person“ trägt den Begriff).

## Manuelle Vorbereitungstätigkeiten

- Keine.

## Manuelle Nachbereitungstätigkeiten

- Keine.

## Warum löst diese Anforderung das Problem?

Auslöser: eine Person lässt sich heute nur über einen API-Aufruf von Hand anlegen (`POST /api/personen`), es gibt keinen Weg, sie zu lesen, und die Aufgabendialoge nehmen das Kürzel als freien Text — wer das Kürzel nicht kennt, fragt nach oder tippt falsch. Öffnet Mira unter „Personen“ die Liste, sieht sie, wer mitarbeitet und ob jemand nur abgebildet ist; legt sie jemanden im Dialog an, steht der Neue sofort in der Liste, und jede Fehlermeldung steht am Feld — dann braucht niemand einen Aufruf von Hand, und die Zuständigkeit hat ein Verzeichnis statt Wissen über die Schnittstelle. Weil die Suche höchstens 20 Treffer liefert und nie „alle“, kann die Auswahl von I0106 und I0193 bei 300 Personen schnell bleiben, ohne das Verzeichnis zu öffnen; weil Liste und Suche zwei Wege sind, ändert eine neue Spalte der Liste (I0134, I0135) nie den Vertrag der Auswahl. Weil jeder Teil seine eigene Karten-Größe hat (sehen, suchen, anlegen) und die API-Teile vor der Freigabe des Artboards laufen, ist jede Stufe für sich nutzbar und prüfbar.

## Missing-Docs

- Keine.

## Notizen

**Optionen des Schnitts** (Skill `optionen-vor-entscheidung`; die technischen Optionen — Wer liest, Wege, Topic, Seite — stehen mit Begründung in ADR-0044):

| | A: eine Interaction „Personen im Browser“ | B: erst alle Wege, am Ende die Maske | C: drei Slices Liste, Suche, Anlegen in der Maske (gewählt) |
|---|---|---|---|
| Nutzbar nach dem ersten Slice | erst nach allem | nichts im Browser bis zum Schluss | Liste sofort; Suche für I0106 unabhängig |
| Parallel baubar | nein | Wege ja, Maske nein | Liste und Suche ja; Anlegen nach der Liste |
| Größe | 11 Bubbles, an das Artboard gebunden | gemischt | 7 / 2 / 2 Bubbles |
| Risiko | Maske wird wieder vertagt, API wartet auf Artboard | Maske wird wieder vertagt (wie bei I0133) | Treiber B0426 und Bausteine B0431 werden geteilt |

Empfehlung und Entscheidung: C — die Maske war schon einmal „zusammen mit D0015“ vertagt worden und bekam keine Karte.

**Verworfene Alternativen:**
- Maske-Anlegen als Bubbles unter I0133: I0133 ist als API abgenommen, und `Braucht` I0190 für die Liste, die selbst I0133 braucht, wäre ein Zyklus; „Ein Ablauf, zwei Wege“ gilt hier ohne Zyklus als eigene Interaction mit Verweis auf R00033.
- Einen eigenen Treiber je Interaction: 13 statt 11 Bubbles, die reservierten Nummern B0421–B0432 reichten nicht; die Kosten sind eine geteilte Testsprache.
- Das Merkmal „abgebildet“ weglassen (ADR-0044 Variante D): vom PO verworfen, das Artboard zeigt es.
- Die Suche unter `/api/personen/suche`: Kollision mit dem Kürzel `suche` und mit I0134.

**Außerhalb dieser Anforderung:** Stilllegen und Zurückholen (I0134), Personenübersicht mit „woran gerade“, Tagesleiste und Datumsblättern (I0135), Auswahl der Zuständigen im Dialog „Neue Aufgabe“ (I0193, eigene Anforderung) und beim Zuständigen-Setzen (I0106), Menü „Mehr“ und `g p` (I0161), Name ohne Format- und Bidi-Zeichen (eigene Karte), Kürzel oder Art ändern (nicht vorgesehen, R00033), Personen löschen (nicht vorgesehen).

**Berichtigung 2026-12-05 (PO #194, Option A; `AI-Team/po-entscheidungen.md`, Zeile vom 2026-12-05 „Art „abgebildet“ in der Personenauswahl“, Commit 0bc83b1a):** Die Suche `GET /api/personen-suche` liefert je Treffer additiv `mitBenutzer` (Bedeutung und Name wie in `GET /api/personen`), damit die Auswahl von I0193 (R00055) und I0106 „abgebildet“ zeigen kann. Berichtigt sind Beschreibung, US „Die Auswahl findet Personen“, die Funktionale Anforderung zur Suche, die Sicherheitszeile der Nicht-funktionalen Anforderungen, die Kriterien „Suche nach j“ (Antwortform) und „geheim.login“ (Verbot) sowie der Grobentwurf. Das frühere Verbot „nie `mitBenutzer`“ entfällt; verboten bleiben genau `anmeldename` (und jede Id) und der Anmeldetext. Begründung des PO: das Merkmal zeigt `GET /api/personen` schon demselben Kreis (jeder Angemeldete, Sitzung oder Key); die Suche braucht `q` und liefert höchstens 20 Treffer, ist also nicht ergiebiger als die Liste. Gebaut wird die Erweiterung mit I0193 (Bubble B0896), nicht als Nacharbeit von I0191.
