(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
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
  const absendenDomElement = document.getElementById("board-absenden");
  const abbrechenDomElement = document.getElementById("board-abbrechen");
  const ansageDomElement = document.getElementById("board-ansage");
  let anfrageLaeuft = false;
  let laufendeKennung = 0;
  let genannterSlug = null;
  let darfDuplizieren = false;
  let oeffnenderKlick = null;
  const wechsel = kanbanE.bindeBoardwechsel(ort, waehleBoard, oeffneArchiv, schliessePopover);

  function zeige() {
    wahlDomElement.hidden = false;
  }

  function verberge() {
    kanbanE.boardDuplizieren.beendeSitzung();
    kanbanE.archiv.beendeSitzung();
    laufendeKennung += 1;
    zeigeLaufendeAnfrage(false);
    if (popoverDomElement.hidden) {
      zeigeBoardaktion();
    } else {
      schliessePopover(false);
    }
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
    if (!anfrageLaeuft) {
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
    leereFehler();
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

  async function beimAbsenden(ereignis) {
    ereignis.preventDefault();
    if (anfrageLaeuft || popoverDomElement.hidden) {
      return;
    }

    laufendeKennung += 1;
    const kennung = laufendeKennung;
    const titel = titelDomElement.value;
    leereFehler();
    zeigeLaufendeAnfrage(true);
    const antwort = await fordereBoardAn(titel);
    if (kennung !== laufendeKennung) {
      return;
    }

    zeigeLaufendeAnfrage(false);
    zeigeAnlegeausgang(antwort);
  }

  function fordereBoardAn(titel) {
    const FRIST_IN_MILLISEKUNDEN = 15000;
    return seite.frage("/api/boards", {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ titel: titel })
    }, FRIST_IN_MILLISEKUNDEN);
  }

  function zeigeLaufendeAnfrage(laeuft) {
    anfrageLaeuft = laeuft;
    kanbanE.maskenbausteine.sperreBeimSenden(formularDomElement, laeuft, true);
    if (laeuft) {
      absendenDomElement.textContent = "Wird angelegt …";
      ansageDomElement.textContent = "Board wird angelegt …";
    } else {
      absendenDomElement.textContent = "Anlegen";
      ansageDomElement.textContent = "";
    }
  }

  function zeigeAnlegeausgang(antwort) {
    const { status, inhalt } = antwort;
    const popoverWarOffen = !popoverDomElement.hidden;
    if (status === 201 && istGueltigesBoard(inhalt)) {
      zeigeAngelegt(inhalt, popoverWarOffen);
      return;
    }

    if (status === 401 && inhalt.fehler === "anmeldung.erforderlich") {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const meldung = beurteileFehler(status, inhalt);
    zeigeFehler(meldung, popoverWarOffen);
  }

  function istGueltigesBoard(board) {
    return istGueltigerSlug(board.slug) && typeof board.titel === "string" && board.titel.length > 0;
  }

  function istGueltigerSlug(slug) {
    return typeof slug === "string" && /^[a-z0-9](?:[a-z0-9-]{0,38}[a-z0-9])?$/.test(slug);
  }

  function oeffneArchiv() {
    const istSchonOffen = window.location.hash === "#/archiv";
    schliessePopover(istSchonOffen);
    if (!istSchonOffen) window.location.hash = "#/archiv";
  }

  function waehleBoard(slug) {
    if (!istGueltigerSlug(slug)) {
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

  function beurteileFehler(status, inhalt) {
    const adresseVergeben = status === 409 && inhalt.fehler === "board.adresse-vergeben" && istGueltigerSlug(inhalt.slug);
    if (adresseVergeben) {
      return { text: "Es gibt schon ein Board unter der Adresse ", slug: inhalt.slug, amFeld: true };
    }

    if (status === 400) {
      return titelFehler(inhalt.fehler);
    }

    if ([403, 409, 413, 415].includes(status)) {
      return bestaetigterFehlschlag();
    }

    return {
      text: "Das Anlegen konnte nicht bestätigt werden. Das Board kann trotzdem angelegt worden sein.",
      amFeld: false,
      neutral: true
    };
  }

  function titelFehler(grund) {
    switch (grund) {
      case "board.titel-leer":
        return { text: "Bitte einen Titel eingeben.", amFeld: true };
      case "board.titel-zu-lang":
        return { text: "Der Titel ist zu lang — höchstens 100 Zeichen.", amFeld: true };
      case "board.titel-ohne-adresse":
        return { text: "Aus diesem Titel entsteht keine Adresse — er braucht mindestens einen der Buchstaben a–z, ä, ö, ü, ß oder eine Ziffer.", amFeld: true };
      case "board.titel-ungueltig":
        return { text: "Gib einen Titel mit 1 bis 100 Zeichen ohne Steuerzeichen ein.", amFeld: true };
      default:
        return bestaetigterFehlschlag();
    }
  }

  function bestaetigterFehlschlag() {
    return { text: "Das Anlegen hat nicht geklappt. Bitte erneut versuchen.", amFeld: false };
  }

  function zeigeFehler(meldung, popoverWarOffen) {
    meldungDomElement.hidden = false;
    meldungDomElement.classList.toggle("neutral", meldung.neutral === true);
    meldungDomElement.textContent = meldung.text;
    if (meldung.slug) {
      const slugDomElement = document.createElement("span");
      slugDomElement.className = "mono";
      slugDomElement.textContent = meldung.slug;
      meldungDomElement.append(slugDomElement, ".");
    }

    if (meldung.amFeld) {
      titelDomElement.setAttribute("aria-invalid", "true");
      titelDomElement.setAttribute("aria-describedby", "board-titel-hilfe board-fehler");
    }

    if (!popoverWarOffen) {
      zeigeAusgangBeiGeschlossenemPopover();
      return;
    }

    (meldung.amFeld ? titelDomElement : meldungDomElement).focus();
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

  function leereFehler() {
    meldungDomElement.hidden = true;
    meldungDomElement.classList.remove("neutral");
    meldungDomElement.textContent = "";
    titelDomElement.removeAttribute("aria-invalid");
    titelDomElement.setAttribute("aria-describedby", "board-titel-hilfe");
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
  formularDomElement.addEventListener("submit", beimAbsenden);
  abbrechenDomElement.addEventListener("click", () => schliessePopover(true));
  titelDomElement.addEventListener("input", leereFehler);
  popoverDomElement.addEventListener("focusout", beimFokusVerlassen);
  tasten.registriere({ ort: ort, kombination: "Escape", text: "Boards schließen", imEingabefeld: true,
    giltFuer: ziel => !anfrageLaeuft && wahlDomElement.contains(ziel), aktion: () => schliessePopover(true) });
  document.addEventListener("click", beimKlickAusserhalb);
  kanbanE.boardAnlegen = {
    zeige: zeige,
    verberge: verberge,
    oeffneAuswahl: oeffneAuswahl,
    nenneBoard: nenneBoard,
    nenneKeinBoard: nenneKeinBoard,
    titelFehler: titelFehler,
    istGueltigesBoard,
    oeffneKopie,
    genannterSlug: function () {
      return genannterSlug;
    }
  };
}());
