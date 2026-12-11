(function () {
  "use strict";

  // Wer gehandelt hat, und wenn ein Agent über den Key eines anderen schrieb, über wessen Key (R00111 K14, Artboard D0011 „Über Key von …“).
  // Alle Angaben kommen als Text ins Dokument, nie als Markup.
  function baue(praefix, person, ueber) {
    const urheberDomElement = document.createElement("div");
    urheberDomElement.className = "key-urheber";
    urheberDomElement.setAttribute("role", "group");
    urheberDomElement.setAttribute("aria-label", beschreibe(praefix, person, ueber));
    const zeileDomElement = document.createElement("span");
    zeileDomElement.setAttribute("aria-hidden", "true");
    if (praefix !== "") {
      zeileDomElement.append(praefix + " ");
    }

    zeileDomElement.append(baueKuerzel(person), " · über Key von ", baueKuerzel(ueber));
    const namenDomElement = document.createElement("span");
    namenDomElement.className = "key-namen";
    namenDomElement.setAttribute("aria-hidden", "true");
    namenDomElement.append(baueName(person), " · ", baueName(ueber));
    urheberDomElement.append(zeileDomElement, namenDomElement);
    return urheberDomElement;
  }

  function beschreibe(praefix, person, ueber) {
    let handelnde = "Kommentar von ";
    if (praefix !== "") {
      handelnde = praefix + " ";
    }

    return handelnde + person.kuerzel + ", " + person.name + "; über Key von " + ueber.kuerzel + ", " + ueber.name;
  }

  function baueKuerzel(person) {
    const kuerzelDomElement = document.createElement("bdi");
    kuerzelDomElement.className = "mono";
    kuerzelDomElement.textContent = String(person.kuerzel);
    return kuerzelDomElement;
  }

  function baueName(person) {
    const nameDomElement = document.createElement("bdi");
    nameDomElement.textContent = String(person.name);
    return nameDomElement;
  }

  window.kanbanE.aufgabeurheber = { baue };
}());
