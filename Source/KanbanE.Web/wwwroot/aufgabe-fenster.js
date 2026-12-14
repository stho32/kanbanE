(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const tasten = kanbanE.tasten;
  const ORT = "aufgabe-fenster";
  // Ersatztitel des Artboards: Der Dialog trägt vom Öffnen an einen Namen, bis der Aufgabentitel vorliegt (WCAG 4.1.2).
  const ERSATZTITEL = "Aufgabe";
  const NICHT_MEHR_VERFUEGBAR = "Die Aufgabe ist nicht mehr verfügbar.";
  const fensterDomElement = document.getElementById("aufgabe-fenster");
  const nummerDomElement = document.getElementById("aufgabe-fenster-nr");
  const vollnummerDomElement = document.getElementById("aufgabe-fenster-vollnummer");
  const klasseDomElement = document.getElementById("aufgabe-fenster-klasse");
  const klassenfarbfeldDomElement = klasseDomElement.querySelector(".klassenkopf-farbfeld");
  const klassentextDomElement = klasseDomElement.querySelector("bdi");
  const titeltextDomElement = document.getElementById("aufgabe-fenster-titeltext");
  const kopfplatzDomElement = document.getElementById("aufgabe-fenster-kopfplatz");
  const quelleDomElement = document.getElementById("aufgabe-fenster-quelle");
  const quelleLinkDomElement = document.getElementById("aufgabe-fenster-quelle-link");
  const quelleNummerDomElement = document.getElementById("aufgabe-fenster-quelle-nr");
  const quelleTitelDomElement = document.getElementById("aufgabe-fenster-quelle-titel");
  const aktionenDomElement = document.getElementById("aufgabe-fenster-aktionen");
  const menueDomElement = document.getElementById("aufgabe-fenster-menue");
  const linkKopierenDomElement = document.getElementById("aufgabe-fenster-link-kopieren");
  const schliessenDomElement = document.getElementById("aufgabe-fenster-schliessen");
  const kopiertDomElement = document.getElementById("aufgabe-fenster-kopiert");
  const kopierfehlerDomElement = document.getElementById("aufgabe-fenster-kopierfehler");
  const zustandDomElement = document.getElementById("aufgabe-fenster-zustand");
  const lesefehlerDomElement = document.getElementById("aufgabe-fenster-lesefehler");
  const erneutDomElement = document.getElementById("aufgabe-fenster-erneut");
  const inhaltDomElement = document.getElementById("aufgabe-fenster-inhalt");
  const INHALT = "inhalt";
  const angemeldeteAnsichten = new Map();
  const abschnitte = [];
  let offen = null;
  let gezeigteAufgabe = null;
  let zurueckgehalten = null;
  let menue = [];
  let gewaehlteAnsicht = INHALT;
  let laufnummer = 0;
  let beimSchliesswunsch = null;

  // Dieselbe Form wie am Leseweg: nur ASCII-Hex 8-4-4-4-12, ohne m-Flag; die Kennung geht klein weiter.
  function pruefeKennung(roh) {
    const kennungsform = /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/;
    const istKennung = typeof roh === "string" && kennungsform.test(roh);
    if (!istKennung) {
      return "";
    }

    return roh.toLowerCase();
  }

  function oeffne(slug, roheKennung, schliesswunsch) {
    const kennung = pruefeKennung(roheKennung);
    if (kennung === "") {
      return;
    }

    beimSchliesswunsch = schliesswunsch;
    const istDieseAufgabeSchonOffen = fensterDomElement.open && offen !== null && offen.kennung === kennung;
    if (istDieseAufgabeSchonOffen) {
      return;
    }

    laufnummer += 1;
    offen = { slug: slug, kennung: kennung, lauf: laufnummer };
    leere();
    zeigeZustand("Aufgabe lädt …");
    if (!fensterDomElement.open) {
      fensterDomElement.showModal();
      tasten.oeffneFenster(ORT, "Aufgabenfenster");
    }

    schliessenDomElement.focus();
    lies(offen);
  }

  function schliesse() {
    laufnummer += 1;
    offen = null;
    beimSchliesswunsch = null;
    leere();
    if (fensterDomElement.open) {
      fensterDomElement.close();
    }

    tasten.schliesseFenster(ORT);
  }

  function spalteAuf(slug) {
    const platz = gezeigteAufgabe?.boards.find(eintrag => eintrag?.slug === slug);
    return platz?.spalte?.id;
  }

  async function lies(auftrag) {
    auftrag.liestErstmals = true;
    const antwort = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, 15000);
    auftrag.liestErstmals = false;
    if (auftrag.lauf !== laufnummer) {
      return;
    }

    if (antwort.status === 200 && istAufgabe(antwort.inhalt)) {
      zeigeAufgabe(antwort.inhalt, auftrag.slug);
      if (auftrag.liestNochmal) {
        const nurFortschritt = !auftrag.liestAufgabeNochmal;
        auftrag.liestNochmal = false;
        auftrag.liestAufgabeNochmal = false;
        await beiAenderung(auftrag.kennung, nurFortschritt);
      }

      return;
    }

    if (antwort.status === 401) {
      schliesse();
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    if (antwort.status === 404) {
      leere();
      zeigeZustand("Aufgabe nicht gefunden");
      return;
    }

    zeigeLesefehler();
  }

  function istAufgabe(aufgabe) {
    return typeof aufgabe.titel === "string" && Array.isArray(aufgabe.boards) && Array.isArray(aufgabe.zustaendige);
  }

  function zeigeLesefehler() {
    leere();
    lesefehlerDomElement.hidden = false;
    erneutDomElement.focus();
  }

  function zeigeZustand(text) {
    zustandDomElement.textContent = text;
    zustandDomElement.hidden = false;
  }

  // Leert alles, was eine Aufgabe zeigte: nach einem Schließen, einem 404 oder einem Wechsel steht nichts mehr von ihr im Fenster.
  function leere() {
    menueDomElement.hidden = true;
    aktionenDomElement.setAttribute("aria-expanded", "false");
    aktionenDomElement.hidden = true;
    nummerDomElement.textContent = "";
    vollnummerDomElement.textContent = "";
    zurueckgehalten = null;
    leereKopfklasse();
    titeltextDomElement.textContent = ERSATZTITEL;
    kopfplatzDomElement.replaceChildren();
    leereQuelle();
    zustandDomElement.textContent = "";
    zustandDomElement.hidden = true;
    lesefehlerDomElement.hidden = true;
    kopiertDomElement.hidden = true;
    kopierfehlerDomElement.hidden = true;
    inhaltDomElement.replaceChildren();
    inhaltDomElement.hidden = true;
    vergissDieAnsichten();
    abschnitte.forEach(function (abschnitt) {
      if (abschnitt.vergiss) {
        abschnitt.vergiss();
      }
    });
  }

  function zeigeAufgabe(aufgabe, slug) {
    leere();
    zeigeKopf(aufgabe, slug);
    gezeigteAufgabe = aufgabe;
    const angeboteneAnsichten = bestimmeAngeboteneAnsichten(aufgabe.ansichten, angemeldeteAnsichten);
    inhaltDomElement.append(baueAnsichtsmenue(angeboteneAnsichten));
    waehleAnsicht(INHALT, false);
    inhaltDomElement.hidden = false;
    aktionenDomElement.hidden = false;
  }

  function zeigeKopf(aufgabe, slug) {
    const hatNummer = aufgabe.nummer !== null && typeof aufgabe.nummer === "object";
    if (hatNummer) {
      nummerDomElement.textContent = kanbanE.boardsicht.nummerAlsText(aufgabe.nummer, slug);
      vollnummerDomElement.textContent = aufgabe.nummer.anzeige;
    }

    zeigeTitelUndKlasse(aufgabe);
    zeigeQuelle(aufgabe, slug);
  }

  // Der Rückverweis einer ausgegliederten Aufgabe (ADR-0056 Festlegung 7): Nummer und Titel stehen nur als Text, der Verweis wird aus Kennung der Quelle und
  // dem Board der Adresse gebaut, nie aus Titel oder Nummer. Fehlt das Feld (keine Ausgliederung oder die Quelle ist nicht sichtbar), fehlt die ganze Zeile.
  function zeigeQuelle(aufgabe, slug) {
    const quelle = aufgabe.ausgegliedertAus;
    const hatQuelle = quelle !== null && typeof quelle === "object";
    const kennung = hatQuelle ? pruefeKennung(quelle.id) : "";
    const istDarstellbar = kennung !== "" && typeof quelle.titel === "string" && typeof slug === "string" && slug !== "";
    if (!istDarstellbar) {
      leereQuelle();
      return;
    }

    const hatNummer = quelle.nummer !== null && typeof quelle.nummer === "object" && typeof quelle.nummer.anzeige === "string";
    quelleNummerDomElement.textContent = hatNummer ? quelle.nummer.anzeige : "";
    quelleTitelDomElement.textContent = quelle.titel;
    quelleLinkDomElement.href = "#/board/" + encodeURIComponent(slug) + "/aufgabe/" + kennung;
    quelleDomElement.hidden = false;
  }

  function leereQuelle() {
    quelleDomElement.hidden = true;
    quelleNummerDomElement.textContent = "";
    quelleTitelDomElement.textContent = "";
    quelleLinkDomElement.removeAttribute("href");
  }

  function zeigeTitelUndKlasse(aufgabe) {
    titeltextDomElement.textContent = aufgabe.titel;
    zeigeKopfklasse(aufgabe.klasse);
  }

  function zeigeKopfklasse(klasse) {
    if (klasse === null || typeof klasse !== "object") {
      leereKopfklasse();
      return;
    }

    loescheKopffarbe();
    const istGefuehrt = typeof klasse.bezeichnung === "string";
    if (istGefuehrt) {
      klassentextDomElement.textContent = klasse.bezeichnung;
      kanbanE.klassen.setzeFarbe(fensterDomElement, klasse.farbe);
    } else {
      klassentextDomElement.textContent = klasse.schluessel;
    }

    klasseDomElement.classList.toggle("klassenkopf-fremd", !istGefuehrt);
    klassenfarbfeldDomElement.hidden = !istGefuehrt;
    klasseDomElement.hidden = false;
  }

  function leereKopfklasse() {
    klasseDomElement.hidden = true;
    klassenfarbfeldDomElement.hidden = true;
    klassentextDomElement.textContent = "";
    klasseDomElement.classList.remove("klassenkopf-fremd");
    loescheKopffarbe();
  }

  function loescheKopffarbe() {
    fensterDomElement.style.removeProperty("--klasse-grund");
    fensterDomElement.style.removeProperty("--klasse-linie");
  }

  // Der Server nennt die Ansichten der Aufgabe; gezeigt wird nur, wofür ein Modul angemeldet ist, Inhalt immer zuerst.
  // Namen aus der Antwort sind nur Schlüssel in die Map der Anmeldungen, nie Text, Attribut oder Selektor.
  function bestimmeAngeboteneAnsichten(namenDerAntwort, anmeldungen) {
    const angeboteneAnsichten = [];
    if (anmeldungen.has(INHALT)) {
      angeboteneAnsichten.push(anmeldungen.get(INHALT));
    }

    if (!Array.isArray(namenDerAntwort)) {
      return angeboteneAnsichten;
    }

    namenDerAntwort.forEach(function (name) {
      const istAngemeldet = typeof name === "string" && anmeldungen.has(name);
      if (!istAngemeldet) {
        return;
      }

      const ansicht = anmeldungen.get(name);
      if (!angeboteneAnsichten.includes(ansicht)) {
        angeboteneAnsichten.push(ansicht);
      }
    });
    return angeboteneAnsichten;
  }

  // Reiterband (tablist „Ansichten“) und je Ansicht ein leerer Bereich; Kennungen aus festem Präfix und dem Namen des Moduls.
  function baueAnsichtsmenue(angeboteneAnsichten) {
    const fragment = document.createDocumentFragment();
    const bandDomElement = document.createElement("div");
    bandDomElement.className = "ansichten-band";
    const reiterlisteDomElement = document.createElement("div");
    reiterlisteDomElement.className = "ansichten-reiterliste";
    reiterlisteDomElement.setAttribute("role", "tablist");
    reiterlisteDomElement.setAttribute("aria-label", "Ansichten");
    reiterlisteDomElement.addEventListener("keydown", beiTasteImMenue);
    bandDomElement.append(reiterlisteDomElement);
    haltDieBandhoeheFrei(bandDomElement);
    fragment.append(bandDomElement);
    menue = angeboteneAnsichten.map(function (ansicht) {
      const eintrag = { ansicht: ansicht, reiterDomElement: baueAnsichtsreiter(ansicht), bereichDomElement: baueAnsichtsbereich(ansicht), gezeichnet: false };
      eintrag.reiterDomElement.addEventListener("click", function () {
        waehleAnsicht(ansicht.name, true);
      });
      reiterlisteDomElement.append(eintrag.reiterDomElement);
      fragment.append(eintrag.bereichDomElement);
      return eintrag;
    });
    return fragment;
  }

  // Das Band haftet oben im scrollenden Bereich: dessen scroll-padding-top (CSS) folgt der tatsächlichen Höhe des Bands, auch wenn sich
  // Schrift, Zoom oder eine Bildlaufleiste ändern; so landet ein fokussiertes Element nie unter dem Band.
  function haltDieBandhoeheFrei(bandDomElement) {
    const beobachter = new ResizeObserver(function () {
      const rolleDomElement = bandDomElement.closest(".aufgabe-rolle");
      if (rolleDomElement === null) {
        return;
      }

      rolleDomElement.style.setProperty("--ansichten-band-hoehe", bandDomElement.getBoundingClientRect().height + "px");
    });
    beobachter.observe(bandDomElement);
  }

  function baueAnsichtsreiter(ansicht) {
    const reiterDomElement = document.createElement("button");
    reiterDomElement.type = "button";
    reiterDomElement.className = "ansichten-reiter";
    reiterDomElement.id = "aufgabe-ansicht-reiter-" + ansicht.name;
    reiterDomElement.setAttribute("role", "tab");
    reiterDomElement.setAttribute("aria-controls", "aufgabe-ansicht-bereich-" + ansicht.name);
    reiterDomElement.setAttribute("aria-selected", "false");
    reiterDomElement.tabIndex = -1;
    reiterDomElement.textContent = ansicht.titel;
    return reiterDomElement;
  }

  function baueAnsichtsbereich(ansicht) {
    const bereichDomElement = document.createElement("div");
    bereichDomElement.className = "ansichten-bereich";
    bereichDomElement.id = "aufgabe-ansicht-bereich-" + ansicht.name;
    bereichDomElement.setAttribute("role", "tabpanel");
    bereichDomElement.setAttribute("aria-labelledby", "aufgabe-ansicht-reiter-" + ansicht.name);
    bereichDomElement.hidden = true;
    return bereichDomElement;
  }

  // Wählen zeigt nur: ein Bereich wird beim ersten Wählen gezeichnet und danach nie neu gebaut, damit Entwürfe darin bleiben.
  function waehleAnsicht(name, mitFokus) {
    const gewaehlt = menue.find(function (eintrag) {
      return eintrag.ansicht.name === name;
    });
    gewaehlteAnsicht = name;
    menue.forEach(function (eintrag) {
      const istGewaehlt = eintrag === gewaehlt;
      eintrag.reiterDomElement.setAttribute("aria-selected", String(istGewaehlt));
      eintrag.reiterDomElement.tabIndex = -1;
      if (istGewaehlt) {
        eintrag.reiterDomElement.tabIndex = 0;
      }

      eintrag.bereichDomElement.hidden = !istGewaehlt;
    });
    if (!gewaehlt.gezeichnet) {
      zeichneAnsicht(gewaehlt);
    }

    if (mitFokus) {
      gewaehlt.reiterDomElement.focus({ preventScroll: true });
    }

    holeDenReiterInsBand(gewaehlt.reiterDomElement);
  }

  // Scheitert das Zeichnen, bleibt die Ansicht ungezeichnet: erneutes Wählen versucht es noch einmal (PO #100).
  function zeichneAnsicht(eintrag) {
    const bereichDomElement = eintrag.bereichDomElement;
    bereichDomElement.replaceChildren();
    try {
      eintrag.ansicht.zeige(bereichDomElement, gezeigteAufgabe);
      eintrag.gezeichnet = true;
    } catch (fehler) {
      console.error("Ansicht „" + eintrag.ansicht.name + "“ konnte nicht gezeichnet werden:", fehler);
      zeigeAnsichtsfehler(bereichDomElement);
    }

    const hatBedienelement = bereichDomElement.querySelector("button, a[href], textarea, input, select, [tabindex]:not([tabindex='-1'])") !== null;
    if (hatBedienelement) {
      bereichDomElement.removeAttribute("tabindex");
      return;
    }

    bereichDomElement.tabIndex = 0;
  }

  function zeigeAnsichtsfehler(bereichDomElement) {
    const meldungDomElement = document.createElement("p");
    meldungDomElement.className = "aufgabe-fehler ansichten-fehler";
    meldungDomElement.setAttribute("role", "alert");
    meldungDomElement.textContent = "Diese Ansicht konnte nicht angezeigt werden.";
    bereichDomElement.replaceChildren(meldungDomElement);
  }

  // Nur das Band scrollt: der Reiter wird über scrollLeft des Bands geholt, nie über scrollIntoView (das verschöbe Fenster und Inhalt).
  function holeDenReiterInsBand(reiterDomElement) {
    const bandDomElement = reiterDomElement.closest(".ansichten-band");
    const bandRect = bandDomElement.getBoundingClientRect();
    const reiterRect = reiterDomElement.getBoundingClientRect();
    if (reiterRect.left < bandRect.left) {
      bandDomElement.scrollLeft -= bandRect.left - reiterRect.left;
      return;
    }

    if (reiterRect.right > bandRect.right) {
      bandDomElement.scrollLeft += reiterRect.right - bandRect.right;
    }
  }

  function beiTasteImMenue(ereignis) {
    const platz = menue.findIndex(function (eintrag) {
      return eintrag.ansicht.name === gewaehlteAnsicht;
    });
    const zielplatz = bestimmeZielplatz(ereignis.key, platz, menue.length);
    if (zielplatz === -1) {
      return;
    }

    ereignis.preventDefault();
    waehleAnsicht(menue[zielplatz].ansicht.name, true);
  }

  // Pfeile umlaufend, Pos1 und Ende an die Ränder; jede andere Taste wählt nichts (-1).
  function bestimmeZielplatz(taste, platz, anzahl) {
    switch (taste) {
      case "ArrowRight":
        return (platz + 1) % anzahl;
      case "ArrowLeft":
        return (platz - 1 + anzahl) % anzahl;
      case "Home":
        return 0;
      case "End":
        return anzahl - 1;
      default:
        return -1;
    }
  }

  function vergissDieAnsichten() {
    menue.forEach(function (eintrag) {
      if (eintrag.gezeichnet && eintrag.ansicht.vergiss) {
        eintrag.ansicht.vergiss();
      }
    });
    menue = [];
    gewaehlteAnsicht = INHALT;
    gezeigteAufgabe = null;
  }

  function zeigeInhalt(bereichDomElement, aufgabe) {
    bereichDomElement.append(baueRaster(aufgabe));
  }

  function baueRaster(aufgabe) {
    const rasterDomElement = document.createElement("div");
    rasterDomElement.className = "aufgabe-raster";
    const datenDomElement = document.createElement("section");
    datenDomElement.className = "aufgabe-daten";
    datenDomElement.setAttribute("aria-label", "Felder und Zuständige");
    zeigeAbschnitte(datenDomElement, aufgabe, "daten");
    const freiDomElement = document.createElement("div");
    freiDomElement.className = "aufgabe-frei";
    zeigeAbschnitte(freiDomElement, aufgabe, "frei");
    rasterDomElement.append(datenDomElement, freiDomElement);
    return rasterDomElement;
  }

  // Abschnitte späterer Karten (Beschreibung, Felder, Teilaufgaben, Kommentare) melden sich an und zeichnen sich selbst in ihren Platz
  // in der Hauptfläche („frei“) oder rechts („daten“); scheitert einer, steht nur in seinem Platz eine Meldung, das übrige Fenster bleibt.
  function zeigeAbschnitte(flaecheDomElement, aufgabe, ort) {
    abschnitte.forEach(function (abschnitt) {
      if (abschnitt.ort !== ort) {
        return;
      }

      const platzDomElement = document.createElement("section");
      platzDomElement.dataset.abschnitt = abschnitt.name;
      flaecheDomElement.append(platzDomElement);
      try {
        abschnitt.zeige(platzDomElement, aufgabe);
      } catch (fehler) {
        zeigeAbschnittsfehler(platzDomElement);
      }
    });
  }

  function zeigeAbschnittsfehler(platzDomElement) {
    const meldungDomElement = document.createElement("p");
    meldungDomElement.className = "aufgabe-abschnittsfehler aufgabe-fehler";
    meldungDomElement.setAttribute("role", "alert");
    meldungDomElement.textContent = "Dieser Abschnitt konnte nicht angezeigt werden.";
    platzDomElement.replaceChildren(meldungDomElement);
  }

  // Ein Abschnitt mit geändertem Entwurf hält Schließen und Adresswechsel mit einer Rückfrage auf; weiter() führt den Wunsch aus.
  function haeltAuf(weiter) {
    const istOffen = fensterDomElement.open && offen !== null;
    if (!istOffen) {
      return false;
    }

    // Die Rückfrage steht im Inhalt: vorher Inhalt zeigen, damit sie nicht unsichtbar in einem versteckten Bereich steht. Hält kein
    // Abschnitt auf, schließt das Fenster oder zeigt eine andere Aufgabe — die Wahl muss dann nicht zurück.
    const zeigtAndereAnsicht = gewaehlteAnsicht !== INHALT && menue.length > 0;
    if (zeigtAndereAnsicht) {
      waehleAnsicht(INHALT, false);
    }

    return abschnitte.some(function (abschnitt) {
      return Boolean(abschnitt.haeltAuf) && abschnitt.haeltAuf(weiter);
    });
  }

  function gibEscAnDenAbschnittMitFokus() {
    const abschnittMitFokus = findeAbschnittMitFokus();
    if (abschnittMitFokus === undefined) {
      return false;
    }

    return abschnittMitFokus.beiEsc();
  }

  // Ein Abschnitt besitzt seinen Platz (data-abschnitt) und, wenn er sich mit `kopf` anmeldet, den Kopfplatz des Fensters.
  function findeAbschnittMitFokus() {
    const aktivDomElement = document.activeElement;
    const liegtImFenster = aktivDomElement !== null && fensterDomElement.contains(aktivDomElement);
    if (!liegtImFenster) {
      return undefined;
    }

    const platzDomElement = aktivDomElement.closest("[data-abschnitt]");
    const liegtImKopf = kopfplatzDomElement.contains(aktivDomElement);
    return abschnitte.find(function (abschnitt) {
      const liegtImPlatz = platzDomElement !== null && platzDomElement.dataset.abschnitt === abschnitt.name;
      return Boolean(abschnitt.beiEsc) && (liegtImPlatz || (liegtImKopf && abschnitt.kopf));
    });
  }

  // Eine Meldung „aufgabe.geaendert“ zur offenen Aufgabe: das Fenster liest nach und gibt den Stand an Abschnitte und Ansichten.
  function beiFortschritt(kennung) {
    return beiAenderung(kennung, true);
  }

  function beiPlatzentfernung(slug) {
    if (offen?.slug === slug) return beiAenderung(offen.kennung);
  }

  async function beiAenderung(kennung, nurFortschritt = false) {
    const auftrag = offen;
    const betrifftDieOffeneAufgabe = auftrag !== null && auftrag.kennung === pruefeKennung(kennung);
    if (!betrifftDieOffeneAufgabe) {
      return;
    }

    // Eine Meldung während eines Nachlesens wird vorgemerkt, nicht verworfen: das laufende Lesen kann den Stand vor ihr gesehen haben
    // (R00051 K6: zwei schnelle Änderungen einer zweiten Sitzung, Angriffsmatrix I0104 F7).
    if (auftrag.liestErstmals || auftrag.liestNach) {
      auftrag.liestNochmal = true;
      auftrag.liestAufgabeNochmal ||= !nurFortschritt;
      return;
    }

    auftrag.liestNach = true;
    const lauf = auftrag.lauf;
    const stand = auftrag.eigenerStand || 0;
    const antwort = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, 15000);
    auftrag.liestNach = false;
    let warVorgemerkt = auftrag.liestNochmal === true;
    const brauchtGanzeAufgabe = auftrag.liestAufgabeNochmal === true;
    auftrag.liestNochmal = false;
    auftrag.liestAufgabeNochmal = false;
    const istNochDieselbeAnsicht = offen === auftrag && auftrag.lauf === lauf;
    // Eine Lesung, die vor einer inzwischen übernommenen eigenen Schreibantwort begann, kann älter sein als diese: sie wird nicht weitergegeben,
    // die neue Lesung folgt (Code-Review #104 B1; sonst dreht sie in jedem Abschnitt den eigenen Stand zurück).
    const istUeberholt = (auftrag.eigenerStand || 0) !== stand;
    if (istNochDieselbeAnsicht && istUeberholt) {
      warVorgemerkt = true;
    } else if (istNochDieselbeAnsicht && antwort.status === 200 && istAufgabe(antwort.inhalt)) {
      gibFortschrittWeiter(antwort.inhalt);
      if (!nurFortschritt && haeltEinAbschnittDenStandZurueck()) {
        zurueckgehalten = antwort.inhalt;
      } else if (!nurFortschritt) {
        gibDenStandWeiter(antwort.inhalt);
      }
    }

    if (istNochDieselbeAnsicht && warVorgemerkt) {
      await beiAenderung(kennung, !brauchtGanzeAufgabe && nurFortschritt);
    }

    return istNochDieselbeAnsicht && antwort.status === 200;
  }

  function gibFortschrittWeiter(aufgabe) {
    if (gezeigteAufgabe !== null) {
      gezeigteAufgabe = { ...gezeigteAufgabe, fortschritt: aufgabe.fortschritt };
    }

    abschnitte.forEach(function (abschnitt) {
      abschnitt.beiFortschritt?.(aufgabe);
    });
  }

  function uebernimmFortschritt(kennung, fortschritt) {
    if (gezeigteAufgabe?.id !== kennung) return;
    meldeEigenenStand();
    gibFortschrittWeiter({ ...gezeigteAufgabe, fortschritt });
  }

  // Eine Meldung „aufgabe.kommentiert“ zur offenen Aufgabe: nur die Abschnitte mit Kommentaren lesen nach, der Stand bleibt.
  function beiKommentar(kennung) {
    const betrifftDieOffeneAufgabe = offen !== null && offen.kennung === pruefeKennung(kennung);
    if (!betrifftDieOffeneAufgabe) {
      return;
    }

    abschnitte.forEach(function (abschnitt) {
      if (abschnitt.beiKommentar) {
        abschnitt.beiKommentar();
      }
    });
  }

  // Ein Abschnitt bekam für die offene Aufgabe 404: das Fenster liest nach. Ist sie nicht mehr da (Zugriff entzogen, Ereignis noch
  // unterwegs), zeigt es seinen Rahmenzustand ohne alte Daten und Aktionen, Fokus am Schließen; sonst geht der Stand an alle (UX #108 M3).
  async function liesNachNichtGefunden(wortlaut = NICHT_MEHR_VERFUEGBAR) {
    const auftrag = offen;
    if (auftrag === null) {
      return;
    }

    const lauf = auftrag.lauf;
    const antwort = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, 15000);
    const istNochDieselbeAnsicht = offen === auftrag && auftrag.lauf === lauf;
    if (!istNochDieselbeAnsicht) {
      return;
    }

    if (antwort.status === 404) {
      leere();
      zeigeZustand(wortlaut);
      schliessenDomElement.focus();
      return;
    }

    if (antwort.status === 200) {
      gibFortschrittWeiter(antwort.inhalt);
      uebernimmStand(antwort.inhalt);
    }
  }

  // Die Antwort einer eigenen Änderung trägt den neuen Stand: alle Abschnitte und Ansichten übernehmen ihn, damit die nächste Änderung ohne Konflikt
  // speichert (R00047 K6, „Antworten aus eigenen Änderungen aktualisieren den Stand für die übrigen Module“).
  function uebernimmStand(aufgabe) {
    const istOffen = offen !== null && istAufgabe(aufgabe) && pruefeKennung(aufgabe.id) === offen.kennung;
    if (!istOffen) {
      return;
    }

    meldeEigenenStand();
    gibDenStandWeiter(aufgabe);
    gibDenZurueckgehaltenenStandFrei();
  }

  // Solange ein Abschnitt die Antwort auf eine eigene Änderung erwartet, zeichnet das Nachlesen nichts: Kopf und Felder wechseln erst mit der
  // Antwort gemeinsam. Der zurückgehaltene Stand geht danach durch denselben Versionsvergleich wie jeder andere.
  function haeltEinAbschnittDenStandZurueck() {
    return abschnitte.some(function (abschnitt) {
      return Boolean(abschnitt.haeltStandZurueck) && abschnitt.haeltStandZurueck();
    });
  }

  function gibDenZurueckgehaltenenStandFrei() {
    const stand = zurueckgehalten;
    if (stand === null || haeltEinAbschnittDenStandZurueck()) {
      return;
    }

    zurueckgehalten = null;
    gibDenStandWeiter(stand);
  }

  // Eingangstür für jeden nachgelesenen Stand, einziger Ort dieser Prüfung: eine Antwort mit kleinerer Version als der gezeigten ist verspätet und
  // zeichnet weder Kopf noch Abschnitte; eine Lesung, die vor einer eigenen Schreibantwort begann (Zähler, für Änderungen ohne Versionssprung
  // wie Teilaufgaben), wird in beiAenderung vor dieser Tür verworfen. Die Abschnitte prüfen nur noch „gleiche Version“.
  function istVeraltet(aufgabe) {
    const kennenwirDieVersion = gezeigteAufgabe !== null && gezeigteAufgabe.id === aufgabe.id && Number.isInteger(gezeigteAufgabe.version);
    return kennenwirDieVersion && Number.isInteger(aufgabe.version) && aufgabe.version < gezeigteAufgabe.version;
  }

  // Ein Abschnitt hat eine eigene Schreibantwort übernommen: eine gerade laufende Lesung kann älter sein und wird verworfen (beiAenderung).
  function meldeEigenenStand() {
    if (offen !== null) {
      offen.eigenerStand = (offen.eigenerStand || 0) + 1;
    }
  }

  // Ein neuer Stand geht an alle Abschnitte und an die gezeichneten Ansichten; eine erst später gewählte Ansicht zeichnet mit ihm.
  function gibDenStandWeiter(aufgabe) {
    if (istVeraltet(aufgabe)) {
      return;
    }

    if (gezeigteAufgabe?.id === aufgabe.id) {
      aufgabe = { ...aufgabe, fortschritt: gezeigteAufgabe.fortschritt };
    }

    gezeigteAufgabe = aufgabe;
    zeigeTitelUndKlasse(aufgabe);
    abschnitte.forEach(function (abschnitt) {
      if (abschnitt.beiNeuemStand) {
        abschnitt.beiNeuemStand(aufgabe);
      }
    });
    menue.forEach(function (eintrag) {
      if (eintrag.gezeichnet && eintrag.ansicht.beiNeuemStand) {
        eintrag.ansicht.beiNeuemStand(aufgabe);
      }
    });
  }

  // Ansichten späterer Karten (Zeiten, Details, Kosten, Commits, Läufe, Verlauf) melden sich unter dem Namen aus `ansichten` an.
  function ansicht(eintrag) {
    angemeldeteAnsichten.set(eintrag.name, { name: eintrag.name, titel: eintrag.titel, zeige: eintrag.zeige, beiNeuemStand: eintrag.beiNeuemStand,
      vergiss: eintrag.vergiss });
  }

  function abschnitt(eintrag) {
    const kuerzel = eintrag.kuerzel;
    if (kuerzel) {
      tasten.registriere({ ort: ORT, fenster: true, kombination: kuerzel.taste, text: kuerzel.text,
        angeboten: kuerzel.angeboten, aktion: function () {
          if (gewaehlteAnsicht !== INHALT) waehleAnsicht(INHALT, false);
          kuerzel.aktion();
        } });
    }

    let ort = "frei";
    if (eintrag.ort === "daten") {
      ort = "daten";
    }

    abschnitte.push({ name: eintrag.name, ort: ort, kopf: eintrag.kopf === true, reihenfolge: eintrag.reihenfolge, zeige: eintrag.zeige,
      vergiss: eintrag.vergiss, beiEsc: eintrag.beiEsc, haeltAuf: eintrag.haeltAuf, beiNeuemStand: eintrag.beiNeuemStand,
      haeltStandZurueck: eintrag.haeltStandZurueck, beiKommentar: eintrag.beiKommentar, beiFortschritt: eintrag.beiFortschritt });
    abschnitte.sort(function (links, rechts) {
      return links.reihenfolge - rechts.reihenfolge;
    });
  }

  function oeffneMenue() {
    menueDomElement.hidden = false;
    aktionenDomElement.setAttribute("aria-expanded", "true");
    linkKopierenDomElement.focus();
  }

  function schliesseMenue() {
    menueDomElement.hidden = true;
    aktionenDomElement.setAttribute("aria-expanded", "false");
    aktionenDomElement.focus();
  }

  // Der kopierte Wert entsteht nur aus geprüften Teilen: Ursprung, Adresse des gezeigten Boards und die kleine Kennung — nie location.href.
  async function kopiereLink() {
    const auftrag = offen;
    schliesseMenue();
    kopiertDomElement.hidden = true;
    kopierfehlerDomElement.hidden = true;
    const link = window.location.origin + "/#/board/" + encodeURIComponent(auftrag.slug) + "/aufgabe/" + auftrag.kennung;
    try {
      await navigator.clipboard.writeText(link);
    } catch (fehler) {
      zeigeKopierausgang(auftrag, kopierfehlerDomElement);
      return;
    }

    zeigeKopierausgang(auftrag, kopiertDomElement);
  }

  function zeigeKopierausgang(auftrag, ausgangDomElement) {
    const istNochOffen = offen !== null && offen.lauf === auftrag.lauf;
    if (istNochOffen) {
      ausgangDomElement.hidden = false;
    }
  }

  // Der Fokus bleibt im Fenster: Tab am letzten Ziel springt zum ersten, Umschalt+Tab am ersten zum letzten (statt in die Browserleiste).
  function halteDenFokusImFenster(ereignis) {
    if (ereignis.key !== "Tab") {
      return;
    }

    const ziele = Array.from(fensterDomElement.querySelectorAll("button, a[href], textarea, input, select, [tabindex]:not([tabindex='-1'])")).filter(function (zielDomElement) {
      return zielDomElement.getClientRects().length > 0 && !zielDomElement.disabled;
    });
    if (ziele.length === 0) {
      return;
    }

    const erstesZiel = ziele[0];
    const letztesZiel = ziele[ziele.length - 1];
    const verlaesstAmEnde = !ereignis.shiftKey && document.activeElement === letztesZiel;
    const verlaesstAmAnfang = ereignis.shiftKey && document.activeElement === erstesZiel;
    if (verlaesstAmEnde) {
      ereignis.preventDefault();
      erstesZiel.focus();
      return;
    }

    if (verlaesstAmAnfang) {
      ereignis.preventDefault();
      letztesZiel.focus();
    }
  }

  function wuenscheSchliessen() {
    const wirdAufgehalten = haeltAuf(wuenscheSchliessen);
    if (wirdAufgehalten) {
      return;
    }

    const schliesswunsch = beimSchliesswunsch;
    if (schliesswunsch === null) {
      schliesse();
      return;
    }

    schliesswunsch();
  }

  // Esc: Kopfmenü, dann der Abschnitt mit Fokus (nur bei gewähltem Inhalt), sonst Schließwunsch.
  function beiSchliessanfrage() {
    if (!menueDomElement.hidden) {
      schliesseMenue();
      return;
    }

    const nahmDerAbschnittEsc = gewaehlteAnsicht === INHALT && gibEscAnDenAbschnittMitFokus();
    if (nahmDerAbschnittEsc) {
      return;
    }

    wuenscheSchliessen();
  }

  // Esc wird schon beim keydown abgefangen: Chromium lässt ein zweites `cancel` ohne Nutzeraktivierung dazwischen nicht mehr abbrechen
  // und schlösse den Dialog samt Entwurf (zweimal Esc: Rückfrage, dann „Weiter bearbeiten“).
  function beiEscImFenster(ereignis) {
    const istEsc = ereignis.key === "Escape" && !ereignis.isComposing && !ereignis.defaultPrevented;
    if (!istEsc) {
      return;
    }

    ereignis.preventDefault();
    beiSchliessanfrage();
  }

  function bindeFenster() {
    let enterHatRueckfrageBedient = false;
    fensterDomElement.addEventListener("keydown", function (ereignis) {
      if (ereignis.key === "Enter" && !ereignis.repeat) {
        enterHatRueckfrageBedient = !ereignis.isComposing
          && ereignis.target.closest(".beschr-entscheidung button") !== null;
      }

      // Nach einem Fokuswechsel darf dieselbe gehaltene Taste weder einen Abschnitt noch den Browser erneut bedienen.
      const wiederholtVerbrauchteTaste = ereignis.repeat
        && (ereignis.key === "Escape" || (ereignis.key === "Enter" && enterHatRueckfrageBedient));
      if (wiederholtVerbrauchteTaste) {
        ereignis.preventDefault();
        ereignis.stopPropagation();
      }
    }, { capture: true });
    fensterDomElement.addEventListener("cancel", function (ereignis) {
      ereignis.preventDefault();
      beiSchliessanfrage();
    });
    fensterDomElement.addEventListener("keydown", beiEscImFenster);
    fensterDomElement.addEventListener("keydown", halteDenFokusImFenster);
    schliessenDomElement.addEventListener("click", wuenscheSchliessen);
    aktionenDomElement.addEventListener("click", function () {
      if (menueDomElement.hidden) {
        oeffneMenue();
        return;
      }

      schliesseMenue();
    });
    linkKopierenDomElement.addEventListener("click", kopiereLink);
    erneutDomElement.addEventListener("click", function () {
      const auftrag = offen;
      if (auftrag === null) {
        return;
      }

      leere();
      zeigeZustand("Aufgabe lädt …");
      schliessenDomElement.focus();
      laufnummer += 1;
      auftrag.lauf = laufnummer;
      lies(auftrag);
    });
  }

  bindeFenster();
  // Der Platz neben dem Titel im Kopf gehört dem Abschnitt „Felder“ (Stift und Editor, Artboard #felder-titel).
  function kopfplatz() {
    return kopfplatzDomElement;
  }

  ansicht({ name: INHALT, titel: "Inhalt", zeige: zeigeInhalt });
  kanbanE.aufgabenfenster = { pruefeKennung: pruefeKennung, oeffne: oeffne, schliesse: schliesse, spalteAuf, ansicht: ansicht, abschnitt: abschnitt,
    haeltAuf: haeltAuf, beiAenderung: beiAenderung, beiKommentar: beiKommentar, beiFortschritt: beiFortschritt, kopfplatz: kopfplatz, uebernimmStand: uebernimmStand,
    gibDenStandFrei: gibDenZurueckgehaltenenStandFrei, liesNachNichtGefunden: liesNachNichtGefunden, meldeEigenenStand: meldeEigenenStand,
    uebernimmFortschritt: uebernimmFortschritt, beiPlatzentfernung: beiPlatzentfernung,
    bestimmeAngeboteneAnsichten: bestimmeAngeboteneAnsichten };
}());
