(function () {
  "use strict";

  function markiereGleichnamige(eintraege) {
    const schluessel = eintraege.map(eintrag => vergleichsschluessel(eintrag?.titel));
    const anzahlJeTitel = new Map();
    for (const titel of schluessel) {
      anzahlJeTitel.set(titel, (anzahlJeTitel.get(titel) || 0) + 1);
    }
    return schluessel.map(titel => titel !== "" && anzahlJeTitel.get(titel) > 1);
  }

  function vergleichsschluessel(titel) {
    if (typeof titel !== "string") {
      return "";
    }
    return titel.normalize("NFKC").replace(/\p{White_Space}+/gu, " ").trim().toLocaleLowerCase("de");
  }

  window.kanbanE.boardEintrag = { markiereGleichnamige };
}());
