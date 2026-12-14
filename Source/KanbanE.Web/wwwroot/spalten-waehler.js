(function () {
  "use strict";

  const kanbanE = window.kanbanE;

  function aktiveSpalteAus(scrollLeft, breite, anzahl) {
    if (breite <= 0 || anzahl <= 0) return -1;
    return Math.max(0, Math.min(anzahl - 1, Math.round(scrollLeft / breite)));
  }

  function bindeSicht(bahnenDomElement, gruppeDomElement, boardIstSchmal) {
    const vorigeDomElement = gruppeDomElement.querySelector("[data-vorige-spalte]");
    const waehlerDomElement = gruppeDomElement.querySelector("[aria-haspopup=menu]");
    const naechsteDomElement = gruppeDomElement.querySelector("[data-naechste-spalte]");
    const nameDomElement = waehlerDomElement.querySelector(".name");
    const zahlDomElement = waehlerDomElement.querySelector(".spalten-waehler-zahl");
    const positionDomElement = waehlerDomElement.querySelector(".spalten-waehler-position");
    const ansageDomElement = gruppeDomElement.querySelector("[role=status]");
    const reduzierteBewegung = window.matchMedia("(prefers-reduced-motion: reduce)");
    let zuletztAngesagteSpalte = "";
    let scrollruhe = 0;

    vorigeDomElement.addEventListener("click", () => blaettere(-1));
    naechsteDomElement.addEventListener("click", () => blaettere(1));
    waehlerDomElement.addEventListener("click", schalteMenue);
    waehlerDomElement.addEventListener("keydown", oeffneMitPfeiltaste);
    bahnenDomElement.addEventListener("scroll", beimBildlauf, { passive: true });
    bahnenDomElement.addEventListener("scrollend", meldeWechsel);
    return { zeichne, verberge, leere, meldeWechsel, zeigeAblage };

    function zeichne() {
      if (!boardIstSchmal.matches || bahnenDomElement.children.length === 0) {
        verberge();
        return;
      }

      gruppeDomElement.hidden = false;
      if (zugLaeuft()) return;
      const aktuelleSpalte = liesAktuelleSpalte();
      if (aktuelleSpalte === null) return;
      zeichneAktuelleSpalte(aktuelleSpalte);
      if (zuletztAngesagteSpalte === "") zuletztAngesagteSpalte = aktuelleSpalte.id;
    }

    function verberge() {
      window.clearTimeout(scrollruhe);
      kanbanE.menue.schliesse(false, gruppeDomElement);
      if (gruppeDomElement.contains(document.activeElement)) {
        document.getElementById("board-umschalter").focus({ preventScroll: true });
      }
      gruppeDomElement.hidden = true;
      zuletztAngesagteSpalte = "";
      ansageDomElement.textContent = "";
    }

    // Das Sitzungsende (I0255): der Wähler zeigt keinen Spaltennamen, keine Zahl und keine Beschriftung mehr.
    function leere() {
      verberge();
      nameDomElement.textContent = "";
      zahlDomElement.textContent = "";
      positionDomElement.textContent = "";
      waehlerDomElement.removeAttribute("aria-label");
      delete waehlerDomElement.dataset.spalte;
    }

    function aktuelleStelle() {
      return aktiveSpalteAus(bahnenDomElement.scrollLeft, bahnenDomElement.clientWidth, bahnenDomElement.children.length);
    }

    function liesAktuelleSpalte() {
      if (gruppeDomElement.hidden) return null;
      const index = aktuelleStelle();
      if (index < 0) return null;
      return liesSpalte(bahnenDomElement.children[index], index, bahnenDomElement.children.length);
    }

    function zeichneAktuelleSpalte({ id, name, karten, index, anzahl, beschriftung }) {
      if (waehlerDomElement.dataset.spalte !== id) kanbanE.menue.schliesse(true, gruppeDomElement);
      waehlerDomElement.dataset.spalte = id;
      nameDomElement.textContent = name;
      zahlDomElement.textContent = karten;
      positionDomElement.textContent = (index + 1) + "/" + anzahl;
      waehlerDomElement.setAttribute("aria-label", beschriftung);
      vorigeDomElement.setAttribute("aria-disabled", String(index === 0));
      naechsteDomElement.setAttribute("aria-disabled", String(index === anzahl - 1));
    }

    function zeigeAblage(spalteId) {
      if (gruppeDomElement.hidden) return;
      const bahnen = Array.from(bahnenDomElement.children);
      const index = bahnen.findIndex(bahnDomElement => Number(bahnDomElement.dataset.spalte) === spalteId);
      if (index >= 0) zeichneAktuelleSpalte(liesSpalte(bahnen[index], index, bahnen.length));
    }

    function blaettere(richtung) {
      const index = aktuelleStelle() + richtung;
      if (index < 0 || index >= bahnenDomElement.children.length) return;
      zeigeSpalte(index);
    }

    function zeigeSpalte(index) {
      let verhalten = "smooth";
      if (reduzierteBewegung.matches) verhalten = "instant";
      bahnenDomElement.scrollTo({ left: index * bahnenDomElement.clientWidth, behavior: verhalten });
    }

    function schalteMenue() {
      if (waehlerDomElement.getAttribute("aria-expanded") === "true") {
        kanbanE.menue.schliesse(true, gruppeDomElement);
        return;
      }
      oeffneMenue(false);
    }

    function oeffneMitPfeiltaste(ereignis) {
      if (ereignis.repeat && (ereignis.key === "Enter" || ereignis.key === " ")) ereignis.preventDefault();
      const letzte = ereignis.key === "ArrowUp";
      if (!letzte && ereignis.key !== "ArrowDown") return;
      ereignis.preventDefault();
      if (!ereignis.repeat) oeffneMenue(letzte);
    }

    function oeffneMenue(letzter) {
      const aktuell = aktuelleStelle();
      const anzahl = bahnenDomElement.children.length;
      const eintraege = Array.from(bahnenDomElement.children, (bahnDomElement, index) => {
        const { id, name, karten } = liesSpalte(bahnDomElement, index, anzahl);
        return { id, text: name + " · " + karten, aktuell: index === aktuell, aktion: () => zeigeSpalte(index) };
      });
      kanbanE.menue.oeffne({ anker: waehlerDomElement, name: "Spalten", eintraege, letzter });
    }

    function beimBildlauf() {
      if (gruppeDomElement.hidden) return;
      zeichne();
      // Aufeinanderfolgende programmatische Wechsel können dasselbe native Scrollende teilen.
      window.clearTimeout(scrollruhe);
      scrollruhe = window.setTimeout(meldeWechsel, 160);
    }

    function meldeWechsel() {
      if (zugLaeuft()) return;
      const spalte = liesAktuelleSpalte();
      if (spalte === null || spalte.id === zuletztAngesagteSpalte) return;
      const zielLinks = spalte.index * bahnenDomElement.clientWidth;
      if (Math.abs(bahnenDomElement.scrollLeft - zielLinks) >= 1) return;
      zuletztAngesagteSpalte = spalte.id;
      ansageDomElement.textContent = "Spalte „" + spalte.name + "“, " + spalte.stelleUndKarten;
    }

    function zugLaeuft() {
      return bahnenDomElement.classList.contains("bahnzug-laeuft");
    }
  }

  function liesSpalte(bahnDomElement, index, anzahl) {
    const id = bahnDomElement.dataset.spalte;
    const name = bahnDomElement.querySelector(".bahn-kopf .name").textContent;
    const karten = bahnDomElement.querySelector(".bahn-kopf .n").textContent;
    const stelleUndKarten = (index + 1) + " von " + anzahl + ", " + karten;
    return { id, name, karten, index, anzahl, stelleUndKarten, beschriftung: name + ", " + stelleUndKarten };
  }

  kanbanE.spaltenWaehler = { aktiveSpalteAus, bindeSicht };
}());
