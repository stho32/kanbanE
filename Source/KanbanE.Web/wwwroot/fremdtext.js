(function () {
  "use strict";

  const segmenter = baueGraphemSegmenter();
  const fuellzeichen = new Set(["\u115F", "\u1160", "\u3164", "\uFFA0", "\u2800"]);

  function ersterSichtbarer(text) {
    const rest = abErstemSichtbaren(text);
    if (rest === "") {
      return "";
    }

    if (segmenter === null) {
      return Array.from(rest)[0];
    }

    return segmenter.segment(rest).containing(0).segment;
  }

  function abErstemSichtbaren(text) {
    const sichtbareZeichenklasse = /[\p{L}\p{N}\p{P}\p{S}]/u;
    let laengeDesUnsichtbarenRands = 0;
    for (const zeichen of text) {
      const istSichtbar = !istFuellzeichen(zeichen) && sichtbareZeichenklasse.test(zeichen);
      if (istSichtbar) {
        return text.slice(laengeDesUnsichtbarenRands);
      }

      laengeDesUnsichtbarenRands += zeichen.length;
    }

    return "";
  }

  function baueGraphemSegmenter() {
    if (typeof Intl === "undefined" || typeof Intl.Segmenter !== "function") {
      return null;
    }

    return new Intl.Segmenter("de-DE", { granularity: "grapheme" });
  }

  function istFuellzeichen(zeichen) {
    return fuellzeichen.has(zeichen);
  }

  function entferneFuellrand(text) {
    const leerraum = /\p{White_Space}/u;
    const traegtText = zeichen => !leerraum.test(zeichen) && !istFuellzeichen(zeichen);
    const zeichen = Array.from(text);
    const anfang = zeichen.findIndex(traegtText);
    if (anfang === -1) {
      return "";
    }

    const ende = zeichen.findLastIndex(traegtText) + 1;
    return zeichen.slice(anfang, ende).join("");
  }

  window.kanbanE.fremdtext = { ersterSichtbarer, istFuellzeichen, entferneFuellrand };
}());
