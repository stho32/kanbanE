(function () {
  "use strict";

  const segmenter = baueGraphemSegmenter();
  const fuellzeichen = new Set(["\u115F", "\u1160", "\u3164", "\uFFA0", "\u2800"]);
  const verboteneEinzeilerklassen = /[\p{Cf}\p{Zl}\p{Zp}\p{Cs}]/u;
  const traegergebundeneZeichen = /[\u034F\u17B4\u17B5\u180B-\u180D\u180F\uFE00-\uFE0F\u{E0100}-\u{E01EF}]/u;

  function pruefeEinzeiler(roh) {
    const zeichen = Array.from(roh);
    if (!zeichen.every((einzeln, stelle) => istImEinzeilerErlaubt(einzeln, stelle, zeichen))) {
      return null;
    }

    const normalisiert = entferneFuellrand(roh.normalize("NFC"));
    if (abErstemSichtbaren(normalisiert) === "") {
      return null;
    }

    return normalisiert;
  }

  function istImEinzeilerErlaubt(einzeln, stelle, zeichen) {
    const links = zeichen[stelle - 1];
    if (traegergebundeneZeichen.test(einzeln)) {
      return istTraeger(links);
    }

    if (!istVerbotenesEinzeilerzeichen(einzeln)) {
      return true;
    }

    if (einzeln !== "\u200C" && einzeln !== "\u200D") {
      return false;
    }

    const rechts = zeichen[stelle + 1];
    if (links !== undefined && traegergebundeneZeichen.test(links)) {
      return istTraeger(zeichen[stelle - 2]) && rechts !== undefined && abErstemSichtbaren(rechts) !== "";
    }

    return istTraeger(links) && istTraeger(rechts);
  }

  function istTraeger(zeichen) {
    return zeichen !== undefined && !/\p{White_Space}/u.test(zeichen) && !istFuellzeichen(zeichen)
      && !istVerbotenesEinzeilerzeichen(zeichen) && !traegergebundeneZeichen.test(zeichen);
  }

  function istVerbotenesEinzeilerzeichen(zeichen) {
    return window.kanbanE.maskenbausteine.hatSteuerzeichen(zeichen) || verboteneEinzeilerklassen.test(zeichen);
  }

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

  window.kanbanE.fremdtext = { ersterSichtbarer, istFuellzeichen, entferneFuellrand, pruefeEinzeiler };
}());
