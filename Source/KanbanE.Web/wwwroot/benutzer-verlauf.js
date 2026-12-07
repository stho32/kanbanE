(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  const artnamen = new Map([
    ["benutzer.angelegt", "Benutzer angelegt"],
    ["benutzer.anmeldung-eingerichtet", "Anmeldung eingerichtet"],
    ["benutzer.passwort-gesetzt", "Passwort neu gesetzt"],
    ["benutzer.passwort-ersetzt", "Vergebenes Passwort ersetzt"],
    ["benutzer.passwort-notweg", "Passwort neu gesetzt"],
    ["benutzer.kuerzel-geaendert", "Kürzel geändert"]
  ]);
  const element = id => document.getElementById(id);
  const dialogDomElement = element("benutzer-verlauf-dialog");
  let ziel = null;
  let leseKennung = 0;

  function init() {
    element("benutzer-verlauf-schliessen").addEventListener("click", schliesse);
    element("benutzer-verlauf-erneut").addEventListener("click", () => lade());
    dialogDomElement.addEventListener("cancel", schliesse);
    bausteine.halteFokusImDialog(dialogDomElement);
  }

  // auftrag: { kuerzel, name, ausloeserDomElement, nachAbgelaufenerSitzung() }
  function oeffne(auftrag) {
    if (dialogDomElement.open) {
      return;
    }

    ziel = auftrag;
    element("benutzer-verlauf-titel").textContent = `Verlauf · ${auftrag.name} (${auftrag.kuerzel})`;
    element("benutzer-verlauf-zeilen").replaceChildren();
    bausteine.oeffneDialog(dialogDomElement, element("benutzer-verlauf-schliessen"));
    lade();
  }

  function verwirf() {
    leseKennung += 1;
    bausteine.schliesseDialog(dialogDomElement, null);
    ziel = null;
  }

  function schliesse(ereignis) {
    ereignis.preventDefault();
    leseKennung += 1;
    bausteine.schliesseDialog(dialogDomElement, ziel.ausloeserDomElement);
  }

  async function lade() {
    const auftrag = ziel;
    const kennung = ++leseKennung;
    zeigeBereich("benutzer-verlauf-laedt");
    const antwort = await seite.frage(`/api/benutzer/${encodeURIComponent(auftrag.kuerzel)}/verlauf?limit=100`, { cache: "no-store" });
    const istVeraltet = kennung !== leseKennung || !dialogDomElement.open;
    if (istVeraltet) {
      return;
    }

    wendeAntwortAn(antwort, auftrag);
  }

  function wendeAntwortAn(antwort, auftrag) {
    if (antwort.status === 401) {
      verwirf();
      auftrag.nachAbgelaufenerSitzung();
      return;
    }

    const istVerlauf = antwort.status === 200 && Array.isArray(antwort.inhalt.eintraege);
    if (!istVerlauf) {
      zeigeBereich("benutzer-verlauf-ladefehler");
      element("benutzer-verlauf-erneut").focus();
      return;
    }

    if (antwort.inhalt.eintraege.length === 0) {
      zeigeBereich("benutzer-verlauf-leer");
      return;
    }

    element("benutzer-verlauf-zeilen").replaceChildren(...antwort.inhalt.eintraege.map(baueZeile));
    zeigeBereich("benutzer-verlauf-tabelle");
  }

  function zeigeBereich(sichtbar) {
    for (const id of ["benutzer-verlauf-laedt", "benutzer-verlauf-leer", "benutzer-verlauf-ladefehler", "benutzer-verlauf-tabelle"]) {
      element(id).hidden = id !== sichtbar;
    }
  }

  function baueZeile(eintrag) {
    const zeileDomElement = document.createElement("div");
    zeileDomElement.className = "benutzer-verlauf-zeile";
    zeileDomElement.setAttribute("role", "row");
    zeileDomElement.append(zelle("Zeit", zeittext(eintrag.zeitpunkt)), zelle("Art", arttext(eintrag)), zelle("Durch", durchtext(eintrag.durch)));
    return zeileDomElement;
  }

  function zelle(feldname, wert) {
    const zelleDomElement = document.createElement("span");
    zelleDomElement.setAttribute("role", "cell");
    const feldnameDomElement = document.createElement("span");
    feldnameDomElement.className = "benutzer-feldname";
    feldnameDomElement.setAttribute("aria-hidden", "true");
    feldnameDomElement.textContent = feldname;
    const wertDomElement = document.createElement("span");
    wertDomElement.textContent = wert;
    zelleDomElement.append(feldnameDomElement, wertDomElement);
    return zelleDomElement;
  }

  function zeittext(zeitpunkt) {
    const datum = new Date(zeitpunkt);
    if (Number.isNaN(datum.getTime())) {
      return "";
    }

    const tag = datum.toLocaleDateString("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
    const uhrzeit = datum.toLocaleTimeString("de-DE", { hour: "2-digit", minute: "2-digit" });
    return `${tag} · ${uhrzeit}`;
  }

  function arttext(eintrag) {
    const name = artnamen.get(eintrag.art);
    if (name === undefined) {
      return String(eintrag.art);
    }

    const nenntKuerzelwechsel = eintrag.kuerzel !== null && typeof eintrag.kuerzel === "object";
    if (nenntKuerzelwechsel) {
      return `${name}: ${String(eintrag.kuerzel.alt)} → ${String(eintrag.kuerzel.neu)}`;
    }

    return name;
  }

  function durchtext(durch) {
    if (durch === null || typeof durch !== "object") {
      return "Notweg am Server";
    }

    return `${durch.name} (${durch.kuerzel})`;
  }

  kanbanE.benutzerverlauf = { oeffne, verwirf };
  init();
}());
