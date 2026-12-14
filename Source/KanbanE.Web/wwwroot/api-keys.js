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
    kopierenFehlt: "Kopieren hat nicht geklappt. Markiere und kopiere den Schlüssel manuell.",
    limit: "Du kannst bis zu 20 aktive API-Keys haben. Widerrufene Keys zählen nicht mit.",
    keineAktiven: "Keine aktiven API-Keys. Du kannst bis zu 20 aktive API-Keys haben. Widerrufene Keys zählen nicht mit.",
    widerrufSendet: "API-Key wird widerrufen …",
    widerrufNichtGefunden: "Der API-Key wurde nicht gefunden. Der Widerruf wurde nicht bestätigt.",
    widerrufUnbestaetigt: "Der Widerruf konnte nicht bestätigt werden. Der API-Key kann trotzdem widerrufen worden sein."
  };
  const bereiche = ["keys-laedt", "keys-leer", "keys-ladefehler", "keys-zugang", "keys-liste"];
  const element = id => document.getElementById(id);
  const dialogDomElement = element("keys-dialog");
  const formularDomElement = element("keys-formular");
  const klartextDomElement = element("keys-klartext");
  const namensfeldDomElement = element("keys-name");
  const neuDomElement = element("keys-neu");
  const widerrufDialogDomElement = element("keys-widerruf-dialog");
  const widerrufFormularDomElement = element("keys-widerruf-formular");
  const widerrufErfolgDomElement = element("keys-widerruf-erfolg");
  const widerrufMeldungDomElement = element("keys-widerruf-meldung");
  const widerrufMeldungstextDomElement = element("keys-widerruf-meldungstext");
  const widerrufAktionDomElement = element("keys-widerruf-aktion");
  const widerrufsknoepfeNachKeyId = new Map();
  let leseKennung = 0;
  let ansichtskennung = 0;
  let sendet = false;
  let widerrufsziel = null;
  let widerruft = false;
  // Wahr erst, wenn nach dem Öffnen des Widerrufsdialogs eine eigene Bedienung des Bestätigungsknopfs begann (Druck oder Taste).
  let bestaetigungBegonnen = false;
  let widerrufMeldungFuehrtZurAnmeldung = false;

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
    element("keys-widerruf-abbrechen").addEventListener("click", brichWiderrufAb);
    widerrufDialogDomElement.addEventListener("cancel", beiWiderrufAbbruchDurchEscape);
    widerrufFormularDomElement.addEventListener("submit", sendeWiderruf);
    // Capture: vor dem Absenden des Formulars. Der zweite Klick eines Doppelklicks auf den Zeilenknopf trägt detail > 1 und trifft
    // den Bestätigungsknopf, noch ehe die Person den Dialog gesehen hat.
    const sendenDomElement = element("keys-widerruf-senden");
    sendenDomElement.addEventListener("pointerdown", merkeBestaetigungsbeginn);
    sendenDomElement.addEventListener("keydown", merkeBestaetigungstaste);
    sendenDomElement.addEventListener("click", weiseUnbewussteBestaetigungAb, true);
    widerrufAktionDomElement.addEventListener("click", beiWiderrufAktion);
    bausteine.halteFokusImDialog(widerrufDialogDomElement);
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
    leereWiderruf();
    bausteine.schliesseDialog(widerrufDialogDomElement, null);
    leereWiderrufmeldungen();
    widerrufsknoepfeNachKeyId.clear();
    element("keys-zeilen").replaceChildren();
    element("keys-limit").textContent = "";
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
      return false;
    }

    return wendeListenantwortAn(antwort);
  }

  function wendeListenantwortAn(antwort) {
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return false;
    }

    if (antwort.status === 403) {
      element("keys-zugangstext").textContent = texte.nurImBrowser;
      zeigeBereich("keys-zugang");
      element("keys-zugang-anmelden").focus();
      return false;
    }

    const eintraege = antwort.inhalt.keys;
    const istListe = antwort.status === 200 && Array.isArray(eintraege)
      && eintraege.every(eintrag => eintrag !== null && typeof eintrag.name === "string" && typeof eintrag.id === "string");
    if (!istListe) {
      zeigeBereich("keys-ladefehler");
      element("keys-erneut").focus();
      return false;
    }

    if (eintraege.length === 0) {
      zeigeBereich("keys-leer");
      return true;
    }

    widerrufsknoepfeNachKeyId.clear();
    element("keys-zeilen").replaceChildren(...eintraege.map(baueZeile));
    const hatAktive = eintraege.some(eintrag => !istWiderrufen(eintrag));
    element("keys-limit").textContent = hatAktive ? texte.limit : texte.keineAktiven;
    zeigeBereich("keys-liste");
    return true;
  }

  function zeigeBereich(sichtbar) {
    for (const id of bereiche) {
      element(id).hidden = id !== sichtbar;
    }

    element("keys-limit").hidden = sichtbar !== "keys-liste";
    element("keys-minutenhinweis").hidden = sichtbar !== "keys-liste";
    element("keys-laedt").setAttribute("aria-busy", String(sichtbar === "keys-laedt"));
    neuDomElement.disabled = sichtbar !== "keys-leer" && sichtbar !== "keys-liste";
  }

  function baueZeile(eintrag) {
    const zeileDomElement = document.createElement("tr");
    zeileDomElement.setAttribute("role", "row");
    if (istWiderrufen(eintrag)) {
      zeileDomElement.className = "keys-widerrufen";
    }

    const namenszelleDomElement = document.createElement("th");
    namenszelleDomElement.setAttribute("role", "rowheader");
    namenszelleDomElement.scope = "row";
    const nameDomElement = baueNamen(eintrag.name);
    nameDomElement.className = "keys-name";
    namenszelleDomElement.append(nameDomElement);

    zeileDomElement.append(
      namenszelleDomElement,
      baueDatenzelle("keys-spaltenkopf-angelegt", baueZeit(eintrag.angelegtAm)),
      baueDatenzelle("keys-spaltenkopf-nutzungszeit", baueNutzungszeit(eintrag.zuletztBenutztAm)),
      baueDatenzelle("keys-spaltenkopf-nutzungsperson", baueNutzungsperson(eintrag.zuletztAls)),
      baueDatenzelle("keys-spaltenkopf-widerruf", baueWiderruf(eintrag))
    );
    return zeileDomElement;
  }

  function baueDatenzelle(spaltenkopfId, wertDomElement) {
    const zelleDomElement = document.createElement("td");
    zelleDomElement.setAttribute("role", "cell");
    const feldnameDomElement = document.createElement("span");
    feldnameDomElement.className = "keys-feldname";
    feldnameDomElement.setAttribute("aria-hidden", "true");
    feldnameDomElement.textContent = element(spaltenkopfId).textContent;
    zelleDomElement.append(feldnameDomElement, wertDomElement);
    return zelleDomElement;
  }

  function baueNutzungszeit(zuletztBenutztAm) {
    if (typeof zuletztBenutztAm === "string") {
      const zeitDomElement = baueZeit(zuletztBenutztAm);
      zeitDomElement.className = "keys-nutzungszeit";
      return zeitDomElement;
    }

    const nieDomElement = document.createElement("span");
    nieDomElement.className = "keys-nutzungszeit keys-nutzung-nie";
    nieDomElement.textContent = "nie";
    return nieDomElement;
  }

  function baueNutzungsperson(person) {
    const personDomElement = document.createElement("span");
    personDomElement.className = "keys-nutzungsperson";
    const art = lesbarePersonenart(person?.art);
    if (typeof person?.kuerzel !== "string" || art === "") {
      personDomElement.classList.add("keys-nutzung-nie");
      personDomElement.textContent = "–";
      return personDomElement;
    }

    const kuerzelDomElement = baueNamen(person.kuerzel);
    kuerzelDomElement.className = "keys-personenkuerzel";
    const artDomElement = document.createElement("span");
    artDomElement.className = "keys-personenart";
    artDomElement.textContent = art;
    personDomElement.append(kuerzelDomElement, " ", artDomElement);
    return personDomElement;
  }

  function lesbarePersonenart(art) {
    switch (art) {
      case "human": return "Mensch";
      case "agent": return "Agent";
      default: return "";
    }
  }

  function baueWiderruf(eintrag) {
    if (!istWiderrufen(eintrag)) {
      return baueWiderrufsknopf(eintrag);
    }

    const widerrufDomElement = document.createElement("span");
    widerrufDomElement.className = "keys-widerrufszeit";
    widerrufDomElement.append("widerrufen am ", baueZeit(eintrag.widerrufenAm));
    return widerrufDomElement;
  }

  function istWiderrufen(eintrag) {
    return typeof eintrag.widerrufenAm === "string";
  }

  // Der Knopf bindet die Kennung seiner Zeile (nie den Namen, nie die Position): gleichnamige Keys bleiben unterscheidbar.
  function baueWiderrufsknopf(eintrag) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.className = "btn";
    const ansageDomElement = document.createElement("span");
    ansageDomElement.className = "keys-ansage";
    ansageDomElement.append(" ", baueNamen(String(eintrag.name)), formatiereAnlageansage(eintrag.angelegtAm));
    knopfDomElement.append("Widerrufen", ansageDomElement);
    knopfDomElement.addEventListener("click", () => oeffneWiderruf(eintrag));
    widerrufsknoepfeNachKeyId.set(eintrag.id, knopfDomElement);
    return knopfDomElement;
  }

  function formatiereAnlageansage(angelegtAm) {
    const zeitpunkt = new Date(String(angelegtAm));
    if (Number.isNaN(zeitpunkt.getTime())) {
      return "";
    }

    const datum = zeitpunkt.toLocaleDateString("de-DE", { day: "2-digit", month: "2-digit", year: "numeric" });
    const uhrzeit = zeitpunkt.toLocaleTimeString("de-DE", { hour: "2-digit", minute: "2-digit" });
    return `, angelegt am ${datum} um ${uhrzeit} Uhr`;
  }

  function baueZeit(zeitangabe) {
    const zeitDomElement = document.createElement("time");
    const zeitpunkt = new Date(String(zeitangabe));
    if (Number.isNaN(zeitpunkt.getTime())) {
      zeitDomElement.textContent = "–";
      return zeitDomElement;
    }

    zeitDomElement.dateTime = String(zeitangabe);
    zeitDomElement.textContent = zeitpunkt.toLocaleString("de-DE", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" });
    return zeitDomElement;
  }

  function zurAnmeldung() {
    kanbanE.anmeldung.zeigeAnmeldeseite();
  }

  function oeffneWiderruf(eintrag) {
    const istBeschaeftigt = widerrufDialogDomElement.open || widerruft || dialogDomElement.open;
    if (istBeschaeftigt) {
      return;
    }

    leereWiderrufmeldungen();
    bestaetigungBegonnen = false;
    widerrufsziel = { id: eintrag.id, name: String(eintrag.name) };
    element("keys-widerruf-name").textContent = widerrufsziel.name;
    const angelegtDomElement = element("keys-widerruf-angelegt");
    angelegtDomElement.replaceChildren(baueZeit(eintrag.angelegtAm));
    bausteine.oeffneDialog(widerrufDialogDomElement, element("keys-widerruf-abbrechen"));
  }

  function merkeBestaetigungsbeginn() {
    bestaetigungBegonnen = true;
  }

  function merkeBestaetigungstaste(ereignis) {
    const istBestaetigungstaste = ereignis.key === "Enter" || ereignis.key === " ";
    if (istBestaetigungstaste && !ereignis.repeat) {
      bestaetigungBegonnen = true;
    }
  }

  // Ein Mausklick ohne eigenen Beginn nach dem Öffnen oder als Folgeklick einer Mehrfachbedienung (detail > 1) bestätigt nichts.
  // detail 0 (Hilfstechnik, Tastenbetätigung) bleibt zulässig: dort gibt es keinen Doppelklick auf eine Stelle.
  function weiseUnbewussteBestaetigungAb(ereignis) {
    const istMausklick = ereignis.detail > 0;
    const istUnbewusst = istMausklick && (!bestaetigungBegonnen || ereignis.detail > 1);
    bestaetigungBegonnen = false;
    if (istUnbewusst) {
      ereignis.preventDefault();
      ereignis.stopImmediatePropagation();
    }
  }

  function beiWiderrufAbbruchDurchEscape(ereignis) {
    ereignis.preventDefault();
    brichWiderrufAb();
  }

  function brichWiderrufAb() {
    if (widerruft) {
      return;
    }

    const ausloeserId = widerrufsziel?.id;
    leereWiderruf();
    bausteine.schliesseDialog(widerrufDialogDomElement, null);
    fokussiereWiderrufsknopfOderNeu(ausloeserId);
  }

  function fokussiereWiderrufsknopfOderNeu(keyId) {
    const knopfDomElement = widerrufsknoepfeNachKeyId.get(keyId);
    const istNochDa = knopfDomElement !== undefined && knopfDomElement.isConnected;
    if (istNochDa) {
      knopfDomElement.focus();
      return;
    }

    fokussiereNeuOderTitel();
  }

  async function sendeWiderruf(ereignis) {
    ereignis.preventDefault();
    const ziel = widerrufsziel;
    const istGesperrt = widerruft || ziel === null;
    if (istGesperrt) {
      return;
    }

    const kennung = ansichtskennung;
    setzeWiderruft(true);
    const antwort = await seite.frage(`${pfad}/${encodeURIComponent(ziel.id)}`, { method: "DELETE" });
    const istVerworfen = kennung !== ansichtskennung || !widerrufDialogDomElement.open;
    if (istVerworfen) {
      return;
    }

    schliesseWiderrufDialog();
    await wendeWiderrufantwortAn(antwort, ziel, kennung);
  }

  // Erst 204 bestätigt den Widerruf. Jede andere Antwort widerruft nie noch einmal: höchstens wird die Liste neu gelesen.
  async function wendeWiderrufantwortAn(antwort, ziel, kennung) {
    const code = antwort.inhalt.fehler;
    if (antwort.status === 204) {
      await zeigeWiderrufErfolg(ziel, kennung);
      return;
    }

    if (antwort.status === 401) {
      zeigeWiderrufMeldung(texte.abgelaufen, true);
      return;
    }

    if (antwort.status === 403 && code === "anmeldung.sitzung-erforderlich") {
      zeigeWiderrufMeldung(texte.nurImBrowser, true);
      return;
    }

    let text = texte.widerrufUnbestaetigt;
    if (antwort.status === 404 && code === "key.unbekannt") {
      text = texte.widerrufNichtGefunden;
    }

    zeigeWiderrufMeldung(text, false);
    const istGelesen = await ladeListe(true);
    if (istGelesen && kennung === ansichtskennung) {
      widerrufMeldungstextDomElement.focus();
    }
  }

  async function zeigeWiderrufErfolg(ziel, kennung) {
    widerrufErfolgDomElement.replaceChildren("API-Key „", baueNamen(ziel.name), "“ widerrufen.");
    widerrufErfolgDomElement.hidden = false;
    widerrufErfolgDomElement.focus();
    const istGelesen = await ladeListe(true);
    if (istGelesen && kennung === ansichtskennung) {
      widerrufErfolgDomElement.focus();
    }
  }

  function baueNamen(name) {
    const nameDomElement = document.createElement("bdi");
    nameDomElement.textContent = name;
    return nameDomElement;
  }

  function zeigeWiderrufMeldung(text, fuehrtZurAnmeldung) {
    leereWiderrufmeldungen();
    widerrufMeldungstextDomElement.textContent = text;
    widerrufMeldungFuehrtZurAnmeldung = fuehrtZurAnmeldung;
    widerrufAktionDomElement.textContent = fuehrtZurAnmeldung ? "Zur Anmeldung" : "Liste neu laden";
    widerrufMeldungDomElement.hidden = false;
    widerrufMeldungstextDomElement.focus();
  }

  async function beiWiderrufAktion() {
    if (widerrufMeldungFuehrtZurAnmeldung) {
      zurAnmeldung();
      return;
    }

    leereWiderrufmeldungen();
    await ladeListe(false);
    if (istRoute()) {
      fokussiereNeuOderTitel();
    }
  }

  function leereWiderrufmeldungen() {
    widerrufErfolgDomElement.hidden = true;
    widerrufErfolgDomElement.replaceChildren();
    widerrufMeldungDomElement.hidden = true;
    widerrufMeldungstextDomElement.textContent = "";
  }

  function schliesseWiderrufDialog() {
    leereWiderruf();
    bausteine.schliesseDialog(widerrufDialogDomElement, null);
  }

  function leereWiderruf() {
    widerrufsziel = null;
    setzeWiderruft(false);
    element("keys-widerruf-name").textContent = "";
    element("keys-widerruf-angelegt").replaceChildren();
  }

  function setzeWiderruft(laeuft) {
    widerruft = laeuft;
    bausteine.sperreBeimSenden(widerrufFormularDomElement, laeuft);
    if (laeuft) {
      element("keys-widerruf-sendestatus").textContent = texte.widerrufSendet;
      return;
    }

    element("keys-widerruf-sendestatus").textContent = "";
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
    bausteine.sperreBeimSenden(formularDomElement, laeuft);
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
  window.kanbanE.sitzungsende.registriere("keys", verwirf);
}());
