# Entscheidungen des Product Owners

Der Product Owner entscheidet Rückfragen der Rollen im Sinne der Vision und legt dem Auftraggeber nur richtungsweisende Fragen vor (Regeln: `rollen/product-owner/entscheiden.md` der Factory). Jede Zeile bleibt stehen; kippt der Auftraggeber eine Entscheidung, kommt eine neue Zeile mit Verweis.

## Vorbehalte des Auftraggebers

Themen, die der Auftraggeber immer selbst entscheiden will:

Keine für dieses Projekt.

## Entscheidungen

| Datum | Karte | Frage (Kurz) | Entscheidung | Begründung | Quelle | Status |
|---|---|---|---|---|---|---|
| 2026-11-28 | #49 I0049 | Nicht sichtbares Board: 404 oder 403? | 404 für ein Board, auf dem der Benutzer kein Recht hat (nicht sichtbar); 403 für ein sichtbares Board mit zu geringer Stufe (und für die Agentenregeln). Eine Stelle (Rechteprüfung ADR-0007) liefert beides. Superadmin sieht alles, bekommt nie 404 für ein vorhandenes Board. | Auftrag: „API … zeigt nur, worauf der Benutzer Zugriff hat“ — Nicht-Sichtbares ist für ihn nicht vorhanden; der Satz „ohne ausreichendes Recht → 403“ bleibt für alles Sichtbare wörtlich erfüllt. Ein 403 würde die Existenz fremder Boards verraten. Kein Widerspruch zu Zielbild oder Leitplanke, daher nicht richtungsweisend. | Auftrag Abschnitt Rechte (Sichtbarkeit, 403-Satz); Auftrag API (404 ist als Code vorgesehen); Referenz: GitHub-Dokumentation antwortet für private Repositories ohne Zugriff mit 404 („to avoid leaking info“) | entschieden |
| 2026-11-28 | #49 I0049 | Darf ein Agent (API-Key) Boards anlegen? | Ja. Anlegen ist keine „Board-Einstellung ändern“; es gelten nur die ausdrücklichen Zusatzregeln (WIP, Menschen-Spalten, Einstellungen 403). Der Benutzer des Keys wird Administrator des neuen Boards; der Agent selbst ändert dessen Einstellungen weiterhin nie. | Auftrag: „Jeder Benutzer darf Boards anlegen“, Key erbt alle Rechte des Benutzers; die Agentenregeln nennen Anlegen nicht und sind eine Ausnahmeliste, die nicht ausgeweitet wird. Leitplanke 6 (nie mehr als der Benutzer) bleibt gewahrt. Leitplanke 1: Agenten arbeiten gleichberechtigt. | Vision Leitplanken 2 und 6; Auftrag Rechte (Grundlagen), Agenten → Regeln für Agenten | entschieden |
