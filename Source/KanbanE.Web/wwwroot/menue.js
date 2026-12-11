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
    offenesMenue = { anker, flaecheDomElement, beiSchliessen };
    document.body.append(flaecheDomElement);
    anker.setAttribute("aria-controls", flaecheDomElement.id);
    anker.setAttribute("aria-expanded", "true");
    ersterMenuefokus(knoepfe, letzter).focus({ preventScroll: true });
  }

  function schliesse(mitFokus, bereichDomElement = document.body) {
    if (offenesMenue === null || !bereichDomElement.contains(offenesMenue.anker)) return;

    const { anker, flaecheDomElement, beiSchliessen } = offenesMenue;
    offenesMenue = null;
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
    flaecheDomElement.append(knopfDomElement);
    return knopfDomElement;
  }

  function ersterMenuefokus(knoepfe, letzter) {
    if (letzter) return knoepfe.at(-1);
    return knoepfe[0];
  }

  kanbanE.menue = { oeffne, schliesse };
}());
