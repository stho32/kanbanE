(function () {
  "use strict";

  // Die eine Tabelle der Linien eines Termins (ADR-0084 Entscheidung 8): Wort → Strichmuster und Wort → Breite. Die Liste, die Vorschau und später „Wie lange noch“ (I0145)
  // zeichnen mit genau diesen Werten; die API kennt keine Pixel. Farbe nur als Palettenname über das Token, nie als freier CSS-Wert.
  const kanbanE = window.kanbanE;
  const LINIEN = new Map([["durchgezogen", "solid"], ["gestrichelt", "dashed"], ["gepunktet", "dotted"]]);
  const STAERKEN = new Map([["duenn", "1px"], ["mittel", "2px"], ["dick", "4px"]]);
  const LINIENNAMEN = new Map([["durchgezogen", "durchgezogen"], ["gestrichelt", "gestrichelt"], ["gepunktet", "gepunktet"]]);
  const STAERKENNAMEN = new Map([["duenn", "dünn"], ["mittel", "mittel"], ["dick", "dick"]]);

  function istBekannt(farbe, linie, staerke) {
    return kanbanE.klassen.farbnamen.has(farbe) && LINIEN.has(linie) && STAERKEN.has(staerke);
  }

  // Setzt Farbton, Strichart und Breite an das Element; ein unbekanntes Wort setzt nichts (das Element bleibt ohne Linie).
  function setzeLinie(domElement, farbe, linie, staerke) {
    if (!istBekannt(farbe, linie, staerke)) {
      domElement.style.removeProperty("--ton");
      domElement.style.removeProperty("--art");
      domElement.style.removeProperty("--breite");
      return;
    }

    domElement.style.setProperty("--ton", `var(--kd-c-${farbe}-line)`);
    domElement.style.setProperty("--art", LINIEN.get(linie));
    domElement.style.setProperty("--breite", STAERKEN.get(staerke));
  }

  kanbanE.terminLinie = { LINIEN, STAERKEN, LINIENNAMEN, STAERKENNAMEN, setzeLinie };
}());
