(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const tasten = kanbanE.tasten;
  const ort = "board-popover";
  const wahlDomElement = document.getElementById("board-wahl");
  const umschalterDomElement = document.getElementById("board-umschalter");
  const aktuellDomElement = document.getElementById("board-aktuell");
  const popoverDomElement = document.getElementById("board-popover");
  const ueberschriftDomElement = document.getElementById("board-popover-titel");
  const neuDomElement = document.getElementById("board-neu");
  const kopierknopfDomElement = document.getElementById("board-duplizieren");
  const kopierdialogDomElement = document.getElementById("board-kopie-dialog");
  const formularDomElement = document.getElementById("board-anlegen");
  const titelDomElement = document.getElementById("board-titel");
  const meldungDomElement = document.getElementById("board-fehler");
  const abbrechenDomElement = document.getElementById("board-abbrechen");
  const ansageDomElement = document.getElementById("board-ansage");
  const formular = kanbanE.anlegeformular.binde("board-", {
    istOffen: () => !popoverDomElement.hidden,
    beiErfolg: zeigeAngelegt,
    beiGeschlossenemFehler: zeigeAusgangBeiGeschlossenemPopover
  });
  let genannterSlug = null;
  let darfDuplizieren = false;
  let oeffnenderKlick = null;
  const wechsel = kanbanE.bindeBoardwechsel(ort, waehleBoard, schliessePopover);

  kanbanE.navigation.registriereZiel({ id: "umschalter", text: "Board-Umschalter", kuerzel: "b", rang: 0,
    oeffne: beimUmschalten, sichtbar: () => wahlDomElement.checkVisibility() });

  function zeige() {
    wahlDomElement.hidden = false;
  }

  function verberge() {
    kanbanE.boardDuplizieren.beendeSitzung();
    kanbanE.archiv.beendeSitzung();
    formular.verwirf();
    if (popoverDomElement.hidden) {
      zeigeBoardaktion();
    } else {
      schliessePopover(false);
    }
    wechsel.verwirf();
    ansageDomElement.textContent = "";
    nenneKeinBoard();
    wahlDomElement.hidden = true;
  }

  function beimUmschalten() {
    if (!popoverDomElement.hidden) {
      schliessePopover(true);
      return;
    }

    umschalterDomElement.setAttribute("aria-expanded", "true");
    popoverDomElement.hidden = false;
    tasten.oeffneFenster(ort);
    if (formularDomElement.hidden) {
      wechsel.oeffne();
    } else {
      titelDomElement.focus();
    }
  }

  // Für Hinweise („Zur Boardauswahl“): derselbe Weg wie der Umschalter der Kopfzeile. Der Klick, der öffnet, liegt außerhalb des
  // Umschalters und würde sonst am Dokument sofort wieder schließen.
  function oeffneAuswahl(klick) {
    oeffnenderKlick = klick;
    if (popoverDomElement.hidden) {
      beimUmschalten();
      return;
    }

    document.getElementById("board-suche").focus({ preventScroll: true });
  }

  function schliessePopover(mitFokus) {
    if (popoverDomElement.hidden) {
      return;
    }

    popoverDomElement.hidden = true;
    wechsel.schliesse();
    tasten.schliesseFenster(ort);
    popoverDomElement.style.marginBlockStart = "";
    umschalterDomElement.setAttribute("aria-expanded", "false");
    if (!formular.sendet()) {
      zeigeBoardaktion();
    }
    if (mitFokus) {
      umschalterDomElement.focus();
    }
  }

  function zeigeBoardaktion() {
    formularDomElement.hidden = true;
    ueberschriftDomElement.textContent = "Boards";
    titelDomElement.value = "";
    formular.leereFehler();
    neuDomElement.hidden = false;
    zeigeKopierknopf();
  }

  function zeigeAnlegeformular() {
    ueberschriftDomElement.textContent = "Board anlegen";
    formularDomElement.hidden = false;
    titelDomElement.focus();
    wechsel.schliesse();
    neuDomElement.hidden = true;
    zeigeKopierknopf();
    ansageDomElement.textContent = "";
  }

  function waehleBoard(slug) {
    if (!kanbanE.boardEintrag.istGueltigerSlug(slug)) {
      return;
    }

    const ziel = "#/board/" + slug;
    const istDasselbeBoard = window.location.hash === ziel && genannterSlug === slug;
    schliessePopover(istDasselbeBoard);
    if (!istDasselbeBoard) {
      kanbanE.boardsicht.oeffneAusUmschalter(ziel);
    }
  }

  function zeigeAngelegt(board, mitFokus) {
    nenneBoard(board.slug, board.titel);
    const ziel = "#/board/" + board.slug;
    if (window.location.hash === ziel) {
      // Dieselbe Adresse löst kein hashchange aus; die Sicht (etwa eine 404-Meldung) muss trotzdem neu folgen.
      window.dispatchEvent(new HashChangeEvent("hashchange"));
    } else {
      window.location.hash = ziel;
    }

    schliessePopover(mitFokus);
    ansageDomElement.textContent = "Board „" + board.titel + "“ angelegt.";
  }

  function oeffneKopie(board) {
    nenneBoard(board.slug, board.titel, board.recht);
    schliessePopover(false);
    kanbanE.boardsicht.oeffneAusUmschalter("#/board/" + board.slug, true);
  }

  function oeffneKopierdialog() {
    if (kopierknopfDomElement.hidden) return;
    kanbanE.boardDuplizieren.oeffne(genannterSlug, aktuellDomElement.textContent, kopierknopfDomElement.id);
  }

  function zeigeKopierknopf() {
    const warFokussiert = document.activeElement === kopierknopfDomElement;
    kopierknopfDomElement.hidden = !darfDuplizieren || !formularDomElement.hidden;
    if (warFokussiert && kopierknopfDomElement.hidden) umschalterDomElement.focus();
  }

  function nenneBoard(slug, titel, recht) {
    genannterSlug = slug;
    darfDuplizieren = recht === "administrator";
    zeigeKopierknopf();
    setzeAktuellenTitel(titel);
  }

  function nenneKeinBoard() {
    genannterSlug = null;
    darfDuplizieren = false;
    zeigeKopierknopf();
    setzeAktuellenTitel("Kein Board");
  }

  function setzeAktuellenTitel(titel) {
    aktuellDomElement.textContent = titel;
    umschalterDomElement.setAttribute("aria-label", "Board-Umschalter: " + titel);
  }

  // Der Nutzer hat das Popover während der Anfrage verlassen: der Ausgang erscheint dort, wo er ihn
  // erwartet, und wird angesagt; der Fokus bleibt, wo der Nutzer ihn hingesetzt hat. Ist dabei das
  // Kontomenü offen, rückt das Popover unter das Menü, damit es das fokussierte Menü nicht verdeckt.
  function zeigeAusgangBeiGeschlossenemPopover() {
    umschalterDomElement.setAttribute("aria-expanded", "true");
    popoverDomElement.hidden = false;
    tasten.oeffneFenster(ort);
    rueckeUnterOffenesKontomenue();
    ansageDomElement.textContent = meldungDomElement.textContent;
  }

  function rueckeUnterOffenesKontomenue() {
    const menueDomElement = document.getElementById("kontomenue");
    if (menueDomElement.hidden) {
      return;
    }

    const ABSTAND_IN_PIXELN = 4;
    const luecke = menueDomElement.getBoundingClientRect().bottom - popoverDomElement.getBoundingClientRect().top;
    if (luecke > 0) {
      popoverDomElement.style.marginBlockStart = (luecke + ABSTAND_IN_PIXELN) + "px";
    }
  }

  function beimDrueckenDesUmschalters(ereignis) {
    if (!popoverDomElement.hidden) {
      ereignis.preventDefault();
    }
  }

  function beimFokusVerlassen(ereignis) {
    if (kopierdialogDomElement.open) return;
    const neuesZiel = ereignis.relatedTarget;
    if (neuesZiel && !popoverDomElement.contains(neuesZiel) && !popoverDomElement.hidden) {
      schliessePopover(false);
    }
  }

  function beimKlickAusserhalb(ereignis) {
    if (ereignis.composedPath().includes(kopierdialogDomElement)) return;
    if (ereignis === oeffnenderKlick) {
      oeffnenderKlick = null;
      return;
    }

    if (!popoverDomElement.hidden && !wahlDomElement.contains(ereignis.target)) {
      schliessePopover(false);
    }
  }

  umschalterDomElement.addEventListener("pointerdown", beimDrueckenDesUmschalters);
  umschalterDomElement.addEventListener("click", beimUmschalten);
  neuDomElement.addEventListener("click", zeigeAnlegeformular);
  kopierknopfDomElement.addEventListener("click", oeffneKopierdialog);
  abbrechenDomElement.addEventListener("click", () => schliessePopover(true));
  popoverDomElement.addEventListener("focusout", beimFokusVerlassen);
  tasten.registriere({ ort: ort, kombination: "Escape", text: "Boards schließen", imEingabefeld: true,
    giltFuer: ziel => !formular.sendet() && wahlDomElement.contains(ziel), aktion: () => schliessePopover(true) });
  document.addEventListener("click", beimKlickAusserhalb);
  kanbanE.boardAnlegen = {
    zeige: zeige,
    verberge: verberge,
    oeffneAuswahl: oeffneAuswahl,
    nenneBoard: nenneBoard,
    nenneKeinBoard: nenneKeinBoard,
    titelFehler: kanbanE.anlegeformular.titelFehler,
    istGueltigesBoard: kanbanE.anlegeformular.istGueltigesBoard,
    oeffneKopie,
    genannterSlug: function () {
      return genannterSlug;
    }
  };
  kanbanE.sitzungsende.registriere("boardAnlegen", verberge);
}());
