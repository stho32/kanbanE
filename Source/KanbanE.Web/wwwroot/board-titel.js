(function () {
  "use strict";

  const kanbanE = window.kanbanE;

  function lies(slug) {
    return kanbanE.seite.frage("/api/boards/" + encodeURIComponent(slug) + "?kartenProSpalte=0", { cache: "no-store" });
  }

  function nachlesen(slug, sichtGilt, uebernimm) {
    let laeuft = false;
    let angefordert = 0;
    return async function leseNach() {
      angefordert += 1;
      if (laeuft || !sichtGilt()) return;

      laeuft = true;
      try {
        let kennung;
        do {
          kennung = angefordert;
          const antwort = await lies(slug);
          if (sichtGilt() && kennung === angefordert) uebernimm(antwort);
        } while (sichtGilt() && kennung !== angefordert);
      } finally {
        laeuft = false;
      }
    };
  }

  function istBoardstand(antwort, slug) {
    return antwort.status === 200 && antwort.inhalt.slug === slug && typeof antwort.inhalt.titel === "string";
  }

  // Die Einrichtungsseiten zeigen ihre Navigation erst nach bestätigtem Verwaltungsrecht: nach dem Neuladen kennt nur diese Stelle es.
  function zeigeEinrichtenNavigation(behaelterDomElement, slug, aktiveSeite) {
    kanbanE.navigation.setzeBoard({ slug, recht: "administrator" });
    const vorlageDomElement = document.getElementById("board-einrichten-navigation");
    const navigationDomElement = vorlageDomElement.content.cloneNode(true);
    for (const linkDomElement of navigationDomElement.querySelectorAll("[data-einrichten]")) {
      const ziel = linkDomElement.dataset.einrichten;
      if (ziel === aktiveSeite) {
        const aktuellDomElement = document.createElement("span");
        aktuellDomElement.setAttribute("aria-current", "page");
        aktuellDomElement.textContent = linkDomElement.textContent;
        linkDomElement.replaceWith(aktuellDomElement);
      } else {
        linkDomElement.href = "#/board/" + encodeURIComponent(slug) + "/" + ziel;
      }
    }

    behaelterDomElement.replaceChildren(navigationDomElement);
    behaelterDomElement.hidden = false;
  }

  kanbanE.boardTitel = { lies, nachlesen, istBoardstand, zeigeEinrichtenNavigation };
}());
