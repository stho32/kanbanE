---
id: D00008
name: Superadmin
status: Aktiv
sprache: de
verwandt: [D00009, D00010, D00012, D00013, D00040, D00042, D00044]
gebiet: Zugang und Rechte
code: [IstSuperadmin, Einrichtung, superadmin]
---

# Superadmin

## Definition

Der Superadmin ist der eine Benutzer der Instanz, der alle Boards sieht und bearbeitet und die instanzweiten Vorgaben pflegt: Benutzer, Ablageordner, Klassen-Vorgabe und Signale, Register der Anwendungen, Vorgabe „Transkripte erfassen“ und boardübergreifende Nummernkreise.

## ELI14

Der Superadmin ist der eine Verwalter der ganzen Installation, der alles sehen darf und die Benutzer anlegt.

## Bestandteile

- `dbo.Benutzer` mit `IstSuperadmin = 1`; gesichert durch einen gefilterten Unique-Index (genau einer)
- fester Anmeldename `superadmin`; anfänglich Kürzel `sa` an seiner [Person](D00040-person.md) der Art Mensch. Das Kürzel ist änderbar und bestimmt nicht das Superadmin-Recht.
- keine Zeile in `BoardRecht`

## Beziehungen

- ist ein [Benutzer](D00042-benutzer.md), aber kein [Administrator eines Boards](D00009-administrator-eines-boards.md); dessen Recht kommt aus `BoardRecht`
- hat das [Instanzrecht „Benutzer verwalten“](D00044-instanzrecht.md)
- entsteht in der [Einrichtung](D00012-einrichtung.md) beim ersten Start
- bekommt nach dem Festlegen eine [Sitzung](D00013-sitzung.md)

## Wechselwirkungen

- sieht und bearbeitet alle Boards, ohne Rechtzeile
- legt Benutzer an und löscht sie; war ein Gelöschter der einzige Administrator eines Boards, verwaltet der Superadmin es, bis ein neuer benannt ist
- ein vergessenes Passwort setzt der Server-Befehl `kanbanE --superadmin-passwort` neu (Notweg), ein Benutzer-Passwort setzt der Superadmin
- ein zweites Festlegen über die Einrichtung wird abgewiesen

## Vorkommen in Anforderungen

- [R00003 Superadmin-Passwort festlegen](../../Anforderungen/R00003-superadmin-passwort-festlegen.md)
- [R00005 Anmelden und abmelden](../../Anforderungen/R00005-anmelden-und-abmelden.md) (Testsprache, Abgrenzung zu Benutzern)
- [R00012 Benutzer anlegen](../../Anforderungen/R00012-benutzer-anlegen.md)
- [R00052 Kürzel ändern mit Folgenwarnung](../../Anforderungen/R00052-kuerzel-aendern-mit-folgenwarnung.md) (K6: Superadmin bleibt Superadmin nach Kürzelwechsel)

## Notizen / Quellen

- Quelle: `Dokumentation/Auftrag/kanbanE-auftrag.md`, Abschnitte „Anmeldung → Superadmin“ und „Benutzer löschen“; [ADR-0010](../../Dokumentation/ADRs/0010-superadmin-einrichtung-passwort-und-sitzung.md); [A00021](../../Dokumentation/Architektur/A00021-benutzer.md).
- Nicht verwenden: „Admin“ — unklar, ob Instanz oder Board; „Administrator“ — das ist die Board-Stufe.
- Person `sa` und Instanzrecht: [ADR-0020](../ADRs/0020-benutzer-anlegen-person-kuerzel-anmeldename-und-erstpasswort.md), Entscheidungen 1 und 4.
- Oberfläche (de): „Superadmin“.
