(function () {
  "use strict";

  const SCHLUESSEL = "kanbanE.teilaufgaben.ausgeblendet";
  const HOECHSTENS = 200;
  const KENNUNG = /^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}$/;
  const HOECHSTENS_ZEICHEN = HOECHSTENS * (36 + 2 + 1) + 1;

  function lade(kennung) {
    return liesKennungen().includes(kennung);
  }

  function speichere(kennung, istAusgeblendet) {
    if (typeof kennung !== "string" || !KENNUNG.test(kennung)) {
      return;
    }

    const kennungen = liesKennungen().filter(eintrag => eintrag !== kennung);
    if (istAusgeblendet) {
      kennungen.push(kennung);
    }

    try {
      window.localStorage.setItem(SCHLUESSEL, JSON.stringify(kennungen.slice(-HOECHSTENS)));
    } catch (fehler) {
      // Ohne Speicher bleibt die Wahl nur im offenen Aufgabenfenster wirksam.
    }
  }

  function liesKennungen() {
    try {
      const roh = window.localStorage.getItem(SCHLUESSEL);
      if (roh === null || roh.length > HOECHSTENS_ZEICHEN) {
        return [];
      }

      const kennungen = JSON.parse(roh);
      if (istGueltigeKennungsliste(kennungen)) {
        return kennungen;
      }
    } catch (fehler) {
      return [];
    }

    return [];
  }

  function istGueltigeKennungsliste(kennungen) {
    return Array.isArray(kennungen) && kennungen.length <= HOECHSTENS
      && kennungen.every(kennung => typeof kennung === "string" && KENNUNG.test(kennung));
  }

  window.kanbanE.teilaufgabenlage = { lade, speichere };
  // Das Sitzungsende (I0255, ADR-0095): die ausgeblendeten Teilaufgaben gehören der Sitzung und werden mit dem Präfix geräumt.
  window.kanbanE.sitzungsende.registriereSpeicher("kanbanE.teilaufgaben.");
}());
