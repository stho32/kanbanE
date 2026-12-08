(function () {
  "use strict";

  function fuegeDerKarteAn(karteDomElement, stand) {
    if (!stand) {
      return;
    }

    const zeileDomElement = baueStand(stand, "fortschritt-karte");
    const alterDomElement = text("time", "fortschritt-alter", alter(stand.gesetztAm, Date.now()));
    alterDomElement.dateTime = stand.gesetztAm;
    zeileDomElement.append(alterDomElement);
    karteDomElement.append(zeileDomElement);
  }

  function baueStand(stand, klasse) {
    const standDomElement = text("div", klasse, "");
    if (Number.isInteger(stand.prozent)) {
      standDomElement.append(baueBalken(stand.prozent));
    }

    if (typeof stand.kurzstatus === "string") {
      const kurzstatusDomElement = text("bdi", "fortschritt-kurz", stand.kurzstatus);
      kurzstatusDomElement.title = stand.kurzstatus;
      standDomElement.append(kurzstatusDomElement);
    }

    return standDomElement;
  }

  function baueBalken(prozent) {
    const balkenDomElement = text("div", "fortschritt-balken", "");
    balkenDomElement.setAttribute("role", "progressbar");
    balkenDomElement.setAttribute("aria-label", "Fortschritt");
    balkenDomElement.setAttribute("aria-valuemin", "0");
    balkenDomElement.setAttribute("aria-valuemax", "100");
    balkenDomElement.setAttribute("aria-valuenow", String(prozent));
    const fuellungDomElement = text("span", "fortschritt-fuellung", "");
    fuellungDomElement.style.setProperty("--fortschritt-wert", prozent + "%");
    fuellungDomElement.setAttribute("aria-hidden", "true");
    balkenDomElement.append(fuellungDomElement);
    const wertDomElement = text("span", "fortschritt-prozent mono", prozent + " %");
    const zeileDomElement = text("div", "fortschritt-balkenzeile", "");
    zeileDomElement.append(balkenDomElement, wertDomElement);
    return zeileDomElement;
  }

  function alter(gesetztAm, jetztInMillisekunden) {
    const minuten = Math.max(0, Math.floor((jetztInMillisekunden - Date.parse(gesetztAm)) / 60000));
    if (minuten < 60) {
      return "vor " + minuten + " min";
    }

    return "vor " + Math.floor(minuten / 60) + " Std.";
  }

  function text(tag, klasse, wortlaut) {
    const elementDomElement = document.createElement(tag);
    elementDomElement.className = klasse;
    elementDomElement.textContent = wortlaut;
    return elementDomElement;
  }

  window.kanbanE.fortschrittsanzeige = { fuegeDerKarteAn, baueStand, alter };
}());
