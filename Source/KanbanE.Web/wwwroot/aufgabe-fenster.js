(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const tasten = kanbanE.tasten;
  const ORT = "aufgabenfenster";
  // Ersatztitel des Artboards: Der Dialog trägt vom Öffnen an einen Namen, bis der Aufgabentitel vorliegt (WCAG 4.1.2).
  const ERSATZTITEL = "Aufgabe";
  const NICHT_MEHR_VERFUEGBAR = "Die Aufgabe ist nicht mehr verfügbar.";
  const fensterDomElement = document.getElementById("aufgabe-fenster");
  const nummerDomElement = document.getElementById("aufgabe-fenster-nr");
  const titeltextDomElement = document.getElementById("aufgabe-fenster-titeltext");
  const kopfplatzDomElement = document.getElementById("aufgabe-fenster-kopfplatz");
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
  const ansichten = [];
  const abschnitte = [];
  let offen = null;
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
      tasten.oeffneFenster(ORT);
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

  async function lies(auftrag) {
    const antwort = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, 15000);
    if (auftrag.lauf !== laufnummer) {
      return;
    }

    if (antwort.status === 200 && istAufgabe(antwort.inhalt)) {
      zeigeAufgabe(antwort.inhalt, auftrag.slug);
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
    titeltextDomElement.textContent = ERSATZTITEL;
    kopfplatzDomElement.replaceChildren();
    zustandDomElement.textContent = "";
    zustandDomElement.hidden = true;
    lesefehlerDomElement.hidden = true;
    kopiertDomElement.hidden = true;
    kopierfehlerDomElement.hidden = true;
    inhaltDomElement.replaceChildren();
    inhaltDomElement.hidden = true;
    abschnitte.forEach(function (abschnitt) {
      if (abschnitt.vergiss) {
        abschnitt.vergiss();
      }
    });
  }

  function zeigeAufgabe(aufgabe, slug) {
    leere();
    zeigeKopf(aufgabe, slug);
    inhaltDomElement.append(baueReiter(), baueRaster(aufgabe));
    inhaltDomElement.hidden = false;
    aktionenDomElement.hidden = false;
  }

  function zeigeKopf(aufgabe, slug) {
    const hatNummer = aufgabe.nummer !== null && typeof aufgabe.nummer === "object";
    if (hatNummer) {
      nummerDomElement.textContent = kanbanE.boardsicht.nummerAlsText(aufgabe.nummer, slug);
    }

    titeltextDomElement.textContent = aufgabe.titel;
  }

  function baueReiter() {
    const reiterDomElement = document.createElement("div");
    reiterDomElement.className = "aufgabe-reiter";
    const inhaltsreiterDomElement = document.createElement("strong");
    inhaltsreiterDomElement.textContent = "Inhalt";
    reiterDomElement.append(inhaltsreiterDomElement);
    return reiterDomElement;
  }

  function baueRaster(aufgabe) {
    const rasterDomElement = document.createElement("div");
    rasterDomElement.className = "aufgabe-raster";
    const datenDomElement = document.createElement("section");
    datenDomElement.className = "aufgabe-daten";
    datenDomElement.setAttribute("aria-label", "Felder und Zuständige");
    zeigeAbschnitte(datenDomElement, aufgabe, "daten");
    datenDomElement.append(baueUeberschrift("Zuständige"), baueZustaendige(aufgabe.zustaendige));
    const freiDomElement = document.createElement("div");
    freiDomElement.className = "aufgabe-frei";
    zeigeAbschnitte(freiDomElement, aufgabe, "frei");
    rasterDomElement.append(datenDomElement, freiDomElement);
    return rasterDomElement;
  }

  function baueUeberschrift(text) {
    const ueberschriftDomElement = document.createElement("h3");
    ueberschriftDomElement.textContent = text;
    return ueberschriftDomElement;
  }

  function baueZustaendige(zustaendige) {
    if (zustaendige.length === 0) {
      const leerDomElement = document.createElement("p");
      leerDomElement.textContent = "Niemand zuständig.";
      return leerDomElement;
    }

    const listeDomElement = document.createElement("ul");
    listeDomElement.className = "aufgabe-zustaendige";
    zustaendige.forEach(function (person) {
      const eintragDomElement = document.createElement("li");
      const kuerzelDomElement = document.createElement("span");
      kuerzelDomElement.className = "person-kuerzel mono";
      kuerzelDomElement.textContent = person.kuerzel;
      const nameDomElement = document.createElement("bdi");
      nameDomElement.textContent = person.name;
      eintragDomElement.append(kuerzelDomElement, " ", nameDomElement);
      listeDomElement.append(eintragDomElement);
    });
    return listeDomElement;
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

    return abschnitte.some(function (abschnitt) {
      return Boolean(abschnitt.haeltAuf) && abschnitt.haeltAuf(weiter);
    });
  }

  // Esc geht an den Abschnitt, in dem der Fokus liegt, auch wenn ein anderer einen Entwurf hat (Code-Review #108 B1); nimmt er es nicht,
  // folgt der Schließwunsch mit seiner Rückfrage. Nur wenn der Fokus in keinem Abschnitt mit eigenem Esc liegt, gilt die Reihenfolge.
  function gibEscAnDieAbschnitte() {
    const abschnittMitFokus = findeAbschnittMitFokus();
    if (abschnittMitFokus !== undefined) {
      return abschnittMitFokus.beiEsc();
    }

    return abschnitte.some(function (abschnitt) {
      return Boolean(abschnitt.beiEsc) && abschnitt.beiEsc();
    });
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

  // Eine Meldung „aufgabe.geaendert“ zur offenen Aufgabe: das Fenster liest nach und gibt den Stand an die Abschnitte.
  async function beiAenderung(kennung) {
    const auftrag = offen;
    const betrifftDieOffeneAufgabe = auftrag !== null && auftrag.kennung === pruefeKennung(kennung);
    if (!betrifftDieOffeneAufgabe || auftrag.liestNach) {
      return;
    }

    auftrag.liestNach = true;
    const lauf = auftrag.lauf;
    const antwort = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, 15000);
    auftrag.liestNach = false;
    const istNochDieselbeAnsicht = offen === auftrag && auftrag.lauf === lauf;
    if (!istNochDieselbeAnsicht || antwort.status !== 200 || !istAufgabe(antwort.inhalt)) {
      return;
    }

    abschnitte.forEach(function (abschnitt) {
      if (abschnitt.beiNeuemStand) {
        abschnitt.beiNeuemStand(antwort.inhalt);
      }
    });
  }

  // Ein Abschnitt bekam für die offene Aufgabe 404: das Fenster liest nach. Ist sie nicht mehr da (Zugriff entzogen, Ereignis noch
  // unterwegs), zeigt es seinen Rahmenzustand ohne alte Daten und Aktionen, Fokus am Schließen; sonst geht der Stand an alle (UX #108 M3).
  async function liesNachNichtGefunden() {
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
      zeigeZustand(NICHT_MEHR_VERFUEGBAR);
      schliessenDomElement.focus();
      return;
    }

    if (antwort.status === 200) {
      uebernimmStand(antwort.inhalt);
    }
  }

  // Die Antwort einer eigenen Änderung trägt den neuen Stand: alle Abschnitte übernehmen ihn, damit die nächste Änderung ohne Konflikt
  // speichert (R00047 K6, „Antworten aus eigenen Änderungen aktualisieren den Stand für die übrigen Module“).
  function uebernimmStand(aufgabe) {
    const istOffen = offen !== null && istAufgabe(aufgabe) && pruefeKennung(aufgabe.id) === offen.kennung;
    if (!istOffen) {
      return;
    }

    abschnitte.forEach(function (abschnitt) {
      if (abschnitt.beiNeuemStand) {
        abschnitt.beiNeuemStand(aufgabe);
      }
    });
  }

  function ansicht(eintrag) {
    ansichten.push({ name: eintrag.name, zeige: eintrag.zeige });
  }

  function abschnitt(eintrag) {
    let ort = "frei";
    if (eintrag.ort === "daten") {
      ort = "daten";
    }

    abschnitte.push({ name: eintrag.name, ort: ort, kopf: eintrag.kopf === true, reihenfolge: eintrag.reihenfolge, zeige: eintrag.zeige,
      vergiss: eintrag.vergiss, beiEsc: eintrag.beiEsc, haeltAuf: eintrag.haeltAuf, beiNeuemStand: eintrag.beiNeuemStand });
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

  function bindeFenster() {
    fensterDomElement.addEventListener("cancel", function (ereignis) {
      ereignis.preventDefault();
      if (!menueDomElement.hidden) {
        schliesseMenue();
        return;
      }

      const nahmEinAbschnittEsc = gibEscAnDieAbschnitte();
      if (nahmEinAbschnittEsc) {
        return;
      }

      wuenscheSchliessen();
    });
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

  function setzeTitel(titel) {
    titeltextDomElement.textContent = titel;
  }

  kanbanE.aufgabenfenster = { pruefeKennung: pruefeKennung, oeffne: oeffne, schliesse: schliesse, ansicht: ansicht, abschnitt: abschnitt,
    haeltAuf: haeltAuf, beiAenderung: beiAenderung, kopfplatz: kopfplatz, setzeTitel: setzeTitel, uebernimmStand: uebernimmStand,
    liesNachNichtGefunden: liesNachNichtGefunden };
}());
