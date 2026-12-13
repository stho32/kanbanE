(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const element = id => document.getElementById("loesch-" + id);
  const dialogDomElement = element("dialog");
  const bedienungDomElement = element("bedienung");
  const eingabeDomElement = element("eingabe");
  const abbrechenDomElement = element("abbrechen");
  const sendenDomElement = element("senden");
  const fehlerDomElement = element("fehler");
  const zahlformat = new Intl.NumberFormat("de-DE");
  let entwurf = null;

  function oeffne(slug, titel, ausloeserDomElement, beiErfolg, beiFehler, ersatzfokus, beiZugriffsverlust) {
    if (entwurf?.phase === "sendet" || dialogDomElement.open) return;
    entwurf = { slug, titel, ausloeserDomElement, beiErfolg, beiFehler, ersatzfokus, beiZugriffsverlust, hash: location.hash, phase: "laedt" };
    element("boardtitel").textContent = titel;
    element("adresse").textContent = slug;
    kanbanE.maskenbausteine.oeffneDialog(dialogDomElement, abbrechenDomElement);
    ladeFolgen(entwurf);
  }

  async function ladeFolgen(kontext) {
    bereiteFolgenabrufVor(kontext);
    const antwort = await kanbanE.seite.frage(boardweg(kontext) + "/loeschfolgen");
    if (!gilt(kontext)) return;
    if (antwort.status !== 200 || !sindFolgen(antwort.inhalt)) {
      zeigeFehler(kontext, antwort, false);
      return;
    }

    kontext.phase = "bereit";
    element("status").textContent = "";
    element("folgen").textContent = beschreibeFolgen(antwort.inhalt);
    element("folgen").hidden = false;
    element("bestaetigung").hidden = false;
    if (document.activeElement === abbrechenDomElement) eingabeDomElement.focus();
  }

  function bereiteFolgenabrufVor(kontext) {
    kontext.phase = "laedt";
    abbrechenDomElement.focus();
    abbrechenDomElement.textContent = "Abbrechen";
    eingabeDomElement.value = "";
    eingabeDomElement.removeAttribute("aria-invalid");
    fehlerDomElement.textContent = "";
    element("folgen").hidden = true;
    element("bestaetigung").hidden = true;
    element("abweichung").hidden = true;
    element("wiederholen").hidden = true;
    element("weiter").hidden = true;
    element("status").textContent = "Folgen werden geladen …";
    sendenDomElement.hidden = false;
    sendenDomElement.disabled = true;
  }

  function sindFolgen(folgen) {
    return Number.isSafeInteger(folgen?.karten) && Number.isSafeInteger(folgen?.nurHier)
      && folgen.nurHier >= 0 && folgen.karten >= folgen.nurHier;
  }

  function beschreibeFolgen(folgen) {
    let karten = "Keine Karten.";
    if (folgen.karten === 1) karten = "1 Karte liegt auf diesem Board.";
    if (folgen.karten > 1) karten = `${zahlformat.format(folgen.karten)} Karten liegen auf diesem Board.`;
    return karten + beschreibeNurHier(folgen.nurHier) + " Alle Aufgaben behalten ihre Nummern.";
  }

  function beschreibeNurHier(anzahl) {
    if (anzahl === 0) return "";
    if (anzahl === 1) return " 1 Aufgabe liegt nur hier – sie bleibt ohne Board bestehen.";
    return ` ${zahlformat.format(anzahl)} Aufgaben liegen nur hier – sie bleiben ohne Board bestehen.`;
  }

  function pruefeEingabe() {
    if (entwurf?.phase !== "bereit") return;
    const bestaetigt = eingabeDomElement.value === entwurf.slug;
    sendenDomElement.disabled = !bestaetigt;
    element("abweichung").hidden = bestaetigt || eingabeDomElement.value === "";
    if (element("abweichung").hidden) {
      eingabeDomElement.removeAttribute("aria-invalid");
    } else {
      eingabeDomElement.setAttribute("aria-invalid", "true");
    }
  }

  async function loesche() {
    const kontext = entwurf;
    const istBestaetigt = dialogDomElement.open && gilt(kontext) && kontext.phase === "bereit"
      && eingabeDomElement.value === kontext.slug;
    if (!istBestaetigt) return;

    zeichneSendung(kontext);
    const antwort = await kanbanE.seite.frage(boardweg(kontext), { method: "DELETE" });
    if (!gilt(kontext)) return;
    if (antwort.status !== 200 || antwort.inhalt?.slug !== kontext.slug || typeof antwort.inhalt.titel !== "string") {
      zeigeFehler(kontext, antwort, true);
      return;
    }

    const fokusFolgt = dialogDomElement.open || document.activeElement === kontext.ausloeserDomElement;
    verwirf();
    kontext.beiErfolg(antwort.inhalt.titel, fokusFolgt);
  }

  function zeichneSendung(kontext) {
    kontext.phase = "sendet";
    kanbanE.maskenbausteine.sperreBeimSenden(bedienungDomElement, true);
    abbrechenDomElement.textContent = "Schließen";
    element("status").textContent = "Board wird gelöscht …";
    element("weiter").hidden = false;
  }

  function zeigeFehler(kontext, antwort, wurdeGesendet) {
    kanbanE.maskenbausteine.sperreBeimSenden(bedienungDomElement, false);
    if (antwort.status === 401) {
      verwirf();
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const ausgang = fehlerausgang(antwort, wurdeGesendet);
    if (kontext.beiZugriffsverlust && [403, 404].includes(antwort.status)) {
      verwirf();
      kontext.beiZugriffsverlust(antwort.status, ausgang.text);
      return;
    }
    if (!dialogDomElement.open) {
      verwirf();
      kontext.beiFehler(ausgang.text);
      return;
    }

    kontext.phase = "fehler";
    fehlerDomElement.textContent = ausgang.text;
    fehlerDomElement.focus();
    element("status").textContent = "";
    element("weiter").hidden = true;
    element("bestaetigung").hidden = true;
    element("folgen").hidden = true;
    sendenDomElement.hidden = true;
    element("wiederholen").hidden = !ausgang.wiederholbar;
    abbrechenDomElement.textContent = "Schließen";
    if (ausgang.wiederholbar) abbrechenDomElement.textContent = "Abbrechen";
  }

  function fehlerausgang(antwort, wurdeGesendet) {
    if (antwort.status === 404) return { text: "Board nicht gefunden.", wiederholbar: false };
    if (antwort.status === 403 && antwort.inhalt.fehler === "anmeldung.sitzung-erforderlich") {
      return { text: "Zum Löschen musst du angemeldet sein.", wiederholbar: false };
    }
    if (antwort.status === 403) return { text: "Du darfst dieses Board nicht löschen.", wiederholbar: false };
    if (wurdeGesendet) {
      return { text: "Das Löschen konnte nicht bestätigt werden. Das Board kann trotzdem gelöscht worden sein.", wiederholbar: true };
    }
    return { text: "Die Folgen konnten nicht geladen werden.", wiederholbar: true };
  }

  function boardweg(kontext) {
    return "/api/boards/" + encodeURIComponent(kontext.slug);
  }

  function gilt(kontext) {
    return kontext !== null && kontext === entwurf && kontext.hash === location.hash;
  }

  function schliesse() {
    if (!dialogDomElement.open) return;
    const zustand = entwurf;
    dialogDomElement.close();
    if (zustand.ausloeserDomElement.getClientRects().length > 0) {
      zustand.ausloeserDomElement.focus();
    } else {
      zustand.ersatzfokus().focus();
    }
    if (zustand.phase !== "sendet") verwirf();
  }

  function verwirf() {
    if (dialogDomElement.open) dialogDomElement.close();
    entwurf = null;
    kanbanE.maskenbausteine.sperreBeimSenden(bedienungDomElement, false);
    eingabeDomElement.value = "";
    eingabeDomElement.removeAttribute("aria-invalid");
  }

  eingabeDomElement.addEventListener("input", pruefeEingabe);
  sendenDomElement.addEventListener("click", loesche);
  abbrechenDomElement.addEventListener("click", schliesse);
  element("wiederholen").addEventListener("click", () => {
    if (gilt(entwurf) && entwurf.phase === "fehler") ladeFolgen(entwurf);
  });
  dialogDomElement.addEventListener("cancel", ereignis => {
    ereignis.preventDefault();
    schliesse();
  });
  window.addEventListener("pagehide", verwirf);
  kanbanE.maskenbausteine.halteFokusImDialog(dialogDomElement);
  kanbanE.boardLoeschen = { oeffne, verwirf };
}());
