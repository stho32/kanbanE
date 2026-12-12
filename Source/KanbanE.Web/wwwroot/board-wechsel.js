(function () {
  "use strict";

  const kanbanE = window.kanbanE;

  function bindeBoardwechsel(ort, waehleBoard, oeffneArchiv, schliessePopover) {
    const bereichDomElement = document.getElementById("board-wechsel");
    const alleDomElement = document.getElementById("board-alle");
    const sucheDomElement = document.getElementById("board-suche");
    const listentitelDomElement = document.getElementById("board-listentitel");
    const optionenDomElement = document.getElementById("board-optionen");
    const suchstatusDomElement = document.getElementById("board-suchstatus");
    const weitereDomElement = document.getElementById("board-weitere");
    const erneutDomElement = document.getElementById("board-suche-erneut");
    let laufnummer = 0;
    let wartezeit;
    let boards = [];
    let archivierte = 0;
    let seite = 1;
    let aktiveOption = 0;
    let sucheLaeuft = false;
    let vorgemerkt = leereVormerkung();

    function oeffne() {
      bereichDomElement.hidden = false;
      sucheDomElement.value = "";
      sucheDomElement.focus({ preventScroll: true });
      beginneSuche(0);
    }

    function leereVormerkung() {
      return { schritte: 0, oeffnen: false };
    }

    function schliesse() {
      bereichDomElement.hidden = true;
      sucheLaeuft = false;
      vorgemerkt = leereVormerkung();
      laufnummer += 1;
      window.clearTimeout(wartezeit);
    }

    function beginneSuche(verzoegerung) {
      const nummer = ++laufnummer;
      window.clearTimeout(wartezeit);
      boards = [];
      archivierte = 0;
      seite = 1;
      sucheLaeuft = true;
      vorgemerkt = leereVormerkung();
      zeichneOptionen("");
      suchstatusDomElement.textContent = "Boards werden geladen …";
      zeigeAktion(weitereDomElement, false);
      zeigeAktion(erneutDomElement, false);
      wartezeit = window.setTimeout(() => ladeSeite(1, nummer), verzoegerung);
    }

    function aendereSuchtext() {
      const suchpauseInMillisekunden = 150;
      beginneSuche(suchpauseInMillisekunden);
    }

    async function ladeSeite(seitennummer, nummer) {
      const suchtext = sucheDomElement.value.replace(/^\p{White_Space}+|\p{White_Space}+$/gu, "");
      const zuletzt = suchtext === "";
      sucheLaeuft = true;
      suchstatusDomElement.textContent = "Boards werden geladen …";
      optionenDomElement.setAttribute("aria-busy", "true");
      weitereDomElement.setAttribute("aria-disabled", "true");
      erneutDomElement.setAttribute("aria-disabled", "true");
      const antwort = await kanbanE.seite.frage(sammlungsadresse(suchtext, seitennummer));
      if (nummer !== laufnummer || bereichDomElement.hidden) {
        return;
      }

      optionenDomElement.setAttribute("aria-busy", "false");
      weitereDomElement.removeAttribute("aria-disabled");
      erneutDomElement.removeAttribute("aria-disabled");
      sucheLaeuft = false;
      if (antwort.status === 401) {
        kanbanE.anmeldung.zeigeAnmeldeseite();
        return;
      }

      if (antwort.status !== 200 || !Array.isArray(antwort.inhalt.boards)) {
        vorgemerkt = leereVormerkung();
        zeigeSuchfehler(seitennummer);
        return;
      }

      boards = boards.concat(antwort.inhalt.boards);
      const anzahlArchivierte = antwort.inhalt.archivierte;
      const hatArchivierte = zuletzt && Number.isSafeInteger(anzahlArchivierte) && anzahlArchivierte > 0;
      if (hatArchivierte) archivierte = anzahlArchivierte;
      seite = seitennummer;
      zeigeBoards(zuletzt, antwort.inhalt.weiter === true);
      fuehreVormerkungAus();
    }

    // Pfeile und Enter, die vor der Antwort kommen, gelten dem ersten Treffer, sobald er da ist.
    function fuehreVormerkungAus() {
      const gemerkt = vorgemerkt;
      vorgemerkt = leereVormerkung();
      if (gemerkt.schritte > 0 && gemerkt.schritte >= optionenDomElement.children.length) {
        alleDomElement.focus();
        if (gemerkt.oeffnen) alleDomElement.click();
        return;
      }
      if (optionenDomElement.children.length === 0 || (gemerkt.schritte === 0 && !gemerkt.oeffnen)) {
        return;
      }

      aktiviereOption(Math.min(gemerkt.schritte, optionenDomElement.children.length - 1));
      if (gemerkt.oeffnen) {
        waehleAktiveOption();
      }
    }

    function sammlungsadresse(suchtext, seitennummer) {
      const abfrage = new URLSearchParams();
      if (suchtext === "") {
        abfrage.set("sortierung", "zuletzt");
        abfrage.set("proSeite", "10");
      } else {
        abfrage.set("q", suchtext);
        abfrage.set("proSeite", "20");
        abfrage.set("seite", String(seitennummer));
      }

      return "/api/boards?" + abfrage;
    }

    function zeigeSuchfehler(seitennummer) {
      suchstatusDomElement.textContent = "Suche fehlgeschlagen";
      erneutDomElement.dataset.seite = String(seitennummer);
      zeigeAktion(weitereDomElement, false);
      zeigeAktion(erneutDomElement, true);
    }

    function zeigeBoards(zuletzt, hatWeitere) {
      let listentitel = "Suchtreffer";
      if (zuletzt) {
        listentitel = "Zuletzt benutzt";
      }

      zeichneOptionen(listentitel);
      suchstatusDomElement.textContent = beschreibeSuchausgang(zuletzt, boards.length, hatWeitere);
      zeigeAktion(weitereDomElement, !zuletzt && hatWeitere);
      zeigeAktion(erneutDomElement, false);
    }

    function beschreibeSuchausgang(zuletzt, anzahl, hatWeitere) {
      if (zuletzt && anzahl === 0) {
        return "Noch kein Board benutzt. Suche nach einem Namen.";
      }
      if (zuletzt && hatWeitere) {
        return "Weitere über die Suche";
      }
      if (zuletzt) {
        return "";
      }
      if (anzahl === 0) {
        return "Keine Treffer";
      }

      return anzahl + " Treffer angezeigt";
    }

    function zeichneOptionen(listentitel) {
      const mitAdressen = kanbanE.boardEintrag.markiereGleichnamige(boards);
      const optionen = boards.map((board, index) => bildeBoardoption(board, index, mitAdressen[index]));
      if (archivierte > 0) {
        optionen.push(bildeOption(`Archivierte Boards (${archivierte})`, optionen.length, oeffneArchiv));
        optionen.at(-1).className = "board-archiv-option";
      }
      const hatOptionen = optionen.length > 0;
      optionenDomElement.replaceChildren(...optionen);
      optionenDomElement.hidden = !hatOptionen;
      listentitelDomElement.hidden = !hatOptionen;
      listentitelDomElement.textContent = listentitel;
      sucheDomElement.setAttribute("aria-expanded", String(hatOptionen));
      sucheDomElement.removeAttribute("aria-activedescendant");
      optionenDomElement.scrollTop = 0;
      if (hatOptionen) {
        aktiviereOption(0);
      }
    }

    function bildeBoardoption(board, index, mitAdresse) {
      const inhaltDomElement = kanbanE.boardEintrag.baue(board, { mitAdresse });
      if (inhaltDomElement.querySelector(".board-adresse")) {
        const kommaDomElement = document.createElement("span");
        kommaDomElement.className = "board-adresse-komma";
        kommaDomElement.textContent = ",";
        inhaltDomElement.firstElementChild.after(kommaDomElement);
      }
      return bildeOption(inhaltDomElement, index, () => waehleBoard(board.slug));
    }

    function bildeOption(inhalt, index, waehle) {
      const optionDomElement = document.createElement("li");
      optionDomElement.id = "board-option-" + index;
      optionDomElement.setAttribute("role", "option");
      optionDomElement.setAttribute("aria-selected", "false");
      optionDomElement.append(inhalt);
      optionDomElement.addEventListener("mousedown", ereignis => ereignis.preventDefault());
      optionDomElement.addEventListener("click", waehle);
      return optionDomElement;
    }

    function aktiviereOption(index) {
      const vorherigeDomElement = optionenDomElement.children[aktiveOption];
      const aktuelleDomElement = optionenDomElement.children[index];
      aktiveOption = index;
      vorherigeDomElement?.setAttribute("aria-selected", "false");
      aktuelleDomElement.setAttribute("aria-selected", "true");
      sucheDomElement.setAttribute("aria-activedescendant", aktuelleDomElement.id);
      scrolleOptionInDieListe(aktuelleDomElement);
    }

    function scrolleOptionInDieListe(optionDomElement) {
      if (archivierte > 0) {
        optionDomElement.scrollIntoView({ block: "nearest" });
        return;
      }
      const listeRect = optionenDomElement.getBoundingClientRect();
      const optionRect = optionDomElement.getBoundingClientRect();
      const sichtOben = listeRect.top + optionenDomElement.clientTop;
      const sichtUnten = sichtOben + optionenDomElement.clientHeight;
      if (optionRect.top < sichtOben) {
        optionenDomElement.scrollTop -= Math.ceil(sichtOben - optionRect.top);
        return;
      }

      if (optionRect.bottom > sichtUnten) {
        optionenDomElement.scrollTop += Math.ceil(optionRect.bottom - sichtUnten);
      }
    }

    function bewegeAktiveOption(richtung) {
      if (!sucheLaeuft && richtung > 0 && aktiveOption + 1 >= optionenDomElement.children.length) {
        alleDomElement.focus();
        return;
      }
      if (optionenDomElement.children.length === 0) {
        vorgemerkt.schritte = Math.max(0, vorgemerkt.schritte + richtung);
        return;
      }

      const naechste = aktiveOption + richtung;
      if (naechste >= 0 && naechste < optionenDomElement.children.length) {
        aktiviereOption(naechste);
      }
    }

    function zeigeAktion(aktionDomElement, sichtbar) {
      if (!sichtbar && document.activeElement === aktionDomElement) {
        sucheDomElement.focus({ preventScroll: true });
      }

      aktionDomElement.hidden = !sichtbar;
    }

    function ladeMitAktion(aktionDomElement, seitennummer) {
      if (aktionDomElement.getAttribute("aria-disabled") !== "true") {
        ladeSeite(seitennummer, ++laufnummer);
      }
    }

    function oeffneAktiveOption() {
      if (optionenDomElement.children.length === 0) {
        vorgemerkt.oeffnen = true;
        return;
      }

      waehleAktiveOption();
    }

    function waehleAktiveOption() {
      if (aktiveOption === boards.length && archivierte > 0) {
        oeffneArchiv();
        return;
      }
      waehleBoard(boards[aktiveOption].slug);
    }

    const giltFuer = ziel => ziel === sucheDomElement && !bereichDomElement.hidden;
    const tasten = kanbanE.tasten;
    tasten.registriere({ ort, kombination: "ArrowDown", text: "Nächstes Board", giltFuer, imEingabefeld: true,
      aktion: () => bewegeAktiveOption(1) });
    tasten.registriere({ ort, kombination: "ArrowUp", text: "Voriges Board", giltFuer, imEingabefeld: true,
      aktion: () => bewegeAktiveOption(-1) });
    tasten.registriere({ ort, kombination: "Enter", text: "Board öffnen", giltFuer, imEingabefeld: true,
      aktion: oeffneAktiveOption });
    alleDomElement.addEventListener("click", () => schliessePopover(location.hash === "#/boards"));
    alleDomElement.addEventListener("keydown", ereignis => {
      if (ereignis.key !== "ArrowUp") return;
      ereignis.preventDefault();
      sucheDomElement.focus();
      if (optionenDomElement.children.length) aktiviereOption(optionenDomElement.children.length - 1);
    });
    sucheDomElement.addEventListener("input", aendereSuchtext);
    weitereDomElement.addEventListener("click", () => ladeMitAktion(weitereDomElement, seite + 1));
    erneutDomElement.addEventListener("click", () => ladeMitAktion(erneutDomElement, Number(erneutDomElement.dataset.seite)));
    return { oeffne, schliesse };
  }

  kanbanE.bindeBoardwechsel = bindeBoardwechsel;
}());
