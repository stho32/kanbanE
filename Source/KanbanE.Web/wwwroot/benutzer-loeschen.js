(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  const meldungen = new Map([
    ["benutzer.unbekannt", ["", "Diesen Benutzer gibt es nicht mehr. Die Liste wurde neu geladen."]],
    ["benutzer.superadmin-nicht-loeschbar", ["", "Den Superadmin kann niemand löschen."]],
    ["recht.fehlt", ["", "Nur der Superadmin darf Benutzer löschen."]]
  ]);
  const element = id => document.getElementById(id);
  const dialogDomElement = element("benutzer-loeschen-dialog");
  const formularDomElement = dialogDomElement.querySelector("form");
  let ziel = null;
  let sendet = false;
  let sendeKennung = 0;

  function init() {
    element("benutzer-loeschen-abbrechen").addEventListener("click", brichAb);
    dialogDomElement.addEventListener("cancel", brichAb);
    formularDomElement.addEventListener("submit", sende);
    bausteine.halteFokusImDialog(dialogDomElement);
  }

  // auftrag: { kuerzel, name, ausloeserDomElement, nachErfolg(name), nachBereitsGeloescht(), nachUnbekannt(), nachAbgelaufenerSitzung() }
  function oeffne(auftrag) {
    if (dialogDomElement.open) {
      return;
    }

    ziel = auftrag;
    leereDialog();
    element("benutzer-loeschen-titel").textContent = `${auftrag.name} (${auftrag.kuerzel}) löschen?`;
    bausteine.oeffneDialog(dialogDomElement, element("benutzer-loeschen-abbrechen"));
  }

  function verwirf() {
    sendeKennung += 1;
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, null);
    ziel = null;
  }

  function leereDialog() {
    element("benutzer-loeschen-meldung").hidden = true;
    setzeSendend(false);
    element("benutzer-loeschen-senden").hidden = false;
    element("benutzer-loeschen-abbrechen").textContent = "Abbrechen";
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

    element("benutzer-loeschen-meldung").hidden = true;
    const auftrag = ziel;
    const kennung = ++sendeKennung;
    setzeSendend(true);
    const antwort = await seite.frage(`/api/benutzer/${encodeURIComponent(auftrag.kuerzel)}`, {
      method: "DELETE",
      headers: { Accept: "application/json" }
    });
    const istVeraltet = kennung !== sendeKennung || !dialogDomElement.open;
    if (istVeraltet) {
      return;
    }

    setzeSendend(false);
    wendeAntwortAn(antwort, auftrag);
  }

  function wendeAntwortAn(antwort, auftrag) {
    if (antwort.status === 200) {
      verwirf();
      auftrag.nachErfolg(auftrag.name);
      return;
    }

    if (antwort.status === 401) {
      verwirf();
      auftrag.nachAbgelaufenerSitzung();
      return;
    }

    const istBereitsGeloescht = antwort.status === 409 && antwort.inhalt.fehler === "benutzer.geloescht";
    if (istBereitsGeloescht) {
      verwirf();
      auftrag.nachBereitsGeloescht();
      return;
    }

    if (antwort.status === 403 || antwort.status === 404 || antwort.status === 409) {
      element("benutzer-loeschen-senden").hidden = true;
      element("benutzer-loeschen-abbrechen").textContent = "Schließen";
    }

    if (antwort.status === 404) {
      auftrag.nachUnbekannt();
    }

    zeigeAbweisung(antwort);
  }

  function zeigeAbweisung(antwort) {
    if (antwort.status === 0) {
      zeigeDialogmeldung("Löschen fehlgeschlagen. Der Benutzer ist unverändert. Prüfe die Verbindung und versuche es erneut.");
      return;
    }

    let code = antwort.inhalt.fehler;
    if (typeof code !== "string" || code === "") {
      code = `http-${antwort.status}`;
    }

    zeigeDialogmeldung(bausteine.bildeFehlermeldung(meldungen, code, "Der Benutzer konnte nicht gelöscht werden.").text);
  }

  function zeigeDialogmeldung(text) {
    const meldungDomElement = element("benutzer-loeschen-meldung");
    meldungDomElement.textContent = text;
    meldungDomElement.hidden = false;
    meldungDomElement.focus();
  }

  // Gesperrt über aria-disabled statt disabled: ein deaktivierter Knopf verlöre den Fokus an den Seitenkörper (WCAG 2.4.3);
  // die Sperre selbst hält „sendet“ in sende und brichAb.
  function setzeSendend(laeuft) {
    sendet = laeuft;
    formularDomElement.setAttribute("aria-busy", String(laeuft));
    element("benutzer-loeschen-senden").setAttribute("aria-disabled", String(laeuft));
    element("benutzer-loeschen-abbrechen").setAttribute("aria-disabled", String(laeuft));
    if (laeuft) {
      element("benutzer-loeschen-sendestatus").textContent = "Benutzer wird gelöscht …";
      return;
    }

    element("benutzer-loeschen-sendestatus").textContent = "";
  }

  kanbanE.benutzerLoeschen = { oeffne, verwirf };
  init();
}());
