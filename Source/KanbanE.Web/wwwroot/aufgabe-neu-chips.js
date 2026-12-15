(function () {
  "use strict";

  // Eine Werteliste als Plaketten im Fenster „Neue Aufgabe“ (I0095, Artboard D0010: Labels und Herkünfte „je Wert mit Enter übernehmen und als Plakette zeigen“).
  // Enter übernimmt den getippten Wert; was beim Senden noch im Feld steht, zählt mit. Werte stehen nur als Text im DOM.
  const kanbanE = window.kanbanE;
  const HOECHSTENS = 20;

  function binde(optionen) {
    const eingabeDomElement = optionen.eingabeDomElement;
    const listeDomElement = optionen.listeDomElement;
    const werte = [];

    function zeichne() {
      listeDomElement.replaceChildren(...werte.map(function (wert) {
        const eintrag = document.createElement("li");
        const text = document.createElement("span");
        text.textContent = wert;
        const weg = document.createElement("button");
        weg.type = "button";
        weg.className = "textknopf";
        weg.textContent = "×";
        weg.setAttribute("aria-label", optionen.entfernenText(wert));
        weg.addEventListener("click", function () {
          entferne(wert);
          eingabeDomElement.focus();
        });
        eintrag.append(text, weg);
        return eintrag;
      }));
      listeDomElement.hidden = werte.length === 0;
    }

    function nimmAuf() {
      const wert = eingabeDomElement.value.trim();
      eingabeDomElement.value = "";
      const istNeu = wert !== "" && !werte.includes(wert) && werte.length < HOECHSTENS;
      if (istNeu) {
        werte.push(wert);
        zeichne();
      }
    }

    function entferne(wert) {
      const stelle = werte.indexOf(wert);
      if (stelle >= 0) {
        werte.splice(stelle, 1);
        zeichne();
      }
    }

    // Die Werte zum Senden: die Plaketten und, was noch im Feld steht (ein Wert, nie mehrere).
    function alle() {
      const offen = eingabeDomElement.value.trim();
      if (offen === "" || werte.includes(offen)) {
        return werte.slice();
      }

      return werte.concat([offen]);
    }

    function leere() {
      werte.length = 0;
      eingabeDomElement.value = "";
      zeichne();
    }

    eingabeDomElement.addEventListener("keydown", function (ereignis) {
      const istReinesEnter = ereignis.key === "Enter" && !ereignis.ctrlKey && !ereignis.metaKey && !ereignis.shiftKey;
      if (istReinesEnter) {
        ereignis.preventDefault();
        ereignis.stopPropagation();
        nimmAuf();
      }
    });
    zeichne();
    return { alle: alle, leere: leere, nimmAuf: nimmAuf };
  }

  kanbanE.aufgabeNeuChips = { binde: binde, HOECHSTENS: HOECHSTENS };
}());
