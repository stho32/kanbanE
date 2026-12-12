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

  function baue(eintrag, { mitAdresse }) {
    const eintragDomElement = document.createElement("span");
    const titelDomElement = document.createElement("bdi");
    titelDomElement.textContent = eintrag.titel;
    eintragDomElement.append(titelDomElement);

    if (mitAdresse && istGueltigerSlug(eintrag.slug)) {
      eintragDomElement.append(" ", baueAdresse(eintrag.slug));
    }
    return eintragDomElement;
  }

  function istGueltigerSlug(slug) {
    return typeof slug === "string" && /^[a-z0-9](?:[a-z0-9-]{0,38}[a-z0-9])?$/.test(slug);
  }

  function baueAdresse(slug) {
    const adresseDomElement = document.createElement("code");
    adresseDomElement.className = "board-adresse";
    const ansageDomElement = document.createElement("span");
    ansageDomElement.className = "nur-screen";
    ansageDomElement.textContent = "Adresse ";
    adresseDomElement.append(ansageDomElement, slug);
    return adresseDomElement;
  }

  window.kanbanE.boardEintrag = { markiereGleichnamige, baue, istGueltigerSlug };
}());
