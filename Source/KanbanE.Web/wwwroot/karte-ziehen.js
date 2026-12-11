(function () {
  "use strict";

  const kanbanE = window.kanbanE;

  function bindeSicht(bahnenDomElement, bereichDomElement, ansageDomElement, bewegeKarte, beimZugende, zeigeAblage) {
    let zug = null;
    const zugklasse = "bahnzug-laeuft";
    const markeDomElement = document.createElement("div");
    markeDomElement.className = "zieh-einfuegemarke";
    markeDomElement.setAttribute("aria-hidden", "true");
    const brichGesteAb = binde(bahnenDomElement, findeKarte, greife, ziehe, lasseFallen, brichAb);
    return { brichAb: brichGesteAb, nachNeuzeichnen, haeltZug: () => zug !== null };

    function greife(karteDomElement, anfang) {
      bahnenDomElement.classList.add(zugklasse);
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
      zug = { aufgabe: karteDomElement.dataset.aufgabe, karteDomElement, kopieDomElement, versatzX: anfang.x - karteRect.left, versatzY: anfang.y - karteRect.top,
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

      const { listeDomElement, oben, index, spalte } = zug.stelle;
      markeDomElement.style.top = (oben + listeDomElement.scrollTop) + "px";
      listeDomElement.append(markeDomElement);
      if (vorher?.spalte !== spalte || vorher?.index !== index) {
        const name = listeDomElement.closest(".bahn").querySelector(".name").textContent;
        zeigeAblage(spalte);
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
      if (stelle === null || istAlteStelleAufDemHandy(stelle, zug.karteDomElement)) {
        brichAb();
        return;
      }

      const aufgabe = zug.aufgabe;
      const spalte = stelle.spalte;
      raeumeZugAuf(stelle.listeDomElement.closest(".bahn"));
      bewegeKarte(aufgabe, spalte, stelle.index);
    }

    function brichAb() {
      raeumeZugAuf(zug.karteDomElement.closest(".bahn"));
      ansageDomElement.textContent = "Bewegen abgebrochen.";
    }

    // Die Sicht ersetzt Bahnen, während jemand zieht (Antwort auf einen früheren Zug, Nachlesen): Die Geste bleibt, nur ihre Bezüge
    // auf die Karte und die Liste werden neu gesetzt. Ist die gegriffene Karte nicht mehr da, endet der Zug wie ein Abbruch.
    function nachNeuzeichnen() {
      if (zug === null) {
        return;
      }

      const karteDomElement = findeKarte(bahnenDomElement, zug.aufgabe);
      if (karteDomElement === null) {
        brichGesteAb();
        return;
      }

      zug.karteDomElement = karteDomElement;
      karteDomElement.classList.add("ka-gezogen");
      zeichneMarke(zug.punkt);
    }

    function raeumeZugAuf(zielbahnDomElement) {
      window.cancelAnimationFrame(zug.bild);
      zug.karteDomElement.classList.remove("ka-gezogen");
      zug.kopieDomElement.remove();
      markeDomElement.remove();
      rasteNachZugEin(zielbahnDomElement);
      zug = null;
      beimZugende();
    }

    function rasteNachZugEin(bahnDomElement) {
      if (istEinrastendeBahn(bahnDomElement)) bahnenDomElement.scrollLeft = bahnDomElement.offsetLeft;
      bahnenDomElement.classList.remove(zugklasse);
    }
  }

  function istAlteStelleAufDemHandy(stelle, karteDomElement) {
    const listeDomElement = stelle.listeDomElement;
    if (karteDomElement.parentElement !== listeDomElement) return false;
    if (!istEinrastendeBahn(listeDomElement.closest(".bahn"))) return false;
    const karten = Array.from(listeDomElement.querySelectorAll(".ka"));
    return karten.indexOf(karteDomElement) === stelle.index;
  }

  function istEinrastendeBahn(bahnDomElement) {
    return bahnDomElement !== null && getComputedStyle(bahnDomElement).scrollSnapAlign === "start";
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
    const spalte = Number(listeDomElement.closest(".bahn").dataset.spalte);
    return { listeDomElement, oben, index, spalte };
  }

  function findeKarte(bahnenDomElement, aufgabe) {
    const karten = bahnenDomElement.querySelectorAll(".ka[data-aufgabe]");
    return Array.from(karten).find(karte => karte.dataset.aufgabe === aufgabe) ?? null;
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

  function binde(bahnenDomElement, findeKarteImBild, beimGreifen, beimZiehen, beimLoslassen, beimAbbruch) {
    let geste = null;

    bahnenDomElement.addEventListener("pointerdown", fasseAn);
    window.addEventListener("pointermove", verschiebeZeiger);
    window.addEventListener("pointerup", lasseLos);
    bahnenDomElement.addEventListener("lostpointercapture", zeigerVerloren);
    window.addEventListener("pointercancel", zeigerVerloren);
    window.addEventListener("blur", brichAb);
    document.addEventListener("visibilitychange", function () {
      if (document.visibilityState === "hidden") {
        brichAb();
      }
    });
    bahnenDomElement.addEventListener("touchmove", verhindereScrollen, { passive: false });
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
      geste = { aufgabe: karteDomElement.dataset.aufgabe, id: ereignis.pointerId, anfang: punkt, punkt, istTouch, zieht: false, frist: null,
        beruehrtesElement: null };
      if (istTouch) {
        // Ersetzt die Sicht die berührte Karte, solange der Finger liegt, gehen die Touch-Ereignisse weiter an das alte, ausgehängte
        // Element und erreichen die Bahnen nicht mehr: dort am Element selbst das Scrollen verhindern.
        geste.beruehrtesElement = ereignis.target;
        ereignis.target.addEventListener("touchmove", verhindereScrollen, { passive: false });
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

    function verhindereScrollen(ereignis) {
      if (geste?.zieht && geste.istTouch && ereignis.cancelable) {
        ereignis.preventDefault();
      }
    }

    // Die Karte wird erst jetzt gesucht: Eine Antwort oder ein Nachlesen kann ihre Bahn seit dem Berühren ersetzt haben.
    function beginneZug() {
      const karteDomElement = findeKarteImBild(bahnenDomElement, geste.aufgabe);
      if (karteDomElement === null) {
        beendeGeste();
        return;
      }

      bahnenDomElement.setPointerCapture(geste.id);
      geste.zieht = true;
      beimGreifen(karteDomElement, geste.anfang);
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
      beendet.beruehrtesElement?.removeEventListener("touchmove", verhindereScrollen);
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
