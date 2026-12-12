---
id: R00122
status: Erledigt
datum: 2026-12-12
ursprung: Bug-Report
ursprungslauf: R00028
---

# R00122: Kontomenü vor dem Festlegen des Ablageordners (#281)

## Beschreibung

Ohne Ablageordner öffnet `mi` das Kontomenü und landet auf „Anzeige“ statt auf „Abmelden“. Die Einrichtungssperre lässt das Speichern von Vorlieben noch nicht zu (R00028). Die Themenwahl aus R00099 gilt für die eingerichtete Instanz.

Zahlt ein auf: [Vision](R00000-vision.md) — erster Start und Bedienung im Browser.

## User Stories

### US-1: Konto wechseln

Als Bestandsbenutzerin möchte ich mich direkt abmelden, damit der Superadmin die Einrichtung abschließen kann.

**Szenario: Die Ablage fehlt**
- **Gegeben** `mi` ist angemeldet, ein Ablageordner ist noch nicht vermerkt.
- **Wenn** sie das Kontomenü öffnet,
- **Dann** hat „Abmelden“ den Fokus und „Anzeige“ fehlt. Nach dem Festlegen steht „Anzeige“ ohne Neuladen zur Verfügung.

## Ursachenanalyse

`8d13caa6` fügte in `wwwroot/index.html` „Anzeige“ vor „Abmelden“ ein, ohne den Eintrag in `anmeldung.js` an `nurEinrichtung` zu binden. Die Fokuslogik wählt korrekt den ersten bedienbaren Eintrag. Der Browserfall war nur eine kürzbare Leitklasse bei Änderungen am Markup.

## Lösungsvorschlag

„Anzeige“ wie die übrigen Kontofunktionen an die Einrichtung binden. Nur den Fokus umzulenken ließe eine nicht speicherbare Wahl stehen. Die Vorlieben vorzeitig freizugeben widerspräche R00028.

## Test-Strategie

`AblageordnerImBrowserTests` prüft den echten Browserfokus, das Abmelden, den Rollenwechsel und den Wechsel in den Betrieb. Ein isolierter Unit-Test kann den DOM-Fokus nicht belegen. Das Fallbuch der Testauswahl prüft beide Menüquellen einzeln.

## Akzeptanzkriterien

- [x] Ohne Ablageordner fokussiert das Kontomenü für `mi` „Abmelden“ und zeigt „Anzeige“ nicht.
- [x] Nach dem Festlegen ist „Anzeige“ ohne Neuladen wieder sichtbar.
- [x] Änderungen an `index.html` oder `anmeldung.js` wählen `AblageordnerImBrowserTests` als Pflichtklasse.

## Warum löst diese Anforderung das Problem?

Sichtbarkeit und Tastaturfolge verwenden dieselbe Menge bedienbarer Einträge, auch beim Wechsel in den Betrieb.
