(function () {
  "use strict";

  // Abschnitt „Herkunft“ im Aufgabenfenster (R00047, Artboard D0011 #herkunft-*, PO #108): Herkünfte als Text, Hinzufügen über
  // Anwendung und Verweis, Entfernen ohne Rückfrage mit Hinweis „Rückgängig“. Fremder Text nur über textContent und Attribute; das
  // Element geht nur über encodeURIComponent in den Pfad — sonst würde ein gespeicherter Verweis zu einem anderen API-Weg
  // (Angriffsmatrix I0108 O3).
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const HOECHSTENS = 100;
  const WORTLAUT = {
    titel: "Herkunft",
    leer: "Keine Herkunft",
    hinzufuegen: "Herkunft hinzufügen",
    anwendung: "Anwendung",
    anwendungWaehlen: "Anwendung wählen",
    verweis: "Verweis",
    hilfe: "Enter fügt hinzu · Esc verwirft.",
    knopf: "Hinzufügen",
    knopfSendet: "Fügt hinzu …",
    verwerfen: "Verwerfen",
    entfernen: "Entfernen",
    hinzugefuegt: "Herkunft hinzugefügt.",
    ohneAnwendung: "Keine Anwendung registriert. Erst wenn eine Anwendung registriert ist, kannst du eine Herkunft hinzufügen.",
    verweisUngueltig: "Der Verweis braucht 1 bis 100 Zeichen und darf keine Leer-, Steuer- oder Formatzeichen enthalten.",
    auswahlFehlt: "Wähle eine registrierte Anwendung.",
    anwendungUnbekannt: "Diese Anwendung ist nicht mehr registriert. Wähle eine andere Anwendung.",
    bisherigesKuerzelUnbekannt: "Diese Herkunft konnte unter dem bisherigen Anwendungskürzel nicht entfernt werden.",
    zuViele: "Höchstens 20 Herkünfte. Entferne zuerst eine Herkunft.",
    anfrageUngueltig: "Die Anfrage war ungültig. Bitte versuche es erneut.",
    ohneRecht: "Du darfst die Herkunft dieser Aufgabe nicht mehr ändern.",
    weg: "Die Aufgabe ist nicht mehr verfügbar.",
    unbestaetigt: {
      hinzufuegen: "Das Hinzufügen konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten.",
      entfernen: "Das Entfernen konnte nicht bestätigt werden.",
      rueckgaengig: "Das Wiederherstellen konnte nicht bestätigt werden."
    },
    sendet: {
      hinzufuegen: "Herkunft wird hinzugefügt …",
      entfernen: "Herkunft wird entfernt …",
      rueckgaengig: "Herkunft wird wiederhergestellt …"
    },
    rueckgaengig: "Rückgängig",
    hinweisSchliessen: "Hinweis schließen",
    wiederhergestellt: "Herkunft wiederhergestellt.",
    fremdeAenderung: "Die Aufgabe wurde inzwischen geändert. Dein Entwurf bleibt erhalten.",
    rueckfrage: "Entwurf verwerfen?",
    rueckfrageText: "Deine Änderungen sind noch nicht gespeichert.",
    weiter: "Weiter bearbeiten",
    entwurfVerwerfen: "Entwurf verwerfen"
  };
  // Regel in zwei Sprachen: wie Aufgabenherkunftspruefung im Server — Leerraum (White_Space), Steuer- (Cc), Format- (Cf) und
  // unpaarige Ersatzzeichen (Cs) sind verboten, gezählt wird in Codepunkten.
  const VERBOTEN = /[\p{White_Space}\p{Cc}\p{Cf}\p{Cs}]/u;
  let zustand = null;

  function pruefeVerweis(verweis) {
    if (typeof verweis !== "string" || VERBOTEN.test(verweis)) {
      return false;
    }

    let laenge = 0;
    for (const codepunkt of verweis) {
      laenge += 1;
    }

    return laenge >= 1 && laenge <= HOECHSTENS;
  }

  function elementText(eintrag) {
    return eintrag.anwendung + ":" + eintrag.verweis;
  }

  // Der einzige Ort, der einen Herkunftsweg baut: die Kennung aus der geprüften Adresse, das Element genau einmal kodiert.
  function herkunftsweg(kennung, eintrag) {
    return "/api/aufgaben/" + kennung + "/herkunft/" + encodeURIComponent(elementText(eintrag));
  }

  function zeige(platzDomElement, aufgabe) {
    vergiss();
    zustand = {
      kennung: kanbanE.aufgabenfenster.pruefeKennung(aufgabe.id),
      platz: platzDomElement,
      eintraege: liesEintraege(aufgabe),
      version: aufgabe.version,
      darfBearbeiten: aufgabe.darfBearbeiten === true,
      anwendungen: null,
      formular: null,
      sendet: null,
      hinweis: null,
      meldung: null,
      status: "",
      lauf: 0
    };
    platzDomElement.className = "herkunft-modul";
    platzDomElement.setAttribute("aria-labelledby", "aufgabe-herkunft-titel");
    baueGeruest();
    zeichne(null);
    if (zustand.darfBearbeiten) {
      ladeAnwendungen(zustand);
    }
  }

  function liesEintraege(aufgabe) {
    if (!Array.isArray(aufgabe.herkunft)) {
      return [];
    }

    return aufgabe.herkunft.filter(eintrag => typeof eintrag.anwendung === "string" && typeof eintrag.verweis === "string")
      .map(eintrag => ({ anwendung: eintrag.anwendung, verweis: eintrag.verweis }));
  }

  function vergiss() {
    if (zustand !== null) {
      zustand.lauf += 1;
    }

    zustand = null;
  }

  function baueGeruest() {
    const titelDomElement = document.createElement("h3");
    titelDomElement.id = "aufgabe-herkunft-titel";
    titelDomElement.textContent = WORTLAUT.titel;
    titelDomElement.tabIndex = -1;
    const statusDomElement = document.createElement("p");
    statusDomElement.id = "aufgabe-herkunft-status";
    statusDomElement.className = "herkunft-leise";
    statusDomElement.setAttribute("role", "status");
    const meldungDomElement = document.createElement("p");
    meldungDomElement.id = "aufgabe-herkunft-meldung";
    meldungDomElement.className = "aufgabe-fehler herkunft-meldung";
    meldungDomElement.setAttribute("role", "alert");
    meldungDomElement.tabIndex = -1;
    const formularplatzDomElement = document.createElement("div");
    formularplatzDomElement.className = "herkunft-formularplatz";
    const listenplatzDomElement = document.createElement("div");
    listenplatzDomElement.className = "herkunft-listenplatz";
    const ausloeserplatzDomElement = document.createElement("div");
    ausloeserplatzDomElement.className = "herkunft-ausloeserplatz";
    const hinweisplatzDomElement = document.createElement("div");
    hinweisplatzDomElement.className = "herkunft-hinweisplatz";
    zustand.platz.replaceChildren(titelDomElement, statusDomElement, meldungDomElement, formularplatzDomElement, listenplatzDomElement,
      ausloeserplatzDomElement, hinweisplatzDomElement);
  }

  // Der Abschnitt entsteht, bevor das Fenster ihn einhängt: gesucht wird im eigenen Platz, nie im Dokument.
  function imAbschnitt(id) {
    return zustand.platz.querySelector("#" + id);
  }

  function teil(klasse) {
    return zustand.platz.querySelector("." + klasse);
  }

  // Zeichnet alles außer einem offenen Formular neu (das Feld behält Wert, Cursor und Fokus); der Fokus folgt einem Inhaltsschlüssel,
  // und was im Abschnitt lag, bleibt im Abschnitt, auch wenn sein Element wegfällt.
  function zeichne(fokusziel) {
    const hatteFokus = zustand.platz.contains(document.activeElement);
    const statusDomElement = imAbschnitt("aufgabe-herkunft-status");
    statusDomElement.textContent = zustand.status;
    statusDomElement.hidden = zustand.status === "";
    const meldungDomElement = imAbschnitt("aufgabe-herkunft-meldung");
    meldungDomElement.textContent = zustand.meldung || "";
    meldungDomElement.hidden = !zustand.meldung;
    zeichneListe();
    zeichneAusloeser();
    zeichneHinweis();
    if (zustand.formular !== null) {
      zeichneFormularzustand();
    } else {
      teil("herkunft-formularplatz").replaceChildren();
    }

    fokussiere(fokusziel);
    const verlorFokus = hatteFokus && !zustand.platz.contains(document.activeElement);
    if (verlorFokus) {
      ersatzziel().focus();
    }
  }

  function zeichneListe() {
    const platzDomElement = teil("herkunft-listenplatz");
    platzDomElement.setAttribute("aria-busy", String(zustand.sendet !== null));
    if (zustand.eintraege.length === 0) {
      const leerDomElement = document.createElement("p");
      leerDomElement.className = "herkunft-leise";
      leerDomElement.textContent = WORTLAUT.leer;
      platzDomElement.replaceChildren(leerDomElement);
      return;
    }

    const listeDomElement = document.createElement("ul");
    listeDomElement.className = "herkunft-liste";
    listeDomElement.setAttribute("role", "list");
    zustand.eintraege.forEach(eintrag => listeDomElement.append(baueEintrag(eintrag)));
    platzDomElement.replaceChildren(listeDomElement);
  }

  function baueEintrag(eintrag) {
    const zeileDomElement = document.createElement("li");
    const wertDomElement = document.createElement("bdi");
    wertDomElement.className = "herkunft-wert mono";
    wertDomElement.textContent = elementText(eintrag);
    zeileDomElement.append(wertDomElement);
    if (zustand.darfBearbeiten) {
      const entfernenDomElement = baueKnopf(WORTLAUT.entfernen, () => entferne(eintrag));
      entfernenDomElement.classList.add("herkunft-entfernen");
      entfernenDomElement.dataset.element = elementText(eintrag);
      entfernenDomElement.setAttribute("aria-label", "Herkunft " + elementText(eintrag) + " entfernen");
      zeileDomElement.append(entfernenDomElement);
    }

    return zeileDomElement;
  }

  function baueKnopf(text, beiKlick) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.className = "aufgabe-knopf";
    knopfDomElement.textContent = text;
    // aria-disabled statt disabled: ein gesperrter Knopf behält den Fokus (WCAG 2.4.3); gesperrt prüft der Klick selbst.
    knopfDomElement.setAttribute("aria-disabled", String(zustand.sendet !== null));
    knopfDomElement.addEventListener("click", beiKlick);
    return knopfDomElement;
  }

  function zeichneAusloeser() {
    const platzDomElement = teil("herkunft-ausloeserplatz");
    const zeigtNichts = !zustand.darfBearbeiten || zustand.anwendungen === null;
    if (zeigtNichts) {
      platzDomElement.replaceChildren();
      return;
    }

    // Der Leerhinweis steht auch neben einem offenen Formular: fällt die letzte Anwendung weg, erklärt er die leere Auswahl (UX #108 M4).
    if (zustand.anwendungen.length === 0) {
      const hinweisDomElement = document.createElement("p");
      hinweisDomElement.className = "herkunft-leise herkunft-ohne-anwendung";
      hinweisDomElement.textContent = WORTLAUT.ohneAnwendung;
      platzDomElement.replaceChildren(hinweisDomElement);
      return;
    }

    if (zustand.formular !== null) {
      platzDomElement.replaceChildren();
      return;
    }

    const ausloeserDomElement = baueKnopf(WORTLAUT.hinzufuegen, oeffneFormular);
    ausloeserDomElement.classList.add("herkunft-aktion", "herkunft-ausloeser");
    platzDomElement.replaceChildren(ausloeserDomElement);
  }

  function zeichneHinweis() {
    const platzDomElement = teil("herkunft-hinweisplatz");
    if (zustand.hinweis === null) {
      platzDomElement.replaceChildren();
      return;
    }

    const hinweisDomElement = document.createElement("div");
    hinweisDomElement.className = "herkunft-hinweis";
    hinweisDomElement.setAttribute("role", "group");
    hinweisDomElement.setAttribute("aria-label", "Hinweis zur Entfernung");
    const textDomElement = document.createElement("p");
    textDomElement.id = "aufgabe-herkunft-hinweis";
    textDomElement.setAttribute("role", "status");
    const wertDomElement = document.createElement("bdi");
    wertDomElement.className = "mono";
    wertDomElement.textContent = elementText(zustand.hinweis);
    textDomElement.append("Herkunft ", wertDomElement, " entfernt.");
    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "herkunft-hinweis-aktionen";
    const rueckgaengigDomElement = baueKnopf(WORTLAUT.rueckgaengig, macheRueckgaengig);
    rueckgaengigDomElement.classList.add("herkunft-rueckgaengig");
    rueckgaengigDomElement.setAttribute("aria-describedby", "aufgabe-herkunft-hinweis");
    const schliessenDomElement = baueKnopf("", schliesseHinweis);
    schliessenDomElement.classList.add("aufgabe-x", "herkunft-hinweis-schliessen");
    schliessenDomElement.setAttribute("aria-label", WORTLAUT.hinweisSchliessen);
    schliessenDomElement.title = WORTLAUT.hinweisSchliessen + " (Esc)";
    const kreuzDomElement = document.createElement("span");
    kreuzDomElement.setAttribute("aria-hidden", "true");
    kreuzDomElement.textContent = "✕";
    schliessenDomElement.append(kreuzDomElement);
    aktionenDomElement.append(rueckgaengigDomElement, schliessenDomElement);
    hinweisDomElement.append(textDomElement, aktionenDomElement);
    platzDomElement.replaceChildren(hinweisDomElement);
  }

  // Fokusziele als Inhaltsschlüssel (nie als Listenposition): „entfernen:<element>“, „ausloeser“, „verweis“, „auswahl“, „rueckgaengig“,
  // „hinweisSchliessen“. Fehlt das Ziel nach dem Neuzeichnen, nimmt ein Ersatzziel im Abschnitt den Fokus — nie BODY (PO #101).
  function fokussiere(fokusziel) {
    if (fokusziel === null) {
      return;
    }

    let zielDomElement = null;
    if (fokusziel.startsWith("entfernen:")) {
      const element = fokusziel.slice("entfernen:".length);
      zielDomElement = Array.from(zustand.platz.querySelectorAll(".herkunft-entfernen")).find(knopf => knopf.dataset.element === element) || null;
    } else if (fokusziel === "ausloeser") {
      zielDomElement = zustand.platz.querySelector(".herkunft-ausloeser") || imAbschnitt("aufgabe-herkunft-verweis");
    } else if (fokusziel === "verweis") {
      zielDomElement = imAbschnitt("aufgabe-herkunft-verweis");
    } else if (fokusziel === "auswahl") {
      zielDomElement = imAbschnitt("aufgabe-herkunft-auswahl");
    } else if (fokusziel === "rueckgaengig") {
      zielDomElement = zustand.platz.querySelector(".herkunft-rueckgaengig");
    } else if (fokusziel === "hinweisSchliessen") {
      zielDomElement = zustand.platz.querySelector(".herkunft-hinweis-schliessen");
    }

    if (zielDomElement === null) {
      zielDomElement = ersatzziel();
    }

    zielDomElement.focus();
  }

  // Erst ein Bedienelement, sonst die Meldung (sie sagt, warum die Aktionen fehlen), sonst die Überschrift des Abschnitts.
  function ersatzziel() {
    const bedienDomElement = zustand.platz.querySelector(".herkunft-ausloeser, .herkunft-entfernen");
    if (bedienDomElement !== null) {
      return bedienDomElement;
    }

    const meldungDomElement = imAbschnitt("aufgabe-herkunft-meldung");
    if (!meldungDomElement.hidden) {
      return meldungDomElement;
    }

    return imAbschnitt("aufgabe-herkunft-titel");
  }

  function sinnvollesZiel() {
    const ersterDomElement = zustand.platz.querySelector(".herkunft-ausloeser, #aufgabe-herkunft-verweis, .herkunft-entfernen");
    if (ersterDomElement === null) {
      return null;
    }

    if (ersterDomElement.classList.contains("herkunft-entfernen")) {
      return "entfernen:" + ersterDomElement.dataset.element;
    }

    if (ersterDomElement.id === "aufgabe-herkunft-verweis") {
      return "verweis";
    }

    return "ausloeser";
  }

  async function ladeAnwendungen(auftrag) {
    const lauf = auftrag.lauf;
    const antwort = await seite.frage("/api/anwendungen", { cache: "no-cache" }, 15000);
    const istNochDerselbeAbschnitt = zustand === auftrag && auftrag.lauf === lauf;
    if (!istNochDerselbeAbschnitt || antwort.status !== 200 || !Array.isArray(antwort.inhalt.anwendungen)) {
      return;
    }

    zustand.anwendungen = antwort.inhalt.anwendungen.filter(anwendung => typeof anwendung.kuerzel === "string" && typeof anwendung.name === "string");
    const fokusziel = merkeFokus();
    if (zustand.formular !== null) {
      fuelleAuswahl();
    }

    zeichne(fokusziel);
  }

  function merkeFokus() {
    const aktivDomElement = document.activeElement;
    const liegtImAbschnitt = aktivDomElement !== null && zustand.platz.contains(aktivDomElement);
    if (!liegtImAbschnitt) {
      return null;
    }

    if (aktivDomElement.classList.contains("herkunft-entfernen")) {
      return "entfernen:" + aktivDomElement.dataset.element;
    }

    if (aktivDomElement.classList.contains("herkunft-rueckgaengig")) {
      return "rueckgaengig";
    }

    if (aktivDomElement.classList.contains("herkunft-ausloeser")) {
      return "ausloeser";
    }

    if (aktivDomElement.classList.contains("herkunft-hinweis-schliessen")) {
      return "hinweisSchliessen";
    }

    return null;
  }

  function oeffneFormular() {
    if (zustand.sendet !== null || zustand.formular !== null) {
      return;
    }

    zustand.formular = { meldungAuswahl: null, meldungVerweis: null, meldungFormular: null, rueckfrage: null };
    zustand.status = "";
    zustand.meldung = null;
    baueFormular();
    zeichne(null);
    imAbschnitt("aufgabe-herkunft-auswahl").focus();
  }

  function baueFormular() {
    const formDomElement = document.createElement("form");
    formDomElement.className = "herkunft-form";
    formDomElement.noValidate = true;
    formDomElement.setAttribute("aria-label", WORTLAUT.hinzufuegen);
    const eingabenDomElement = document.createElement("div");
    eingabenDomElement.className = "herkunft-eingaben";
    const auswahlDomElement = document.createElement("select");
    auswahlDomElement.id = "aufgabe-herkunft-auswahl";
    auswahlDomElement.setAttribute("aria-describedby", "aufgabe-herkunft-auswahlfehler");
    const verweisDomElement = document.createElement("input");
    verweisDomElement.id = "aufgabe-herkunft-verweis";
    verweisDomElement.type = "text";
    verweisDomElement.autocomplete = "off";
    verweisDomElement.spellcheck = false;
    verweisDomElement.setAttribute("aria-describedby", "aufgabe-herkunft-hilfe aufgabe-herkunft-verweisfehler");
    eingabenDomElement.append(baueFeld("aufgabe-herkunft-auswahl", WORTLAUT.anwendung, auswahlDomElement, "aufgabe-herkunft-auswahlfehler"),
      baueFeld("aufgabe-herkunft-verweis", WORTLAUT.verweis, verweisDomElement, "aufgabe-herkunft-verweisfehler"));
    const hilfeDomElement = document.createElement("p");
    hilfeDomElement.id = "aufgabe-herkunft-hilfe";
    hilfeDomElement.className = "herkunft-leise";
    hilfeDomElement.textContent = WORTLAUT.hilfe;
    const formfehlerDomElement = document.createElement("p");
    formfehlerDomElement.id = "aufgabe-herkunft-formfehler";
    formfehlerDomElement.className = "aufgabe-fehler herkunft-meldung";
    formfehlerDomElement.setAttribute("role", "alert");
    const sendenDomElement = document.createElement("button");
    sendenDomElement.type = "submit";
    sendenDomElement.id = "aufgabe-herkunft-senden";
    sendenDomElement.className = "aufgabe-knopf herkunft-aktion";
    // Sichtbarer Rückweg ohne Tastatur (Touch): verwirft nur diesen Entwurf, Wortlaut wie bei Beschreibung und Feldern (UX #108 M5).
    const verwerfenDomElement = baueKnopf(WORTLAUT.verwerfen, beiVerwerfen);
    verwerfenDomElement.id = "aufgabe-herkunft-verwerfen";
    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "herkunft-formaktionen";
    aktionenDomElement.append(verwerfenDomElement, sendenDomElement);
    const rueckfrageplatzDomElement = document.createElement("div");
    rueckfrageplatzDomElement.className = "herkunft-rueckfrageplatz";
    formDomElement.append(eingabenDomElement, hilfeDomElement, formfehlerDomElement, aktionenDomElement, rueckfrageplatzDomElement);
    formDomElement.addEventListener("submit", ereignis => {
      ereignis.preventDefault();
      fuegeHinzu();
    });
    verweisDomElement.addEventListener("input", () => {
      zustand.formular.meldungVerweis = null;
      zeichneFormularzustand();
    });
    auswahlDomElement.addEventListener("change", () => {
      zustand.formular.meldungAuswahl = null;
      zeichneFormularzustand();
    });
    teil("herkunft-formularplatz").replaceChildren(formDomElement);
    fuelleAuswahl();
  }

  function baueFeld(id, beschriftung, eingabeDomElement, fehlerId) {
    const feldDomElement = document.createElement("div");
    feldDomElement.className = "herkunft-feld";
    const labelDomElement = document.createElement("label");
    labelDomElement.htmlFor = id;
    labelDomElement.textContent = beschriftung;
    const fehlerDomElement = document.createElement("p");
    fehlerDomElement.id = fehlerId;
    fehlerDomElement.className = "aufgabe-fehler herkunft-meldung";
    fehlerDomElement.setAttribute("role", "alert");
    feldDomElement.append(labelDomElement, eingabeDomElement, fehlerDomElement);
    return feldDomElement;
  }

  // Die gewählte Anwendung bleibt beim Nachladen gewählt, solange es sie noch gibt; gesendet wird das Kürzel, nie der Name.
  function fuelleAuswahl() {
    const auswahlDomElement = imAbschnitt("aufgabe-herkunft-auswahl");
    const gewaehlt = auswahlDomElement.value;
    const ersteDomElement = new Option(WORTLAUT.anwendungWaehlen, "");
    const optionen = (zustand.anwendungen || []).map(anwendung => new Option(anwendung.kuerzel + " — " + anwendung.name, anwendung.kuerzel));
    auswahlDomElement.replaceChildren(ersteDomElement, ...optionen);
    const gibtEsDieWahlNoch = optionen.some(option => option.value === gewaehlt);
    if (gibtEsDieWahlNoch) {
      auswahlDomElement.value = gewaehlt;
    }
  }

  function zeichneFormularzustand() {
    const formular = zustand.formular;
    const sendetHinzu = zustand.sendet === "hinzufuegen";
    const istGesperrt = zustand.sendet !== null || formular.rueckfrage !== null;
    setzeFeldmeldung("aufgabe-herkunft-auswahl", "aufgabe-herkunft-auswahlfehler", formular.meldungAuswahl);
    setzeFeldmeldung("aufgabe-herkunft-verweis", "aufgabe-herkunft-verweisfehler", formular.meldungVerweis);
    const formfehlerDomElement = imAbschnitt("aufgabe-herkunft-formfehler");
    formfehlerDomElement.textContent = formular.meldungFormular || "";
    formfehlerDomElement.hidden = !formular.meldungFormular;
    const auswahlDomElement = imAbschnitt("aufgabe-herkunft-auswahl");
    auswahlDomElement.disabled = istGesperrt && document.activeElement !== auswahlDomElement;
    auswahlDomElement.setAttribute("aria-disabled", String(istGesperrt));
    imAbschnitt("aufgabe-herkunft-verweis").readOnly = istGesperrt;
    const sendenDomElement = imAbschnitt("aufgabe-herkunft-senden");
    sendenDomElement.textContent = WORTLAUT.knopf;
    if (sendetHinzu) {
      sendenDomElement.textContent = WORTLAUT.knopfSendet;
    }

    sendenDomElement.setAttribute("aria-disabled", String(istGesperrt));
    imAbschnitt("aufgabe-herkunft-verwerfen").setAttribute("aria-disabled", String(istGesperrt));
  }

  function setzeFeldmeldung(feldId, fehlerId, meldung) {
    const fehlerDomElement = imAbschnitt(fehlerId);
    fehlerDomElement.textContent = meldung || "";
    fehlerDomElement.hidden = !meldung;
    imAbschnitt(feldId).setAttribute("aria-invalid", String(Boolean(meldung)));
  }

  function beiVerwerfen() {
    const istGesperrt = zustand.sendet !== null || zustand.formular === null || zustand.formular.rueckfrage !== null;
    if (istGesperrt) {
      return;
    }

    verwirfFormular();
  }

  function verwirfFormular() {
    zustand.formular = null;
    zeichne("ausloeser");
  }

  function verweisentwurf() {
    const verweisDomElement = imAbschnitt("aufgabe-herkunft-verweis");
    if (verweisDomElement === null) {
      return "";
    }

    return verweisDomElement.value;
  }

  async function fuegeHinzu() {
    const formular = zustand.formular;
    if (zustand.sendet !== null || formular === null || formular.rueckfrage !== null) {
      return;
    }

    const kuerzel = imAbschnitt("aufgabe-herkunft-auswahl").value;
    const verweis = verweisentwurf();
    formular.meldungAuswahl = null;
    formular.meldungVerweis = null;
    formular.meldungFormular = null;
    if (kuerzel === "") {
      formular.meldungAuswahl = WORTLAUT.auswahlFehlt;
    }

    if (!pruefeVerweis(verweis)) {
      formular.meldungVerweis = WORTLAUT.verweisUngueltig;
    }

    if (formular.meldungAuswahl !== null) {
      zeichneFormularzustand();
      imAbschnitt("aufgabe-herkunft-auswahl").focus();
      return;
    }

    if (formular.meldungVerweis !== null) {
      zeichneFormularzustand();
      imAbschnitt("aufgabe-herkunft-verweis").focus();
      return;
    }

    await sende("hinzufuegen", "PUT", { anwendung: kuerzel, verweis: verweis });
  }

  function entferne(eintrag) {
    if (zustand.sendet !== null) {
      return;
    }

    sende("entfernen", "DELETE", eintrag);
  }

  function macheRueckgaengig() {
    if (zustand.sendet !== null || zustand.hinweis === null) {
      return;
    }

    sende("rueckgaengig", "PUT", zustand.hinweis);
  }

  function schliesseHinweis() {
    if (zustand.sendet !== null) {
      return;
    }

    zustand.hinweis = null;
    zeichne(null);
    fokussiere(sinnvollesZiel());
  }

  // Genau eine Herkunftsänderung gleichzeitig; die Antwort zählt nur für denselben Abschnitt und Lauf (Kennungs-Wache).
  async function sende(art, methode, eintrag) {
    const auftrag = zustand;
    const lauf = auftrag.lauf;
    const vorher = auftrag.eintraege.map(elementText);
    auftrag.sendet = art;
    auftrag.status = WORTLAUT.sendet[art];
    auftrag.meldung = null;
    zeichne(merkeFokus());
    const antwort = await seite.frage(herkunftsweg(auftrag.kennung, eintrag), { method: methode, headers: { Accept: "application/json" } }, 15000);
    const istNochDerselbeAbschnitt = zustand === auftrag && auftrag.lauf === lauf;
    if (!istNochDerselbeAbschnitt) {
      return;
    }

    auftrag.sendet = null;
    auftrag.status = "";
    if (antwort.status === 200 && Array.isArray(antwort.inhalt.herkunft)) {
      uebernimmAntwort(art, eintrag, antwort.inhalt, vorher);
      return;
    }

    if (antwort.status === 401) {
      zeichne(null);
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    zeigeFehler(art, antwort);
  }

  function uebernimmAntwort(art, eintrag, aufgabe, vorher) {
    uebernimmStand(aufgabe);
    kanbanE.aufgabenfenster.uebernimmStand(aufgabe);
    kanbanE.boardsicht.liesKarteNach(aufgabe);
    if (art === "hinzufuegen") {
      zustand.status = WORTLAUT.hinzugefuegt;
      if (zustand.formular !== null) {
        imAbschnitt("aufgabe-herkunft-verweis").value = "";
      }

      zeichne("verweis");
      return;
    }

    if (art === "rueckgaengig") {
      zustand.hinweis = null;
      zustand.status = WORTLAUT.wiederhergestellt;
      zeichne("entfernen:" + elementText(eintrag));
      return;
    }

    zustand.hinweis = { anwendung: eintrag.anwendung, verweis: eintrag.verweis };
    zeichne(naechstesZiel(vorher, elementText(eintrag)));
  }

  // Nach dem Entfernen: „Entfernen“ des Eintrags, der dem entfernten folgte, sonst des vorigen, sonst „Herkunft hinzufügen“.
  function naechstesZiel(vorher, entfernt) {
    const jetzt = zustand.eintraege.map(elementText);
    const stelle = vorher.indexOf(entfernt);
    const folgende = vorher.slice(stelle + 1).concat(vorher.slice(0, Math.max(stelle, 0)).reverse());
    const ziel = folgende.find(element => jetzt.includes(element));
    if (ziel === undefined) {
      return "ausloeser";
    }

    return "entfernen:" + ziel;
  }

  // Der Fokus folgt seinem Inhaltsschlüssel durch Meldung und Nachlesen; fällt die Aktion weg, nimmt ihn ein Ersatzziel (UX #108 M2).
  // 404 klärt das Fenster: es liest nach und zeigt seinen Rahmenzustand, wenn die Aufgabe nicht mehr da ist (UX #108 M3).
  function zeigeFehler(art, antwort) {
    const code = antwort.inhalt && antwort.inhalt.fehler;
    const formular = zustand.formular;
    if (art === "hinzufuegen" && formular !== null && antwort.status === 400) {
      zeigeFormularfehler(code);
      return;
    }

    const fokusziel = merkeFokus();
    if (antwort.status === 403) {
      zustand.meldung = WORTLAUT.ohneRecht;
      zeichne(fokusziel);
      liesNach();
      return;
    }

    if (antwort.status === 404) {
      zustand.meldung = WORTLAUT.weg;
      zeichne(fokusziel);
      kanbanE.aufgabenfenster.liesNachNichtGefunden();
      return;
    }

    zustand.meldung = fehlerwortlaut(art, code);
    zeichne(fokusziel);
    if (art === "hinzufuegen") {
      imAbschnitt("aufgabe-herkunft-verweis").focus();
    }

    liesNach();
  }

  function fehlerwortlaut(art, code) {
    if (code === "herkunft.zu-viele") {
      return WORTLAUT.zuViele;
    }

    if (art === "entfernen" && code === "herkunft.anwendung-unbekannt") {
      return WORTLAUT.bisherigesKuerzelUnbekannt;
    }

    return WORTLAUT.unbestaetigt[art];
  }

  function zeigeFormularfehler(code) {
    const formular = zustand.formular;
    let fokus = "aufgabe-herkunft-verweis";
    if (code === "herkunft.anwendung-unbekannt") {
      formular.meldungAuswahl = WORTLAUT.anwendungUnbekannt;
      fokus = "aufgabe-herkunft-auswahl";
      ladeAnwendungen(zustand);
    } else if (code === "herkunft.zu-viele") {
      formular.meldungFormular = WORTLAUT.zuViele;
    } else if (code === "herkunft.ungueltig") {
      formular.meldungVerweis = WORTLAUT.verweisUngueltig;
    } else {
      formular.meldungFormular = WORTLAUT.anfrageUngueltig;
    }

    zeichne(null);
    imAbschnitt(fokus).focus();
  }

  // Der Fokus wird erst nach der Antwort gemerkt: dort liegt er dann wirklich.
  async function liesNach() {
    const auftrag = zustand;
    const lauf = auftrag.lauf;
    const antwort = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, 15000);
    const istNochDerselbeAbschnitt = zustand === auftrag && auftrag.lauf === lauf;
    if (!istNochDerselbeAbschnitt || antwort.status !== 200 || !Array.isArray(antwort.inhalt.herkunft)) {
      return;
    }

    const fokusziel = merkeFokus();
    uebernimmStand(antwort.inhalt);
    kanbanE.aufgabenfenster.uebernimmStand(antwort.inhalt);
    zeichne(fokusziel);
  }

  function uebernimmStand(aufgabe) {
    zustand.eintraege = liesEintraege(aufgabe);
    zustand.version = aufgabe.version;
    const darfJetzt = aufgabe.darfBearbeiten === true;
    if (!darfJetzt) {
      zustand.formular = null;
      zustand.hinweis = null;
    }

    if (darfJetzt && !zustand.darfBearbeiten) {
      ladeAnwendungen(zustand);
    }

    zustand.darfBearbeiten = darfJetzt;
  }

  // Meldung „aufgabe.geaendert“ oder Antwort eines anderen Abschnitts: Liste und Stand neu, Entwurf und Hinweis bleiben.
  function beiNeuemStand(aufgabe) {
    if (zustand === null || aufgabe.version === zustand.version || zustand.sendet !== null) {
      return;
    }

    const fokusziel = merkeFokus();
    const hatEntwurf = verweisentwurf() !== "";
    uebernimmStand(aufgabe);
    if (hatEntwurf && zustand.formular !== null) {
      zustand.status = WORTLAUT.fremdeAenderung;
    }

    zeichne(fokusziel);
  }

  // Esc: im Formular verwirft es den Entwurf, im Hinweis schließt es nur ihn — das Fenster bleibt offen.
  function beiEsc() {
    if (zustand === null) {
      return false;
    }

    const aktivDomElement = document.activeElement;
    const liegtImAbschnitt = aktivDomElement !== null && zustand.platz.contains(aktivDomElement);
    if (!liegtImAbschnitt) {
      return false;
    }

    if (zustand.formular !== null && zustand.formular.rueckfrage !== null) {
      bearbeiteWeiter();
      return true;
    }

    if (zustand.sendet !== null) {
      return true;
    }

    const imHinweis = aktivDomElement.closest(".herkunft-hinweis") !== null;
    if (imHinweis) {
      schliesseHinweis();
      return true;
    }

    const imFormular = aktivDomElement.closest(".herkunft-form") !== null;
    if (imFormular) {
      verwirfFormular();
      return true;
    }

    return false;
  }

  // ✕, Zurück-Taste und Adresswechsel: ein offener Verweis-Entwurf hält das Fenster mit der Rückfrage „Entwurf verwerfen?“ auf.
  function haeltAuf(weiter) {
    const hatEntwurf = zustand !== null && zustand.formular !== null && zustand.sendet === null && verweisentwurf() !== "";
    if (!hatEntwurf) {
      return false;
    }

    zustand.formular.rueckfrage = weiter;
    const entscheidungDomElement = document.createElement("div");
    entscheidungDomElement.className = "beschr-entscheidung herkunft-entscheidung";
    entscheidungDomElement.setAttribute("role", "group");
    entscheidungDomElement.setAttribute("aria-labelledby", "aufgabe-herkunft-rueckfrage");
    const frageDomElement = document.createElement("h4");
    frageDomElement.id = "aufgabe-herkunft-rueckfrage";
    frageDomElement.textContent = WORTLAUT.rueckfrage;
    const textDomElement = document.createElement("p");
    textDomElement.textContent = WORTLAUT.rueckfrageText;
    const weiterDomElement = baueKnopf(WORTLAUT.weiter, bearbeiteWeiter);
    weiterDomElement.id = "aufgabe-herkunft-weiter";
    const verwerfenDomElement = baueKnopf(WORTLAUT.entwurfVerwerfen, fuehreWunschAus);
    entscheidungDomElement.append(frageDomElement, textDomElement, weiterDomElement, verwerfenDomElement);
    teil("herkunft-rueckfrageplatz").replaceChildren(entscheidungDomElement);
    zeichneFormularzustand();
    weiterDomElement.focus();
    return true;
  }

  function bearbeiteWeiter() {
    zustand.formular.rueckfrage = null;
    teil("herkunft-rueckfrageplatz").replaceChildren();
    zeichneFormularzustand();
    imAbschnitt("aufgabe-herkunft-verweis").focus();
  }

  function fuehreWunschAus() {
    const weiter = zustand.formular.rueckfrage;
    zustand.formular = null;
    zeichne(null);
    weiter();
  }

  kanbanE.aufgabenfenster.abschnitt({ name: "herkunft", ort: "daten", reihenfolge: 20, zeige: zeige, vergiss: vergiss, beiEsc: beiEsc,
    haeltAuf: haeltAuf, beiNeuemStand: beiNeuemStand });
  kanbanE.aufgabeHerkunft = { pruefeVerweis: pruefeVerweis, herkunftsweg: herkunftsweg };
}());
