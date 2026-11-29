(function () {
  "use strict";

  // Tastenregister: ein Hörer am Dokument, die Schutzregeln an einer Stelle. Kein Modul hängt selbst keydown an.
  const kanbanE = window.kanbanE = window.kanbanE || {};
  const eintraege = [];
  let aktuellerOrt = "";
  let offenesFenster = "";

  function registriere(eintrag) {
    const gibtEsSchon = eintraege.some(function (vorhandener) {
      return vorhandener.ort === eintrag.ort && vorhandener.kombination === eintrag.kombination;
    });
    if (gibtEsSchon) {
      throw new Error("Die Kombination " + eintrag.kombination + " ist im Ort " + eintrag.ort + " schon vergeben.");
    }

    eintraege.push(eintrag);
  }

  function setzeOrt(ort) {
    aktuellerOrt = ort;
  }

  function oeffneFenster(ort) {
    offenesFenster = ort;
  }

  function schliesseFenster(ort = offenesFenster) {
    if (offenesFenster === ort) {
      offenesFenster = "";
    }
  }

  function liste(ort) {
    return eintraege.filter(function (eintrag) {
      return eintrag.ort === ort;
    }).map(function (eintrag) {
      return { kombination: eintrag.kombination, text: eintrag.text };
    });
  }

  // Meta zählt wie Strg; Umschalt erscheint nur neben Strg, Alt oder einer benannten Taste.
  function kombinationAus(ereignis) {
    const mitStrg = ereignis.ctrlKey || ereignis.metaKey;
    const istBenannteTaste = ereignis.key.length > 1;
    const mitUmschalt = ereignis.shiftKey && (mitStrg || ereignis.altKey || istBenannteTaste);
    let kombination = "";
    if (mitUmschalt) {
      kombination += "Umschalt+";
    }

    if (mitStrg) {
      kombination += "Strg+";
    }

    if (ereignis.altKey) {
      kombination += "Alt+";
    }

    return kombination + ereignis.key;
  }

  function findeEintrag(ereignis) {
    if (ereignis.repeat || ereignis.isComposing) {
      return null;
    }

    const kombination = kombinationAus(ereignis);
    const ort = geltenderOrt();
    const eintrag = eintraege.find(function (kandidat) {
      return kandidat.ort === ort && kandidat.kombination === kombination;
    });
    if (eintrag === undefined) {
      return null;
    }

    if (eintrag.giltFuer && !eintrag.giltFuer(ereignis.target)) {
      return null;
    }

    const tipptGeradeText = istEingabefeld(ereignis.target) && !ereignis.ctrlKey && !ereignis.metaKey && !ereignis.altKey;
    if (tipptGeradeText && !eintrag.imEingabefeld) {
      return null;
    }

    return eintrag;
  }

  // Ein offenes Fenster, das nicht über das Register läuft (Umschalter, Kontomenü), sperrt die Kürzel der Seite.
  function geltenderOrt() {
    if (offenesFenster !== "") {
      return offenesFenster;
    }

    const fremdesFensterIstOffen = document.querySelector('[role="dialog"]:not([hidden]):not(dialog), [role="menu"]:not([hidden]), dialog[open]') !== null;
    if (fremdesFensterIstOffen) {
      return "";
    }

    return aktuellerOrt;
  }

  function istEingabefeld(ziel) {
    if (!(ziel instanceof Element)) {
      return false;
    }

    return ziel.matches("input, textarea, select") || ziel.isContentEditable;
  }

  function beiTaste(ereignis) {
    const eintrag = findeEintrag(ereignis);
    if (eintrag === null) {
      return;
    }

    ereignis.preventDefault();
    try {
      eintrag.aktion(ereignis);
    } catch (fehler) {
      console.error("tasten.aktion-fehlgeschlagen", eintrag.kombination, eintrag.ort, fehler);
    }
  }

  document.addEventListener("keydown", beiTaste);
  kanbanE.tasten = {
    registriere: registriere,
    setzeOrt: setzeOrt,
    oeffneFenster: oeffneFenster,
    schliesseFenster: schliesseFenster,
    liste: liste,
    kombinationAus: kombinationAus
  };
}());
