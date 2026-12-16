(function () {
  "use strict";

  // Zeiten und Details bis zu den Karten ihrer Daten (I0114/I0117, I0121/I0151); der Verlauf hat seit I0113 eine eigene Ansicht (aufgabe-verlauf.js): je ein schlichter Leerzustand als Text
  // im Bereich, ohne Ladezustand und ohne Aufruf an den Server. Wortlaute freigegeben vom product-owner (2026-12-02, Karte #100).
  const fenster = window.kanbanE.aufgabenfenster;

  function meldeLeereAnsichtAn(name, titel, leertext) {
    fenster.ansicht({
      name: name,
      titel: titel,
      zeige: function (bereichDomElement) {
        const leerDomElement = document.createElement("p");
        leerDomElement.className = "ansichten-leer";
        leerDomElement.textContent = leertext;
        bereichDomElement.append(leerDomElement);
      }
    });
  }

  meldeLeereAnsichtAn("zeiten", "Zeiten", "Noch keine Zeiten erfasst.");
  meldeLeereAnsichtAn("details", "Details", "Noch keine Durchläufe erfasst.");
}());
