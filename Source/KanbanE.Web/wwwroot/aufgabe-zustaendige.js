(function () {
  "use strict";

  // Abschnitt „Zuständige“ im Aufgabenfenster (R00096, Artboard D0011 #zustaendige-*, PO #106): Chips mit „Entfernen“ ohne Rückfrage, darunter die
  // Auswahl der Personensuche im Modus „einzeln“ — je Wahl genau eine Person, sofort gespeichert. Namen sind Fremdtext und stehen nur über
  // textContent und Attributwerte im Dokument; das Kürzel geht nur aus dem Treffer und nur über encodeURIComponent in den Pfad
  // (Angriffsmatrix I0106 O1, O2). Die Chips zeigen den bestätigten Stand, nie die Wahl: kein optimistischer Chip.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const WORTLAUT = {
    titel: "Zuständige",
    leer: "Niemand zuständig.",
    auswahl: "Person hinzufügen",
    hilfe: "Kürzel oder Name tippen.",
    esc: "Esc schließt die Auswahl zuerst.",
    entfernen: "Entfernen",
    entfernenName: "Entfernen: ",
    stillgelegt: "stillgelegt",
    sendet: {
      setzen: "Zuständige wird gesetzt …",
      entfernen: "Zuständige wird entfernt …"
    },
    istZustaendig: "ist zuständig.",
    istNichtMehrZustaendig: "ist nicht mehr zuständig.",
    stillgelegtFehler: "ist stillgelegt und kann nicht zuständig werden.",
    unbekannt: "Diese Person gibt es unter diesem Kürzel nicht mehr.",
    zuViele: "Höchstens 20 Zuständige.",
    ohneRecht: "Du darfst die Zuständigen dieser Aufgabe nicht mehr ändern.",
    weg: "Die Aufgabe ist nicht mehr verfügbar.",
    unbestaetigt: "Die Änderung der Zuständigen konnte nicht bestätigt werden.",
    vielleichtGespeichert: "Sie kann trotzdem gespeichert worden sein."
  };
  let zustand = null;

  // Der einzige Ort, der einen Zuständigenweg baut: die Kennung aus der geprüften Adresse, das Kürzel genau einmal kodiert.
  function zustaendigenweg(kennung, kuerzel) {
    return "/api/aufgaben/" + kennung + "/zustaendige/" + encodeURIComponent(kuerzel);
  }

  function liesZustaendige(aufgabe) {
    if (!Array.isArray(aufgabe.zustaendige)) {
      return [];
    }

    return aufgabe.zustaendige.filter(person => typeof person.kuerzel === "string" && typeof person.name === "string")
      .map(person => ({ kuerzel: person.kuerzel, name: person.name, stillgelegt: person.stillgelegt === true }));
  }

  function zeige(platzDomElement, aufgabe) {
    vergiss();
    zustand = {
      kennung: kanbanE.aufgabenfenster.pruefeKennung(aufgabe.id),
      platz: platzDomElement,
      zustaendige: liesZustaendige(aufgabe),
      version: aufgabe.version,
      darfBearbeiten: aufgabe.darfBearbeiten === true,
      sendet: null,
      status: "",
      meldung: null,
      suche: null,
      lauf: 0
    };
    platzDomElement.className = "zst";
    platzDomElement.setAttribute("aria-labelledby", "zst-titel");
    baueGeruest();
    zeichne(null);
  }

  function vergiss() {
    if (zustand !== null) {
      zustand.lauf += 1;
      if (zustand.suche !== null) {
        zustand.suche.setzeZurueck();
      }
    }

    zustand = null;
  }

  function baueGeruest() {
    const titelDomElement = document.createElement("h3");
    titelDomElement.id = "zst-titel";
    titelDomElement.textContent = WORTLAUT.titel;
    titelDomElement.tabIndex = -1;
    const chipsplatzDomElement = document.createElement("div");
    chipsplatzDomElement.className = "zst-chipsplatz";
    const wahlplatzDomElement = document.createElement("div");
    wahlplatzDomElement.className = "zst-wahlplatz";
    const statusDomElement = document.createElement("p");
    statusDomElement.id = "zst-status";
    statusDomElement.className = "zst-status";
    statusDomElement.setAttribute("role", "status");
    const meldungDomElement = document.createElement("p");
    meldungDomElement.id = "zst-meldung";
    meldungDomElement.className = "zst-status aufgabe-fehler";
    meldungDomElement.setAttribute("role", "alert");
    meldungDomElement.tabIndex = -1;
    zustand.platz.replaceChildren(titelDomElement, chipsplatzDomElement, wahlplatzDomElement, statusDomElement, meldungDomElement);
  }

  // Der Abschnitt entsteht, bevor das Fenster ihn einhängt: gesucht wird im eigenen Platz, nie im Dokument.
  function teil(klasse) {
    return zustand.platz.querySelector("." + klasse);
  }

  function imAbschnitt(id) {
    return zustand.platz.querySelector("#" + id);
  }

  // Zeichnet Chips, Meldungen und den Zustand der Auswahl neu; die Auswahl selbst (Feld, Liste) bleibt stehen, solange das Recht bleibt.
  // Der Fokus folgt einem Inhaltsschlüssel („entfernen:<kuerzel>“, „feld“, „meldung“, „titel“) und fällt nie auf BODY.
  function zeichne(fokusziel) {
    const hatteFokus = zustand.platz.contains(document.activeElement);
    zeichneChips();
    zeichneWahl();
    zeichneMeldungen();
    if (zustand.suche !== null) {
      zustand.suche.kennzeichne();
    }

    fokussiere(fokusziel);
    const verlorFokus = hatteFokus && !zustand.platz.contains(document.activeElement);
    if (verlorFokus) {
      ersatzziel().focus();
    }
  }

  function zeichneChips() {
    const platzDomElement = teil("zst-chipsplatz");
    platzDomElement.setAttribute("aria-busy", String(zustand.sendet !== null));
    if (zustand.zustaendige.length === 0) {
      const leerDomElement = document.createElement("p");
      leerDomElement.className = "zst-leise";
      leerDomElement.textContent = WORTLAUT.leer;
      platzDomElement.replaceChildren(leerDomElement);
      return;
    }

    const listeDomElement = document.createElement("ul");
    listeDomElement.className = "zst-chips aufgabe-zustaendige";
    listeDomElement.setAttribute("role", "list");
    zustand.zustaendige.forEach(person => listeDomElement.append(baueChip(person)));
    platzDomElement.replaceChildren(listeDomElement);
  }

  function baueChip(person) {
    const chipDomElement = document.createElement("li");
    chipDomElement.className = "zst-chip";
    const personDomElement = document.createElement("span");
    personDomElement.className = "zst-person";
    const kuerzelDomElement = document.createElement("bdi");
    kuerzelDomElement.className = "person-kuerzel mono";
    kuerzelDomElement.textContent = person.kuerzel;
    const textDomElement = document.createElement("span");
    textDomElement.className = "zst-chiptext";
    const nameDomElement = document.createElement("bdi");
    nameDomElement.textContent = person.name;
    textDomElement.append(nameDomElement);
    if (person.stillgelegt) {
      const zusatzDomElement = document.createElement("span");
      zusatzDomElement.className = "zst-leise";
      zusatzDomElement.textContent = WORTLAUT.stillgelegt;
      textDomElement.append(" ", zusatzDomElement);
    }

    personDomElement.append(kuerzelDomElement, " ", textDomElement);
    chipDomElement.append(personDomElement);
    if (zustand.darfBearbeiten) {
      chipDomElement.append(" ", baueEntfernen(person));
    }

    return chipDomElement;
  }

  function baueEntfernen(person) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.className = "aufgabe-knopf zst-entfernen";
    knopfDomElement.dataset.kuerzel = person.kuerzel;
    knopfDomElement.textContent = WORTLAUT.entfernen;
    knopfDomElement.setAttribute("aria-label", WORTLAUT.entfernenName + person.name);
    // aria-disabled statt disabled: ein gesperrter Knopf behält den Fokus (WCAG 2.4.3); gesperrt prüft der Klick selbst.
    knopfDomElement.setAttribute("aria-disabled", String(zustand.sendet !== null));
    knopfDomElement.addEventListener("click", () => entferne(person));
    return knopfDomElement;
  }

  // Ohne Schreibrecht entfallen Feld und „Entfernen“ (auch im leeren Zustand); mit Recht entsteht die Auswahl einmal und bleibt.
  function zeichneWahl() {
    const platzDomElement = teil("zst-wahlplatz");
    if (!zustand.darfBearbeiten) {
      if (zustand.suche !== null) {
        zustand.suche.setzeZurueck();
        zustand.suche = null;
      }

      platzDomElement.replaceChildren();
      return;
    }

    if (zustand.suche === null) {
      platzDomElement.replaceChildren(baueWahl());
      zustand.suche = kanbanE.personenAuswahl.binde({
        modus: "einzeln",
        feldDomElement: imAbschnitt("zst-feld"),
        listeDomElement: imAbschnitt("zst-liste"),
        statusDomElement: imAbschnitt("zst-suchstatus"),
        escHinweisDomElement: imAbschnitt("zst-esc"),
        beiAbmeldung: function () {
          kanbanE.aufgabenfenster.schliesse();
          kanbanE.anmeldung.zeigeAnmeldeseite();
        },
        beiWahl: wahl => setze(wahl),
        istSchonZustaendig: kuerzel => zustand !== null && zustand.zustaendige.some(person => person.kuerzel === kuerzel)
      });
    }

    const feldDomElement = imAbschnitt("zst-feld");
    const istGesperrt = zustand.sendet !== null;
    feldDomElement.readOnly = istGesperrt;
    feldDomElement.setAttribute("aria-disabled", String(istGesperrt));
    feldDomElement.setAttribute("aria-invalid", String(zustand.meldung !== null && zustand.meldung.amFeld));
  }

  function baueWahl() {
    const wahlDomElement = document.createElement("div");
    wahlDomElement.className = "zst-wahl";
    const labelDomElement = document.createElement("label");
    labelDomElement.htmlFor = "zst-feld";
    labelDomElement.textContent = WORTLAUT.auswahl;
    const feldDomElement = document.createElement("input");
    feldDomElement.id = "zst-feld";
    feldDomElement.type = "text";
    feldDomElement.autocomplete = "off";
    feldDomElement.spellcheck = false;
    feldDomElement.setAttribute("role", "combobox");
    feldDomElement.setAttribute("aria-autocomplete", "list");
    feldDomElement.setAttribute("aria-expanded", "false");
    feldDomElement.setAttribute("aria-controls", "zst-liste");
    feldDomElement.setAttribute("aria-describedby", "zst-hilfe");
    const listeDomElement = document.createElement("ul");
    listeDomElement.id = "zst-liste";
    listeDomElement.className = "personen-auswahl-liste";
    listeDomElement.setAttribute("role", "listbox");
    listeDomElement.setAttribute("aria-label", "Personentreffer");
    listeDomElement.hidden = true;
    const suchstatusDomElement = document.createElement("p");
    suchstatusDomElement.id = "zst-suchstatus";
    suchstatusDomElement.className = "personen-auswahl-status";
    suchstatusDomElement.setAttribute("role", "status");
    const hilfeDomElement = document.createElement("p");
    hilfeDomElement.id = "zst-hilfe";
    hilfeDomElement.className = "zst-leise";
    hilfeDomElement.textContent = WORTLAUT.hilfe;
    const escDomElement = document.createElement("p");
    escDomElement.id = "zst-esc";
    escDomElement.className = "zst-leise personen-auswahl-esc";
    escDomElement.textContent = WORTLAUT.esc;
    escDomElement.hidden = true;
    wahlDomElement.append(labelDomElement, feldDomElement, listeDomElement, suchstatusDomElement, hilfeDomElement, escDomElement);
    return wahlDomElement;
  }

  function zeichneMeldungen() {
    // Die Regionen stehen von Anfang an im Zugänglichkeitsbaum; leer sind sie nur geklippt (CSS :empty), nie hidden — sonst sagt ein Screenreader
    // den ersten Text nicht an (Muster fokusfuehrung-im-dom, Baustein 6).
    const statusDomElement = imAbschnitt("zst-status");
    statusDomElement.replaceChildren(...baueSatz(zustand.status));
    statusDomElement.classList.toggle("aufgabe-ok", zustand.status !== "" && zustand.sendet === null);
    const meldungDomElement = imAbschnitt("zst-meldung");
    const hatMeldung = zustand.meldung !== null;
    meldungDomElement.replaceChildren(...baueSatz(hatMeldung ? zustand.meldung.text : ""));
  }

  // Ein Satz ist Text oder { vor, name, nach }: der Name steht als Fremdtext in einem bdi, nie als Markup.
  function baueSatz(satz) {
    if (typeof satz === "string") {
      if (satz === "") {
        return [];
      }

      return [document.createTextNode(satz)];
    }

    const nameDomElement = document.createElement("bdi");
    nameDomElement.textContent = satz.name;
    return [document.createTextNode(satz.vor), nameDomElement, document.createTextNode(satz.nach)];
  }

  function fokussiere(fokusziel) {
    if (fokusziel === null) {
      return;
    }

    let zielDomElement = null;
    if (fokusziel.startsWith("entfernen:")) {
      const kuerzel = fokusziel.slice("entfernen:".length);
      zielDomElement = Array.from(zustand.platz.querySelectorAll(".zst-entfernen")).find(knopf => knopf.dataset.kuerzel === kuerzel) || null;
    } else if (fokusziel === "feld") {
      zielDomElement = imAbschnitt("zst-feld");
    } else if (fokusziel === "meldung") {
      zielDomElement = imAbschnitt("zst-meldung");
    }

    const istLeereMeldung = zielDomElement !== null && zielDomElement.id === "zst-meldung" && zielDomElement.textContent === "";
    if (zielDomElement === null || istLeereMeldung) {
      zielDomElement = ersatzziel();
    }

    zielDomElement.focus();
  }

  // Erst das Feld, dann ein „Entfernen“, dann die Meldung (sie sagt, warum die Aktionen fehlen), sonst die Überschrift — nie BODY.
  function ersatzziel() {
    const feldDomElement = zustand.platz.querySelector("#zst-feld");
    if (feldDomElement !== null) {
      return feldDomElement;
    }

    const bedienDomElement = zustand.platz.querySelector(".zst-entfernen");
    if (bedienDomElement !== null) {
      return bedienDomElement;
    }

    const meldungDomElement = imAbschnitt("zst-meldung");
    if (meldungDomElement.textContent !== "") {
      return meldungDomElement;
    }

    return imAbschnitt("zst-titel");
  }

  function merkeFokus() {
    const aktivDomElement = document.activeElement;
    const liegtImAbschnitt = aktivDomElement !== null && zustand.platz.contains(aktivDomElement);
    if (!liegtImAbschnitt) {
      return null;
    }

    if (aktivDomElement.classList.contains("zst-entfernen")) {
      return "entfernen:" + aktivDomElement.dataset.kuerzel;
    }

    if (aktivDomElement.id === "zst-feld") {
      return "feld";
    }

    if (aktivDomElement.id === "zst-meldung") {
      return "meldung";
    }

    return null;
  }

  function wechsleEigeneZustaendigkeit() {
    const kuerzel = kanbanE.anmeldung.kuerzel();
    const eigene = zustand.zustaendige.find(person => person.kuerzel === kuerzel);
    if (eigene) sende("entfernen", eigene, true);
    else sende("setzen", { kuerzel, name: kuerzel }, true);
  }

  function setze(person) {
    if (zustand === null || zustand.sendet !== null) {
      return;
    }

    sende("setzen", person);
  }

  function entferne(person) {
    if (zustand === null || zustand.sendet !== null) {
      return;
    }

    sende("entfernen", person);
  }

  // Genau eine Änderung der Zuständigen gleichzeitig; die Antwort zählt nur für denselben Abschnitt und Lauf (Kennungs-Wache). Das Fenster kann
  // währenddessen schließen: eine späte Antwort zeigt dann nichts und berührt kein anderes Fenster.
  async function sende(art, person, perTaste = false) {
    const auftrag = zustand;
    const lauf = auftrag.lauf;
    const vorher = auftrag.zustaendige.map(eintrag => eintrag.kuerzel);
    auftrag.sendet = art;
    auftrag.status = WORTLAUT.sendet[art];
    auftrag.meldung = null;
    zeichne(merkeFokus());
    let methode = "DELETE";
    if (art === "setzen") {
      methode = "PUT";
    }

    const antwort = await seite.frage(zustaendigenweg(auftrag.kennung, person.kuerzel), { method: methode, headers: { Accept: "application/json" } }, 15000);
    const istNochDerselbeAbschnitt = zustand === auftrag && auftrag.lauf === lauf;
    if (!istNochDerselbeAbschnitt) {
      return;
    }

    auftrag.sendet = null;
    auftrag.status = "";
    if (antwort.status === 200 && Array.isArray(antwort.inhalt.zustaendige)) {
      uebernimmAntwort(art, person, antwort.inhalt, vorher, perTaste);
      return;
    }

    if (antwort.status === 401) {
      zeichne(null);
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    zeigeFehler(art, person, antwort, perTaste);
  }

  function uebernimmAntwort(art, person, aufgabe, vorher, perTaste) {
    uebernimmStand(aufgabe);
    kanbanE.aufgabenfenster.uebernimmStand(aufgabe);
    kanbanE.boardsicht.liesKarteNach(aufgabe);
    zeigeErfolg(art, person, vorher, perTaste);
  }

  function zeigeErfolg(art, person, vorher, perTaste) {
    if (art === "setzen") {
      zustand.status = { vor: "„", name: nameAusStand(person), nach: "“ " + WORTLAUT.istZustaendig };
      if (perTaste) zeichne(null);
      else zeichne("feld");
      return;
    }

    zustand.status = { vor: "„", name: person.name, nach: "“ " + WORTLAUT.istNichtMehrZustaendig };
    if (perTaste) zeichne(null);
    else zeichne(naechstesZiel(vorher, person.kuerzel));
  }

  // Der Name aus dem bestätigten Stand; fehlt die Person dort (unwahrscheinlich), der Name des Treffers.
  function nameAusStand(person) {
    const gelesen = zustand.zustaendige.find(eintrag => eintrag.kuerzel === person.kuerzel);
    if (gelesen === undefined) {
      return person.name;
    }

    return gelesen.name;
  }

  // Nach dem Entfernen: „Entfernen“ der Person, die dem entfernten folgte, sonst der vorigen, sonst das Feld der Auswahl.
  function naechstesZiel(vorher, entfernt) {
    const jetzt = zustand.zustaendige.map(eintrag => eintrag.kuerzel);
    const stelle = vorher.indexOf(entfernt);
    const folgende = vorher.slice(stelle + 1).concat(vorher.slice(0, Math.max(stelle, 0)).reverse());
    const ziel = folgende.find(kuerzel => jetzt.includes(kuerzel));
    if (ziel === undefined) {
      return "feld";
    }

    return "entfernen:" + ziel;
  }

  // Der Fokus folgt seinem Inhaltsschlüssel durch Meldung und Nachlesen; fällt die Aktion weg, nimmt ihn ein Ersatzziel.
  // 404 klärt das Fenster: es liest nach und zeigt seinen Rahmenzustand, wenn die Aufgabe nicht mehr da ist.
  function zeigeFehler(art, person, antwort, perTaste) {
    const code = antwort.inhalt && antwort.inhalt.fehler;
    const fokusziel = merkeFokus();
    if (antwort.status === 403) {
      zustand.meldung = { text: WORTLAUT.ohneRecht, amFeld: false };
      zeichne(fokusziel);
      liesNach(null).then(() => fokussiereDieMeldungWennAktionenFehlen());
      return;
    }

    if (antwort.status === 404) {
      zustand.meldung = { text: WORTLAUT.weg, amFeld: false };
      zeichne(fokusziel);
      kanbanE.aufgabenfenster.liesNachNichtGefunden();
      return;
    }

    const istAbweisung = antwort.status === 400;
    if (istAbweisung && code === "zustaendige.stillgelegt") {
      zustand.meldung = { text: { vor: "", name: person.name, nach: " " + WORTLAUT.stillgelegtFehler }, amFeld: true };
    } else if (istAbweisung && code === "zustaendige.unbekannt") {
      zustand.meldung = { text: WORTLAUT.unbekannt, amFeld: true };
    } else if (istAbweisung && code === "zustaendige.zu-viele") {
      zustand.meldung = { text: WORTLAUT.zuViele, amFeld: true };
    } else {
      zeigeUnbestaetigt(art, person, fokusziel, perTaste);
      return;
    }

    zeichne(fokusziel);
    imAbschnitt("zst-feld").focus();
    liesNach(null);
  }

  // 5xx, Abbruch, Frist oder eine unerwartete Antwort: Das Nachlesen entscheidet. Stimmt der gelesene Stand mit der Wahl, gilt sie als gespeichert;
  // sonst steht „nicht bestätigt“, und ließ sich nichts lesen, zusätzlich „kann trotzdem gespeichert worden sein“.
  async function zeigeUnbestaetigt(art, person, fokusziel, perTaste) {
    const vorher = zustand.zustaendige.map(eintrag => eintrag.kuerzel);
    zeichne(fokusziel);
    const auftrag = zustand;
    const lauf = auftrag.lauf;
    const gelesen = await liesNach(fokusziel);
    const istNochDerselbeAbschnitt = zustand === auftrag && auftrag.lauf === lauf;
    if (!istNochDerselbeAbschnitt) {
      return;
    }

    if (gelesen !== null) {
      const traegt = zustand.zustaendige.some(eintrag => eintrag.kuerzel === person.kuerzel);
      const istDieWahlGespeichert = traegt === (art === "setzen");
      if (istDieWahlGespeichert) {
        zeigeErfolg(art, person, vorher, perTaste);
        return;
      }
    }

    let text = WORTLAUT.unbestaetigt;
    if (gelesen === null) {
      text += " " + WORTLAUT.vielleichtGespeichert;
    }

    zustand.meldung = { text: text, amFeld: true };
    zeichne(merkeFokus() || fokusziel);
  }

  // Liest die Aufgabe neu und übernimmt den gelesenen Stand; antwortet mit ihm oder null, wenn sich nichts lesen ließ.
  async function liesNach(fokusziel) {
    const auftrag = zustand;
    const lauf = auftrag.lauf;
    const antwort = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, 15000);
    const istNochDerselbeAbschnitt = zustand === auftrag && auftrag.lauf === lauf;
    if (!istNochDerselbeAbschnitt || antwort.status !== 200 || !Array.isArray(antwort.inhalt.zustaendige)) {
      return null;
    }

    const ziel = merkeFokus() || fokusziel;
    uebernimmStand(antwort.inhalt);
    kanbanE.aufgabenfenster.uebernimmStand(antwort.inhalt);
    zeichne(ziel);
    return antwort.inhalt;
  }

  // Verlor der Benutzer das Recht, entfallen Feld und „Entfernen“: die Meldung sagt warum und nimmt den Fokus.
  function fokussiereDieMeldungWennAktionenFehlen() {
    if (zustand === null || zustand.darfBearbeiten) {
      return;
    }

    imAbschnitt("zst-meldung").focus();
  }

  function uebernimmStand(aufgabe) {
    zustand.zustaendige = liesZustaendige(aufgabe);
    zustand.version = aufgabe.version;
    zustand.darfBearbeiten = aufgabe.darfBearbeiten === true;
  }

  function gleicheZustaendige(links, rechts) {
    return links.length === rechts.length && links.every((person, stelle) => person.kuerzel === rechts[stelle].kuerzel
      && person.name === rechts[stelle].name && person.stillgelegt === rechts[stelle].stillgelegt);
  }

  // Meldung „aufgabe.geaendert“ oder Antwort eines anderen Abschnitts: nur die Zuständigen werden nachgeführt. Offene Auswahl, getippter Text und
  // Entwürfe anderer Abschnitte bleiben; ein „Entfernen“, das wegfiel, gibt den Fokus an die folgende, sonst die vorige Person.
  function beiNeuemStand(aufgabe) {
    if (zustand === null || zustand.sendet !== null || aufgabe.version === zustand.version) {
      return;
    }

    const neu = liesZustaendige(aufgabe);
    const darfJetzt = aufgabe.darfBearbeiten === true;
    const vorher = zustand.zustaendige.map(eintrag => eintrag.kuerzel);
    const aendertSich = !gleicheZustaendige(zustand.zustaendige, neu) || darfJetzt !== zustand.darfBearbeiten;
    zustand.version = aufgabe.version;
    if (!aendertSich) {
      return;
    }

    const fokusziel = merkeFokus();
    zustand.zustaendige = neu;
    zustand.darfBearbeiten = darfJetzt;
    zeichne(fokusAnDieNachbarn(fokusziel, vorher));
  }

  function fokusAnDieNachbarn(fokusziel, vorher) {
    const warAufEinemEntfernen = fokusziel !== null && fokusziel.startsWith("entfernen:");
    if (!warAufEinemEntfernen) {
      return fokusziel;
    }

    const kuerzel = fokusziel.slice("entfernen:".length);
    if (zustand.zustaendige.some(eintrag => eintrag.kuerzel === kuerzel)) {
      return fokusziel;
    }

    return naechstesZiel(vorher, kuerzel);
  }

  // Esc schließt zuerst die offene Auswahl; ohne offene Liste gehört Esc dem Fenster.
  function beiEsc() {
    if (zustand === null || zustand.suche === null) {
      return false;
    }

    if (zustand.suche.istOffen()) {
      zustand.suche.setzeZurueck();
      return true;
    }

    return false;
  }

  kanbanE.aufgabenfenster.abschnitt({ name: "zustaendige",
    kuerzel: { taste: "m", text: "Mich zuweisen oder entfernen", aktion: wechsleEigeneZustaendigkeit,
      angeboten: () => zustand !== null && zustand.darfBearbeiten && !zustand.sendet && Boolean(kanbanE.anmeldung.kuerzel()) },
    ort: "daten", reihenfolge: 30, zeige: zeige, vergiss: vergiss, beiEsc: beiEsc,
    beiNeuemStand: beiNeuemStand });
  kanbanE.aufgabeZustaendige = { zustaendigenweg: zustaendigenweg };
}());
