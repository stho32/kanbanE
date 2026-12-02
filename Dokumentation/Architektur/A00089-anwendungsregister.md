---
id: A00089
name: Anwendungsregister
code: KanbanE.BL/Anwendungsregister
ebene: Komponente
eltern: A00004
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Anwendungsregister/
  - Source/KanbanE.Web/Anwendungsregister/
verwandt:
  - A00021
  - A00087
  - A00088
domaene:
  - D00008
  - D00041
---

# Anwendungsregister

## Verantwortung

Das Topic Anwendungsregister besitzt die in der Instanz eingetragenen Anwendungen (Kürzel, Name, Repository-Text) und ihre Pflege durch den Superadmin. Es ist die eine Lesestelle für „gibt es dieses Kürzel“; den Repository-Text speichert und liefert es nur, es greift nie darauf zu.

## Schnittstellen

- eingehend: `Anwendungsauskunft.LiesAsync()` aus `GET /api/anwendungen` (jeder angemeldete Aufrufer, auch Key); `Anwendungsauskunft.KenntAsync(kuerzel)` für I0078 (Bindung), I0108 (Herkunft), I0122 (Commit-Verweise)
- eingehend: `AnwendungAnlegen`, `AnwendungAendern`, `AnwendungEntfernen` (je ein Einstieg, Ausgänge: `Angelegt | Geaendert | Entfernt | KeinRecht | KuerzelUngueltig | NameUngueltig | RepositoryUngueltig | Unbekannt | KuerzelVergeben | NameVergeben | ZuViele`, ab I0078 `Gebunden`) aus `POST/PUT/DELETE /api/anwendungen[/{kuerzel}]` ([A00003](A00003-host-und-api.md))
- ausgehend: `dbo.Anwendung` über [A00005 Datenzugriff](A00005-datenzugriff.md); `Instanzrecht.DarfAnwendungsregisterPflegen(benutzer)` aus [A00021 Benutzer](A00021-benutzer.md) (rein, `IstSuperadmin`); Zeit über `TimeProvider`; Protokollzeilen `anwendung.*` ([X00001](Aspekte/X00001-logging-und-diagnose.md))
- rein: `Anwendungskuerzel` (`^[a-z0-9]{1,8}$`), `Anwendungsname` (getrimmt 1–60), `Repositorytext` (null oder 1–500 Codepunkte, unverändert, ohne Steuerzeichen und Rand-Leerraum)

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (Recht, Fremdschlüssel auf den Benutzer)
- [A00005 Datenzugriff](A00005-datenzugriff.md)
- keine auf Netz, Prozess, Dateisystem oder Git (Abhängigkeitstest); Boards (I0078) und Aufgaben (I0108, I0122) sind nur **Leser** von `Anwendungsauskunft`; kein Fremdschlüssel von Aufgaben auf `dbo.Anwendung`, ab I0078 einer von der Bindung

## Entscheidungen

- [ADR-0040: Register der Anwendungen pflegen](../ADRs/0040-register-der-anwendungen-pflegen-eigene-tabelle-kuerzel-fest-repository-text-nie-aufgerufen-lesen-fuer-jeden-pflegen-nur-superadmin-und-entfernen-nur-ohne-gebundene-boards.md) — Akzeptiert, 2026-12-01
- [ADR-0049: Verweise per Primärschlüssel — Zuständige per PersonId, Anwendung mit Surrogat-Id, Ereignisse neu per Id (Altform bleibt), Schemaregel als Architekturtest](../ADRs/0049-verweise-per-primaerschluessel-zustaendige-per-person-id-anwendung-mit-surrogat-id-ereignisse-neu-per-id-altform-bleibt-schemaregel-als-architekturtest.md) — Akzeptiert, 2026-12-02

## Offene Fragen

- Darf Entfernen an gebundenen Boards mit 409 scheitern, und löst der Superadmin Bindungen? Empfehlung: ja (ADR-0040, Frage 1).
- Kürzelform 1–8 Kleinbuchstaben und Ziffern? Empfehlung: ja (ADR-0040, Frage 2).
- Repository-Text für alle Angemeldeten lesbar? Empfehlung: ja (ADR-0040, Frage 3).
- Mit I0108 bekommt `dbo.Anwendung` eine `Id` als Primärschlüssel-Ziel, `AufgabeHerkunft (AufgabeId, AnwendungId, Verweis)` verweist darauf; die Karte zeigt das aktuelle Kürzel (ADR-0048, Entscheidung 5; Betreiber-Regel 2026-12-02).

## Notizen / Quellen

Topic-Ordner mit je einem Einstieg je Operation, Form wie [A00087](A00087-signale.md). Datenhoheit: nur dieses Topic schreibt `dbo.Anwendung`. Erster Test (Einheit): `Anwendungskuerzel` — `kd`, `gw`, `a1b2c3d4` gültig; `KD`, `k d`, `kd:x`, `` (leer), 9 Zeichen, `ä` ungültig. Danach `Anwendungsname` (Trimmen, 1–60, Steuerzeichen) und `Repositorytext` (`ssh://host/kanbanD` unverändert; 500 gültig, 501, Zeilenumbruch, Rand-Leerraum, leer → ungültig). Abhängigkeitstest des Topics (kein `System.Net`, `Process`, `System.IO`). Integration gegen SQL Server: Anlegen, Ändern, Entfernen, zwei parallele Anlegungen desselben Kürzels (eine 201, eine 409), Obergrenze 50. Akzeptanz: Kriterium von I0024 (Superadmin trägt `kd: kanbanD`/`ssh://host/kanbanD` ein, `GET` liefert es unverändert; lauschender Socket auf dem Text sieht nie eine Verbindung; doppeltes Kürzel 409; Nicht-Superadmin und Key beim Pflegen 403). Betrieb: kein Start, keine Konfiguration; Fehlerpfad sind die Codes und Protokollzeilen, nie Name oder Repository-Text im Protokoll. Keine Zugriffsgrenze neu; der Repository-Text ist Fremdtext, der nie aufgerufen oder verlinkt wird (Prüfpunkt für den security-reviewer).

**Soll nach ADR-0049 (#201)**: `Anwendung.Id INT IDENTITY` ist Primärschlüssel (`PK_Anwendung`, gruppiert), `UQ_Anwendung_Kuerzel` (BIN2) hält die Eindeutigkeit; die API und `Anwendungsauskunft` bleiben beim Kürzel. Bindung (I0078) und Herkunft (I0108) verweisen auf `Anwendung.Id`. Der Sperrhinweis `INDEX(PK_Anwendung)` beim Zählen sperrt weiter die ganze Tabelle. Ob das Kürzel änderbar wird, entscheidet #202 (Empfehlung: ja, mit Folgenwarnung).
