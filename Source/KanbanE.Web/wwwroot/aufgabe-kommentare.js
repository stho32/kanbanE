(function () {
  "use strict";

  // Abschnitt „Kommentare“ im Aufgabenfenster (R00049, Artboard D0011 #kommentare-*): die neueste Seite aufsteigend, frühere darüber,
  // Text nur über die eine Senke, Person und Zeitpunkt nur als Text; Senden genau einmal, fremde Kommentare ohne Neuladen, Abgleich
  // über die Kommentar-Id. Kommentare sind unveränderlich: es gibt keine Aktion zum Ändern oder Löschen.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const HOECHSTENS = 20000;
  const SEITENGROESSE = 50;
  const UEBERSCHRIFTSTUFE = 4;
  const ZEITFORMAT = new Intl.DateTimeFormat("de-DE", { day: "2-digit", month: "2-digit", year: "numeric", hour: "2-digit", minute: "2-digit" });

  const WORTLAUT = {
    titel: "Kommentare",
    nachgetragen: "nachgetragen",
    geschriebenAm: "Geschrieben am",
    leer: "Noch keine Kommentare.",
    frueher: "Frühere Kommentare zeigen",
    frueherFehler: "Frühere Kommentare konnten nicht geladen werden.",
    laedt: "Kommentare werden geladen …",
    lesefehler: "Die Kommentare konnten nicht geladen werden.",
    feld: "Kommentar (Markdown)",
    kommentieren: "Kommentieren",
    sendet: "Sendet …",
    sendetStatus: "Kommentar wird gesendet …",
    gesendet: "Kommentar gesendet.",
    neuerKommentar: "Neuer Kommentar hinzugefügt.",
    leerEingabe: "Gib einen Kommentar ein.",
    zuLang: "Der Kommentar darf höchstens 20 000 Zeichen haben.",
    ungueltig: "Der Text enthält ein ungültiges Zeichen. Prüfe deine Eingabe.",
    ohneRecht: "Du darfst diese Aufgabe nicht mehr kommentieren. Dein Entwurf bleibt erhalten.",
    weg: "Die Aufgabe ist nicht mehr verfügbar. Dein Entwurf bleibt erhalten.",
    unbestaetigt: "Das Senden konnte nicht bestätigt werden. Dein Entwurf bleibt erhalten. Prüfe in der Liste, ob der Kommentar schon angekommen ist, bevor du erneut sendest.",
    rueckfrage: "Entwurf verwerfen?",
    rueckfrageText: "Dein Kommentar ist noch nicht gesendet.",
    weiter: "Weiter bearbeiten",
    entwurfVerwerfen: "Entwurf verwerfen",
    rohtext: "Die Formatierung konnte nicht angezeigt werden. Hier ist der Originaltext.",
    zeitUnbekannt: "Zeitpunkt unbekannt",
    tabelle: "Tabelle",
    codeblock: "Codeblock"
  };
  let zustand = null;

  // Dieselbe Regel wie die Prüfregel des Servers (Kommentarpruefung): leer heißt nur White_Space und Formatzeichen (Cf) je Codepunkt;
  // gezählt wird in Codepunkten nach \r\n → \n.
  function istLeer(text) {
    return /^[\p{White_Space}\p{Cf}]*$/u.test(text);
  }

  function zaehleCodepunkte(text) {
    let anzahl = 0;
    for (const codepunkt of text.replace(/\r\n?/g, "\n")) {
      anzahl += 1;
    }

    return anzahl;
  }

  function zahlAlsText(zahl) {
    return String(zahl).replace(/\B(?=(\d{3})+(?!\d))/g, " ");
  }

  function zeige(platzDomElement, aufgabe) {
    vergiss();
    zustand = {
      kennung: kanbanE.aufgabenfenster.pruefeKennung(aufgabe.id),
      platz: platzDomElement,
      darfBearbeiten: aufgabe.darfBearbeiten === true,
      ids: new Set(),
      frueher: null,
      geladen: false,
      liestNach: false,
      nachlesenAusstehend: false,
      entwurf: { text: "", sendet: false, meldung: null, rueckfrage: null, cursor: null },
      lauf: 0
    };
    platzDomElement.className = "beschr kommentar-abschnitt";
    platzDomElement.setAttribute("aria-labelledby", "aufgabe-kommentare-titel");
    zeichneGeruest();
    zeigeStatus(WORTLAUT.laedt);
    liesNeuesteSeite();
  }

  function vergiss() {
    if (zustand !== null) {
      zustand.lauf += 1;
    }

    zustand = null;
  }

  function zeichneGeruest() {
    const kopfDomElement = document.createElement("div");
    kopfDomElement.className = "beschr-kopf";
    const titelDomElement = document.createElement("h3");
    titelDomElement.id = "aufgabe-kommentare-titel";
    titelDomElement.textContent = WORTLAUT.titel;
    kopfDomElement.append(titelDomElement);
    const statusDomElement = document.createElement("p");
    statusDomElement.id = "aufgabe-kommentare-status";
    statusDomElement.className = "beschr-neben";
    statusDomElement.setAttribute("role", "status");
    const frueherDomElement = document.createElement("div");
    frueherDomElement.id = "aufgabe-kommentare-frueher";
    const listeDomElement = document.createElement("ol");
    listeDomElement.id = "aufgabe-kommentare-liste";
    listeDomElement.className = "kommentar-liste";
    listeDomElement.setAttribute("role", "list");
    const leerDomElement = document.createElement("p");
    leerDomElement.id = "aufgabe-kommentare-leer";
    leerDomElement.className = "beschr-neben";
    leerDomElement.textContent = WORTLAUT.leer;
    leerDomElement.hidden = true;
    zustand.platz.replaceChildren(kopfDomElement, frueherDomElement, listeDomElement, leerDomElement, statusDomElement);
    if (zustand.darfBearbeiten) {
      zustand.platz.append(baueEingabe());
      zeichneEntwurfszustand();
    }
  }

  // Lesen: die neueste Seite beim Öffnen und nach jeder Meldung; Folgemeldungen während eines Lesens werden zu einem zweiten Lesen
  // zusammengefasst (Angriffsmatrix I0105 F6). Neue Kommentare hängen unten an, bekannte Ids zählen nicht doppelt (F2).
  async function liesNeuesteSeite() {
    if (zustand.liestNach) {
      zustand.nachlesenAusstehend = true;
      return;
    }

    const auftrag = { zustand: zustand, lauf: zustand.lauf };
    zustand.liestNach = true;
    const antwort = await seite.frage(kommentarweg(zustand.kennung) + "?limit=" + SEITENGROESSE, undefined, 15000);
    const istNochDieselbeAufgabe = zustand === auftrag.zustand && zustand.lauf === auftrag.lauf;
    if (!istNochDieselbeAufgabe) {
      return;
    }

    zustand.liestNach = false;
    if (antwort.status !== 200 || !istSeite(antwort.inhalt)) {
      zustand.nachlesenAusstehend = false;
    }

    if (antwort.status === 404) {
      kanbanE.aufgabenfenster.liesNachNichtGefunden();
      return;
    }

    if (antwort.status !== 200 || !istSeite(antwort.inhalt)) {
      zeigeStatus(WORTLAUT.lesefehler);
      return;
    }

    uebernimmNeuesteSeite(antwort.inhalt);
    if (zustand.nachlesenAusstehend) {
      zustand.nachlesenAusstehend = false;
      liesNeuesteSeite();
    }
  }

  function kommentarweg(kennung) {
    return "/api/aufgaben/" + kennung + "/kommentare";
  }

  function istSeite(inhalt) {
    return typeof inhalt.anzahl === "number" && Array.isArray(inhalt.kommentare);
  }

  function uebernimmNeuesteSeite(seiteninhalt) {
    const neue = seiteninhalt.kommentare.filter(kommentar => !zustand.ids.has(kommentar.id));
    const istErstesLesen = !zustand.geladen;
    if (istErstesLesen) {
      zustand.geladen = true;
      zustand.frueher = cursorAus(seiteninhalt);
      zeichneFrueherKnopf();
      if (element("status").textContent === WORTLAUT.laedt) {
        zeigeStatus("");
      }
    }

    haengeUntenAn(neue);
    zeigeLeerzustand();
    const kamFremdesHinzu = !istErstesLesen && neue.length > 0;
    if (kamFremdesHinzu) {
      zeigeStatus(WORTLAUT.neuerKommentar);
    }
  }

  function cursorAus(seiteninhalt) {
    if (typeof seiteninhalt.frueher !== "number") {
      return null;
    }

    return seiteninhalt.frueher;
  }

  function haengeUntenAn(kommentare) {
    const listeDomElement = element("liste");
    kommentare.forEach(function (kommentar) {
      if (zustand.ids.has(kommentar.id)) {
        return;
      }

      zustand.ids.add(kommentar.id);
      fuegeNachIdEin(listeDomElement, baueEintrag(kommentar), kommentar.id);
    });
  }

  // Die Reihenfolge ist die der Kommentar-Ids, nicht die des Antworteingangs: Erstantwort und Sendeantwort dürfen in jeder Folge ankommen.
  function fuegeNachIdEin(listeDomElement, eintragDomElement, id) {
    const naechster = Array.from(listeDomElement.children).find(vorhanden => Number(vorhanden.dataset.kommentar) > id);
    listeDomElement.insertBefore(eintragDomElement, naechster || null);
  }

  function zeigeLeerzustand() {
    element("leer").hidden = zustand.ids.size > 0;
  }

  function zeigeStatus(text) {
    element("status").textContent = text;
  }

  // Ein Kommentar: Kopf (Kürzel, Name, Zeitpunkt) als Text außerhalb des gerenderten Texts, der Text nur über die Senke (G2, G4).
  function baueEintrag(kommentar) {
    const eintragDomElement = document.createElement("li");
    eintragDomElement.className = "kommentar-eintrag";
    eintragDomElement.dataset.kommentar = String(kommentar.id);
    eintragDomElement.tabIndex = -1;
    eintragDomElement.append(baueMetadaten(kommentar), baueLesetext(kommentar.text));
    return eintragDomElement;
  }

  function baueMetadaten(kommentar) {
    const metadatenDomElement = document.createElement("div");
    metadatenDomElement.className = "kommentar-metadaten";
    const handeltUeberFremdenKey = typeof kommentar.ueber === "object" && kommentar.ueber !== null;
    if (handeltUeberFremdenKey) {
      metadatenDomElement.append(kanbanE.aufgabeurheber.baue("", kommentar.person, kommentar.ueber), baueZeitangabe(kommentar));
      return metadatenDomElement;
    }

    const personDomElement = document.createElement("strong");
    const kuerzelDomElement = document.createElement("bdi");
    kuerzelDomElement.className = "person-kuerzel mono";
    const nameDomElement = document.createElement("bdi");
    const person = kommentar.person || {};
    kuerzelDomElement.textContent = String(person.kuerzel || "");
    nameDomElement.textContent = String(person.name || "");
    personDomElement.append(kuerzelDomElement, " ", nameDomElement);
    metadatenDomElement.append(personDomElement, baueZeitangabe(kommentar));
    return metadatenDomElement;
  }

  // Der Zeitpunkt allein, oder — bei einem Nachtrag — Zeitpunkt, Marke und Schreibzeit als eine Gruppe, die per Fokus die Schreibzeit zeigt (D0011 #kommentare-nachgetragen).
  // Die Marke ist festes Wort, nie ein Datenfeld; nur `nachgetragen === true` setzt sie.
  function baueZeitangabe(kommentar) {
    const zeitDomElement = baueZeitpunkt(kommentar.zeitpunkt);
    const istNachgetragen = kommentar.nachgetragen === true && typeof kommentar.id === "number";
    if (!istNachgetragen) {
      return zeitDomElement;
    }

    const markeId = "kommentar-" + kommentar.id + "-marke";
    const schreibzeitId = "kommentar-" + kommentar.id + "-schreibzeit";
    const gruppeDomElement = document.createElement("div");
    gruppeDomElement.className = "kommentar-zeitgruppe";
    gruppeDomElement.setAttribute("role", "group");
    gruppeDomElement.tabIndex = 0;
    gruppeDomElement.setAttribute("aria-labelledby", markeId);
    gruppeDomElement.setAttribute("aria-describedby", schreibzeitId);
    const markeDomElement = document.createElement("span");
    markeDomElement.className = "kommentar-nachgetragen";
    markeDomElement.id = markeId;
    markeDomElement.textContent = WORTLAUT.nachgetragen;
    const schreibzeitDomElement = document.createElement("span");
    schreibzeitDomElement.className = "kommentar-schreibzeit";
    schreibzeitDomElement.id = schreibzeitId;
    const geschriebenDomElement = baueZeitpunkt(kommentar.geschriebenAm);
    schreibzeitDomElement.append(WORTLAUT.geschriebenAm + " ", geschriebenDomElement);
    markeDomElement.setAttribute("title", WORTLAUT.geschriebenAm + " " + geschriebenDomElement.textContent);
    gruppeDomElement.append(zeitDomElement, markeDomElement, schreibzeitDomElement);
    return gruppeDomElement;
  }

  function baueZeitpunkt(roherZeitpunkt) {
    const zeitDomElement = document.createElement("time");
    const zeitpunkt = new Date(roherZeitpunkt);
    const istLesbar = typeof roherZeitpunkt === "string" && !Number.isNaN(zeitpunkt.getTime());
    if (!istLesbar) {
      zeitDomElement.textContent = WORTLAUT.zeitUnbekannt;
      return zeitDomElement;
    }

    zeitDomElement.dateTime = zeitpunkt.toISOString();
    zeitDomElement.textContent = ZEITFORMAT.format(zeitpunkt) + " Uhr";
    return zeitDomElement;
  }

  function baueLesetext(text) {
    const lesetextDomElement = document.createElement("div");
    lesetextDomElement.className = "beschr-lesetext";
    const istGerendert = kanbanE.markdownSenke.zeige(lesetextDomElement, String(text), UEBERSCHRIFTSTUFE);
    if (!istGerendert) {
      lesetextDomElement.classList.add("beschr-roh");
      lesetextDomElement.setAttribute("title", WORTLAUT.rohtext);
      return lesetextDomElement;
    }

    lesetextDomElement.querySelectorAll(".md-tab").forEach(huelleDomElement => macheErreichbar(huelleDomElement, WORTLAUT.tabelle));
    lesetextDomElement.querySelectorAll("pre").forEach(huelleDomElement => macheErreichbar(huelleDomElement, WORTLAUT.codeblock));
    return lesetextDomElement;
  }

  function macheErreichbar(huelleDomElement, name) {
    huelleDomElement.tabIndex = 0;
    huelleDomElement.setAttribute("role", "region");
    huelleDomElement.setAttribute("aria-label", name);
  }

  // Frühere Kommentare: oberhalb eingefügt, Fokus auf dem ersten neu geladenen; ein Ladefehler lässt Liste und Entwurf stehen.
  function zeichneFrueherKnopf() {
    const ortDomElement = element("frueher");
    if (zustand.frueher === null) {
      ortDomElement.replaceChildren();
      return;
    }

    const knopfDomElement = baueKnopf("aufgabe-kommentare-frueher-knopf", WORTLAUT.frueher, liesFruehereSeite);
    knopfDomElement.classList.add("kommentar-frueher");
    knopfDomElement.setAttribute("aria-describedby", "aufgabe-kommentare-frueher-fehler");
    const fehlerDomElement = document.createElement("p");
    fehlerDomElement.id = "aufgabe-kommentare-frueher-fehler";
    fehlerDomElement.className = "beschr-meldung aufgabe-fehler";
    fehlerDomElement.setAttribute("role", "alert");
    fehlerDomElement.hidden = true;
    ortDomElement.replaceChildren(knopfDomElement, fehlerDomElement);
  }

  async function liesFruehereSeite() {
    const auftrag = { zustand: zustand, lauf: zustand.lauf };
    const pfad = kommentarweg(zustand.kennung) + "?limit=" + SEITENGROESSE + "&frueher=" + encodeURIComponent(String(zustand.frueher));
    const antwort = await seite.frage(pfad, undefined, 15000);
    const istNochDieselbeAufgabe = zustand === auftrag.zustand && zustand.lauf === auftrag.lauf;
    if (!istNochDieselbeAufgabe) {
      return;
    }

    if (antwort.status !== 200 || !istSeite(antwort.inhalt)) {
      const fehlerDomElement = element("frueher-fehler");
      fehlerDomElement.textContent = WORTLAUT.frueherFehler;
      fehlerDomElement.hidden = false;
      return;
    }

    const ersterNeuer = fuegeObenEin(antwort.inhalt.kommentare);
    zustand.frueher = cursorAus(antwort.inhalt);
    zeichneFrueherKnopf();
    if (ersterNeuer !== null) {
      ersterNeuer.focus();
    }
  }

  function fuegeObenEin(kommentare) {
    const listeDomElement = element("liste");
    const unbekannte = kommentare.filter(kommentar => !zustand.ids.has(kommentar.id));
    const eintraege = unbekannte.map(function (kommentar) {
      zustand.ids.add(kommentar.id);
      return baueEintrag(kommentar);
    });
    listeDomElement.prepend(...eintraege);
    if (eintraege.length === 0) {
      return null;
    }

    return eintraege[0];
  }

  // Eingabe: nur mit Bearbeitungsrecht; Enter beginnt eine neue Zeile, Strg+Enter und „Kommentieren“ senden.
  function baueEingabe() {
    const editDomElement = document.createElement("div");
    editDomElement.className = "beschr-edit";
    editDomElement.id = "aufgabe-kommentare-eingabe";
    const labelDomElement = document.createElement("label");
    labelDomElement.htmlFor = "aufgabe-kommentare-feld";
    labelDomElement.textContent = WORTLAUT.feld;
    const feldDomElement = document.createElement("textarea");
    feldDomElement.id = "aufgabe-kommentare-feld";
    feldDomElement.className = "beschr-feld";
    feldDomElement.rows = 4;
    feldDomElement.setAttribute("aria-describedby", "aufgabe-kommentare-zaehler aufgabe-kommentare-meldung aufgabe-kommentare-hilfe");
    feldDomElement.addEventListener("input", aktualisiereEntwurf);
    feldDomElement.addEventListener("keydown", beiTasteImFeld);
    const zaehlerDomElement = document.createElement("p");
    zaehlerDomElement.id = "aufgabe-kommentare-zaehler";
    zaehlerDomElement.className = "beschr-neben mono";
    const meldungDomElement = document.createElement("p");
    meldungDomElement.id = "aufgabe-kommentare-meldung";
    meldungDomElement.className = "beschr-meldung aufgabe-fehler";
    meldungDomElement.setAttribute("role", "alert");
    const sendestatusDomElement = document.createElement("p");
    sendestatusDomElement.id = "aufgabe-kommentare-sendestatus";
    sendestatusDomElement.className = "beschr-neben";
    sendestatusDomElement.setAttribute("role", "status");
    const hilfeDomElement = document.createElement("p");
    hilfeDomElement.id = "aufgabe-kommentare-hilfe";
    hilfeDomElement.className = "beschr-neben";
    hilfeDomElement.textContent = "Strg + Enter sendet · Enter beginnt eine neue Zeile · Esc verwirft.";
    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "beschr-aktionen";
    const sendenDomElement = baueKnopf("aufgabe-kommentare-senden", WORTLAUT.kommentieren, sende);
    sendenDomElement.classList.add("beschr-haupt");
    aktionenDomElement.append(sendenDomElement);
    editDomElement.append(labelDomElement, feldDomElement, zaehlerDomElement, meldungDomElement, sendestatusDomElement, hilfeDomElement, aktionenDomElement);
    return editDomElement;
  }

  function baueKnopf(id, text, beiKlick) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.id = id;
    knopfDomElement.className = "aufgabe-knopf";
    knopfDomElement.textContent = text;
    knopfDomElement.addEventListener("click", beiKlick);
    return knopfDomElement;
  }

  function feld() {
    return element("feld");
  }

  // Elemente des Abschnitts über seinen Platz, nicht über das Dokument: beim ersten Zeichnen hängt der Platz noch nicht im Fenster.
  function element(name) {
    return zustand.platz.querySelector("#aufgabe-kommentare-" + name);
  }

  function aktualisiereEntwurf() {
    zustand.entwurf.text = feld().value;
    zustand.entwurf.meldung = null;
    zeichneEntwurfszustand();
  }

  // Zeichnet nur Zähler, Meldung, Status und Knopf; das Feld behält Wert, Cursor und Fokus.
  function zeichneEntwurfszustand() {
    const entwurf = zustand.entwurf;
    const laenge = zaehleCodepunkte(entwurf.text);
    const istZuLang = laenge > HOECHSTENS;
    element("zaehler").textContent = zahlAlsText(laenge) + " von " + zahlAlsText(HOECHSTENS) + " Zeichen";
    let meldung = entwurf.meldung;
    if (istZuLang) {
      meldung = WORTLAUT.zuLang;
    }

    const meldungDomElement = element("meldung");
    meldungDomElement.textContent = meldung || "";
    meldungDomElement.hidden = !meldung;
    feld().setAttribute("aria-invalid", String(Boolean(meldung)));
    let sendestatus = "";
    if (entwurf.sendet) {
      sendestatus = WORTLAUT.sendetStatus;
    }

    element("sendestatus").textContent = sendestatus;
    // Während des Sendens und der Rückfrage ist das Feld gesperrt; aria-disabled statt disabled hält den Fokus am Knopf (WCAG 2.4.3).
    const istGesperrt = entwurf.sendet || entwurf.rueckfrage !== null;
    feld().readOnly = istGesperrt;
    const sendenDomElement = element("senden");
    sendenDomElement.textContent = WORTLAUT.kommentieren;
    if (entwurf.sendet) {
      sendenDomElement.textContent = WORTLAUT.sendet;
    }

    sendenDomElement.setAttribute("aria-disabled", String(istGesperrt || istZuLang));
  }

  function beiTasteImFeld(ereignis) {
    const istStrgEnter = ereignis.key === "Enter" && (ereignis.ctrlKey || ereignis.metaKey);
    if (istStrgEnter) {
      ereignis.preventDefault();
      sende();
    }
  }

  // Senden genau einmal: die Leer- und Längenregel prüft vor jedem Aufruf; während des Sendens sind Feld und Knopf gesperrt, und die
  // Antwort zählt nur für denselben Lauf. Nach einem unbestätigten Senden wird nie still wiederholt (F5).
  async function sende() {
    const entwurf = zustand.entwurf;
    const darfSenden = !entwurf.sendet && entwurf.rueckfrage === null && zaehleCodepunkte(entwurf.text) <= HOECHSTENS;
    if (!darfSenden) {
      return;
    }

    if (istLeer(entwurf.text)) {
      entwurf.meldung = WORTLAUT.leerEingabe;
      zeichneEntwurfszustand();
      feld().focus();
      return;
    }

    entwurf.sendet = true;
    entwurf.meldung = null;
    zeigeStatus("");
    zeichneEntwurfszustand();
    const auftrag = { zustand: zustand, lauf: zustand.lauf, entwurf: entwurf };
    const koerper = JSON.stringify({ text: entwurf.text });
    const antwort = await seite.frage(kommentarweg(zustand.kennung),
      { method: "POST", headers: { Accept: "application/json", "Content-Type": "application/json" }, body: koerper }, 15000);
    const istNochDerselbeEntwurf = zustand === auftrag.zustand && zustand.lauf === auftrag.lauf && zustand.entwurf === auftrag.entwurf;
    if (!istNochDerselbeEntwurf) {
      return;
    }

    entwurf.sendet = false;
    if (antwort.status === 201 && typeof antwort.inhalt.id === "number") {
      uebernimmGesendet(antwort.inhalt);
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    entwurf.meldung = fehlerwortlaut(antwort);
    zeichneEntwurfszustand();
    feld().focus();
  }

  function fehlerwortlaut(antwort) {
    const code = antwort.inhalt.fehler;
    if (antwort.status === 413 || code === "kommentar.zu-lang") {
      return WORTLAUT.zuLang;
    }

    if (code === "kommentar.ungueltig") {
      return WORTLAUT.ungueltig;
    }

    if (code === "kommentar.leer") {
      return WORTLAUT.leerEingabe;
    }

    if (antwort.status === 403) {
      return WORTLAUT.ohneRecht;
    }

    if (antwort.status === 404) {
      return WORTLAUT.weg;
    }

    return WORTLAUT.unbestaetigt;
  }

  function uebernimmGesendet(kommentar) {
    haengeUntenAn([kommentar]);
    zeigeLeerzustand();
    zustand.entwurf = { text: "", sendet: false, meldung: null, rueckfrage: null, cursor: null };
    const feldDomElement = feld();
    feldDomElement.value = "";
    zeichneEntwurfszustand();
    zeigeStatus(WORTLAUT.gesendet);
    feldDomElement.focus();
    holeDieEingabeInDenSichtbarenBereich();
  }

  // Der neue Kommentar schiebt die Eingabe nach unten; focus() scrollt nicht, wenn das Feld schon den Fokus hat. Erst die ganze Eingabe
  // (Feld und Knopf), danach das Feld selbst, falls die Eingabe höher ist als der sichtbare Bereich.
  function holeDieEingabeInDenSichtbarenBereich() {
    element("eingabe").scrollIntoView({ block: "nearest" });
    feld().scrollIntoView({ block: "nearest" });
  }

  // Esc im Feld verwirft den Entwurf ohne Aufruf und lässt das Fenster offen; ohne Entwurf schließt es (der Rahmen fragt weiter).
  // In der Rückfrage wirkt Esc wie „Weiter bearbeiten“, während des Sendens bleibt alles stehen.
  function beiEsc() {
    if (zustand === null || !zustand.darfBearbeiten) {
      return false;
    }

    const entwurf = zustand.entwurf;
    if (entwurf.rueckfrage !== null) {
      bearbeiteWeiter();
      return true;
    }

    if (entwurf.sendet) {
      return true;
    }

    if (entwurf.text === "") {
      return false;
    }

    verwirfEntwurf();
    return true;
  }

  function verwirfEntwurf() {
    zustand.entwurf = { text: "", sendet: false, meldung: null, rueckfrage: null, cursor: null };
    const feldDomElement = feld();
    feldDomElement.value = "";
    zeichneEntwurfszustand();
    feldDomElement.focus();
  }

  function hatEntwurf() {
    return zustand !== null && zustand.darfBearbeiten && !zustand.entwurf.sendet && zustand.entwurf.text !== "";
  }

  // ✕, Zurück-Taste und Aufgabenwechsel: mit Entwurf hält der Abschnitt das Fenster mit einer Rückfrage auf (wie „Beschreibung“).
  function haeltAuf(weiter) {
    if (!hatEntwurf()) {
      return false;
    }

    const entwurf = zustand.entwurf;
    const offeneRueckfrage = zustand.platz.querySelector(".beschr-entscheidung");
    if (offeneRueckfrage !== null) {
      entwurf.rueckfrage = weiter;
      element("weiter").focus();
      return true;
    }

    const feldDomElement = feld();
    entwurf.cursor = [feldDomElement.selectionStart, feldDomElement.selectionEnd];
    entwurf.rueckfrage = weiter;
    const entscheidungDomElement = document.createElement("div");
    entscheidungDomElement.className = "beschr-entscheidung";
    entscheidungDomElement.setAttribute("role", "group");
    entscheidungDomElement.setAttribute("aria-labelledby", "aufgabe-kommentare-rueckfrage");
    const frageDomElement = document.createElement("h4");
    frageDomElement.id = "aufgabe-kommentare-rueckfrage";
    frageDomElement.textContent = WORTLAUT.rueckfrage;
    const textDomElement = document.createElement("p");
    textDomElement.textContent = WORTLAUT.rueckfrageText;
    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "beschr-aktionen";
    const weiterDomElement = baueKnopf("aufgabe-kommentare-weiter", WORTLAUT.weiter, bearbeiteWeiter);
    weiterDomElement.classList.add("beschr-haupt");
    aktionenDomElement.append(weiterDomElement, baueKnopf("aufgabe-kommentare-entwurf-verwerfen", WORTLAUT.entwurfVerwerfen, fuehreWunschAus));
    entscheidungDomElement.append(frageDomElement, textDomElement, aktionenDomElement);
    element("eingabe").append(entscheidungDomElement);
    zeichneEntwurfszustand();
    weiterDomElement.focus();
    return true;
  }

  function bearbeiteWeiter() {
    const entscheidungDomElement = zustand.platz.querySelector(".beschr-entscheidung");
    if (entscheidungDomElement !== null) {
      entscheidungDomElement.remove();
    }

    let cursor = [0, 0];
    if (zustand.entwurf.cursor !== null) {
      cursor = zustand.entwurf.cursor;
    }

    zustand.entwurf.rueckfrage = null;
    zeichneEntwurfszustand();
    const feldDomElement = feld();
    feldDomElement.focus();
    feldDomElement.setSelectionRange(cursor[0], cursor[1]);
  }

  function fuehreWunschAus() {
    const weiter = zustand.entwurf.rueckfrage;
    zustand.entwurf = { text: "", sendet: false, meldung: null, rueckfrage: null, cursor: null };
    weiter();
  }

  // Meldung „aufgabe.kommentiert“ zur offenen Aufgabe: nur die Kommentare lesen nach; Entwurf, Fokus und Cursor bleiben unberührt.
  function beiKommentar() {
    if (zustand === null || !zustand.geladen) {
      return;
    }

    liesNeuesteSeite();
  }

  function warnVorDemVerlassen(ereignis) {
    if (hatEntwurf()) {
      ereignis.preventDefault();
      ereignis.returnValue = "";
    }
  }

  window.addEventListener("beforeunload", warnVorDemVerlassen);
  kanbanE.aufgabenfenster.abschnitt({ name: "kommentare",
    kuerzel: { taste: "k", text: "Kommentar schreiben", aktion: () => feld().focus(),
      angeboten: () => zustand !== null && zustand.darfBearbeiten && !zustand.entwurf.sendet },
    reihenfolge: 40, zeige: zeige, vergiss: vergiss, beiEsc: beiEsc, haeltAuf: haeltAuf,
    beiKommentar: beiKommentar });
  kanbanE.aufgabeKommentare = { istLeer: istLeer, zaehleCodepunkte: zaehleCodepunkte };
}());
