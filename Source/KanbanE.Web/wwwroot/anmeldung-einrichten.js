(function () {
  "use strict";

  // Dialog „Anmeldung einrichten“ (R00059, I0206, Artboard D0015): einem abgebildeten Menschen eine Anmeldung einrichten. Er nennt nur Name und Kürzel
  // der Zeile; entscheiden tut der Server bei jedem Aufruf. Das Erstpasswort lebt nur im Feld dieses Dialogs: nach Erfolg, Schließen und pagehide ist es weg,
  // nie in Adresse, Verlauf, Storage oder Protokoll.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const bausteine = kanbanE.maskenbausteine;
  const formhinweis = "1 bis 64 Zeichen: Buchstaben A–Z oder a–z, Ziffern, Punkt, Unterstrich oder Bindestrich. Beginne und ende mit einem Buchstaben oder einer Ziffer.";
  // code → [Feld, Text, Zeile hat sich geändert]. Feld "" heißt: Meldung im Dialog, die Eingaben bleiben stehen; die Liste lädt beim Schließen neu,
  // wenn der Stand der Person betroffen ist.
  const meldungen = new Map([
    ["anmeldename.ungueltig", ["anmeldename", formhinweis, false]],
    ["passwort.zu-kurz", ["passwort", "Das Erstpasswort ist zu kurz. Verwende mindestens 12 Zeichen.", false]],
    ["passwort.zu-lang", ["passwort", "Das Erstpasswort ist zu lang. Verwende höchstens 128 Zeichen.", false]],
    ["benutzer.anmeldename-vergeben", ["anmeldename", "Dieser Anmeldename ist schon vergeben. Wähle einen anderen.", false]],
    ["person.hat-benutzer", ["", "Diese Person hat bereits eine Anmeldung. Schließe den Dialog.", true]],
    ["person.stillgelegt", ["", "Diese Person ist stillgelegt. Schließe den Dialog und prüfe ihren Status in der Liste.", true]],
    ["person.ist-agent", ["", "Diese Person ist ein Agent. Für Agenten lässt sich hier keine Anmeldung einrichten.", true]],
    ["benutzer.geloescht", ["", "Der Benutzer dieser Person wurde gelöscht. Hier lässt sich keine Anmeldung einrichten.", true]],
    ["person.unbekannt", ["", "Diese Person wurde nicht gefunden. Prüfe die Personenliste.", true]],
    ["recht.fehlt", ["", "Du darfst keine Anmeldung einrichten.", false]],
    ["anmeldung.sitzung-erforderlich", ["", "Du darfst keine Anmeldung einrichten.", false]],
    ["anfrage.ungueltig", ["", "Die Angaben konnten nicht verarbeitet werden. Prüfe deine Eingaben.", false]],
    ["anfrage.zu-gross", ["", "Die Angaben konnten nicht verarbeitet werden. Prüfe deine Eingaben.", false]],
    ["anfrage.kein-json", ["", "Die Angaben konnten nicht verarbeitet werden. Prüfe deine Eingaben.", false]],
    ["anfrage.zu-langsam", ["", "Die Übertragung hat zu lange gedauert. Sende die Angaben erneut.", false]]
  ]);
  const nichtBestaetigt = "Die Einrichtung konnte nicht bestätigt werden. Schließe den Dialog und prüfe in der Liste, ob die Anmeldung eingerichtet wurde.";
  const element = id => document.getElementById(id);
  const dialogDomElement = element("einrichten-dialog");
  const formularDomElement = dialogDomElement.querySelector("form");
  const anmeldenameDomElement = element("einrichten-anmeldename");
  const passwortDomElement = element("einrichten-passwort");
  const passwortfeld = bausteine.baueVorschlagsfeld({
    feldDomElement: passwortDomElement,
    hilfeDomElement: element("einrichten-passwort-hilfe"),
    erzeugenDomElement: element("einrichten-vorschlag-erzeugen"),
    kopierenDomElement: element("einrichten-vorschlag-kopieren"),
    statusDomElement: element("einrichten-vorschlag-status"),
    erzeugtHilfe: "20 Zeichen erzeugt. Kopiere das Erstpasswort, bevor du die Anmeldung einrichtest.",
    kopierfehler: "Kopieren hat nicht geklappt. Kopiere das Erstpasswort aus dem Feld."
  });
  let ziel = null;
  let sendet = false;
  let sendeKennung = 0;
  let listeNeuLaden = false;

  function init() {
    element("einrichten-abbrechen").addEventListener("click", schliesse);
    dialogDomElement.addEventListener("cancel", schliesse);
    formularDomElement.addEventListener("submit", sende);
    window.addEventListener("pagehide", verwirf);
    bausteine.halteFokusImDialog(dialogDomElement);
  }

  // auftrag: { kuerzel, name, ausloeserDomElement, nachErfolg(name, kuerzel), nachNeuLaden(), nachAbgelaufenerSitzung() }
  function oeffne(auftrag) {
    if (dialogDomElement.open) {
      return;
    }

    ziel = auftrag;
    listeNeuLaden = false;
    leereDialog();
    element("einrichten-name").textContent = auftrag.name;
    element("einrichten-kuerzel").textContent = auftrag.kuerzel;
    element("einrichten-wechsel-name").textContent = auftrag.name;
    bausteine.oeffneDialog(dialogDomElement, anmeldenameDomElement);
  }

  // Beim Verlassen der Seite und bei jedem Abbruch von außen: das Erstpasswort ist weg, späte Antworten zeigen nichts mehr.
  function verwirf() {
    sendeKennung += 1;
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, null);
    ziel = null;
  }

  function leereDialog() {
    formularDomElement.reset();
    anmeldenameDomElement.value = "";
    passwortfeld.leere();
    leereMeldungen();
    setzeSendend(false);
    element("einrichten-senden").hidden = false;
    element("einrichten-abbrechen").textContent = "Abbrechen";
  }

  function schliesse(ereignis) {
    ereignis.preventDefault();
    if (sendet || ziel === null) {
      return;
    }

    const auftrag = ziel;
    const mussNeuLaden = listeNeuLaden;
    sendeKennung += 1;
    leereDialog();
    bausteine.schliesseDialog(dialogDomElement, auftrag.ausloeserDomElement);
    ziel = null;
    if (mussNeuLaden) {
      auftrag.nachNeuLaden();
    }
  }

  async function sende(ereignis) {
    ereignis.preventDefault();
    const istSendbar = !sendet && dialogDomElement.open && !element("einrichten-senden").hidden;
    if (!istSendbar) {
      return;
    }

    leereMeldungen();
    const auftrag = ziel;
    const kennung = ++sendeKennung;
    setzeSendend(true);
    const antwort = await seite.frage(`/api/personen/${encodeURIComponent(auftrag.kuerzel)}/anmeldung`, {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ anmeldename: anmeldenameDomElement.value, passwort: passwortDomElement.value })
    });
    const istVeraltet = kennung !== sendeKennung || !dialogDomElement.open;
    if (istVeraltet) {
      return;
    }

    setzeSendend(false);
    wendeAntwortAn(antwort, auftrag);
  }

  function wendeAntwortAn(antwort, auftrag) {
    if (antwort.status === 201) {
      leereDialog();
      bausteine.schliesseDialog(dialogDomElement, null);
      ziel = null;
      auftrag.nachErfolg(auftrag.name, auftrag.kuerzel);
      return;
    }

    if (antwort.status === 401) {
      verwirf();
      auftrag.nachAbgelaufenerSitzung();
      return;
    }

    zeigeAbweisung(antwort);
  }

  function zeigeAbweisung(antwort) {
    const code = typeof antwort.inhalt?.fehler === "string" ? antwort.inhalt.fehler : "";
    const hatKeinenCode = code === "";
    if (antwort.status === 0 || antwort.status >= 500 || hatKeinenCode) {
      zeigeUnbestaetigt();
      return;
    }

    const bekannt = meldungen.get(code) ?? (antwort.status === 403 ? meldungen.get("recht.fehlt") : undefined);
    if (bekannt === undefined) {
      // Ein Code, den die Maske nicht kennt, steht mit seinem Code im Dialog, nie leer; betrifft er den Stand der Person, lädt Schließen die Liste neu.
      const betrifftDiePerson = antwort.status === 404 || antwort.status === 409;
      zeigeDialogmeldung(bausteine.bildeFehlermeldung(meldungen, code, "Die Anmeldung konnte nicht eingerichtet werden.").text);
      if (betrifftDiePerson) {
        listeNeuLaden = true;
        beendeEingabe();
      }
      return;
    }

    const [feld, text, hatSichGeaendert] = bekannt;
    if (hatSichGeaendert) {
      listeNeuLaden = true;
    }

    if (feld === "anmeldename") {
      zeigeFeldfehler(element("einrichten-anmeldename-fehler"), anmeldenameDomElement, text);
      return;
    }

    if (feld === "passwort") {
      zeigeFeldfehler(element("einrichten-passwort-fehler"), passwortDomElement, text);
      return;
    }

    zeigeDialogmeldung(text);
    if (hatSichGeaendert || antwort.status === 403) {
      beendeEingabe();
    }
  }

  // Nicht bestätigt: kein erneutes Senden, die neu geladene Liste zeigt den wahren Stand.
  function zeigeUnbestaetigt() {
    listeNeuLaden = true;
    zeigeDialogmeldung(nichtBestaetigt);
    beendeEingabe();
  }

  function beendeEingabe() {
    element("einrichten-senden").hidden = true;
    element("einrichten-abbrechen").textContent = "Schließen";
  }

  function zeigeDialogmeldung(text) {
    const meldungDomElement = element("einrichten-meldung");
    meldungDomElement.textContent = text;
    meldungDomElement.hidden = false;
    meldungDomElement.focus();
  }

  function zeigeFeldfehler(fehlerDomElement, eingabeDomElement, text) {
    fehlerDomElement.textContent = text;
    fehlerDomElement.hidden = false;
    eingabeDomElement.setAttribute("aria-invalid", "true");
    eingabeDomElement.focus();
  }

  function leereMeldungen() {
    element("einrichten-meldung").hidden = true;
    for (const [fehlerId, eingabeDomElement] of [["einrichten-anmeldename-fehler", anmeldenameDomElement], ["einrichten-passwort-fehler", passwortDomElement]]) {
      element(fehlerId).hidden = true;
      eingabeDomElement.removeAttribute("aria-invalid");
    }
  }

  function setzeSendend(laeuft) {
    sendet = laeuft;
    bausteine.sperreBeimSenden(formularDomElement, laeuft);
    passwortfeld.sperre(laeuft);
    if (laeuft) {
      element("einrichten-sendestatus").textContent = "Anmeldung wird eingerichtet …";
      return;
    }

    element("einrichten-sendestatus").textContent = "";
  }

  kanbanE.anmeldungEinrichten = { oeffne, verwirf };
  init();
}());
