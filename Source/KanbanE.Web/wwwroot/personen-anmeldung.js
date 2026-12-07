(function () {
  "use strict";

  // Die Spalten der Anmeldung auf der Seite „Benutzer“ (R00093 K8, Artboard D0015 „Benutzer · Superadmin“): Anmeldename, Zustand, Anlegedatum.
  // Der Server entscheidet, wer sie sieht — er sendet das Feld `anmeldung` nur dem Superadmin mit Sitzung. Die Spalten entstehen nur, wenn die Antwort das Feld
  // trägt; für alle anderen werden sie nie erzeugt, auch nicht leer und nicht versteckt (Angriffsmatrix I0233 D1). Nichts davon bleibt im Modul stehen.
  const kanbanE = window.kanbanE;
  const markierung = "anmeldespalte";
  const spaltenueberschriften = ["Anmeldename", "Zustand", "Anlegedatum"];
  const zustandstexte = new Map([["aktiv", "aktiv"], ["muss-passwort-aendern", "muss Passwort ändern"], ["geloescht", "gelöscht"]]);

  function tragtAnmeldung(eintraege) {
    return eintraege.some(eintrag => eintrag !== null && typeof eintrag === "object" && Object.hasOwn(eintrag, "anmeldung"));
  }

  // kopfDomElement: die Kopfzeile; die Spalten stehen hinter „Anmeldung“ und vor „Aktionen“.
  function setzeKopf(kopfDomElement, mitSpalten) {
    for (const altDomElement of kopfDomElement.querySelectorAll(`[data-${markierung}]`)) {
      altDomElement.remove();
    }

    if (!mitSpalten) {
      return;
    }

    const kopfspalten = spaltenueberschriften.map(text => {
      const spalteDomElement = document.createElement("span");
      spalteDomElement.setAttribute("role", "columnheader");
      spalteDomElement.dataset[markierung] = "";
      spalteDomElement.textContent = text;
      return spalteDomElement;
    });
    kopfDomElement.querySelector("#personen-aktionen-kopf").before(...kopfspalten);
  }

  // Der Satz zu einem Board ohne Administrator (R00037 US-2, R00095, Artboard D0015): der Titel steht als Text in `bdi`, nie als HTML — `bdi` hält auch einen Titel
  // mit umgekehrter Schreibrichtung in seinem Satz. Die Zeile der gelöschten Person und die Statuszeile nach dem Löschen setzen ihn beide aus dieser Stelle zusammen.
  function verwaistesBoardsatz(neuesElement, titel) {
    return ["Board „", neuesElement("bdi", "", String(titel)), "“ verwaltest du, bis ein Admin benannt ist."];
  }

  // Je Board der gelöschten Person ein Satz in der Reihenfolge der Antwort (nach Titel geordnet); ohne Boards oder ohne das Feld nichts, auch keine leere Hülle.
  function verwaisteSaetze(angaben, neuesElement) {
    if (!Array.isArray(angaben.verwaisteBoards)) {
      return [];
    }

    return angaben.verwaisteBoards.filter(board => board !== null && typeof board === "object" && typeof board.titel === "string").map(board => {
      const satzDomElement = neuesElement("span", "personen-folge", "");
      satzDomElement.append(...verwaistesBoardsatz(neuesElement, board.titel));
      return satzDomElement;
    });
  }

  // Die drei Zellen einer Zeile; zelle(klasse, feldname, ...inhalte) und neuesElement(tag, klasse, text) liefert die Seite.
  function baueZellen(eintrag, zelle, neuesElement) {
    const angaben = eintrag.anmeldung;
    if (angaben === undefined || angaben === null || typeof angaben !== "object") {
      return spaltenueberschriften.map(ueberschrift => zelle("personen-anmeldedaten", ueberschrift, ...keinWert(neuesElement)));
    }

    const anmeldename = [neuesElement("bdi", "mono", String(angaben.anmeldename))];
    if (angaben.istSuperadmin === true) {
      anmeldename.push(" ", neuesElement("span", "personen-chip", "Superadmin"));
    }

    const saetze = verwaisteSaetze(angaben, neuesElement);
    let zustandsklasse = "personen-anmeldedaten";
    if (saetze.length > 0) {
      zustandsklasse += " personen-anmeldezustand-mit-folge";
    }

    return [
      zelle("personen-anmeldedaten", "Anmeldename", ...anmeldename),
      zelle(zustandsklasse, "Zustand", zustandstext(angaben.zustand), ...saetze),
      zelle("personen-anmeldedaten", "Anlegedatum", datumstext(angaben.angelegtAm))
    ];
  }

  // Der Hinweis im Suchfeld nennt den Anmeldenamen nur dort, wo die Suche ihn auch trifft (Artboard D0015).
  function setzeSuchhinweis(suchfeldDomElement, mitAnmeldung) {
    if (mitAnmeldung) {
      suchfeldDomElement.placeholder = "Name, Kürzel oder Anmeldename";
    } else {
      suchfeldDomElement.placeholder = "Name oder Kürzel";
    }
  }

  function keinWert(neuesElement) {
    const strich = neuesElement("span", "", "—");
    strich.setAttribute("aria-hidden", "true");
    return [strich, neuesElement("span", "personen-vorgelesen", "Kein Wert")];
  }

  function zustandstext(zustand) {
    const text = zustandstexte.get(zustand);
    if (text === undefined) {
      return "unbekannt";
    }

    return text;
  }

  function datumstext(angelegtAm) {
    const datum = new Date(angelegtAm);
    if (Number.isNaN(datum.getTime())) {
      return "—";
    }

    return datum.toLocaleDateString("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
  }

  kanbanE.personenAnmeldung = { tragtAnmeldung, setzeKopf, setzeSuchhinweis, baueZellen, verwaistesBoardsatz };
}());
