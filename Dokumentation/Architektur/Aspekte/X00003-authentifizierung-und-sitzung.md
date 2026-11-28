---
id: X00003
name: Authentifizierung und Sitzung
art: Aspekt
geltung: Makro
befund: Ungeklaert
hausantwort: ""
betrifft:
  - A00003
  - A00015
herkunft: vermutung
quellen:
  - Source/KanbanE.BL/Benutzer/
  - Source/KanbanE.Web/Anmeldung/
---

# Authentifizierung und Sitzung

## Hausantwort

Keine — die .NET-Vorlagen des Hauses decken CLI-Werkzeuge und Dienste ab, nicht eine Weboberfläche mit Anmeldung im LAN.

## Systemantwort

Noch nicht entschieden. Bekannt aus Vision und Auftrag: Anmeldung mit Name und Passwort, Passwörter gehasht, Fehlversuche gebremst, keine E-Mail, kein Passwort-Reset per E-Mail; Agenten rufen mit API-Key auf, der die Rechte seines Benutzers erbt; ein Key gehört genau einem Benutzer; `X-KanbanE-Wer` nennt die handelnde Agenten-Person. Nicht entschieden: ob der Browser eine Sitzung über Cookie (HttpOnly, SameSite) oder über ein Bearer-Token hält, wie lange sie gilt und wie sie erneuert wird.

## Abweichungen

Keine — es gibt noch nichts, wovon abzuweichen wäre. Die Durchsetzung (Makro) folgt mit der Entscheidung in I0014; bis dahin prüft keine Regel etwas.

## Offene Fragen

- **Form der Sitzung im Browser**: Cookie-Sitzung mit Ablauf (Empfehlung: Cookie `HttpOnly`, `SameSite=Lax`, `Secure`, Ablauf 12 h, Erneuerung bei Aktivität) oder Bearer-Token im Speicher der Seite? Die Entscheidung fällt mit I0014 (Anmelden und abmelden); sie bestimmt, was die Oberfläche beim Neuladen behält.

## Notizen / Quellen

WBS I0014–I0018, I0028–I0032; Leitplanke 15 (nur HTTPS, `Secure`-Cookie). Bis die Frage entschieden ist, baut niemand Anmeldung; I0001 braucht sie nicht.
