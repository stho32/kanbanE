import heapq
from collections.abc import Iterable


def makespan(klassendauern: Iterable[float], worker: int) -> float:
    dauern = sorted(klassendauern, reverse=True)
    if worker < 1:
        raise ValueError("Worker-Zahl muss positiv sein")
    if not dauern:
        return 0
    belegung = [0.0] * min(worker, len(dauern))
    for dauer in dauern:
        heapq.heapreplace(belegung, belegung[0] + dauer)
    return max(belegung)


def kontention_aus(daten: dict) -> dict[str, dict[str, float]]:
    werte = dict(daten.get("kontention", {}))
    for projekt, faktor in daten.get("faktoren", {}).items():
        werte.setdefault(projekt, {"1": faktor})
    return werte


def projektworker(projekt: str, worker: int) -> int:
    return 1 if projekt == "KanbanE.BL.Tests" else worker


def schaetze(klassendauern: Iterable[float], werte: dict[str, float],
             worker: int) -> tuple[float, bool]:
    if str(worker) in werte:
        return werte[str(worker)] * makespan(klassendauern, worker), False
    kleiner = max((int(n) for n in werte if int(n) < worker), default=0)
    return werte.get(str(kleiner), 1.0) * makespan(klassendauern, worker), True
