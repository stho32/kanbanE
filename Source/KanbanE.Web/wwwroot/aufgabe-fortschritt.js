(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const anzeige = kanbanE.fortschrittsanzeige;
  const zeitformat = new Intl.DateTimeFormat("de-DE", { hour: "2-digit", minute: "2-digit" });
  const datumformat = new Intl.DateTimeFormat("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
  let offen = null;

  function zeige(platzDomElement, aufgabe) {
    const titelDomElement = text("h3", "", "Fortschritt");
    titelDomElement.id = "aufgabe-fortschritt-titel";
    platzDomElement.classList.add("fortschritt-abschnitt");
    platzDomElement.setAttribute("aria-labelledby", titelDomElement.id);
    const kopfDomElement = text("div", "fortschritt-kopf");
    const lesenDomElement = text("div", "fortschritt-stand");
    const zustand = { aufgabe: aufgabe.id, stand: aufgabe.fortschritt, lesenDomElement };
    offen = zustand;
    kopfDomElement.append(titelDomElement);
    platzDomElement.append(kopfDomElement, lesenDomElement);
    zeichneLesestand(zustand);
  }

  function zeichneLesestand({ lesenDomElement, stand }) {
    if (!stand) {
      lesenDomElement.replaceChildren(text("p", "fortschritt-neben", "Noch kein Fortschritt."));
      return;
    }

    lesenDomElement.replaceChildren(anzeige.baueStand(stand, "fortschritt-stand"), baueSetzende(stand));
  }

  function baueSetzende(stand) {
    const zeileDomElement = text("p", "fortschritt-neben", "Gesetzt von ");
    const personDomElement = text("bdi", "", stand.von.name + " (" + stand.von.kuerzel + ")");
    const gesetztAm = new Date(stand.gesetztAm);
    const datum = datumformat.format(gesetztAm);
    const uhrzeit = zeitformat.format(gesetztAm);
    const alter = anzeige.alter(stand.gesetztAm, Date.now());
    const zeitDomElement = text("time", "", alter + " · " + datum + " um " + uhrzeit + " Uhr");
    zeitDomElement.dateTime = stand.gesetztAm;
    zeileDomElement.append(personDomElement, " · ", zeitDomElement);
    return zeileDomElement;
  }

  function beiFortschritt(aufgabe) {
    const zustand = offen;
    if (zustand?.aufgabe !== aufgabe.id) return;
    zustand.stand = aufgabe.fortschritt;
    zeichneLesestand(zustand);
  }

  function text(tag, klasse, wortlaut = "") {
    const elementDomElement = document.createElement(tag);
    elementDomElement.className = klasse;
    elementDomElement.textContent = wortlaut;
    return elementDomElement;
  }

  kanbanE.aufgabenfenster.abschnitt({ name: "fortschritt", reihenfolge: 5, zeige, beiFortschritt,
    vergiss: () => { offen = null; } });
}());
