(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const element = id => document.getElementById("archiv-" + id);
  const rueckholfehler = "Das Zurückholen konnte nicht bestätigt werden. Das Board kann trotzdem bereits zurückgeholt worden sein.";
  const fehltImArchiv = "Das Board ist nicht mehr im Archiv.";
  const listenDomElement = element("liste");
  const nachladenDomElement = element("mehr");
  const titelDomElement = element("titel");
  let ansicht = null;
  let rueckgaengig = null;

  function istRoute() {
    return location.hash === "#/archiv";
  }

  function zeige() {
    const gespeicherteSeiten = history.state?.archivseiten;
    const istSeitennummer = Number.isSafeInteger(gespeicherteSeiten) && gespeicherteSeiten > 0;
    let bis = 1;
    if (istSeitennummer) bis = gespeicherteSeiten;
    ansicht = { geladen: 0, bis, laedt: false };
    listenDomElement.replaceChildren();
    element("leer").hidden = true;
    element("erneut").hidden = true;
    nachladenDomElement.hidden = true;
    element("ladefehler").textContent = "";
    element("ansage").textContent = "";
    element("oeffnen").hidden = true;
    seite.zeigeNur(["archiv-seite"]);
    seite.setzeZustand("angemeldet");
    seite.setzeTitel("Archivierte Boards");
    kanbanE.boardAnlegen.nenneKeinBoard();
    titelDomElement.focus();
    ladeSeite(ansicht);
  }

  function verwirf() {
    ansicht = null;
    kanbanE.boardLoeschen.verwirf();
    element("seite").hidden = true;
    listenDomElement.replaceChildren();
    element("ansage").textContent = "";
    element("oeffnen").removeAttribute("href");
  }

  async function ladeSeite(sicht) {
    if (!sicht || sicht.laedt) return;
    const vorherigeAktionWarFokussiert = [nachladenDomElement, element("erneut")].includes(document.activeElement);
    sicht.laedt = true;
    element("laden").textContent = "Archivierte Boards werden geladen …";
    nachladenDomElement.setAttribute("aria-disabled", "true");
    element("erneut").setAttribute("aria-disabled", "true");
    const naechsteSeite = sicht.geladen + 1;
    const antwort = await seite.frage(`/api/archivierte-boards?seite=${naechsteSeite}&proSeite=20`);
    if (ansicht !== sicht || !istRoute()) return;
    sicht.laedt = false;
    nachladenDomElement.removeAttribute("aria-disabled");
    element("erneut").removeAttribute("aria-disabled");
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }
    element("laden").textContent = "";
    if (antwort.status !== 200 || !Array.isArray(antwort.inhalt.boards)) {
      element("ladefehler").textContent = "Archivierte Boards konnten nicht geladen werden.";
      element("erneut").hidden = false;
      nachladenDomElement.hidden = true;
      if (vorherigeAktionWarFokussiert) element("erneut").focus();
      return;
    }
    sicht.geladen = naechsteSeite;
    zeichneSeite(sicht, antwort.inhalt, vorherigeAktionWarFokussiert);
    if (sicht.geladen < sicht.bis && antwort.inhalt.weiter === true) {
      await ladeSeite(sicht);
      return;
    }

    history.replaceState({ ...history.state, archivseiten: sicht.geladen }, "");
  }

  function zeichneSeite(sicht, inhalt, fokusFolgt) {
    element("ladefehler").textContent = "";
    element("erneut").hidden = true;
    const zeilen = inhalt.boards.filter(istArchiveintrag).map(board => bildeArchiveintrag(sicht, board));
    listenDomElement.append(...zeilen);
    element("leer").hidden = listenDomElement.children.length > 0;
    nachladenDomElement.hidden = inhalt.weiter !== true;
    if (!fokusFolgt) return;
    const ersterKnopfDomElement = zeilen[0]?.querySelector("button");
    fokussiereZeile(ersterKnopfDomElement || titelDomElement);
  }

  function istArchiveintrag(board) {
    return board && typeof board.slug === "string" && /^[a-z0-9](?:[a-z0-9-]{0,38}[a-z0-9])?$/.test(board.slug) &&
      typeof board.titel === "string" && Number.isInteger(board.karten) && board.karten >= 0 &&
      typeof board.archiviertVon?.kuerzel === "string" && typeof board.archiviertVon?.name === "string" &&
      typeof board.archiviertAm === "string" && Number.isFinite(Date.parse(board.archiviertAm));
  }

  function bildeArchiveintrag(sicht, board) {
    const zeileDomElement = document.createElement("li");
    zeileDomElement.className = "archiv-eintrag";
    zeileDomElement.dataset.slug = board.slug;
    const datenDomElement = document.createElement("div");
    const adresseDomElement = bildeText("p", "Adresse: ");
    adresseDomElement.append(bildeText("code", board.slug));
    const boardtitelDomElement = bildeText("h2", board.titel);
    boardtitelDomElement.tabIndex = -1;
    datenDomElement.append(boardtitelDomElement, adresseDomElement);
    const aktionDomElement = document.createElement("div");
    const fehlerDomElement = bildeText("p", "");
    fehlerDomElement.setAttribute("role", "alert");
    const knopfDomElement = bildeText("button", "Zurückholen");
    knopfDomElement.type = "button";
    knopfDomElement.className = "btn";
    knopfDomElement.setAttribute("aria-label", `${board.titel} zurückholen`);
    knopfDomElement.addEventListener("click", () => holeZeileZurueck(sicht, board, zeileDomElement, knopfDomElement, fehlerDomElement));
    const loeschenDomElement = bildeLoeschknopf(sicht, board, zeileDomElement, fehlerDomElement);
    aktionDomElement.className = "archiv-loeschaktionen";
    aktionDomElement.append(fehlerDomElement, knopfDomElement, loeschenDomElement);
    zeileDomElement.append(datenDomElement, bildeText("p", archivierungszeit(board)), bildeText("p", `${board.karten} Karten`), aktionDomElement);
    return zeileDomElement;
  }

  function bildeLoeschknopf(sicht, board, zeileDomElement, fehlerDomElement) {
    const knopfDomElement = bildeText("button", "Löschen …");
    knopfDomElement.type = "button";
    knopfDomElement.className = "btn loesch-destruktiv";
    knopfDomElement.setAttribute("aria-haspopup", "dialog");
    knopfDomElement.setAttribute("aria-label", `Löschen …: ${board.titel}`);
    knopfDomElement.addEventListener("click", () => {
      fehlerDomElement.textContent = "";
      kanbanE.boardLoeschen.oeffne(board.slug, board.titel, knopfDomElement,
        (titel, fokusFolgt) => entferneGeloeschtesBoard(sicht, zeileDomElement, titel, fokusFolgt),
        text => { fehlerDomElement.textContent = text; }, () => naechsterZeilentitel(zeileDomElement));
    });
    return knopfDomElement;
  }

  function entferneGeloeschtesBoard(sicht, zeileDomElement, titel, fokusFolgt) {
    if (ansicht !== sicht || !istRoute()) return;
    if (fokusFolgt) fokussiereZeile(naechsterZeilentitel(zeileDomElement));
    zeileDomElement.remove();
    element("leer").hidden = listenDomElement.children.length > 0;
    element("oeffnen").hidden = true;
    element("ansage").textContent = loeschmeldung(titel);
  }

  function naechsterZeilentitel(zeileDomElement) {
    return zeileDomElement.nextElementSibling?.querySelector("h2") || titelDomElement;
  }

  function archivierungszeit(board) {
    const datum = new Date(board.archiviertAm);
    const tag = datum.toLocaleDateString("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
    const uhrzeit = datum.toLocaleTimeString("de-DE", { hour: "2-digit", minute: "2-digit" });
    const person = board.archiviertVon;
    return `archiviert von ${person.name} (${person.kuerzel}) am ${tag} um ${uhrzeit} Uhr`;
  }

  function bildeText(tag, text) {
    const textDomElement = document.createElement(tag);
    textDomElement.textContent = text;
    return textDomElement;
  }

  async function holeZeileZurueck(sicht, board, zeileDomElement, knopfDomElement, fehlerDomElement) {
    if (knopfDomElement.getAttribute("aria-disabled") === "true") return;
    knopfDomElement.setAttribute("aria-disabled", "true");
    knopfDomElement.textContent = "Wird zurückgeholt …";
    knopfDomElement.removeAttribute("aria-label");
    const antwort = await holeBoardZurueck(board.slug);
    if (ansicht !== sicht || !istRoute()) return;
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }
    if (antwort.status === 200 || antwort.status === 404) {
      entferneArchivzeile(zeileDomElement);
      zeigeZurueckholergebnis(board, antwort.status);
      return;
    }
    fehlerDomElement.textContent = rueckholfehler;
    knopfDomElement.textContent = "Erneut versuchen";
    knopfDomElement.removeAttribute("aria-disabled");
  }

  function entferneArchivzeile(zeileDomElement) {
    if (zeileDomElement.contains(document.activeElement)) {
      const nachfolgerDomElement = zeileDomElement.nextElementSibling?.querySelector("button");
      const vorgaengerDomElement = zeileDomElement.previousElementSibling?.querySelector("button");
      fokussiereZeile(nachfolgerDomElement || vorgaengerDomElement || titelDomElement);
    }
    zeileDomElement.remove();
    element("leer").hidden = listenDomElement.children.length > 0;
  }

  function fokussiereZeile(zielDomElement) {
    zielDomElement.focus({ preventScroll: true });
    zielDomElement.scrollIntoView({ block: "nearest", inline: "nearest" });
  }

  function zeigeZurueckholergebnis(board, status) {
    const linkDomElement = element("oeffnen");
    linkDomElement.hidden = status !== 200;
    if (status === 200) {
      element("ansage").textContent = `Board „${board.titel}“ ist wieder da.`;
      linkDomElement.href = "#/board/" + encodeURIComponent(board.slug);
    } else {
      element("ansage").textContent = fehltImArchiv;
      linkDomElement.removeAttribute("href");
    }
  }

  function holeBoardZurueck(slug) {
    return seite.frage(`/api/boards/${encodeURIComponent(slug)}/archivierung`, { method: "DELETE" });
  }

  function zeigeArchiviert(board) {
    rueckgaengig = board;
    element("hinweistext").textContent = `Board „${board.titel}“ archiviert.`;
    element("rueckgaengig").textContent = "Rückgängig";
    element("rueckgaengig").hidden = false;
    location.hash = "#/";
    aktualisiereHinweisSichtbarkeit();
  }

  function zeigeGeloescht(titel, fokusFolgt) {
    rueckgaengig = null;
    element("rueckgaengig").hidden = true;
    element("hinweistext").textContent = loeschmeldung(titel);
    const umschalterDomElement = document.getElementById("board-umschalter");
    if (fokusFolgt) umschalterDomElement.focus({ preventScroll: true });
    kanbanE.boardsicht.merkeStartNachLoeschung(fokusFolgt);
    location.hash = "#/";
    aktualisiereHinweisSichtbarkeit();
  }

  function loeschmeldung(titel) {
    return `Board „${titel}“ gelöscht.`;
  }

  function aktualisiereHinweisSichtbarkeit() {
    const istStartseite = ["", "#", "#/"].includes(location.hash);
    element("hinweis").hidden = !istStartseite || element("hinweistext").textContent === "";
  }

  async function macheArchivierungRueckgaengig() {
    if (!rueckgaengig || rueckgaengig.sendet) return;
    const board = rueckgaengig;
    board.sendet = true;
    element("rueckgaengig").setAttribute("aria-disabled", "true");
    element("hinweistext").textContent = `Board „${board.titel}“ wird zurückgeholt …`;
    const antwort = await holeBoardZurueck(board.slug);
    if (rueckgaengig !== board) return;
    board.sendet = false;
    element("rueckgaengig").removeAttribute("aria-disabled");
    if (antwort.status === 401) {
      beendeSitzung();
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }
    if (antwort.status === 200 || antwort.status === 404) {
      element("hinweistext").textContent = fehltImArchiv;
      if (antwort.status === 200) {
        element("hinweistext").textContent = `Board „${board.titel}“ ist wieder da.`;
      }
      if (document.activeElement === element("rueckgaengig")) element("hinweistext").focus();
      element("rueckgaengig").hidden = true;
      rueckgaengig = null;
      return;
    }
    element("hinweistext").textContent = rueckholfehler;
    element("rueckgaengig").textContent = "Erneut versuchen";
  }

  function beendeSitzung() {
    verwirf();
    rueckgaengig = null;
    element("hinweis").hidden = true;
    element("hinweistext").textContent = "";
    element("rueckgaengig").removeAttribute("aria-disabled");
  }

  nachladenDomElement.addEventListener("click", () => ladeSeite(ansicht));
  element("erneut").addEventListener("click", () => ladeSeite(ansicht));
  element("rueckgaengig").addEventListener("click", macheArchivierungRueckgaengig);
  window.addEventListener("hashchange", aktualisiereHinweisSichtbarkeit);
  kanbanE.archiv = { rueckholfehler, holeBoardZurueck, istRoute, zeige, verwirf, zeigeArchiviert, zeigeGeloescht, beendeSitzung };
}());
