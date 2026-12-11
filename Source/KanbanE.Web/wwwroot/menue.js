(function () {
  "use strict";

  const kanbanE = window.kanbanE = window.kanbanE || {};
  let offenesMenue = null;

  function oeffne({ anker, eintraege, letzter = false, beiSchliessen }) {
    schliesse(false);
    if (eintraege.length === 0) return;

    const flaecheDomElement = document.createElement("div");
    flaecheDomElement.id = "aktionsmenue";
    flaecheDomElement.setAttribute("role", "menu");
    flaecheDomElement.setAttribute("aria-label", anker.getAttribute("aria-label") || anker.textContent.trim());
    const knoepfe = eintraege.map(eintrag => baueEintrag(flaecheDomElement, eintrag));
    const hoerer = new AbortController();
    offenesMenue = { anker, flaecheDomElement, beiSchliessen, hoerer };
    document.body.append(flaecheDomElement);
    anker.setAttribute("aria-controls", flaecheDomElement.id);
    anker.setAttribute("aria-expanded", "true");
    bindeBedienung(offenesMenue, knoepfe);
    ersterMenuefokus(knoepfe, letzter).focus({ preventScroll: true });
  }

  function schliesse(mitFokus, bereichDomElement = null) {
    if (offenesMenue === null) return;
    if (bereichDomElement !== null && !bereichDomElement.contains(offenesMenue.anker)) return;

    const { anker, flaecheDomElement, beiSchliessen, hoerer } = offenesMenue;
    offenesMenue = null;
    hoerer.abort();
    anker.setAttribute("aria-expanded", "false");
    anker.removeAttribute("aria-controls");
    if (mitFokus) anker.focus({ preventScroll: true });
    flaecheDomElement.remove();
    beiSchliessen?.();
  }

  function baueEintrag(flaecheDomElement, eintrag) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.tabIndex = -1;
    knopfDomElement.setAttribute("role", "menuitem");
    knopfDomElement.textContent = eintrag.text;
    if (eintrag.grund) {
      fuegeGesperrtenEintragAn(flaecheDomElement, knopfDomElement, eintrag);
    } else {
      flaecheDomElement.append(knopfDomElement);
      knopfDomElement.addEventListener("click", function () {
        schliesse(true);
        eintrag.aktion();
      });
    }

    return knopfDomElement;
  }

  function fuegeGesperrtenEintragAn(flaecheDomElement, knopfDomElement, eintrag) {
    const grundDomElement = document.createElement("span");
    grundDomElement.id = flaecheDomElement.id + "-grund-" + eintrag.id;
    grundDomElement.className = "menue-grund";
    grundDomElement.textContent = eintrag.grund;
    knopfDomElement.setAttribute("aria-disabled", "true");
    knopfDomElement.setAttribute("aria-describedby", grundDomElement.id);
    flaecheDomElement.append(knopfDomElement, grundDomElement);
  }

  function ersterMenuefokus(knoepfe, letzter) {
    const bedienbare = knoepfe.filter(knopfDomElement => knopfDomElement.getAttribute("aria-disabled") !== "true");
    if (bedienbare.length === 0) return letzterMenuefokus(knoepfe, letzter);
    return letzterMenuefokus(bedienbare, letzter);
  }

  function letzterMenuefokus(knoepfe, letzter) {
    if (letzter) return knoepfe.at(-1);
    return knoepfe[0];
  }

  function bindeBedienung({ anker, flaecheDomElement, hoerer }, knoepfe) {
    const signal = hoerer.signal;
    flaecheDomElement.addEventListener("keydown", ereignis => bedieneMenue(ereignis, knoepfe), { signal });
    function schliesseVonAussen(ereignis) {
      if (!anker.contains(ereignis.target) && !flaecheDomElement.contains(ereignis.target)) schliesse(false);
    }
    document.addEventListener("pointerdown", schliesseVonAussen, { capture: true, signal });
    document.addEventListener("focusin", schliesseVonAussen, { signal });
  }

  function bedieneMenue(ereignis, knoepfe) {
    const taste = ereignis.key;
    if (taste === "Tab") {
      // Das Menü steht außerhalb der Bahn; der Browser tabbt vom Anker in natürlicher Reihenfolge weiter.
      schliesse(true);
      return;
    }

    const stelle = knoepfe.indexOf(document.activeElement);
    const fokusziel = bestimmeFokusziel(taste, stelle, knoepfe.length);
    if (fokusziel !== -1) {
      verbraucheTaste(ereignis);
      knoepfe[fokusziel].focus();
    } else if (taste === "Escape") {
      verbraucheTaste(ereignis);
      schliesse(true);
    } else if (taste === "Enter" || taste === " ") {
      verbraucheTaste(ereignis);
      if (!ereignis.repeat) knoepfe[stelle]?.click();
    }
  }

  function bestimmeFokusziel(taste, stelle, anzahl) {
    switch (taste) {
      case "ArrowDown": return (stelle + 1) % anzahl;
      case "ArrowUp": return (stelle - 1 + anzahl) % anzahl;
      case "Home": return 0;
      case "End": return anzahl - 1;
      default: return -1;
    }
  }

  function verbraucheTaste(ereignis) {
    ereignis.preventDefault();
    ereignis.stopPropagation();
  }

  kanbanE.menue = { oeffne, schliesse };
}());
