(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  const meldungen = new Map([
    ["passwort.zu-kurz", ["passwort", "Das Passwort ist zu kurz. Verwende mindestens 12 Zeichen."]],
    ["passwort.zu-lang", ["passwort", "Das Passwort ist zu lang. Verwende höchstens 128 Zeichen."]],
    ["anfrage.ungueltig", ["passwort", "Das Passwort konnte nicht gelesen werden. Gib es erneut ein."]],
    ["anfrage.zu-langsam", ["", "Die Übertragung hat zu lange gedauert. Sende das Passwort erneut."]],
    ["benutzer.unbekannt", ["", "Diesen Benutzer gibt es nicht mehr. Die Liste wurde neu geladen."]],
    ["benutzer.superadmin-nur-notweg", ["", "Das Passwort des Superadmin ändert nur er selbst oder der Notweg am Server."]],
    ["benutzer.geloescht", ["", "Dieser Benutzer wurde gelöscht. Die Liste wurde neu geladen."]],
    ["recht.fehlt", ["", "Nur der Superadmin darf Passwörter setzen."]]
  ]);
  const element = id => document.getElementById(id);
  const dialogDomElement = element("benutzer-neusetzen-dialog");
  const formularDomElement = dialogDomElement.querySelector("form");
  const passwortDomElement = element("benutzer-neues-passwort");
  const passwortfeld = bausteine.baueVorschlagsfeld({
    feldDomElement: passwortDomElement,
    hilfeDomElement: element("benutzer-neues-passwort-hilfe"),
    erzeugenDomElement: element("benutzer-neusetzen-vorschlag-erzeugen"),
    kopierenDomElement: element("benutzer-neusetzen-vorschlag-kopieren"),
    statusDomElement: element("benutzer-neusetzen-vorschlag-status")
  });
  let ziel = null;
  let sendet = false;
  let sendeKennung = 0;

  function init() {
    element("benutzer-neusetzen-abbrechen").addEventListener("click", brichAb);
    dialogDomElement.addEventListener("cancel", brichAb);
    formularDomElement.addEventListener("submit", sende);
    bausteine.halteFokusImDialog(dialogDomElement);
  }

  // auftrag: { kuerzel, name, ausloeserDomElement, nachErfolg(name), nachUnbekannt(), nachAbgelaufenerSitzung() }
  function oeffne(auftrag) {
    if (dialogDomElement.open) {
      return;
    }

    ziel = auftrag;
    leereDialog();
    element("benutzer-neusetzen-titel").textContent = `Passwort neu setzen · ${auftrag.name} (${auftrag.kuerzel})`;
    element("benutzer-neusetzen-hinweis").textContent =
      `${auftrag.name} muss das neue Passwort bei der nächsten Anmeldung ersetzen. Alle seine Sitzungen enden. ` +
      "Die API-Keys des Benutzers pausieren, bis er das Passwort geändert hat.";
    bausteine.oeffneDialog(dialogDomElement, passwortDomElement);
  }

  function verwirf() {
    sendeKennung += 1;
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, null);
    ziel = null;
  }

  function leereDialog() {
    formularDomElement.reset();
    passwortfeld.leere();
    leereMeldungen();
    setzeSendend(false);
    element("benutzer-neusetzen-senden").hidden = false;
    element("benutzer-neusetzen-abbrechen").textContent = "Abbrechen";
  }

  function brichAb(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    const ausloeserDomElement = ziel.ausloeserDomElement;
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, ausloeserDomElement);
  }

  async function sende(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    leereMeldungen();
    const auftrag = ziel;
    const kennung = ++sendeKennung;
    setzeSendend(true);
    const antwort = await seite.frage(`/api/benutzer/${encodeURIComponent(auftrag.kuerzel)}/passwort`, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ neues: passwortDomElement.value })
    });
    const istVeraltet = kennung !== sendeKennung || !dialogDomElement.open;
    if (istVeraltet) {
      return;
    }

    setzeSendend(false);
    wendeAntwortAn(antwort, auftrag);
  }

  function wendeAntwortAn(antwort, auftrag) {
    if (antwort.status === 204) {
      leereDialog();
      bausteine.schliesseDialog(dialogDomElement, null);
      auftrag.nachErfolg(auftrag.name);
      return;
    }

    if (antwort.status === 401) {
      verwirf();
      auftrag.nachAbgelaufenerSitzung();
      return;
    }

    // Nach einem Formfehler kann die Eingabe korrigiert, nach einem Übertragungsfehler erneut gesendet werden.
    const behaeltEingabe = antwort.status === 400 || antwort.status === 408 || antwort.status === 0;
    if (!behaeltEingabe) {
      passwortfeld.leere();
    }

    if (antwort.status === 403 || antwort.status === 409 || antwort.status === 404) {
      element("benutzer-neusetzen-senden").hidden = true;
      element("benutzer-neusetzen-abbrechen").textContent = "Schließen";
    }

    // Unbekannt oder inzwischen gelöscht: die Zeile hat sich geändert, also die Liste neu laden.
    const zeileHatSichGeaendert = antwort.status === 404 || (antwort.status === 409 && antwort.inhalt.fehler === "benutzer.geloescht");
    if (zeileHatSichGeaendert) {
      auftrag.nachUnbekannt();
    }

    zeigeAbweisung(antwort);
  }

  function zeigeAbweisung(antwort) {
    if (antwort.status === 0) {
      zeigeDialogmeldung("Passwort setzen fehlgeschlagen. Prüfe die Verbindung und sende erneut.");
      return;
    }

    let code = antwort.inhalt.fehler;
    if (typeof code !== "string" || code === "") {
      code = `http-${antwort.status}`;
    }

    const meldung = bausteine.bildeFehlermeldung(meldungen, code, "Das Passwort konnte nicht gesetzt werden.");
    if (meldung.feld === "") {
      zeigeDialogmeldung(meldung.text);
      return;
    }

    zeigeFeldfehler(meldung.text);
  }

  function zeigeDialogmeldung(text) {
    const meldungDomElement = element("benutzer-neusetzen-meldung");
    meldungDomElement.textContent = text;
    meldungDomElement.hidden = false;
    meldungDomElement.focus();
  }

  function zeigeFeldfehler(text) {
    const fehlerDomElement = element("benutzer-neues-passwort-fehler");
    fehlerDomElement.textContent = text;
    fehlerDomElement.hidden = false;
    passwortDomElement.setAttribute("aria-invalid", "true");
    passwortDomElement.focus();
  }

  function leereMeldungen() {
    element("benutzer-neusetzen-meldung").hidden = true;
    element("benutzer-neues-passwort-fehler").hidden = true;
    passwortDomElement.removeAttribute("aria-invalid");
  }

  function setzeSendend(laeuft) {
    sendet = laeuft;
    bausteine.sperreBeimSenden(formularDomElement, laeuft);
    passwortfeld.sperre(laeuft);
    if (laeuft) {
      element("benutzer-neusetzen-sendestatus").textContent = "Passwort wird gesetzt …";
      return;
    }

    element("benutzer-neusetzen-sendestatus").textContent = "";
  }

  kanbanE.passwortNeuSetzen = { oeffne, verwirf };
  init();
}());
