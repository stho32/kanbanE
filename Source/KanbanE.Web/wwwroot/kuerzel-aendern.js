(function () {
  "use strict";

  // Baustein „Kürzel ändern“ (R00052, D0015 und D0004): zwei Schritte — Folgen prüfen, dann bestätigt ändern.
  // Die Warnung gilt genau dem geprüften Kürzel; jede Änderung am Feld verwirft sie samt Haken.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  const formtext = "Das Kürzel braucht 1 bis 8 Kleinbuchstaben oder Ziffern (a–z, 0–9).";
  const feldmeldungen = new Map([
    ["kuerzel.ungueltig", formtext],
    ["kuerzel.unveraendert", "Das neue Kürzel ist mit dem bisherigen identisch."],
    ["person.kuerzel-vergeben", "Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben."]
  ]);
  const dialogmeldungen = new Map([
    ["recht.fehlt", "Du darfst dieses Kürzel nicht ändern."],
    ["anmeldung.sitzung-erforderlich", "Du darfst dieses Kürzel nicht ändern."],
    ["person.unbekannt", "Diese Person ist unter dem bisherigen Kürzel nicht mehr verfügbar."],
    ["kuerzel.unbestaetigt", "Bestätige die Folgen, bevor du das Kürzel änderst."]
  ]);
  const pruefungFehlgeschlagen = "Die Folgen konnten nicht geprüft werden. Versuche es erneut.";
  const aenderungUnbestaetigt = "Die Änderung konnte nicht bestätigt werden. Lade die Liste neu, bevor du es erneut versuchst.";
  const element = id => document.getElementById(id);
  const dialogDomElement = element("kuerzel-dialog");
  const formularDomElement = dialogDomElement.querySelector("form");
  const neuDomElement = element("kuerzel-neu");
  const hakenDomElement = element("kuerzel-bestaetigen");
  let ziel = null;
  let anfrageKennung = 0;
  let sendet = false;
  let geprueftesKuerzel = null;

  function init() {
    formularDomElement.addEventListener("submit", pruefeFolgen);
    neuDomElement.addEventListener("input", verwirfWarnung);
    hakenDomElement.addEventListener("change", gibAendernFrei);
    element("kuerzel-aendern").addEventListener("click", aendere);
    element("kuerzel-abbrechen").addEventListener("click", brichAb);
    element("kuerzel-neu-laden").addEventListener("click", ladeListeNeu);
    dialogDomElement.addEventListener("cancel", brichAb);
    bausteine.halteFokusImDialog(dialogDomElement);
  }

  // auftrag: { kuerzel, name, ausloeserDomElement, nachErfolg(kuerzel, name), nachNeuLaden(), nachAbgelaufenerSitzung() }
  function oeffne(auftrag) {
    if (dialogDomElement.open) {
      return;
    }

    ziel = auftrag;
    anfrageKennung += 1;
    formularDomElement.reset();
    element("kuerzel-person-name").textContent = String(auftrag.name);
    element("kuerzel-bisher").textContent = String(auftrag.kuerzel);
    zeigeEingabe();
    bausteine.oeffneDialog(dialogDomElement, neuDomElement);
  }

  function verwirf() {
    anfrageKennung += 1;
    sendet = false;
    bausteine.schliesseDialog(dialogDomElement, null);
    ziel = null;
  }

  function brichAb(ereignis) {
    ereignis.preventDefault();
    if (sendet || ziel === null) {
      return;
    }

    anfrageKennung += 1;
    bausteine.schliesseDialog(dialogDomElement, ziel.ausloeserDomElement);
    ziel = null;
  }

  function zeigeEingabe() {
    sendet = false;
    geprueftesKuerzel = null;
    neuDomElement.readOnly = false;
    leereMeldungen();
    element("kuerzel-status").textContent = "";
    element("kuerzel-folgen").hidden = true;
    element("kuerzel-bestaetigung").hidden = true;
    hakenDomElement.checked = false;
    element("kuerzel-pruefen").hidden = false;
    element("kuerzel-pruefen").disabled = false;
    element("kuerzel-aendern").hidden = true;
    element("kuerzel-aendern").disabled = true;
    element("kuerzel-neu-laden").hidden = true;
    element("kuerzel-abbrechen").disabled = false;
  }

  function verwirfWarnung() {
    if (sendet) {
      return;
    }

    anfrageKennung += 1;
    zeigeEingabe();
  }

  function gibAendernFrei() {
    element("kuerzel-aendern").disabled = !hakenDomElement.checked || sendet;
  }

  async function pruefeFolgen(ereignis) {
    ereignis.preventDefault();
    if (sendet || ziel === null) {
      return;
    }

    const auftrag = ziel;
    const neu = neuDomElement.value;
    const kennung = ++anfrageKennung;
    leereMeldungen();
    setzeSendend(true, "Folgen werden geprüft …");
    const antwort = await seite.frage(
      `/api/personen/${encodeURIComponent(auftrag.kuerzel)}/kuerzel-folgen?neu=${encodeURIComponent(neu)}`,
      { headers: { Accept: "application/json" }, cache: "no-store" });
    const istVeraltet = kennung !== anfrageKennung || !dialogDomElement.open;
    if (istVeraltet) {
      return;
    }

    setzeSendend(false, "");
    if (antwort.status === 200) {
      zeigeWarnung(antwort.inhalt, auftrag, neu);
      return;
    }

    zeigeAbweisung(antwort, auftrag, zeigeFehlgeschlagenePruefung);
  }

  async function aendere() {
    const darfSenden = !sendet && ziel !== null && hakenDomElement.checked && geprueftesKuerzel !== null;
    if (!darfSenden) {
      return;
    }

    const auftrag = ziel;
    const neu = geprueftesKuerzel;
    const kennung = ++anfrageKennung;
    leereMeldungen();
    setzeSendend(true, "Kürzel wird geändert …");
    const antwort = await seite.frage(`/api/personen/${encodeURIComponent(auftrag.kuerzel)}/kuerzel`, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ neu, bestaetigt: true })
    });
    const istVeraltet = kennung !== anfrageKennung || !dialogDomElement.open;
    if (istVeraltet) {
      return;
    }

    setzeSendend(false, "");
    if (antwort.status === 200) {
      sendet = false;
      bausteine.schliesseDialog(dialogDomElement, null);
      ziel = null;
      kanbanE.anmeldung.liesKuerzelNeu();
      auftrag.nachErfolg(String(antwort.inhalt.kuerzel), String(antwort.inhalt.name));
      return;
    }

    zeigeAbweisung(antwort, auftrag, zeigeUnbestaetigteAenderung);
  }

  function zeigeAbweisung(antwort, auftrag, zeigeOhneBekanntenCode) {
    if (antwort.status === 401) {
      verwirf();
      auftrag.nachAbgelaufenerSitzung();
      return;
    }

    const code = antwort.inhalt && antwort.inhalt.fehler;
    if (feldmeldungen.has(code)) {
      zeigeEingabe();
      zeigeFeldfehler(feldmeldungen.get(code));
      return;
    }

    if (dialogmeldungen.has(code)) {
      zeigeEingabe();
      zeigeDialogmeldung(dialogmeldungen.get(code));
      return;
    }

    zeigeOhneBekanntenCode();
  }

  function zeigeFehlgeschlagenePruefung() {
    zeigeEingabe();
    zeigeDialogmeldung(pruefungFehlgeschlagen);
  }

  // Ob ein abgebrochener Wechsel geschrieben wurde, weiß der Browser nicht: erst die Liste zeigt den Stand, nie ein blindes zweites Senden.
  function zeigeUnbestaetigteAenderung() {
    neuDomElement.readOnly = true;
    element("kuerzel-folgen").hidden = true;
    element("kuerzel-bestaetigung").hidden = true;
    element("kuerzel-pruefen").hidden = true;
    element("kuerzel-aendern").hidden = true;
    element("kuerzel-neu-laden").hidden = false;
    zeigeDialogmeldung(aenderungUnbestaetigt);
  }

  function ladeListeNeu() {
    const auftrag = ziel;
    anfrageKennung += 1;
    bausteine.schliesseDialog(dialogDomElement, null);
    ziel = null;
    auftrag.nachNeuLaden();
  }

  function zeigeWarnung(folgen, auftrag, neu) {
    geprueftesKuerzel = neu;
    const alt = String(auftrag.kuerzel);
    const listeDomElement = element("kuerzel-folgen-liste");
    const saetze = [zutunSatz(folgen), textSatz(folgen, alt)];
    const istAgent = folgen.art === "agent";
    if (istAgent) {
      saetze.unshift(leereSatz(alt));
    } else {
      saetze.push(leereSatz(alt));
    }

    if (folgen.art === "human" && folgen.mitBenutzer === true) {
      saetze.push([text("Anmeldename und Passwort bleiben unverändert.")]);
    }

    listeDomElement.replaceChildren(...saetze.map(teile => listeneintrag(teile)));
    const sperreDomElement = document.createElement("strong");
    sperreDomElement.append(text("„"), code(alt), text("“ wird nie wieder frei, auch nicht für „"), bdi(String(auftrag.name)), text("“."));
    element("kuerzel-sperre").replaceChildren(sperreDomElement);
    element("kuerzel-folgen").hidden = false;
    element("kuerzel-bestaetigung").hidden = false;
    hakenDomElement.checked = false;
    element("kuerzel-pruefen").hidden = true;
    element("kuerzel-aendern").hidden = false;
    element("kuerzel-aendern").disabled = true;
    element("kuerzel-folgen-titel").focus();
  }

  function zutunSatz(folgen) {
    const anzahl = Number(folgen.zustaendigkeiten);
    if (anzahl === 0) {
      return [text("Keine Zuständigkeiten.")];
    }

    return [text(`Folgt ohne Zutun: ${anzahl} ${mehrzahl(anzahl, "Zuständigkeit", "Zuständigkeiten")}, Rechte, API-Keys und Verlauf.`)];
  }

  function textSatz(folgen, alt) {
    const aufgaben = Number(folgen.aufgabenMitErwaehnung);
    const infobereiche = Number(folgen.infobereicheMitErwaehnung);
    if (aufgaben === 0 && infobereiche === 0) {
      return [text("Keine Erwähnungen von "), code(`@${alt}`), text(" gefunden.")];
    }

    return [text("Bleibt als Text stehen: Erwähnungen von "), code(`@${alt}`),
      text(` in ${aufgaben} ${mehrzahl(aufgaben, "Aufgabe", "Aufgaben")} und ${infobereiche} ${mehrzahl(infobereiche, "Info-Bereich", "Info-Bereichen")}.`)];
  }

  function leereSatz(alt) {
    return [text("Läuft ins Leere: Agenten und Skripte mit „"), code(`X-KanbanE-Wer: ${alt}`), text("“, Adressen und Lesezeichen mit „"),
      code(alt), text("“, Schnelleingaben und Filter mit „"), code(`@${alt}`), text("“.")];
  }

  function mehrzahl(anzahl, einzahl, mehrzahlwort) {
    if (anzahl === 1) {
      return einzahl;
    }

    return mehrzahlwort;
  }

  function listeneintrag(teile) {
    const eintragDomElement = document.createElement("li");
    eintragDomElement.append(...teile);
    return eintragDomElement;
  }

  function text(inhalt) {
    return document.createTextNode(inhalt);
  }

  function code(inhalt) {
    const codeDomElement = document.createElement("code");
    codeDomElement.textContent = inhalt;
    return codeDomElement;
  }

  function bdi(inhalt) {
    const bdiDomElement = document.createElement("bdi");
    bdiDomElement.textContent = inhalt;
    return bdiDomElement;
  }

  function setzeSendend(laeuft, status) {
    sendet = laeuft;
    formularDomElement.setAttribute("aria-busy", String(laeuft));
    neuDomElement.readOnly = laeuft;
    element("kuerzel-pruefen").disabled = laeuft;
    element("kuerzel-abbrechen").disabled = laeuft;
    hakenDomElement.disabled = laeuft;
    element("kuerzel-aendern").disabled = laeuft || !hakenDomElement.checked;
    element("kuerzel-status").textContent = status;
    if (laeuft) {
      element("kuerzel-status").focus();
    }
  }

  function zeigeFeldfehler(meldung) {
    const fehlerDomElement = element("kuerzel-neu-fehler");
    fehlerDomElement.textContent = meldung;
    fehlerDomElement.hidden = false;
    neuDomElement.setAttribute("aria-invalid", "true");
    neuDomElement.focus();
  }

  function zeigeDialogmeldung(meldung) {
    const meldungDomElement = element("kuerzel-dialogmeldung");
    meldungDomElement.textContent = meldung;
    meldungDomElement.hidden = false;
    meldungDomElement.focus();
  }

  function leereMeldungen() {
    element("kuerzel-dialogmeldung").hidden = true;
    element("kuerzel-neu-fehler").hidden = true;
    neuDomElement.removeAttribute("aria-invalid");
  }

  kanbanE.kuerzelAendern = { oeffne, verwirf };
  init();
}());
