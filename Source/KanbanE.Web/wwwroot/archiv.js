(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const element = id => document.getElementById("archiv-" + id);
  const rueckholfehler = "Das Zurückholen konnte nicht bestätigt werden. Das Board kann trotzdem bereits zurückgeholt worden sein.";
  const fehltImArchiv = "Das Board ist nicht mehr im Archiv.";
  let rueckgaengig = null;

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
    rueckgaengig = null;
    element("hinweis").hidden = true;
    element("hinweistext").textContent = "";
    element("rueckgaengig").removeAttribute("aria-disabled");
  }

  element("rueckgaengig").addEventListener("click", macheArchivierungRueckgaengig);
  window.addEventListener("hashchange", aktualisiereHinweisSichtbarkeit);
  kanbanE.archiv = { rueckholfehler, holeBoardZurueck, zeigeArchiviert, zeigeGeloescht, beendeSitzung };
}());
