(function () {
  "use strict";

  const kanbanE = window.kanbanE;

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
}());
