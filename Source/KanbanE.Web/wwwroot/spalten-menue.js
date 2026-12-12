(function () {
  "use strict";

  const kanbanE = window.kanbanE;

  function fuegeSpaltenmenueAn(kopfDomElement, sicht, spalte, ordne) {
    const liesEintraege = () => spaltenMenueEintraege(sicht.recht, spalte, liesLage(sicht, spalte.id), ordne);
    if (liesEintraege().length === 0) return;

    const knopfDomElement = baueMenueknopf(spalte.name);
    kopfDomElement.append(knopfDomElement);
    bindeAusloeser(kopfDomElement, knopfDomElement, liesEintraege);
  }

  function liesLage(sicht, spalteId) {
    return {
      slug: sicht.slug,
      position: sicht.spalten.findIndex(spalte => spalte.id === spalteId),
      anzahlSpalten: sicht.spalten.length,
      laeuft: sicht.spaltenzugLaeuft
    };
  }

  function baueMenueknopf(spaltenname) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.className = "spaltenmenue-knopf";
    knopfDomElement.setAttribute("aria-label", "Menü der Spalte " + spaltenname);
    knopfDomElement.setAttribute("aria-haspopup", "menu");
    knopfDomElement.setAttribute("aria-expanded", "false");
    knopfDomElement.append(baueDreiPunkte());
    return knopfDomElement;
  }

  function baueDreiPunkte() {
    const svgNamensraum = "http://www.w3.org/2000/svg";
    const symbolDomElement = document.createElementNS(svgNamensraum, "svg");
    symbolDomElement.setAttribute("viewBox", "0 0 16 16");
    symbolDomElement.setAttribute("aria-hidden", "true");
    symbolDomElement.setAttribute("focusable", "false");
    for (const x of [3, 8, 13]) {
      const punktDomElement = document.createElementNS(svgNamensraum, "circle");
      punktDomElement.setAttribute("cx", String(x));
      punktDomElement.setAttribute("cy", "8");
      punktDomElement.setAttribute("r", "1.5");
      symbolDomElement.append(punktDomElement);
    }

    return symbolDomElement;
  }

  function bindeAusloeser(kopfDomElement, anker, liesEintraege) {
    function oeffne(letzter) {
      const eintraege = liesEintraege();
      if (eintraege.length === 0) return;

      anker.scrollIntoView({ block: "nearest", inline: "nearest" });
      kanbanE.menue.oeffne({ anker, eintraege, letzter });
    }

    anker.addEventListener("click", function () {
      if (anker.getAttribute("aria-expanded") === "true") {
        kanbanE.menue.schliesse(true);
      } else {
        oeffne(false);
      }
    });
    kopfDomElement.addEventListener("contextmenu", function (ereignis) {
      if (ereignis.pointerType === "touch") return;
      ereignis.preventDefault();
      oeffne(false);
    });
    kopfDomElement.addEventListener("keydown", function (ereignis) {
      if (!istMenuetaste(ereignis, anker)) return;
      ereignis.preventDefault();
      ereignis.stopPropagation();
      if (!ereignis.repeat) oeffne(ereignis.key === "ArrowUp");
    });
  }

  function istMenuetaste(ereignis, anker) {
    const taste = ereignis.key;
    const istKontexttaste = taste === "ContextMenu" || (taste === "F10" && ereignis.shiftKey);
    const istPfeilAmKnopf = ereignis.target === anker && (taste === "ArrowDown" || taste === "ArrowUp");
    return istKontexttaste || istPfeilAmKnopf;
  }

  function spaltenMenueEintraege(recht, spalte, lage, ordne) {
    const darfAnlegen = recht === "bearbeiten" || recht === "administrator";
    if (!darfAnlegen) return [];

    const spalteId = spalte.id;
    const eintraege = [{
      id: "karte-hinzufuegen",
      text: "Karte hinzufügen",
      aktion: () => kanbanE.aufgabeNeu.oeffne(spalteId)
    }];
    if (recht !== "administrator") return eintraege;

    eintraege.push(
      richtungseintrag(spalteId, lage, -1, "links", ordne),
      richtungseintrag(spalteId, lage, 1, "rechts", ordne),
      {
        id: "spalten-einrichten",
        text: "Spalten einrichten",
        aktion: () => { window.location.hash = "#/board/" + encodeURIComponent(lage.slug) + "/spalten"; }
      });
    return eintraege;
  }

  function richtungseintrag(spalteId, lage, schritt, richtung, ordne) {
    return {
      id: "spalte-nach-" + richtung,
      text: "Spalte nach " + richtung,
      grund: sperrgrund(lage, schritt),
      aktion: () => ordne(spalteId, schritt)
    };
  }

  function sperrgrund(lage, schritt) {
    if (lage.laeuft) return "Eine Änderung läuft";
    if (lage.position + schritt < 0) return "Schon die erste Spalte";
    if (lage.position + schritt >= lage.anzahlSpalten) return "Schon die letzte Spalte";
    return undefined;
  }

  async function sendeSpaltenzug(sicht, spalteId, schritt, uebernimmAntwort) {
    const lage = liesLage(sicht, spalteId);
    if (lage.position < 0 || sperrgrund(lage, schritt)) return;

    const alterAbschluss = sicht.spalten.at(-1).id;
    sicht.spaltenzugLaeuft = true;
    try {
      const pfad = "/api/boards/" + encodeURIComponent(sicht.slug) + "/spalten/" + spalteId + "/stelle";
      const antwort = await kanbanE.seite.frage(pfad, {
        method: "PUT",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ index: lage.position + schritt })
      });
      await uebernimmAntwort(antwort, alterAbschluss);
    } finally {
      sicht.spaltenzugLaeuft = false;
    }
  }

  function spaltenzugErgebnis(antwort) {
    const fehler = antwort.inhalt?.fehler;
    if (antwort.status === 200) return { art: "geordnet", text: "" };
    if (antwort.status === 401) return { art: "anmelden", text: "" };
    if (antwort.status === 403) return { art: "nachlesen", text: "Du darfst die Spalten dieses Boards nicht ordnen." };
    if (antwort.status === 404 && fehler === "board.nicht-gefunden") return { art: "zugriff-verloren", text: "" };
    if (antwort.status === 404 && fehler === "spalte.nicht-gefunden") {
      return { art: "nachlesen", text: "Die Spalte gibt es nicht mehr. Die Sicht wurde aktualisiert." };
    }
    return { art: "nachlesen", text: "Die Änderung konnte nicht bestätigt werden. Sie kann trotzdem erfolgt sein; die Sicht wird neu gelesen." };
  }

  function abschlussNachSpaltenzug(alterAbschluss, spalten) {
    const letzteSpalte = spalten.at(-1);
    if (!letzteSpalte || letzteSpalte.id === alterAbschluss) return "";
    return "Abschlussspalte ist jetzt „" + letzteSpalte.name + "“.";
  }

  kanbanE.spaltenMenueEintraege = spaltenMenueEintraege;
  kanbanE.fuegeSpaltenmenueAn = fuegeSpaltenmenueAn;
  kanbanE.sendeSpaltenzug = sendeSpaltenzug;
  kanbanE.spaltenzugErgebnis = spaltenzugErgebnis;
  kanbanE.abschlussNachSpaltenzug = abschlussNachSpaltenzug;
}());
