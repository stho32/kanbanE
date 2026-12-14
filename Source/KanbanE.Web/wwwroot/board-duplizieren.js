(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const bausteine = kanbanE.maskenbausteine;
  const element = id => document.getElementById("board-kopie-" + id);
  const dialogDomElement = element("dialog");
  const formularDomElement = element("formular");
  const titelDomElement = element("titel");
  const meldungDomElement = element("fehler");
  let entwurf = null;
  let sendung = null;

  function oeffne(slug, titel, ausloeserId, beiKopie, beiFehler) {
    if (sendung || dialogDomElement.open) return;

    if (entwurf?.slug !== slug || !entwurf.meldung) {
      entwurf = { slug, wert: kopiertitel(titel), meldung: null };
    }
    entwurf.hash = window.location.hash;
    entwurf.ausloeserId = ausloeserId;
    entwurf.beiKopie = beiKopie;
    entwurf.beiFehler = beiFehler;
    formularDomElement.hidden = false;
    element("ergebnis").hidden = true;
    element("geschlossen-fehler").textContent = "";
    element("vorlage").textContent = titel;
    titelDomElement.value = entwurf.wert;
    zeichneMeldung(entwurf.meldung);
    bausteine.oeffneDialog(dialogDomElement, titelDomElement);
    titelDomElement.select();
  }

  function kopiertitel(titel) {
    const zusatz = " (Kopie)";
    const TITELGRENZE = 100;
    return Array.from(titel).slice(0, TITELGRENZE - zusatz.length).join("") + zusatz;
  }

  function schliesse() {
    const ausloeserDomElement = document.getElementById(entwurf.ausloeserId);
    const fallbackDomElement = document.getElementById("board-umschalter");
    dialogDomElement.close();
    if (ausloeserDomElement?.getClientRects().length > 0) {
      ausloeserDomElement.focus();
    } else {
      fallbackDomElement.focus();
    }
    if (entwurf.kopiert) entwurf.beiKopie(true);
    if (!sendung) entwurf = null;
  }

  function verwirf() {
    if (dialogDomElement.open) dialogDomElement.close();
    entwurf = null;
    titelDomElement.value = "";
    element("geschlossen-fehler").textContent = "";
  }

  function beendeSitzung() {
    verwirf();
    sendung = null;
    zeichneSendung(false);
  }

  async function sende(ereignis) {
    ereignis.preventDefault();
    if (!dialogDomElement.open || sendung || entwurf.meldung?.sperrt) return;

    const dieserEntwurf = entwurf;
    sendung = dieserEntwurf;
    dieserEntwurf.wert = titelDomElement.value;
    zeichneSendung(true);
    const antwort = await fordereKopieAn(dieserEntwurf);
    if (sendung !== dieserEntwurf) return;

    sendung = null;
    zeichneSendung(false);
    if (entwurf !== dieserEntwurf || dieserEntwurf.hash !== window.location.hash) return;

    zeigeAusgang(antwort);
  }

  function fordereKopieAn({ slug, wert }) {
    const FRIST_IN_MILLISEKUNDEN = 15000;
    const pfad = "/api/boards/" + encodeURIComponent(slug) + "/kopien";
    return kanbanE.seite.frage(pfad, {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ titel: wert })
    }, FRIST_IN_MILLISEKUNDEN);
  }

  function zeichneSendung(laeuft) {
    bausteine.sperreBeimSenden(formularDomElement, laeuft, true);
    beschrifteSchliessknopf(laeuft || entwurf?.meldung?.sperrt === true);
    if (laeuft) {
      element("status").textContent = "Board wird dupliziert … Die Anfrage läuft nach dem Schließen weiter.";
    } else {
      element("status").textContent = "";
    }
  }

  function beschrifteSchliessknopf(nurSchliessen) {
    element("abbrechen").textContent = "Abbrechen";
    if (nurSchliessen) element("abbrechen").textContent = "Schließen";
  }

  function zeigeAusgang({ status, inhalt }) {
    if (status === 201 && kanbanE.boardAnlegen.istGueltigesBoard(inhalt)) {
      if (entwurf.beiKopie) {
        zeigeVerweis(inhalt);
        return;
      }
      verwirf();
      kanbanE.boardAnlegen.oeffneKopie(inhalt);
      return;
    }
    if (status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    const meldung = beurteileFehler(status, inhalt);
    if (entwurf.beiFehler && [403, 404].includes(status)) {
      const beiFehler = entwurf.beiFehler;
      verwirf();
      beiFehler(status, meldung.text);
      return;
    }
    entwurf.meldung = meldung;
    if (!dialogDomElement.open) {
      const hinweisDomElement = element("geschlossen-fehler");
      zeichneFehlertext(hinweisDomElement, meldung);
      return;
    }

    zeichneMeldung(meldung);
    fokussiereFehler(meldung);
  }

  function zeigeVerweis(board) {
    if (!dialogDomElement.open) {
      entwurf.beiKopie(false);
      verwirf();
      return;
    }
    entwurf.kopiert = true;
    formularDomElement.hidden = true;
    element("ergebnis").hidden = false;
    element("link").href = "#/board/" + board.slug;
    element("link").textContent = board.titel;
    element("link").focus();
  }

  function beurteileFehler(status, inhalt) {
    if (status === 0) {
      return { text: "Das Duplizieren konnte nicht bestätigt werden. Die Kopie kann trotzdem angelegt worden sein.", erneut: true };
    }
    if (status >= 500 || status === 201) {
      return { text: "Der Server konnte das Duplizieren nicht bestätigen. Die Kopie kann trotzdem angelegt worden sein.", erneut: true };
    }

    switch (status) {
      case 400: return titelOderAnfragefehler(inhalt.fehler);
      case 403: return fehlendesRecht(inhalt.fehler);
      case 404: return { text: "Die Vorlage ist nicht verfügbar.", sperrt: true };
      case 408: return { text: "Die Übertragung hat zu lange gedauert. Sende die Anfrage erneut." };
      case 409: return adresskonflikt(inhalt);
      case 413: return { text: "Die Anfrage zum Duplizieren ist zu groß." };
      case 415: return { text: "Das Format der Anfrage wird nicht unterstützt." };
      default: return ungueltigeAnfrage();
    }
  }

  function titelOderAnfragefehler(grund) {
    const feldfehler = kanbanE.boardAnlegen.titelFehler(grund);
    if (feldfehler.amFeld) return feldfehler;
    return ungueltigeAnfrage();
  }

  function fehlendesRecht(grund) {
    switch (grund) {
      case "recht.fehlt":
        return { text: "Nur Administratoren dieses Boards und der Superadmin dürfen es duplizieren.", sperrt: true };
      case "anmeldung.sitzung-erforderlich":
        return { text: "Melde dich im Browser an, um das Board zu duplizieren." };
      default:
        return { text: "Die Aktion wurde abgewiesen. Öffne kanbanE direkt und versuche es dort erneut." };
    }
  }

  function adresskonflikt({ fehler, slug }) {
    if (fehler === "einrichtung.offen" || fehler === "einrichtung.ablage-fehlt") {
      return { text: "Die Einrichtung von kanbanE ist noch nicht abgeschlossen." };
    }
    if (fehler !== "board.adresse-vergeben" || typeof slug !== "string" || slug === "") return ungueltigeAnfrage();
    return { text: "Es gibt schon ein Board unter der Adresse ", adresse: slug, amFeld: true };
  }

  function ungueltigeAnfrage() {
    return { text: "Die Anfrage zum Duplizieren war ungültig." };
  }

  function zeichneMeldung(meldung) {
    zeichneFehlertext(meldungDomElement, meldung);
    beschrifteSchliessknopf(meldung?.sperrt === true);
    const istFeldfehler = meldung?.amFeld === true;
    let hinweise = "board-kopie-titelhilfe";
    if (istFeldfehler) {
      titelDomElement.setAttribute("aria-invalid", "true");
      hinweise += " board-kopie-fehler";
    } else {
      titelDomElement.removeAttribute("aria-invalid");
    }
    titelDomElement.setAttribute("aria-describedby", hinweise);
    titelDomElement.readOnly = meldung?.sperrt === true;
    element("erneut").hidden = meldung?.erneut !== true;
    element("senden").hidden = meldung?.erneut === true || meldung?.sperrt === true;
  }

  function zeichneFehlertext(zielDomElement, meldung) {
    zielDomElement.textContent = meldung?.text || "";
    zielDomElement.classList.toggle("unbestaetigt", meldung?.erneut === true);
    if (!meldung?.adresse) return;

    const adresseDomElement = document.createElement("code");
    adresseDomElement.textContent = meldung.adresse;
    zielDomElement.append(adresseDomElement, ". Wähle einen anderen Titel.");
  }

  function fokussiereFehler(meldung) {
    let fokusDomElement = meldungDomElement;
    if (meldung.amFeld) fokusDomElement = titelDomElement;
    if (meldung.erneut) fokusDomElement = element("erneut");
    fokusDomElement.focus({ preventScroll: true });
    fokusDomElement.scrollIntoView({ block: "nearest", inline: "nearest" });
  }

  function beimTippen() {
    if (!entwurf.meldung?.amFeld) return;
    entwurf.meldung = null;
    zeichneMeldung(null);
  }

  dialogDomElement.addEventListener("keydown", ereignis => {
    if (ereignis.repeat && ["Enter", "Escape"].includes(ereignis.key)) ereignis.preventDefault();
  }, true);
  dialogDomElement.addEventListener("cancel", ereignis => {
    ereignis.preventDefault();
    schliesse();
  });
  element("schliessen").addEventListener("click", schliesse);
  element("abbrechen").addEventListener("click", schliesse);
  formularDomElement.addEventListener("submit", sende);
  titelDomElement.addEventListener("input", beimTippen);
  bausteine.halteFokusImDialog(dialogDomElement);
  window.addEventListener("hashchange", () => {
    if (entwurf && entwurf.hash !== window.location.hash) verwirf();
  });
  kanbanE.boardDuplizieren = { oeffne, beendeSitzung };
}());
