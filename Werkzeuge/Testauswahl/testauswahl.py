import argparse
import json
import math
from pathlib import Path
import sys

if not __package__:
    sys.dont_write_bytecode = True
    sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
    __package__ = "Werkzeuge.Testauswahl"

from .ausgabe import ausgabedateien, kurzfassung, schreibe_auswahl
from .klassen import PROJEKTE, diff_pfade, index
from .lauf import abgleichen, lernen, lese_laufzeiten, lese_trx
from .planung import auswahl, kappen
from .zuordnung import lese_regeln, pruefen, wirkung


def _sekunden(text: str) -> float:
    wert = float(text)
    if not math.isfinite(wert) or wert < 0:
        raise argparse.ArgumentTypeError("Sekunden müssen endlich und nichtnegativ sein")
    return wert


def _budget(text: str) -> int:
    wert = int(text)
    if wert <= 0:
        raise argparse.ArgumentTypeError("Budget muss positiv sein")
    return wert


def _worker(text: str) -> int:
    wert = int(text)
    if wert < 1:
        raise argparse.ArgumentTypeError("Worker-Zahl muss positiv sein")
    return wert


def _parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description="Testauswahl des Gates aus dem Git-Diff")
    befehle = parser.add_subparsers(dest="befehl", required=True)
    waehle = befehle.add_parser("waehle", help="Auswahl und Filter schreiben")
    waehle.add_argument("--basis", required=True)
    waehle.add_argument("--ausgabe", required=True, type=Path)
    waehle.add_argument("--budget", type=_budget)
    waehle.add_argument("--worker", type=_worker, default=2)
    waehle.add_argument("--ohne-kappung", action="store_true")
    befehle.add_parser("pruefen", help="Zuordnung gegen den Baum prüfen")
    abgleich = befehle.add_parser("abgleichen", help="Auswahl mit den Ergebnissen vergleichen")
    abgleich.add_argument("--auswahl", required=True, type=Path)
    abgleich.add_argument("--trx", required=True, type=Path)
    abgleich.add_argument("--sekunden", required=True, type=_sekunden)
    abgleich.add_argument("--build-sekunden", default=0, type=_sekunden)
    lernbefehl = befehle.add_parser("lernen", help="Laufzeitdaten aus TRX fortschreiben")
    lernbefehl.add_argument("--trx", required=True, type=Path)
    lernbefehl.add_argument("--worker", type=_worker, default=2)
    lernbefehl.add_argument("--build-sekunden", type=_sekunden,
                            help="gemessener Aufschlag für Bau und Start in Sekunden")
    return parser


def main(argv: list[str] | None = None, wurzel: Path | None = None) -> int:
    args = _parser().parse_args(argv)
    projekt = Path(__file__).resolve().parents[2] if wurzel is None else wurzel
    werkzeug = projekt / "Werkzeuge" / "Testauswahl"
    laufzeiten = werkzeug / "laufzeiten.json"
    try:
        if args.befehl == "abgleichen":
            return _abgleichen(args)
        if args.befehl == "lernen":
            lernen(laufzeiten, lese_trx(args.trx), args.build_sekunden, worker=args.worker)
            print("Laufzeitdaten geschrieben")
            return 0
        if args.befehl == "waehle":
            return _waehle(args, projekt, werkzeug, laufzeiten)
        fehler, hinweise = pruefen(projekt, lese_regeln(werkzeug / "zuordnung.toml"),
                                   index(projekt), lese_laufzeiten(laufzeiten))
        for hinweis in hinweise:
            print(f"Hinweis: {hinweis}")
        for meldung in fehler:
            print(meldung, file=sys.stderr)
        if not fehler:
            print("Zuordnung geprüft")
        return int(bool(fehler))
    except (OSError, ValueError, KeyError, TypeError) as fehler:
        print(f"Testauswahl: {fehler}", file=sys.stderr)
        return 2


def _waehle(args: argparse.Namespace, projekt: Path, werkzeug: Path, laufzeiten: Path) -> int:
    pfade = diff_pfade(projekt, args.basis)
    klassen = index(projekt)
    regeln = lese_regeln(werkzeug / "zuordnung.toml")
    zeiten = lese_laufzeiten(laufzeiten)
    plan = auswahl(pfade, klassen, regeln, zeiten,
                   budget=args.budget, ohne_kappung=args.ohne_kappung, worker=args.worker)
    schreibe_auswahl(args.ausgabe, plan)
    for warnung in plan["warnungen"]:
        print(f"Hinweis: {warnung}")
    for befehl in plan["zusatz"]:
        print(f"Zusatz: {befehl}")
    print(kurzfassung(plan))
    return plan["ausgang"]


def _abgleichen(args: argparse.Namespace) -> int:
    plan = json.loads(args.auswahl.read_text(encoding="utf-8"))
    code, text = abgleichen(plan, lese_trx(args.trx), args.sekunden, args.build_sekunden)
    print(text)
    return code


if __name__ == "__main__":
    raise SystemExit(main())
