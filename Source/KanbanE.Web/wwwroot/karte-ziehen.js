(function () {
  "use strict";

  const kanbanE = window.kanbanE;

  function bindeSicht(bahnenDomElement, bereichDomElement, ansageDomElement, bewegeKarte) {
    let zug = null;
    const markeDomElement = document.createElement("div");
    markeDomElement.className = "zieh-einfuegemarke";
    markeDomElement.setAttribute("aria-hidden", "true");
    return binde(bahnenDomElement, greife, ziehe, lasseFallen, brichAb);

    function greife(karteDomElement, anfang) {
      const karteRect = karteDomElement.getBoundingClientRect();
      const kopieDomElement = karteDomElement.cloneNode(true);
      kopieDomElement.classList.add("zieh-karte");
      kopieDomElement.setAttribute("aria-hidden", "true");
      kopieDomElement.removeAttribute("data-aufgabe");
      kopieDomElement.style.width = karteRect.width + "px";
      kopieDomElement.style.transform = "translate(" + karteRect.left + "px, " + karteRect.top + "px)";
      bereichDomElement.append(kopieDomElement);
      karteDomElement.classList.add("ka-gezogen");
      karteDomElement.closest(".karten").focus({ preventScroll: true });
      const titel = karteDomElement.querySelector(".titel").textContent;
      const randzone = Number.parseFloat(getComputedStyle(bahnenDomElement).getPropertyValue("--kd-ziel"));
      zug = { karteDomElement, kopieDomElement, versatzX: anfang.x - karteRect.left, versatzY: anfang.y - karteRect.top,
        punkt: anfang, stelle: null, bild: null, letztesBild: null, randzone };
      ansageDomElement.textContent = "Gegriffen: „" + titel + "“. Der Platz bleibt frei.";
      zug.bild = window.requestAnimationFrame(scrolleAmRand);
    }

    function ziehe(punkt) {
      zug.punkt = punkt;
      const x = punkt.x - zug.versatzX;
      const y = punkt.y - zug.versatzY;
      zug.kopieDomElement.style.transform = "translate(" + x + "px, " + y + "px)";
      zeichneMarke(punkt);
    }

    function zeichneMarke(punkt) {
      const vorher = zug.stelle;
      zug.stelle = liesEinfuegestelle(bahnenDomElement, zug.karteDomElement, punkt);
      markeDomElement.remove();
      if (zug.stelle === null) {
        return;
      }

      const { listeDomElement, oben, index } = zug.stelle;
      markeDomElement.style.top = (oben + listeDomElement.scrollTop) + "px";
      listeDomElement.append(markeDomElement);
      if (vorher?.listeDomElement !== listeDomElement || vorher?.index !== index) {
        const name = listeDomElement.closest(".bahn").querySelector(".name").textContent;
        sageEinfuegestelle(index, name);
      }
    }

    function sageEinfuegestelle(index, spalte) {
      if (index === 0) {
        ansageDomElement.textContent = "Einfügestelle: oben in „" + spalte + "“.";
        return;
      }

      ansageDomElement.textContent = "Einfügestelle: Platz " + (index + 1) + " in „" + spalte + "“.";
    }

    function scrolleAmRand(zeit) {
      const punkt = zug.punkt;
      const bahnenRect = bahnenDomElement.getBoundingClientRect();
      const letztesBild = zug.letztesBild || zeit;
      const abstand = Math.min(32, zeit - letztesBild);
      zug.letztesBild = zeit;
      const pixelJeMillisekunde = 0.55;
      const schritt = abstand * pixelJeMillisekunde;
      const horizontal = randrichtung(punkt.x, bahnenRect.left, bahnenRect.right, zug.randzone);
      const imBereich = punkt.y >= bahnenRect.top && punkt.y <= bahnenRect.bottom;
      const vorherLinks = bahnenDomElement.scrollLeft;
      if (imBereich && horizontal !== 0) {
        bahnenDomElement.scrollLeft += horizontal * schritt;
      }

      const spalteGescrollt = scrolleSpalteAmRand(punkt, zug.randzone, schritt);
      if (spalteGescrollt || bahnenDomElement.scrollLeft !== vorherLinks) {
        zeichneMarke(punkt);
      }

      zug.bild = window.requestAnimationFrame(scrolleAmRand);
    }

    function scrolleSpalteAmRand(punkt, randzone, schritt) {
      const listeDomElement = listeAmPunkt(bahnenDomElement, punkt);
      if (listeDomElement === null) {
        return false;
      }

      const listeRect = listeDomElement.getBoundingClientRect();
      const richtung = randrichtung(punkt.y, listeRect.top, listeRect.bottom, randzone);
      const vorherOben = listeDomElement.scrollTop;
      listeDomElement.scrollTop += richtung * schritt;
      return listeDomElement.scrollTop !== vorherOben;
    }

    function lasseFallen(punkt) {
      const stelle = liesEinfuegestelle(bahnenDomElement, zug.karteDomElement, punkt);
      if (stelle === null) {
        brichAb();
        return;
      }

      const aufgabe = zug.karteDomElement.dataset.aufgabe;
      const spalte = Number(stelle.listeDomElement.closest(".bahn").dataset.spalte);
      raeumeZugAuf();
      bewegeKarte(aufgabe, spalte, stelle.index);
    }

    function brichAb() {
      raeumeZugAuf();
      ansageDomElement.textContent = "Bewegen abgebrochen.";
    }

    function raeumeZugAuf() {
      window.cancelAnimationFrame(zug.bild);
      zug.karteDomElement.classList.remove("ka-gezogen");
      zug.kopieDomElement.remove();
      markeDomElement.remove();
      zug = null;
    }
  }

  function liesEinfuegestelle(bahnenDomElement, karteDomElement, punkt) {
    const listeDomElement = listeAmPunkt(bahnenDomElement, punkt);
    if (listeDomElement === null) {
      return null;
    }

    const karten = Array.from(listeDomElement.querySelectorAll(".ka")).filter(karte => karte !== karteDomElement);
    const kartenRechtecke = karten.map(karte => karte.getBoundingClientRect());
    const index = einfuegeindex(punkt.y, kartenRechtecke);
    const listeRect = listeDomElement.getBoundingClientRect();
    const vorher = kartenRechtecke[index - 1];
    const nachher = kartenRechtecke[index];
    const oben = positionDerMarke(listeRect, vorher, nachher) - listeRect.top;
    return { listeDomElement, oben, index };
  }

  function einfuegeindex(y, rechtecke) {
    const davor = rechtecke.findIndex(rect => y < (rect.top + rect.bottom) / 2);
    if (davor === -1) {
      return rechtecke.length;
    }

    return davor;
  }

  function positionDerMarke(listeRect, vorher, nachher) {
    if (vorher && nachher) {
      return (vorher.bottom + nachher.top) / 2;
    }

    return vorher?.bottom || nachher?.top || listeRect.top + 2;
  }

  function listeAmPunkt(bahnenDomElement, punkt) {
    const bahnDomElement = document.elementFromPoint(punkt.x, punkt.y)?.closest(".bahn");
    if (!bahnDomElement || !bahnenDomElement.contains(bahnDomElement)) {
      return null;
    }

    return bahnDomElement.querySelector(".karten");
  }

  function randrichtung(wert, anfang, ende, randzone) {
    if (wert >= anfang - 1 && wert < anfang + randzone) {
      return -1;
    }

    if (wert <= ende + 1 && wert > ende - randzone) {
      return 1;
    }

    return 0;
  }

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
      if (!geste.istTouch) {
        beimZiehen(geste.punkt);
      }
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
      const istUnserZeiger = geste?.id === ereignis.pointerId;
      const istAbbruch = ereignis.type === "pointercancel" || ereignis.target === bahnenDomElement;
      if (istUnserZeiger && istAbbruch) {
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

  kanbanE.karteZiehen = { bindeSicht };
}());
