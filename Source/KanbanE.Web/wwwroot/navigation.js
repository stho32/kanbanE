(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const kopfDomElement = document.getElementById("hauptnavigation");
  const ziele = [];
  let aktiv = false;
  let board = {};

  function registriereZiel(ziel) {
    if (ziele.some(e => e.id === ziel.id || (ziel.kuerzel && e.kuerzel === ziel.kuerzel))) {
      throw new Error("Navigationsziel oder Kürzel schon vergeben: " + ziel.id);
    }
    if (ziel.kuerzel) {
      kanbanE.tasten.registriere({ ort: "*", kombination: ziel.kuerzel, text: ziel.text, rang: ziel.rang,
        angeboten: () => istAngeboten(ziel, board), aktion: () => oeffneZiel(ziel) });
    }
    ziele.push(ziel);
  }

  function adresse(ziel) {
    if (typeof ziel.hash === "function") return ziel.hash(board);
    return ziel.hash;
  }

  function oeffneZiel(ziel) {
    if (ziel.oeffne) ziel.oeffne();
    else window.location.hash = adresse(ziel);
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
    if (kopfDomElement) kopfDomElement.hidden = false;
  }

  function sperre() {
    kanbanE.tasten.verwirfFolge();
    if (kopfDomElement) {
      kanbanE.menue.schliesse(false, kopfDomElement);
      kopfDomElement.hidden = true;
    }
    aktiv = false;
    board = {};
  }

  function zeigeMenue(anker) {
    if (!aktiv) return;
    if (anker.getAttribute("aria-expanded") === "true") {
      kanbanE.menue.schliesse(true, kopfDomElement);
      return;
    }
    const eintraege = angebotene().filter(ziel => ziel.hash).map(ziel => ({
      text: ziel.text, kuerzel: ziel.kuerzel, href: adresse(ziel)
    }));
    if (anker.id === "mobilmenue") eintraege.unshift(...kopfziele());
    kanbanE.menue.oeffne({ anker, name: anker.getAttribute("aria-label"), eintraege });
  }

  function kopfziele() {
    const startDomElement = document.getElementById("zum-board");
    const rechteDomElement = document.getElementById("rechte-link");
    const infoDomElement = document.getElementById("info-knopf");
    const eintraege = [{ text: startDomElement.textContent, href: startDomElement.hash }];
    if (!rechteDomElement.hidden) eintraege.push({ text: rechteDomElement.textContent, href: rechteDomElement.hash });
    if (!infoDomElement.hidden) eintraege.push({ text: "Info", aktion: () => infoDomElement.click() });
    return eintraege;
  }

  if (kopfDomElement) {
    const mobilDomElement = document.getElementById("mobilmenue");
    mobilDomElement.addEventListener("click", () => zeigeMenue(mobilDomElement));
    const mehrDomElement = document.getElementById("mehr");
    mehrDomElement.addEventListener("click", () => zeigeMenue(mehrDomElement));
    window.matchMedia("(width < 600px)").addEventListener("change", () => {
      if (!kopfDomElement.querySelector('[aria-expanded="true"]')) return;
      kanbanE.menue.schliesse(false, kopfDomElement);
      if (mobilDomElement.checkVisibility()) mobilDomElement.focus();
      else mehrDomElement.focus();
    });
    window.addEventListener("hashchange", () => kanbanE.menue.schliesse(true, kopfDomElement));
  }

  kanbanE.navigation = { registriereZiel, angebotene, setzeBoard, aktiviere, sperre };
  kanbanE.sitzungsende.registriere("navigation", sperre);
}());
