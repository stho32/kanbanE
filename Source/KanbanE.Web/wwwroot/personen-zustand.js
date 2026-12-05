(function () {
  "use strict";

  // Stilllegen mit Rückfrage und Zurückholen ohne: ein Weg, höchstens ein Auftrag in der Luft (R00054, Artboard D0015 #stilllegen-*).
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  // Je Code die Teile der Meldung (Text und Elemente); das Kürzel der bedienten Zeile steht in Festbreite (PO #134, 404).
  const abweisungen = new Map([
    ["recht.fehlt", () => ["Du darfst den Zustand dieser Person nicht ändern."]],
    ["person.hat-benutzer", () => ["Diese Person hat einen Benutzer. Sie wird nur stillgelegt, wenn ihr Benutzer in den Einstellungen der Instanz gelöscht wird."]],
    ["person.benutzer-geloescht", () => ["Der Benutzer dieser Person wurde gelöscht. Die Person kann nicht zurückgeholt werden."]],
    ["person.unbekannt", aktuell => ["Unter dem Kürzel „", baueKuerzel(aktuell.kuerzel), "“ gibt es keine Person mehr. Die Liste wurde neu geladen."]]
  ]);
  const element = id => document.getElementById(id);
  const dialogDomElement = element("person-still-dialog");
  const formularDomElement = dialogDomElement.querySelector("form");
  let auftrag = null;
  let sendet = false;
  let sendeKennung = 0;

  function init() {
    element("person-still-abbrechen").addEventListener("click", brichAb);
    dialogDomElement.addEventListener("cancel", brichAb);
    formularDomElement.addEventListener("submit", sendeAusDemDialog);
    bausteine.halteFokusImDialog(dialogDomElement);
  }

  // auftrag: { kuerzel, name, ausloeserDomElement, zeigeStatus(text), sperreSeite(istGesperrt), nachErfolg(text), nachAbweisung(text), nachUnbestaetigt(text),
  //            nachNeuLaden(), nachAbgelaufenerSitzung() }
  function stilllegen(neuerAuftrag) {
    if (sendet || dialogDomElement.open) {
      return;
    }

    auftrag = neuerAuftrag;
    leereDialog();
    setzeTitel(neuerAuftrag);
    bausteine.oeffneDialog(dialogDomElement, element("person-still-abbrechen"));
  }

  function zurueckholen(neuerAuftrag) {
    if (sendet || dialogDomElement.open) {
      return;
    }

    auftrag = neuerAuftrag;
    sende("aktiv");
  }

  function verwirf() {
    sendeKennung += 1;
    sendet = false;
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, null);
    auftrag = null;
  }

  // Der Name steht nur als Text; das Kürzel in Festbreite wie auf dem Artboard.
  function setzeTitel(neuerAuftrag) {
    element("person-still-titel").replaceChildren(`${String(neuerAuftrag.name)} (`, baueKuerzel(neuerAuftrag.kuerzel), ") stilllegen?");
  }

  function baueKuerzel(kuerzel) {
    const kuerzelDomElement = document.createElement("bdi");
    kuerzelDomElement.className = "mono";
    kuerzelDomElement.textContent = String(kuerzel);
    return kuerzelDomElement;
  }

  function leereDialog() {
    bausteine.sperreBeimSenden(formularDomElement, false);
    element("person-still-sendestatus").textContent = "";
  }

  function brichAb(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    const ausloeserDomElement = auftrag.ausloeserDomElement;
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, ausloeserDomElement);
    auftrag = null;
  }

  function sendeAusDemDialog(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    sende("stillgelegt");
  }

  async function sende(zustand) {
    const aktuell = auftrag;
    const kennung = ++sendeKennung;
    zeigeSendend(aktuell, zustand);
    const antwort = await seite.frage(`/api/personen/${encodeURIComponent(aktuell.kuerzel)}/zustand`, {
      method: "PUT",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ zustand: zustand })
    });
    const istVeraltet = kennung !== sendeKennung;
    if (istVeraltet) {
      return;
    }

    beendeSenden(aktuell);
    wendeAntwortAn(antwort, aktuell, zustand);
  }

  function zeigeSendend(aktuell, zustand) {
    sendet = true;
    aktuell.sperreSeite(true);
    const name = `${String(aktuell.name)} (${String(aktuell.kuerzel)})`;
    if (zustand === "stillgelegt") {
      bausteine.sperreBeimSenden(formularDomElement, true);
      element("person-still-sendestatus").textContent = `${name} wird stillgelegt …`;
      return;
    }

    aktuell.ausloeserDomElement.setAttribute("aria-disabled", "true");
    aktuell.zeigeStatus(`${name} wird zurückgeholt …`);
  }

  function beendeSenden(aktuell) {
    sendet = false;
    element("person-still-sendestatus").textContent = "";
    bausteine.sperreBeimSenden(formularDomElement, false);
    aktuell.ausloeserDomElement.removeAttribute("aria-disabled");
    aktuell.sperreSeite(false);
  }

  function wendeAntwortAn(antwort, aktuell, zustand) {
    bausteine.schliesseDialog(dialogDomElement, null);
    auftrag = null;
    if (antwort.status === 200 && antwort.inhalt.zustand === zustand) {
      aktuell.nachErfolg(erfolgstext(aktuell, zustand));
      return;
    }

    if (antwort.status === 401) {
      aktuell.nachAbgelaufenerSitzung();
      return;
    }

    const code = antwort.inhalt.fehler;
    const istBekannteAbweisung = [403, 404, 409].includes(antwort.status) && typeof code === "string" && abweisungen.has(code);
    if (istBekannteAbweisung) {
      aktuell.nachAbweisung(abweisungen.get(code)(aktuell));
      aktuell.nachNeuLaden();
      return;
    }

    aktuell.nachUnbestaetigt(unbestaetigtText(zustand));
  }

  function erfolgstext(aktuell, zustand) {
    const name = `${String(aktuell.name)} (${String(aktuell.kuerzel)})`;
    if (zustand === "stillgelegt") {
      return `${name} ist stillgelegt.`;
    }

    return `${name} ist wieder aktiv.`;
  }

  function unbestaetigtText(zustand) {
    if (zustand === "stillgelegt") {
      return "Das Stilllegen konnte nicht bestätigt werden. Lade die Liste neu, um den Zustand zu prüfen.";
    }

    return "Das Zurückholen konnte nicht bestätigt werden. Lade die Liste neu, um den Zustand zu prüfen.";
  }

  // Solange ein Auftrag in der Luft ist oder die Rückfrage offensteht, nimmt die Seite keinen zweiten an.
  function laeuft() {
    return sendet || dialogDomElement.open;
  }

  kanbanE.personenZustand = { stilllegen, zurueckholen, verwirf, laeuft };
  init();
}());
