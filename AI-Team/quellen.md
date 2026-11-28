# Quellen

Was die Rollen dieses Projekts lesen dürfen, wo es liegt und wie sie es nutzen. Angelegt bei der Bestückung (Factory: `rollen/director/bestueckung.md`), fortgeschrieben nur vom Director. Eine Rolle liest die Zeilen, in denen sie oder `alle` steht. Prüfen: `python3 werkzeuge/quellen.py pruefen <projekt>/AI-Team` (aus der Factory).

## Orte

- `repo:<pfad>` — im Projekt-Repo, relativ zur Wurzel, versioniert.
- `extern:<absoluter pfad>` — außerhalb des Repos auf diesem Rechner; die Session braucht Lesezugriff.
- `url:<adresse>` — im Netz; beim Zitieren mit Abrufdatum.
- `person:<rolle beim Auftraggeber>` — Auskunft nur über den Betreiber.

## Nutzung

- `lesen` — lesen und in eigenen Worten verwenden, mit Fundstelle.
- `zitieren` — zusätzlich kurze wörtliche Zitate mit Fundstelle.
- `nur-verweis` — nennen, nicht öffnen.

Externe Quellen werden nie ins Repo kopiert. Ausnahme ist Quelltext von kanbanD (Q04): Er darf nach Leitplanke 4 der Vision übernommen werden, mit Lizenzhinweisen (MIT).

## Verzeichnis

| ID | Was | Ort | Nutzung | Ins Repo | Für Rollen |
|---|---|---|---|---|---|
| Q01 | Auftrag des Auftraggebers: Beschreibung von kanbanE | repo:Dokumentation/Auftrag/kanbanE-auftrag.md | zitieren | ja | alle |
| Q02 | Wireframes des Auftrags, 15 HTML-Seiten | repo:Dokumentation/Auftrag/Wireframes/ | lesen | ja | gestalter, ux-reviewer, planer, entwickler, entwicklertester, product-owner |
| Q03 | Analyse des Vorgängers kanbanD: Anforderungsentwurf, Herkunft (584 Fundstellen mit Ziel), beantwortete Fragen | repo:Dokumentation/Vorgaenger/kanband/ | zitieren | ja | alle |
| Q04 | Quelltext, Anforderungen und Tests von kanbanD (Vorgänger) | extern:/home/shoff/Projekte/kanbanD | lesen | ja — Quelltext aus web/ und Szenarien aus e2e/ dürfen übernommen werden (Leitplanke 4), nur lesen, nie dort schreiben | architekt, planer, entwickler, code-reviewer, ux-reviewer, entwicklertester, product-owner |

## Offen

Keine für dieses Projekt.
