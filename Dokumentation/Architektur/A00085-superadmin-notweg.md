---
id: A00085
name: Superadmin-Notweg
code: KanbanE.BL/Benutzer/Notweg
ebene: Komponente
eltern: A00021
repo: kanbanE
status: Geplant
herkunft: dialog
quellen:
  - Source/KanbanE.BL/Benutzer/Notweg/
  - Source/KanbanE.Web/Start/
verwandt:
  - A00023
  - A00026
  - A00041
domaene: []
---

# Superadmin-Notweg

## Verantwortung

Die Komponente setzt auf dem Server das Passwort des Superadmins neu (`kanbanE --superadmin-passwort`), beendet dessen Sitzungen und vermerkt den Notweg in der Historie, in einer Transaktion und ohne dass das Passwort irgendwo außer im Hash liegt.

## Schnittstellen

- eingehend: `SuperadminNotweg.SetzeNeuAsync(eingabe, osBenutzer)` aus dem dünnen Sonderlauf in `Program.cs` (nach der Erkennung des Schalters, nach `Startkonfiguration.Lies` ohne den Schalter); Ergebnis: gesetzt mit Anzahl beendeter Sitzungen oder ein Ausgang (`EingabenVerschieden`, `PasswortZuKurz`, `PasswortZuLang`, `KeineEingabe`, `KeinSuperadmin`); `Program.cs` bildet auf Exit 0 oder `StartVerweigertException` mit Code 2 ab
- eingehend: die Erkennung `Sonderlauf` im Topic `Start` ([A00023](A00023-start.md)): Schalter ohne Wert, höchstens ein Sonderlauf, die übrigen Argumente ohne den Schalter
- ausgehend: `IPassworteingabe` (Terminal ohne Echo über `ReadKey(intercept)`, bis 3 Versuche; umgeleitete Standardeingabe: zwei Zeilen, ein Versuch; je Zeile höchstens 4096 Zeichen) — Umsetzung im Host, Fake im Test
- ausgehend: `IBenutzerRepository` (neu: Hash des Superadmins ersetzen, Sitzungen löschen, Ereignis anhängen in einer Transaktion über [A00005](A00005-datenzugriff.md)); `Passwort.Hashe` und `Passwortregel` ([A00021](A00021-benutzer.md)); `TimeProvider`
- ausgehend: `Ereignisse.BenutzerEreignisAnhaengen(tx, …)` ([A00026](A00026-ereignisse.md)) — `Art benutzer.passwort-notweg`, Bezug `BetroffenerBenutzerId`, Handelnder `NULL`
- Ausgabe: stdout `Superadmin-Passwort neu gesetzt · beendete Sitzungen: <n>` und eine Hinweiszeile zur Anmeldesperre; Fehler als eine Zeile auf stderr über `Startausgang` ([A00023](A00023-start.md)); Exit 0 / 2 (Eingabe, kein Superadmin, Schema steht aus) / 5 (Datenbank nicht erreichbar) / 1 (Unerwartetes)

## Abhaengigkeiten

- [A00021 Benutzer](A00021-benutzer.md) (Passwort, Passwortregel, Tabellen `Benutzer`, `Sitzung`)
- [A00026 Ereignisse](A00026-ereignisse.md) (Tabelle `BenutzerEreignis`)
- [A00023 Start](A00023-start.md) (Sonderlauf-Einstieg, Exit-Codes)
- [A00017 Konfiguration](A00017-konfiguration.md) (`datenbank`)

## Entscheidungen

- [ADR-0035: Superadmin-Passwort per Befehl neu setzen](../ADRs/0035-superadmin-passwort-per-befehl-neu-setzen-eingabe-ohne-echo-alle-sitzungen-enden-benutzerereignis-notweg.md) — Akzeptiert, 2026-12-01
- [ADR-0010: Einrichtung der Instanz, Passwort-Hash und serverseitige Sitzung](../ADRs/0010-superadmin-einrichtung-passwort-und-sitzung.md) — Akzeptiert, 2026-11-28
- [ADR-0014: Historie als anhängende Ereignistabellen](../ADRs/0014-historie-als-anhaengende-ereignisse-neben-dem-zustand.md) — Akzeptiert, 2026-11-28

## Offene Fragen

- Keine für den Bau. Wer `BenutzerEreignis` anzeigt (I0020/I0021), ist nicht dieser Slice.

## Notizen / Quellen

Zugriffsgrenze: nur auf dem Server (Zugang zur Konfiguration und zur Datenbank), nie über HTTP; keine Prüfung des Betriebssystem-Benutzers. Der Sonderlauf öffnet weder Protokolldatei (die Instanz hält sie) noch Port, Zertifikate oder Migrationen; er läuft neben einer laufenden Instanz, deren Sitzungen jede Anfrage aus der Datenbank liest. Der Hash-Austausch ist bedingungslos (der Notweg gewinnt gegen gleichzeitiges Ändern oder Neu-Hashen). Erster Test: Integrationstest gegen SQL Server — Superadmin mit Sitzung und eine Sitzung eines zweiten Benutzers; Notweg mit Fake-Eingabe; danach neuer Hash passt, alter nicht, Sitzung des Superadmins weg, die zweite lebt, genau eine Zeile `benutzer.passwort-notweg` ohne Passwort und Hash; `THROW` nach dem `UPDATE` → alles unverändert. Ersetzte Provider: Eingabe, Uhr, Zufall (Salz), Betriebssystem-Benutzer als Parameter. Akzeptanz am Programm über die Standardeingabe ohne Terminal.
