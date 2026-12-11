(function () {
  "use strict";

  const kanbanE = window.kanbanE;

  function fuegeSpaltenmenueAn(kopfDomElement, board, spalte) {
    const liesEintraege = () => spaltenMenueEintraege(board.recht, spalte);
    if (liesEintraege().length === 0) return;

    const knopfDomElement = baueMenueknopf(spalte.name);
    kopfDomElement.append(knopfDomElement);
    bindeAusloeser(kopfDomElement, knopfDomElement, liesEintraege);
  }

  function baueMenueknopf(spaltenname) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.className = "spaltenmenue-knopf";
    knopfDomElement.setAttribute("aria-label", "Menü der Spalte " + spaltenname);
    knopfDomElement.setAttribute("aria-haspopup", "menu");
    knopfDomElement.setAttribute("aria-expanded", "false");
    knopfDomElement.innerHTML = '<svg viewBox="0 0 16 16" aria-hidden="true" focusable="false"><circle cx="3" cy="8" r="1.5"/><circle cx="8" cy="8" r="1.5"/><circle cx="13" cy="8" r="1.5"/></svg>';
    return knopfDomElement;
  }

  function bindeAusloeser(kopfDomElement, anker, liesEintraege) {
    function oeffne(letzter) {
      const eintraege = liesEintraege();
      if (eintraege.length === 0) return;

      anker.scrollIntoView({ block: "nearest", inline: "nearest" });
      kanbanE.menue.oeffne({ anker, eintraege, letzter });
    }

    anker.addEventListener("click", function () {
      if (anker.getAttribute("aria-expanded") === "true") {
        kanbanE.menue.schliesse(true);
      } else {
        oeffne(false);
      }
    });
    kopfDomElement.addEventListener("contextmenu", function (ereignis) {
      if (ereignis.pointerType === "touch") return;
      ereignis.preventDefault();
      oeffne(false);
    });
    kopfDomElement.addEventListener("keydown", function (ereignis) {
      if (!istMenuetaste(ereignis, anker)) return;
      ereignis.preventDefault();
      ereignis.stopPropagation();
      if (!ereignis.repeat) oeffne(ereignis.key === "ArrowUp");
    });
  }

  function istMenuetaste(ereignis, anker) {
    const taste = ereignis.key;
    const istKontexttaste = taste === "ContextMenu" || (taste === "F10" && ereignis.shiftKey);
    const istPfeilAmKnopf = ereignis.target === anker && (taste === "ArrowDown" || taste === "ArrowUp");
    return istKontexttaste || istPfeilAmKnopf;
  }

  function spaltenMenueEintraege(recht, spalte) {
    const darfAnlegen = recht === "bearbeiten" || recht === "administrator";
    if (!darfAnlegen) return [];

    const spalteId = spalte.id;
    return [{
      id: "karte-hinzufuegen",
      text: "Karte hinzufügen",
      aktion: () => kanbanE.aufgabeNeu.oeffne(spalteId)
    }];
  }

  kanbanE.spaltenMenueEintraege = spaltenMenueEintraege;
  kanbanE.fuegeSpaltenmenueAn = fuegeSpaltenmenueAn;
}());
