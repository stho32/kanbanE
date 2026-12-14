(function () {
  "use strict";

  const HOECHSTZAHL_SPALTEN = 100;
  let geladeneLage = null;

  function lade(slug, spaltenIds) {
    const sichtbar = new Set(spaltenIds);
    const zu = new Set(liesIds(slug).filter(id => sichtbar.has(id)));
    geladeneLage = { slug, sichtbar, zu };
    return zu;
  }

  function setze(slug, spalteId, zuklappen) {
    if (!istSpaltenId(spalteId)) return;
    const lageDerSicht = geladeneLage?.slug === slug;
    let zu;
    if (lageDerSicht) {
      if (!geladeneLage.sichtbar.has(spalteId)) return;
      zu = geladeneLage.zu;
    } else {
      zu = new Set(liesIds(slug));
    }

    if (zuklappen) {
      zu.add(spalteId);
    } else {
      zu.delete(spalteId);
    }
    speichere(slug, zu);
  }

  function liesIds(slug) {
    const HOECHSTLAENGE = 2048;
    try {
      const roh = window.localStorage.getItem(schluessel(slug));
      if (!roh || roh.length > HOECHSTLAENGE) return [];
      const lage = JSON.parse(roh);
      if (!Array.isArray(lage?.zu) || lage.zu.length > HOECHSTZAHL_SPALTEN) return [];
      return lage.zu.filter(istSpaltenId);
    } catch (fehler) {
      return [];
    }
  }

  function istSpaltenId(id) {
    return Number.isSafeInteger(id) && id > 0;
  }

  function speichere(slug, zu) {
    const ids = [...zu].slice(-HOECHSTZAHL_SPALTEN);
    try {
      window.localStorage.setItem(schluessel(slug), JSON.stringify({ zu: ids }));
    } catch (fehler) {
      // Bei gesperrtem oder vollem Speicher bleibt die Lage für die offene Sicht wirksam.
    }
  }

  function schluessel(slug) {
    return "kanbanE.spalten." + slug;
  }

  window.kanbanE.spaltenlage = { lade, setze };
  // Das Sitzungsende (I0255, ADR-0095): die Lage je Gerät und Board gehört der Sitzung; der Speicher wird mit dem Präfix geräumt, der Stand im Speicher hier.
  window.kanbanE.sitzungsende.registriereSpeicher("kanbanE.spalten.");
  window.kanbanE.sitzungsende.registriere("spaltenlage", () => { geladeneLage = null; });
}());
