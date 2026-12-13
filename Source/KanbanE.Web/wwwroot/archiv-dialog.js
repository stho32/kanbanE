(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const element = id => document.getElementById("archiv-dialog-" + id);
  const dialogDomElement = element("maske");
  const abbrechenDomElement = element("abbrechen");
  const sendenDomElement = element("senden");
  let entwurf = null;

  function oeffne(slug, titel, ausloeserDomElement, beiErfolg = kanbanE.archiv.zeigeArchiviert, beiFehler) {
    if (entwurf?.sendet || dialogDomElement.open) return;
    entwurf = { slug, titel, beiErfolg, beiFehler, ausloeserDomElement, hash: location.hash, sendet: false };
    element("titel").textContent = `Board „${titel}“ archivieren?`;
    element("fehler").textContent = "";
    zeichneSendung(false);
    sendenDomElement.textContent = "Archivieren";
    sendenDomElement.hidden = false;
    kanbanE.maskenbausteine.oeffneDialog(dialogDomElement, abbrechenDomElement);
  }

  function schliesse() {
    if (!dialogDomElement.open) return;
    dialogDomElement.close();
    const ausloeserDomElement = entwurf?.ausloeserDomElement;
    if (ausloeserDomElement?.getClientRects().length) {
      ausloeserDomElement.focus({ preventScroll: true });
    } else {
      document.getElementById("board-umschalter").focus({ preventScroll: true });
    }
    if (!entwurf?.sendet) entwurf = null;
  }

  function verwirf() {
    if (dialogDomElement.open) dialogDomElement.close();
    entwurf = null;
  }

  async function archiviere(ereignis) {
    ereignis.preventDefault();
    if (!dialogDomElement.open || !entwurf || entwurf.sendet || sendenDomElement.hidden) return;
    const sendung = entwurf;
    sendung.sendet = true;
    zeichneSendung(true);
    const antwort = await seite.frage(`/api/boards/${encodeURIComponent(sendung.slug)}/archivierung`, { method: "PUT" });
    if (sendung !== entwurf) return;
    sendung.sendet = false;
    zeichneSendung(false);
    if (sendung.hash !== location.hash) {
      verwirf();
      return;
    }
    zeigeAusgang(sendung, antwort);
  }

  function zeichneSendung(laeuft) {
    element("formular").setAttribute("aria-busy", String(laeuft));
    sendenDomElement.setAttribute("aria-disabled", String(laeuft));
    element("fortschritt").textContent = "";
    element("weiter").hidden = !laeuft;
    abbrechenDomElement.textContent = "Abbrechen";
    if (laeuft) {
      element("fortschritt").textContent = "Board wird archiviert …";
      abbrechenDomElement.textContent = "Schließen";
    }
  }

  function zeigeAusgang(sendung, antwort) {
    if (antwort.status === 200) {
      verwirf();
      sendung.beiErfolg(sendung, document.activeElement === sendung.ausloeserDomElement);
      return;
    }
    if (antwort.status === 401) {
      verwirf();
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }
    const meldung = meldeFehler(antwort.status);
    if (sendung.beiFehler && (!dialogDomElement.open || !meldung.erneut)) {
      verwirf();
      sendung.beiFehler(antwort.status, meldung.text);
      return;
    }
    if (!dialogDomElement.open) {
      document.getElementById("allgemein-archivfehler").textContent = meldung.text;
      entwurf = null;
      return;
    }
    element("fehler").textContent = meldung.text;
    sendenDomElement.hidden = !meldung.erneut;
    sendenDomElement.textContent = "Erneut versuchen";
    if (meldung.erneut) {
      sendenDomElement.focus({ preventScroll: true });
    } else {
      abbrechenDomElement.textContent = "Schließen";
      abbrechenDomElement.focus({ preventScroll: true });
    }
  }

  function meldeFehler(status) {
    if (status === 403) return { text: "Du darfst dieses Board nicht archivieren.", erneut: false };
    if (status === 404) return { text: "Board nicht gefunden.", erneut: false };
    return { text: "Das Archivieren konnte nicht bestätigt werden. Das Board kann trotzdem archiviert worden sein.", erneut: true };
  }

  element("formular").addEventListener("submit", archiviere);
  kanbanE.maskenbausteine.halteFokusImDialog(dialogDomElement);
  abbrechenDomElement.addEventListener("click", schliesse);
  dialogDomElement.addEventListener("cancel", ereignis => {
    ereignis.preventDefault();
    schliesse();
  });
  kanbanE.archivDialog = { oeffne, verwirf };
}());
