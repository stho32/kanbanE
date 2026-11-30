# Belegliste #172 — Browser-Varianten

Vorher-Stand: `ae2f5a4` (nach I0170 und I0171). Die folgende Tabelle nennt die Fallzahlen und historischen Referenzzeiten aus `Werkzeuge/Testauswahl/laufzeiten.json`; sie sind **kein** Ersatz für das Messpaar K8.

| Browserklasse | Fälle vorher | Fälle nachher (Ziel) |
|---|---:|---:|
| `EigenesPasswortImBehaelterBrowserTests` | 120 | 56 = 50 Vertreter + 1 Mitglied + 5 Spiegel |
| `BoardWechselnImBrowserTests` | 85 | 50 = 30 Vertreter + 1 Mitglied + 6 Spiegel + 13 unveränderte Fälle |
| `AufgabeAnlegenImBrowserTests` | 70 | 41 = 20 Vertreter + 2 Mitglieder + 5 Spiegel + 14 unveränderte Fälle |

Die Testnamen sind innerhalb von `KanbanE.AcceptanceTests.Testfaelle` angegeben. `PW` steht für `Benutzer.EigenesPasswortImBehaelterBrowserTests`, `BW` für `Boards.BoardWechselnImBrowserTests`, `AA` für `Aufgaben.AufgabeAnlegenImBrowserTests`. Die unveränderten Einzeltests behalten Name, Argumente und Prüfkörper. R00013:124 wird nach Betreiberfreigabe als Vollprodukt über die Ausgangsklassen, mit je einem Mitgliedsfall und mit paarweiser Rollendeckung gelesen (nicht als Produkt über die einzelnen gleichwertigen Ausgänge und Rollen).

## Passwort — R00008

| Kriterium / Anteil | Test vorher (Browser-E2E) | Test nachher (Browser-E2E) | Art / Mutant |
|---|---|---|---|
| 89: Erfolg, Ansage, Anmelden mit neuem statt altem Passwort | `PW.Wenn_Mi_Kontomenue_BleibtOffen_Geaendert` | Passwort-Raster, Ausgang `Geaendert`; separater Hot Path `EigenesPasswortBrowserTests` bleibt unangetastet | Vertreter, Spiegel; P2/P3 für den Fokus |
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
| 129: Senden, Fehler, Neuversuch, Titel-/Fokuszustand, abgelaufene Sitzung | `AA.Wenn_das_Fenster_waehrend_der_Anfrage_verlassen_werden_soll_dann_bleibt_es_offen_bis_zum_Ausgang_und_zeigt_ihn`, `AA.Wenn_das_Anlegen_nach_2_s_mit_500_antwortet_dann_bleibt_das_Fenster_mit_dem_Titel_offen_und_Erneut_versuchen_legt_an`, `AA.Wenn_die_Antwort_ausbleibt_dann_ist_der_Ausgang_unbestaetigt_und_der_Titel_bleibt`, `AA.Wenn_mi_ohne_Titel_Strg_Enter_drueckt_dann_bleibt_das_Fenster_offen_mit_dem_Hinweis_und_es_entsteht_keine_Karte`, `AA.Wenn_die_Sitzung_abgelaufen_ist_dann_fuehrt_Strg_Enter_zur_Anmeldeseite` | Aufgabenraster und dieselben Einzeltests (Browser) | Vertreter, Mitglied (Frist mit eigener Uhr), Spiegel; A1/A2/A3 |

Netzabbruch/Frist: kein Unterschied unten (beide Antworten im Browser gefälscht). Die Zuständigen-Regeln liefern zwei verschiedene fachliche Texte; die Klasse fasst **nur** das Fokusziel und den Schließweg zusammen, nie den Text.
