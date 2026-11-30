# Belegliste #172 — Browser-Varianten

Vorher-Stand: `ae2f5a4` (nach I0170 und I0171). Die folgende Tabelle nennt die Fallzahlen und historischen Referenzzeiten aus `Werkzeuge/Testauswahl/laufzeiten.json`; sie sind **kein** Ersatz für das Messpaar K8.

| Browserklasse | Fälle vorher | historische Referenz (s) | Fälle nachher |
|---|---:|---:|---:|
| `EigenesPasswortImBehaelterBrowserTests` | 120 | 958,8 | 56 = 50 Vertreter + 1 Mitglied + 5 Spiegel |
| `BoardWechselnImBrowserTests` | 85 | 692,2 | 50 = 30 Vertreter + 1 Mitglied + 6 Spiegel + 13 unveränderte Fälle |
| `AufgabeAnlegenImBrowserTests` | 70 | 635,9 | 41 = 20 Vertreter + 2 Mitglieder + 5 Spiegel + 14 unveränderte Fälle |

### Messpaar (R00021: K1, K8 und K9)

Jeweils derselbe Rechner und 2 NUnit-Worker, `nice -n 10`, `-m:1`; ohne Coverage, nur die drei Browserklassen. Vorher `ae2f5a4`, danach `de969eb`. Die Startlast (1/5/15 min) betrug `2,57 / 3,66 / 4,39` bzw. `5,80 / 8,15 / 7,47` (160 s bis zur Lastfreigabe nach dem ersten Lauf). Beide Läufe bestanden ohne übersprungene Tests; die Namen der 27 Einzeltests stimmen im TRX überein.

| Klasse | Summe vorher (s) | Summe nachher (s) |
|---|---:|---:|
| Passwort | 769,56 | 419,61 |
| Boardwechsel | 636,31 | 316,52 |
| Aufgabe | 463,29 | 327,08 |
| **Summe** | **1.869,16** | **1.063,21 (−43,12 %)** |

Wanduhr (TRX): 1.100,78 → 645,38 s. `lernen --worker 2` übernahm 56/50/41 Tests; `pruefen` endete mit Ausgang 0, `zuordnung.toml` blieb unverändert. Nur als Schätzung über sämtliche Akzeptanzklassen aus den Laufzeit-Snapshots vor/nach der Messung: Σ ÷ 3 = 35,96 → 29,16 min, kein gemessener Gesamtlauf.

Die Testnamen sind innerhalb von `KanbanE.AcceptanceTests.Testfaelle` angegeben. `PW` steht für `Benutzer.EigenesPasswortImBehaelterBrowserTests`, `BW` für `Boards.BoardWechselnImBrowserTests`, `AA` für `Aufgaben.AufgabeAnlegenImBrowserTests`. Die unveränderten Einzeltests behalten Name, Argumente und Prüfkörper. R00013:124 wird nach Betreiberfreigabe als Vollprodukt über die Ausgangsklassen, mit je einem Mitgliedsfall und mit paarweiser Rollendeckung gelesen (nicht als Produkt über die einzelnen gleichwertigen Ausgänge und Rollen).

Die drei Bezeichnungen **Passwort-Raster**, **Boardwechsel-Raster** und **Aufgabenraster** stehen für diese Testmethoden einschließlich ihrer erzeugten Fallnamen `<Methode>_<Art>_<Rolle>_<Klasse>_<Ausgang>_<Weg>[_<Behälter>]`:

- Passwort-Raster: `PW.Wenn_ein_behaelter_waehrend_der_anfrage_offen_ist_dann_bleibt_der_fokus_und_der_ausgang_sichtbar_oder_angesagt`
- Boardwechsel-Raster: `BW.Wenn_eine_Suche_antwortet_und_das_Popover_verlassen_wird_dann_bleibt_der_Fokus_stabil`
- Aufgabenraster: `AA.Wenn_das_Fenster_waehrend_der_Anfrage_verlassen_werden_soll_dann_bleibt_es_offen_bis_zum_Ausgang_und_zeigt_ihn`

## Passwort — R00008

| Kriterium / Anteil | Test vorher (Browser-E2E) | Test nachher (Browser-E2E) | Art / Mutant |
|---|---|---|---|
| 89: Erfolg, Ansage, Anmelden mit neuem statt altem Passwort | `PW.Wenn_Mi_Kontomenue_BleibtOffen_Geaendert` | Passwort-Raster, Ausgang `Geaendert`; separater Hot Path `EigenesPasswortBrowserTests` bleibt unangetastet | Vertreter, Spiegel; P2/P3 für den Fokus |
| 90, 94, 95 (Teil): welches Passwort sich nach Erfolg bzw. Fehlschlag zur Anmeldung eignet | `PW.Wenn_Mi_Kontomenue_BleibtOffen_Geaendert`, `PW.Wenn_Mi_Kontomenue_BleibtOffen_BisherigesFalsch`, `PW.Wenn_Mi_Kontomenue_BleibtOffen_RegelverstossAmServer` | Passwort-Raster, dieselben Ausgänge und unveränderte Prüfung der zwei Anmeldungen; Status, Grenzen und Sitzungen bleiben auf API-/Integrationsebene | Vertreter; nichts nach unten verschoben |
| 100: bisheriges falsch, Fokus, Eingaben und bisheriges Passwort bleiben | `PW.Wenn_Mi_Kontomenue_BleibtOffen_BisherigesFalsch` | Passwort-Raster, Ausgang `BisherigesFalsch`; Korrektur und erneutes Absenden bleiben separat geprüft | Vertreter; P2 für den Fokus |
| 101: Verbindungsabbruch und 503; Meldung, Eingaben und bisheriges Passwort | `PW.Wenn_Mi_Kontomenue_BleibtOffen_Netzabbruch`, `PW.Wenn_Mi_Kontomenue_BleibtOffen_Serverfehler` | Passwort-Raster, Klasse `Netzabbruch`, mit demselben Prüfweg für den 503 | Vertreter und Mitglied; P1 |
| 101: zusätzliche Fehleranzeige bei Regelverstoß vom Server | `PW.Wenn_Mi_Kontomenue_BleibtOffen_RegelverstossAmServer` | Passwort-Raster, Ausgang `RegelverstossAmServer`; lokale Prüfungen bleiben separat | Vertreter; P2 für den Fokus |

Netzabbruch/503: kein Unterschied unten (beide Antworten im Browser gefälscht). `PruefeGueltigesPasswortAsync` bleibt auch für diese Ausgänge bestehen.

## Boardwechsel — R00013

| Kriterium / Anteil | Test vorher (Browser-E2E) | Test nachher (Browser-E2E) | Art / Mutant |
|---|---|---|---|
| 106: Nutzungen, Reihenfolge, leere Liste des Superadmin | `BW.Wenn_mi_Boards_benutzt_hat_dann_beginnt_der_Umschalter_mit_dem_juengsten`, `BW.Wenn_mi_12_Boards_benutzt_hat_dann_sieht_er_10_und_der_Superadmin_keine_Auffuellung` | dieselben Tests | unverändert |
| 110: Suchreihenfolge | `BW.Wenn_mi_sucht_und_Pfeil_und_Enter_drueckt_dann_oeffnet_das_zweite_Board` | derselbe Test | unverändert |
| 111: Folgeantwort, nächster Ausschnitt und Fokus | `BW.Wenn_eine_Folgeseite_die_letzte_ist_dann_haengt_sie_Treffer_an_und_der_Fokus_kehrt_zurueck`, `BW.Wenn_der_Bildschirm_niedrig_ist_dann_bleiben_Suche_Status_und_Anlegen_ohne_Seitenscrollen_bedienbar` | dieselben Tests | unverändert |
| 113: Suchfeldgrenze und Suche danach | `BW.Wenn_mehr_als_100_Zeichen_eingefuegt_werden_dann_haelt_das_Suchfeld_100_und_die_Suche_laeuft` | derselbe Test | unverändert |
| 117: fremde Boards nicht sichtbar | `BW.Wenn_mi_Personal_sucht_dann_bleibt_es_verborgen_und_bei_ungueltiger_Sitzung_folgt_die_Anmeldung` | derselbe Test | unverändert |
| 123: Tastatur, Literaltext, aktive Adresse und Fokus | `BW.Wenn_mi_sucht_und_Pfeil_und_Enter_drueckt_dann_oeffnet_das_zweite_Board`, `BW.Wenn_mi_die_erste_Option_waehlt_dann_bleibt_die_Adresse_und_Titel_sind_Text_auch_bei_320_Pixeln`, `BW.Wenn_Pfeil_und_Enter_direkt_nach_dem_Tippen_kommen_dann_oeffnet_das_zweite_Board_sobald_die_Antwort_da_ist` | dieselben Tests | unverändert |
| 124: veraltete und späte Antworten, Fokus je Ausgang und Weg, Wiederöffnen, leere Treffer, Fehler und Retry | `BW.Wenn_eine_Suche_antwortet_und_das_Popover_verlassen_wird_dann_bleibt_der_Fokus_stabil` (72 Fälle); 401: `BW.Wenn_mi_Personal_sucht_dann_bleibt_es_verborgen_und_bei_ungueltiger_Sitzung_folgt_die_Anmeldung` | Boardwechsel-Raster und unveränderter 401-Test | Vertreter, Mitglied, Spiegel; B1/B2 |

Serverfehler/Netzabbruch: kein Unterschied unten (beide Antworten im Browser gefälscht).

## Aufgabe — R00009

| Kriterium / Anteil | Test vorher (Browser-E2E bzw. API) | Test nachher | Art / Mutant |
|---|---|---|---|
| 111: Hot Path mit Neuladen und zweitem Treiber | `AA.Wenn_mi_mit_1_und_2_auf_Entwicklung_Login_reparieren_anlegt_dann_liegt_3_mit_mi_oben_in_Zu_erledigen` | derselbe Test (Browser und API) | unverändert |
| 112: Tastenkombinationen und Fensterzustand | `AA.Wenn_mi_mit_Umschalt_Strg_Enter_und_dann_mit_Strg_Enter_anlegt_dann_bleibt_das_Fenster_erst_offen_und_schliesst_dann` | derselbe Test (Browser) | unverändert |
| 113: Eingabe `n`, gehaltene und wiederholte Tasten | `AA.Wenn_mi_im_Titelfeld_von_Board_anlegen_n_tippt_dann_steht_n_im_Feld_und_kein_Fenster_oeffnet_sich`, `AA.Wenn_mi_Strg_Enter_gedrueckt_haelt_dann_entsteht_genau_eine_Aufgabe`, `AA.Wenn_mi_waehrend_einer_Antwort_von_2_s_ein_zweites_Mal_Strg_Enter_drueckt_dann_entsteht_genau_eine_Aufgabe` | dieselben Tests (Browser) | unverändert |
| 117: Kürzel statt Anmeldename; unbekannte/zu viele Zuständige | `AA.Wenn_michaela_mit_dem_Kuerzel_mi_anlegt_dann_ist_mi_vorbelegt_und_zustaendig`, `AA.Wenn_das_Fenster_waehrend_der_Anfrage_verlassen_werden_soll_dann_bleibt_es_offen_bis_zum_Ausgang_und_zeigt_ihn`, `Aufgaben.AufgabeAnlegenTests.Wenn_Zustaendige_doppelt_unbekannt_oder_zu_viele_sind_dann_zaehlen_Doppel_einmal_und_Fehlfaelle_legen_nichts_an` (API) | unveränderter Kürzel- und API-Test; Aufgabenraster prüft beide genauen Meldungen am selben Feld | Vertreter + Mitglied + tiefer Beleg; A2/A4 |
| 118: Anlegen über beide Schaltflächen | `AA.Wenn_mi_ueber_Plus_in_In_Arbeit_und_ueber_Neue_Aufgabe_anlegt_dann_liegt_jede_oben_in_ihrer_Spalte` | derselbe Test (Browser) | unverändert |
| 124 (Teil): nach ungültigem Titel keine Aufgabe | `AA.Wenn_das_Fenster_waehrend_der_Anfrage_verlassen_werden_soll_dann_bleibt_es_offen_bis_zum_Ausgang_und_zeigt_ihn` (`TitelUngueltig`), `AA.Wenn_mi_ohne_Titel_Strg_Enter_drueckt_dann_bleibt_das_Fenster_offen_mit_dem_Hinweis_und_es_entsteht_keine_Karte` | Aufgabenraster (`TitelUngueltig`) und derselbe Einzeltest; API-Grenzen separat | Vertreter und Spiegel; A2 für den Feldfokus |
| 125 (Teil): Aufgabe als Superadmin anlegen | `AA.Wenn_das_Fenster_waehrend_der_Anfrage_verlassen_werden_soll_dann_bleibt_es_offen_bis_zum_Ausgang_und_zeigt_ihn` (`Angelegt` als Superadmin) | Aufgabenraster, Spiegelfall `Angelegt` | Spiegel; A3 ist die Rollenkontrolle am Fehlerpfad, nicht die API-Rechteprobe |
| 129: Senden, Fehler, Neuversuch, Titel-/Fokuszustand, abgelaufene Sitzung | `AA.Wenn_das_Fenster_waehrend_der_Anfrage_verlassen_werden_soll_dann_bleibt_es_offen_bis_zum_Ausgang_und_zeigt_ihn`, `AA.Wenn_das_Anlegen_nach_2_s_mit_500_antwortet_dann_bleibt_das_Fenster_mit_dem_Titel_offen_und_Erneut_versuchen_legt_an`, `AA.Wenn_die_Antwort_ausbleibt_dann_ist_der_Ausgang_unbestaetigt_und_der_Titel_bleibt`, `AA.Wenn_mi_ohne_Titel_Strg_Enter_drueckt_dann_bleibt_das_Fenster_offen_mit_dem_Hinweis_und_es_entsteht_keine_Karte`, `AA.Wenn_die_Sitzung_abgelaufen_ist_dann_fuehrt_Strg_Enter_zur_Anmeldeseite` | Aufgabenraster und dieselben Einzeltests (Browser) | Vertreter, Mitglied (Frist mit eigener Uhr), Spiegel; A1/A2/A3 |

Netzabbruch/Frist: kein Unterschied unten (beide Antworten im Browser gefälscht). Die Zuständigen-Regeln liefern zwei verschiedene fachliche Texte; die Klasse fasst **nur** das Fokusziel und den Schließweg zusammen, nie den Text.

## Mutationsproben

Je Zeile genau eine Änderung in einer Kopie des committeten Stands (`35451cc` bis A2, `3464a68` ab A3; unveränderte Raster und Prüfkörper). Die Fallnamen der Raster sind hier durch ihre Suffixe in der angegebenen Klasse bezeichnet. Die Builds der Mutanten waren grün; die roten Proben brachen jeweils an der angegebenen Beobachtung ab.

| Probe | Änderung (Datei und Stelle) | Geforderter roter Fall bzw. Mengenzuwachs | Ergebnis |
|---|---|---|---|
| R1 | `Anmeldeseite.Passwort.cs`: `NochOhneKlasse` zu `Passwortausgang` hinzufügen | `Wenn_das_Passwortraster_entsteht_dann_deckt_es_beide_Behaelter_und_alle_Klassen_Wege_und_Rollen`: Fehler nennt den neuen Wert | Exit 1: „Passwortausgang ohne Klasse“, Wert `NochOhneKlasse` |
| R2 | `Variantenraster.cs`: beim Spiegel immer den ersten Behälter wählen | derselbe Rastertest: `Boardpopover` fehlt beim Superadmin | Exit 1: Behälterpaar fehlt |
| R3 | `Variantenraster.cs`: `mitgliedsfaelle` nicht ausgeben | derselbe Rastertest: Mitglied `Serverfehler` fehlt | Exit 1: Mitglied fehlt |
| R4 | `Anmeldeseite.Passwort.cs`: `NeuerSchliessweg` zu `Behaelterweg` hinzufügen | Passwort-Discovery: 60 statt 50 `Vertreter` | 60 gefunden |
| P1 | `passwort-aendern.js`, `zeigeAusgang`: Standardzweig „nicht geklappt“ entfernen | `Vertreter_Mi_Netzabbruch_Netzabbruch_BleibtOffen_Kontomenue` und `Mitglied_Mi_Netzabbruch_Serverfehler_BleibtOffen_Kontomenue` | Exit 1, beide rot: erwarteter Ausgang erscheint nicht |
| P2 | `passwort-aendern.js`, `setzeAusgangsfokus`: `return` nach der Kopf-Ansage entfernen | `Vertreter_Mi_Geaendert_Geaendert_BleibtOffen_Kontomenue` | Exit 1: Ausgang holt Fokus aus dem Kopf |
| P3 | `passwort-aendern.js`, `setzeAusgangsfokus`: beim Superadmin auch aus dem Kopf in den Ausgang fokussieren | `Spiegel_Superadmin_Geaendert_Geaendert_BleibtOffen_Kontomenue` | Exit 1: Ausgang holt Fokus aus dem Kopf |
| B1 | `board-wechsel.js`: `zeigeSuchfehler` leeren | `Vertreter_Mi_Serverfehler_Serverfehler_Tab` und `Mitglied_Mi_Serverfehler_Netzabbruch_Tab` | Exit 1, beide rot: „Suche fehlgeschlagen“ fehlt |
| B2 | `board-wechsel.js`, `oeffne`: beim Superadmin Fokus nicht ins Suchfeld setzen | `Spiegel_Superadmin_Treffer_Treffer_Tab` | Exit 1: Suchfeld nicht fokussiert |
| A1 | `aufgabe-neu.js`, `zeigeAusgang`: Zweig `status === 0` entfernen | `Vertreter_Mi_Netzabbruch_Netzabbruch_KlickDaneben` und `Mitglied_Mi_Netzabbruch_Fristablauf_KlickDaneben` | Exit 1, beide rot: Meldung „konnte nicht bestätigt werden“ fehlt |
| A2 | `aufgabe-neu.js`, `zeigeFeldfehler`: Feld nicht fokussieren | `Vertreter_Mi_ZustaendigeUnbekannt_ZustaendigeUnbekannt_Escape` und `Mitglied_Mi_ZustaendigeUnbekannt_ZustaendigeUngueltig_Escape` | Exit 1, beide rot: Zuständigenfeld nicht fokussiert |
| A3 | `aufgabe-neu.js`, `zeigeMeldung`: beim Superadmin den Titel statt des Retry-Ziels fokussieren | `Spiegel_Superadmin_Serverfehler_Serverfehler_Kontoknopf` | Exit 1: „Erneut versuchen“ nicht fokussiert |
| A4 | `Aufgabenendpunkt.cs`, `Beantworte`: bei `ZustaendigeAbgelehnt` den Fehlercode `zustaendige.unbekannt` statt `zustaendige.ungueltig` zurückgeben | `AufgabeAnlegenTests.Wenn_Zustaendige_doppelt_unbekannt_oder_zu_viele_sind_dann_zaehlen_Doppel_einmal_und_Fehlfaelle_legen_nichts_an` (API, ohne Browser) | Exit 1: bei 21 Kürzeln falscher Fehlercode |
| A5 | `aufgabe-neu.js`, `zeigeMeldung`: Meldungs-/Retry-Fokussierung entfernen | `Vertreter_Mi_Serverfehler_Serverfehler_Escape` | Exit 1: „Erneut versuchen“ nicht fokussiert |
| S1 | `Passwortendpunkt.cs`: bei `passwort.bisheriges-falsch` 401 statt 400 | `EigenesPasswortApiTests.Wenn_das_bisherige_falsch_ist_dann_bleiben_passwort_und_sitzungen` (beide Eingaben; zusätzlicher tiefer Beleg aus ADR-0029) | Exit 1, beide rot: falscher Status |
| S2 | `Aufgabenendpunkt.cs`: bei `titel.ungueltig` 500 statt 400 | `AufgabeAnlegenTests.Wenn_ein_Titel_aus_201_Zeichen_kommt_dann_ist_es_400_titel_ungueltig` (zusätzlicher tiefer Beleg aus ADR-0029) | Exit 1: falscher Status |

Die drei Fälle von S1 und S2 sind auf dem unveränderten Stand `77a59bf` grün (Exit 0); A4 ist dort Teil des Gates. Mutanten und Original liefen auf Testdatenbanken, nicht auf der Demo.

## Abnahme auf `77a59bf`

| R00021 | Test bzw. Aufruf | Ergebnis |
|---|---|---|
| K1 Fallzahlen | `VariantenrasterTests` und TRX des Messpaars | 56, 50, 41; 27 Einzeltestnamen unverändert |
| K2 Rasterdeckung | `VariantenrasterTests`, ohne Browser; R2, R3 | 4 grün in 195 ms beim ersten grünen Lauf; beide Mutanten rot |
| K3 Ergänzen einer Achse | R1 und R4 | nicht eingeordneter Ausgang wirft mit Namen; zusätzlicher Weg erzeugt 10 Vertreter |
| K4 Oberfläche | P1, P2, B1, A1, A2, A5 | jeweilige Prüfkörper rot; bei den zusammengelegten Ausgängen Vertreter und Mitglieder rot |
| K5 Rolle | P3, B2, A3 | je ein Spiegelfall rot |
| K6 Tiefer Unterschied | A4 in `AufgabeAnlegenTests` (API) | rot bei vertauschtem Fehlercode |
| K7 Belege | Nachher-Methoden und ihre Fälle gegen Akzeptanz-TRX des Gates | 24 namentliche Belege bestanden; erfundener Name wird als fehlend erkannt |
| K8 Laufzeit | Messpaar oben | −43,12 % Klassenzeit |
| K9 Gate-Werkzeuge | `lernen --trx … --worker 2`, `pruefen`, Diff der Zuordnung | 56/50/41 gelernt, Zuordnung unverändert, `pruefen` Exit 0 |

Nacht-Gate mit `waehle --basis 3655201 --worker 2`, Warnungsbuild und `dotnet test --no-build` mit Diff-Filter, TRX und XPlat Code Coverage (2 Worker, `nice -n 19`, `-m:1`). `abgleichen` meldete: „Gate: 90 Klassen / 1192 Tests · Soll 29,2 min · Ist 25,1 min (Bau 0,1 min) · zurückgestellt 2 Klassen (24,5 min), Liste: auswahl.md“ (Exit 0). Zurückgestellt wegen Budget (Auswahl Exit 10): `KarteZiehenTests` (1.227,61 s) und `EigenesPasswortApiTests` (244,11 s; S1 als gezielte Kontrolle separat grün). Warnungsbuild 0 Warnungen / 0 Fehler; 485 Unit-, 148 Integrations-, 559 Akzeptanzprojekt-Tests und 34 Python-Tests grün. Linienabdeckung: 46,90 % Unit, 68,42 % Integration, 7,30 % Akzeptanzprojekt; Vereinigung 87,30 %. Der Diff betrifft Testcode, der Collector instrumentiert weder diesen noch den Web-Kindprozess; die Raster- und Browser-Mutanten belegen die betroffenen Pfade.
