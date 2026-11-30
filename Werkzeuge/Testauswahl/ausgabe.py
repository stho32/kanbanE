import json
from pathlib import Path


def minuten(sekunden: float) -> str:
    return f"{sekunden / 60:.1f}".removesuffix(".0").replace(".", ",")


def rueckstellung(plan: dict) -> str:
    klassen = plan["zurueckgestellt"]
    anzahl = len(klassen)
    einheit = "Klasse" if anzahl == 1 else "Klassen"
    sekunden = sum(k["sekunden"] for k in klassen)
    return f"zurückgestellt {anzahl} {einheit} ({minuten(sekunden)} min)"


def kurzfassung(plan: dict) -> str:
    klassen = plan["gewaehlt"]
    anzahl_tests = sum(k["tests"] or 0 for k in klassen)
    testzusatz = "+?" if any(k["tests"] is None for k in klassen) else ""
    text = (f"Auswahl: {len(klassen)} Klassen / {anzahl_tests}{testzusatz} Tests · "
            f"Soll {minuten(plan['soll'])} min · {rueckstellung(plan)}")
    if plan["ausgang"] == 11:
        text += " · Muss-Menge allein über Budget"
    elif plan["soll"] > plan["budget"]:
        text += f" · über Budget {minuten(plan['budget'])} min"
    return text


def ausgabedateien(plan: dict) -> dict[str, str]:
    snapshot = json.dumps(plan, ensure_ascii=True, sort_keys=True, indent=2) + "\n"
    return {
        "auswahl.json": snapshot,
        "auswahl.filter": "|".join(f"FullyQualifiedName~{klasse['name']}."
                                   for klasse in plan["gewaehlt"]) + "\n",
        "auswahl.md": _bericht(plan),
    }


def schreibe_auswahl(ordner: Path, plan: dict) -> None:
    dateien = ausgabedateien(plan)
    ordner.mkdir(parents=True, exist_ok=True)
    for name, inhalt in dateien.items():
        (ordner / name).write_text(inhalt, encoding="utf-8", errors="backslashreplace",
                                   newline="\n")


def _bericht(plan: dict) -> str:
    zeilen = ["# Testauswahl", "", kurzfassung(plan), "",
              f"Aufschlag: {plan['aufschlag']:g} s · Worker: {plan['worker']}",
              "", "## Soll je Testprojekt", ""]
    for projekt, sekunden in sorted(plan["soll_projekt"].items()):
        ersatz = " (Kontention geschätzt)" if projekt in plan["geschaetzte_kontention"] else ""
        zeilen.append(f"- {projekt}: {sekunden:.1f} s{ersatz}")
    zeilen.extend(["", "## Gewählt", ""])
    for klasse in plan["gewaehlt"]:
        schaetzung = " (geschätzt)" if klasse["geschaetzt"] else ""
        zeilen.append(f"- {klasse['name']} — {klasse['sekunden']:g} s{schaetzung} · "
                      f"Rang {klasse['rang']} · {klasse['grund']}")
    zeilen.extend(["", "## Zurückgestellt", ""])
    for klasse in plan["zurueckgestellt"]:
        schaetzung = " (geschätzt)" if klasse["geschaetzt"] else ""
        zeilen.append(f"- {klasse['name']} — {klasse['sekunden']:g} s{schaetzung} · "
                      f"{klasse['auslassgrund']} · Rang {klasse['rang']} · {klasse['grund']}")
    for titel, schluessel in (("Zusatzbefehle", "zusatz"), ("Warnungen", "warnungen")):
        if plan[schluessel]:
            zeilen.extend(["", f"## {titel}", "", *(f"- {text}" for text in plan[schluessel])])
    return "\n".join(zeilen) + "\n"
