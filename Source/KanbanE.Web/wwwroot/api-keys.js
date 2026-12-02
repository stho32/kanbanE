(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  const route = "#/konto/keys";
  const pfad = "/api/wer/keys";
  const texte = {
    ladefehler: "Deine API-Keys konnten nicht geladen werden.",
    namensfehler: "Gib einen Namen mit 1 bis 64 Zeichen ohne Steuerzeichen ein.",
    namensdoppel: "Dieser Name ist bereits vergeben. Wähle einen anderen Namen.",
    zuViele: "Du hast bereits 20 aktive API-Keys. Du kannst keinen weiteren anlegen.",
    unbestaetigt: "Das Anlegen konnte nicht bestätigt werden. Lade zuerst die Liste neu, bevor du es erneut versuchst.",
    abgelaufen: "Deine Sitzung ist abgelaufen. Melde dich erneut an.",
    nurImBrowser: "Um API-Keys zu verwalten, musst du im Browser angemeldet sein.",
    kopiert: "Kopiert.",
    kopierenFehlt: "Kopieren hat nicht geklappt. Markiere und kopiere den Schlüssel manuell."
  };
  const bereiche = ["keys-laedt", "keys-leer", "keys-ladefehler", "keys-zugang", "keys-liste"];
  const element = id => document.getElementById(id);
  const dialogDomElement = element("keys-dialog");
  const formularDomElement = element("keys-formular");
  const klartextDomElement = element("keys-klartext");
  const namensfeldDomElement = element("keys-name");
  const neuDomElement = element("keys-neu");
  let leseKennung = 0;
  let ansichtskennung = 0;
  let sendet = false;

  function init() {
    neuDomElement.addEventListener("click", oeffneAnlegen);
    element("keys-erneut").addEventListener("click", () => ladeListe(false));
    element("keys-zugang-anmelden").addEventListener("click", zurAnmeldung);
    element("keys-zur-anmeldung").addEventListener("click", zurAnmeldung);
    element("keys-abbrechen").addEventListener("click", brichAb);
    element("keys-liste-neu").addEventListener("click", ladeListeNeuUndSchliesse);
    element("keys-schliessen").addEventListener("click", schliesseKlartext);
    element("keys-kopieren").addEventListener("click", kopiere);
    dialogDomElement.addEventListener("cancel", beiAbbruchDurchEscape);
    formularDomElement.addEventListener("submit", sende);
    bausteine.halteFokusImDialog(dialogDomElement);
    // Vor dem Einfrieren der Seite (Weggehen, Rückwärts-Cache) muss der Klartext weg sein: aus dem Cache kommt sie unverändert zurück.
    window.addEventListener("pagehide", verwirf);
  }

  function istRoute() {
    return window.location.hash === route;
  }

  function zeige() {
    seite.zeigeNur(["keys"]);
    seite.setzeTitel("Eigene API-Keys");
    seite.setzeZustand("angemeldet");
    fokussiereTitel();
    ladeListe(false);
  }

  function fokussiereTitel() {
    element("keys-titel").focus();
  }

  // Alles Gezeigte und Eingegebene verschwindet, auch der Klartext eines Schlüssels: er lebt nur im offenen Dialog.
  function verwirf() {
    ansichtskennung += 1;
    leseKennung += 1;
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, null);
    element("keys-zeilen").replaceChildren();
    zeigeBereich("");
    neuDomElement.disabled = true;
    element("keys").hidden = true;
  }

  async function ladeListe(still) {
    const kennung = ++leseKennung;
    if (!still) {
      zeigeBereich("keys-laedt");
    }

    const antwort = await seite.frage(pfad, { cache: "no-store" });
    if (kennung !== leseKennung || !istRoute()) {
      return;
    }

    wendeListenantwortAn(antwort);
  }

  function wendeListenantwortAn(antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (antwort.status === 403) {
      element("keys-zugangstext").textContent = texte.nurImBrowser;
      zeigeBereich("keys-zugang");
      element("keys-zugang-anmelden").focus();
      return;
    }

    const eintraege = antwort.inhalt.keys;
    const istListe = antwort.status === 200 && Array.isArray(eintraege) && eintraege.every(eintrag => eintrag !== null && typeof eintrag.name === "string");
    if (!istListe) {
      zeigeBereich("keys-ladefehler");
      element("keys-erneut").focus();
      return;
    }

    if (eintraege.length === 0) {
      zeigeBereich("keys-leer");
      return;
    }

    element("keys-zeilen").replaceChildren(...eintraege.map(baueZeile));
    zeigeBereich("keys-liste");
  }

  function zeigeBereich(sichtbar) {
    for (const id of bereiche) {
      element(id).hidden = id !== sichtbar;
    }

    element("keys-laedt").setAttribute("aria-busy", String(sichtbar === "keys-laedt"));
    neuDomElement.disabled = sichtbar !== "keys-leer" && sichtbar !== "keys-liste";
  }

  // Der Name kommt vom Server und wird nur als Text eingesetzt, isoliert gegen den umliegenden Text.
  function baueZeile(eintrag) {
    const zeileDomElement = document.createElement("tr");
    const namensZelle = document.createElement("td");
    const nameDomElement = document.createElement("bdi");
    nameDomElement.className = "keys-name";
    nameDomElement.textContent = String(eintrag.name);
    namensZelle.append(nameDomElement);
    const zeitZelle = document.createElement("td");
    zeitZelle.append(baueZeit(eintrag.angelegtAm));
    zeileDomElement.append(namensZelle, zeitZelle);
    return zeileDomElement;
  }

  function baueZeit(angelegtAm) {
    const zeitDomElement = document.createElement("time");
    const zeitpunkt = new Date(String(angelegtAm));
    if (Number.isNaN(zeitpunkt.getTime())) {
      zeitDomElement.textContent = "–";
      return zeitDomElement;
    }

    zeitDomElement.dateTime = String(angelegtAm);
    zeitDomElement.textContent = zeitpunkt.toLocaleString("de-DE", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" });
    return zeitDomElement;
  }

  function zurAnmeldung() {
    kanbanE.anmeldung.zeigeAnmeldeseite();
  }

  function oeffneAnlegen() {
    if (dialogDomElement.open) {
      return;
    }

    leereDialog();
    let fokusDomElement = namensfeldDomElement;
    if (window.matchMedia("(pointer: coarse)").matches) {
      fokusDomElement = element("keys-dialogtitel");
    }

    bausteine.oeffneDialog(dialogDomElement, fokusDomElement);
  }

  function beiAbbruchDurchEscape(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    if (klartextDomElement.hidden) {
      brichAb();
      return;
    }

    schliesseKlartext();
  }

  function brichAb() {
    if (sendet) {
      return;
    }

    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, null);
    fokussiereNeuOderTitel();
  }

  function fokussiereNeuOderTitel() {
    if (neuDomElement.disabled) {
      fokussiereTitel();
      return;
    }

    neuDomElement.focus();
  }

  function schliesseKlartext() {
    brichAb();
  }

  async function ladeListeNeuUndSchliesse() {
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, null);
    await ladeListe(false);
    if (istRoute()) {
      fokussiereNeuOderTitel();
    }
  }

  async function sende(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    leereMeldungen();
    const name = namensfeldDomElement.value;
    const kennung = ansichtskennung;
    setzeSendend(true);
    const antwort = await seite.frage(pfad, {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ name: name })
    });
    const istVerworfen = kennung !== ansichtskennung || !dialogDomElement.open;
    if (istVerworfen) {
      return;
    }

    setzeSendend(false);
    wendeAnlegeantwortAn(antwort);
  }

  function wendeAnlegeantwortAn(antwort) {
    const code = antwort.inhalt.fehler;
    const istAngelegt = antwort.status === 201 && typeof antwort.inhalt.schluessel === "string" && typeof antwort.inhalt.name === "string";
    if (istAngelegt) {
      zeigeKlartext(antwort.inhalt.name, antwort.inhalt.schluessel);
      ladeListe(true);
      return;
    }

    if (antwort.status === 401) {
      zeigeNurMeldung(texte.abgelaufen);
      return;
    }

    if (antwort.status === 403) {
      zeigeNurMeldung(texte.nurImBrowser);
      return;
    }

    if (antwort.status === 400 && code === "name.ungueltig") {
      zeigeFeldfehler(texte.namensfehler);
      return;
    }

    if (antwort.status === 409 && code === "key.name-vergeben") {
      zeigeFeldfehler(texte.namensdoppel);
      return;
    }

    if (antwort.status === 409 && code === "key.zu-viele") {
      zeigeDialogmeldung(texte.zuViele);
      element("keys-anlegen").disabled = true;
      return;
    }

    zeigeDialogmeldung(texte.unbestaetigt);
    element("keys-abbrechen").textContent = "Schließen";
    element("keys-anlegen").hidden = true;
    element("keys-liste-neu").hidden = false;
  }

  function zeigeKlartext(name, schluessel) {
    element("keys-dialogtitel").textContent = "Key angelegt";
    element("keys-klartext-name").textContent = name;
    element("keys-klartext-wert").textContent = schluessel;
    formularDomElement.hidden = true;
    klartextDomElement.hidden = false;
    dialogDomElement.setAttribute("aria-describedby", "keys-klartext-hinweis");
    element("keys-klartext-hinweis").focus();
  }

  function zeigeNurMeldung(text) {
    zeigeDialogmeldung(text);
    element("keys-eingabe").hidden = true;
    element("keys-abbrechen").textContent = "Schließen";
    element("keys-anlegen").hidden = true;
    element("keys-zur-anmeldung").hidden = false;
  }

  async function kopiere() {
    const statusDomElement = element("keys-kopierstatus");
    const wert = element("keys-klartext-wert").textContent;
    statusDomElement.textContent = "";
    let meldung = texte.kopiert;
    try {
      await navigator.clipboard.writeText(wert);
    } catch {
      meldung = texte.kopierenFehlt;
    }

    // Die Antwort kann spät kommen: gilt nur, solange derselbe Schlüssel noch offen steht.
    const istDerselbeSchluessel = !klartextDomElement.hidden && element("keys-klartext-wert").textContent === wert;
    if (istDerselbeSchluessel) {
      statusDomElement.textContent = meldung;
    }
  }

  function zeigeDialogmeldung(text) {
    const meldungDomElement = element("keys-dialogmeldung");
    meldungDomElement.textContent = text;
    meldungDomElement.hidden = false;
    meldungDomElement.focus();
  }

  function zeigeFeldfehler(text) {
    const fehlerDomElement = element("keys-name-fehler");
    fehlerDomElement.textContent = text;
    fehlerDomElement.hidden = false;
    namensfeldDomElement.setAttribute("aria-invalid", "true");
    namensfeldDomElement.focus();
  }

  function leereMeldungen() {
    element("keys-dialogmeldung").hidden = true;
    element("keys-name-fehler").hidden = true;
    namensfeldDomElement.removeAttribute("aria-invalid");
  }

  // Zurück auf den Ausgangszustand „Key anlegen“: leeres Feld, keine Meldung, kein Klartext, keine Wertreste im Dokument.
  function leereDialog() {
    formularDomElement.reset();
    leereMeldungen();
    setzeSendend(false);
    element("keys-dialogtitel").textContent = "Key anlegen";
    element("keys-klartext-name").textContent = "";
    element("keys-klartext-wert").textContent = "";
    element("keys-kopierstatus").textContent = "";
    formularDomElement.hidden = false;
    klartextDomElement.hidden = true;
    dialogDomElement.removeAttribute("aria-describedby");
    element("keys-eingabe").hidden = false;
    element("keys-abbrechen").textContent = "Abbrechen";
    element("keys-anlegen").hidden = false;
    element("keys-anlegen").disabled = false;
    element("keys-liste-neu").hidden = true;
    element("keys-zur-anmeldung").hidden = true;
  }

  function setzeSendend(laeuft) {
    sendet = laeuft;
    formularDomElement.setAttribute("aria-busy", String(laeuft));
    namensfeldDomElement.disabled = laeuft;
    element("keys-anlegen").disabled = laeuft;
    if (laeuft) {
      element("keys-anlegen").textContent = "Legt an …";
      element("keys-sendestatus").textContent = "API-Key wird angelegt …";
      return;
    }

    element("keys-anlegen").textContent = "Anlegen";
    element("keys-sendestatus").textContent = "";
  }

  kanbanE.keys = { istRoute, zeige, verwirf, fokussiereTitel };
  init();
}());
