(function () {
  "use strict";

  const kanbanE = window.kanbanE;

  function binde(bahnenDomElement, beimGreifen, beimZiehen, beimLoslassen, beimAbbruch) {
    let geste = null;

    bahnenDomElement.addEventListener("pointerdown", fasseAn);
    window.addEventListener("pointermove", verschiebeZeiger);
    window.addEventListener("pointerup", lasseLos);
    bahnenDomElement.addEventListener("lostpointercapture", zeigerVerloren);
    window.addEventListener("pointercancel", zeigerVerloren);
    window.addEventListener("blur", brichAb);
    bahnenDomElement.addEventListener("touchmove", function (ereignis) {
      if (geste?.zieht && geste.istTouch && ereignis.cancelable) {
        ereignis.preventDefault();
      }
    }, { passive: false });
    bahnenDomElement.addEventListener("contextmenu", function (ereignis) {
      if (geste?.istTouch) {
        ereignis.preventDefault();
      }
    });
    kanbanE.tasten.registriere({ ort: "board", kombination: "Escape", text: "Bewegen abbrechen",
      giltFuer: () => geste !== null, aktion: brichAb });
    return brichAb;

    function fasseAn(ereignis) {
      const karteDomElement = ereignis.target.closest(".ka[data-aufgabe]");
      if (geste !== null || !ereignis.isPrimary || ereignis.button !== 0 || karteDomElement === null) {
        return;
      }

      const punkt = zeigerpunkt(ereignis);
      const istTouch = ereignis.pointerType === "touch";
      geste = { karteDomElement, id: ereignis.pointerId, anfang: punkt, punkt, istTouch, zieht: false, frist: null };
      if (istTouch) {
        const haltezeitInMillisekunden = 350;
        geste.frist = window.setTimeout(beginneZug, haltezeitInMillisekunden);
      }
    }

    function verschiebeZeiger(ereignis) {
      if (geste?.id !== ereignis.pointerId) {
        return;
      }

      geste.punkt = zeigerpunkt(ereignis);
      if (geste.zieht) {
        beimZiehen(geste.punkt);
        return;
      }

      const abstandInPixeln = Math.hypot(geste.punkt.x - geste.anfang.x, geste.punkt.y - geste.anfang.y);
      const wischschwelleInPixeln = 8;
      const ziehschwelleInPixeln = 5;
      if (geste.istTouch) {
        if (abstandInPixeln >= wischschwelleInPixeln) {
          beendeGeste();
        }
      } else if (abstandInPixeln >= ziehschwelleInPixeln) {
        beginneZug();
      }
    }

    function beginneZug() {
      if (!geste.karteDomElement.isConnected) {
        beendeGeste();
        return;
      }

      bahnenDomElement.setPointerCapture(geste.id);
      geste.zieht = true;
      beimGreifen(geste.karteDomElement, geste.anfang);
      beimZiehen(geste.punkt);
    }

    function lasseLos(ereignis) {
      if (geste?.id !== ereignis.pointerId) {
        return;
      }

      if (beendeGeste()) {
        beimLoslassen(zeigerpunkt(ereignis));
      }
    }

    function zeigerVerloren(ereignis) {
      if (geste?.id === ereignis.pointerId && ereignis.type !== "lostpointercapture") {
        brichAb();
      }

      if (geste?.id === ereignis.pointerId && ereignis.target === bahnenDomElement) {
        brichAb();
      }
    }

    function brichAb() {
      if (geste !== null && beendeGeste()) {
        beimAbbruch();
      }
    }

    function beendeGeste() {
      const beendet = geste;
      geste = null;
      window.clearTimeout(beendet.frist);
      if (bahnenDomElement.hasPointerCapture(beendet.id)) {
        bahnenDomElement.releasePointerCapture(beendet.id);
      }

      return beendet.zieht;
    }
  }

  function zeigerpunkt(ereignis) {
    return { x: ereignis.clientX, y: ereignis.clientY };
  }

  kanbanE.karteZiehen = { binde };
}());
