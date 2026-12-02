(function () {
  "use strict";

  // Zeiten, Details und Verlauf bis zu den Karten ihrer Daten (I0114/I0117, I0121/I0151, I0113): je ein schlichter Leerzustand als Text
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
  meldeLeereAnsichtAn("verlauf", "Verlauf", "Der Verlauf wird noch nicht angezeigt.");
}());
