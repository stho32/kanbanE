(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const ziele = [];
  let aktiv = false;
  let board = {};

  function registriereZiel(ziel) {
    if (ziele.some(e => e.id === ziel.id || (ziel.kuerzel && e.kuerzel === ziel.kuerzel))) {
      throw new Error("Navigationsziel oder Kürzel schon vergeben: " + ziel.id);
    }
    ziele.push(ziel);
  }

  function angebotene(kontext = board) {
    return ziele.filter(ziel => istAngeboten(ziel, kontext)).sort((a, b) => a.rang - b.rang);
  }

  function istAngeboten(ziel, kontext) {
    if (!aktiv) return false;
    try {
      return ziel.sichtbar(kontext) === true;
    } catch {
      console.error("navigation.ziel-fehlgeschlagen", ziel.id);
      return false;
    }
  }

  function setzeBoard({ slug, recht }) {
    board = { slug, recht };
  }

  function aktiviere() {
    aktiv = true;
  }

  function sperre() {
    aktiv = false;
    board = {};
  }

  kanbanE.navigation = { registriereZiel, angebotene, setzeBoard, aktiviere, sperre };
}());
