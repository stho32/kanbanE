(function () {
  "use strict";

  // Abschnitt „Signale“ im Aufgabenfenster (R00050, Artboard D0011 #signale-*, PO #110): getragene Signale mit Bezeichnung in ihrer
  // Farbe, entfernte als Schlüssel ohne Farbe; Setzen über das Menü „Signal setzen“, Zurücknehmen ohne Rückfrage. Fremder Text nur über
  // textContent und Attribute, Farben nur aus der festen Palette, der Schlüssel geht nur über encodeURIComponent in den Pfad
  // (Angriffsmatrix I0110 O1–O3).
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const FRIST_IN_MILLISEKUNDEN = 15000;
  const PALETTE = ["yellow", "amber", "orange", "red", "rose", "pink", "magenta", "violet", "indigo", "blue", "sky", "cyan", "teal", "green",
    "lime", "grey"];
  const WORTLAUT = {
    titel: "Signale",
    leer: "Noch keine Signale.",
    setzen: "Signal setzen",
    zuruecknehmen: "Zurücknehmen",
    nichtMehrEingerichtet: "nicht mehr eingerichtet",
    alleGesetzt: "Alle eingerichteten Signale sind gesetzt.",
    keineEingerichtet: "Keine Signale eingerichtet.",
    sendet: { setzen: "Signal wird gesetzt …", zuruecknehmen: "Signal wird zurückgenommen …" },
    entfernt: "Dieses Signal ist nicht mehr eingerichtet.",
    unbestaetigt: "Die Signaländerung konnte nicht bestätigt werden.",
    vielleichtGespeichert: "Sie kann trotzdem gespeichert worden sein.",
    zuViele: "Höchstens 50 Signale an einer Aufgabe. Nimm zuerst eines zurück.",
    ohneRecht: "Du darfst die Signale dieser Aufgabe nicht mehr ändern.",
    weg: "Die Aufgabe ist nicht mehr verfügbar."
  };
  const SETZEN = "setzen";
  const EINGABEN = ["keydown", "pointerdown", "wheel", "touchstart"];
  const DRUCKTOLERANZ_IN_PIXELN = 6;
  let zustand = null;

  // Die Statusmeldung besteht aus Teilen: die Bezeichnung steht isoliert in einem eigenen bdi, ein Steuerzeichen darin dreht den Rest nicht um.
  function einTeil(text) {
    return [{ text: text }];
  }

  function gesetztMeldung(name) {
    return [{ text: "Signal „" }, { text: name, isoliert: true }, { text: "“ gesetzt." }];
  }

  function zurueckgenommenMeldung(name) {
    return [{ text: "Signal „" }, { text: name, isoliert: true }, { text: "“ zurückgenommen." }];
  }

  // Der einzige Ort, der einen Signalweg baut: die Kennung aus der geprüften Adresse, der Schlüssel genau einmal kodiert.
  function signalweg(kennung, schluessel) {
    return "/api/aufgaben/" + kennung + "/signale/" + encodeURIComponent(schluessel);
  }

  // Nur ein Name aus der festen Palette wird zur Farbe; alles andere bleibt ohne Farbe wie ein entferntes Signal (O2).
  function palettenfarbe(farbe) {
    if (typeof farbe === "string" && PALETTE.includes(farbe)) {
      return farbe;
    }

    return null;
  }

  function signalname(signal) {
    if (signal.bezeichnung !== null) {
      return signal.bezeichnung;
    }

    return signal.schluessel;
  }

  function liesSignale(liste) {
    if (!Array.isArray(liste)) {
      return [];
    }

    return liste.filter(signal => signal !== null && typeof signal === "object" && typeof signal.schluessel === "string")
      .map(function (signal) {
        let bezeichnung = null;
        if (typeof signal.bezeichnung === "string") {
          bezeichnung = signal.bezeichnung;
        }

        return { schluessel: signal.schluessel, bezeichnung: bezeichnung, farbe: palettenfarbe(signal.farbe) };
      });
  }

  function zeige(platzDomElement, aufgabe) {
    vergiss();
    zustand = {
      kennung: kanbanE.aufgabenfenster.pruefeKennung(aufgabe.id),
      platz: platzDomElement,
      signale: liesSignale(aufgabe.signale),
      version: aufgabe.version,
      darfBearbeiten: aufgabe.darfBearbeiten === true,
      eingerichtete: null,
      menueOffen: false,
      menueGewuenscht: false,
      sendet: null,
      meldung: null,
      status: [],
      lauf: 0,
      beobachter: null
    };
    platzDomElement.className = "signale-modul";
    platzDomElement.setAttribute("aria-labelledby", "aufgabe-signale-titel");
    zeichne(null);
    if (zustand.darfBearbeiten) {
      ladeEingerichtete(zustand);
    }
  }

  function vergiss() {
    if (zustand !== null) {
      zustand.lauf += 1;
      beendeFokusBeobachtung();
    }

    zustand = null;
  }

  // ---------- Zeichnen ----------

  function zeichne(fokusziel) {
    const hatteFokus = zustand.platz.contains(document.activeElement);
    const optionenVorher = Array.from(zustand.platz.querySelectorAll(".signale-option")).map(option => option.dataset.fokus);
    const titelDomElement = document.createElement("h3");
    titelDomElement.id = "aufgabe-signale-titel";
    titelDomElement.textContent = WORTLAUT.titel;
    zustand.platz.replaceChildren(titelDomElement, baueListe());
    if (zustand.darfBearbeiten) {
      zustand.platz.append(...baueEinstieg());
    }

    zustand.platz.append(baueStatus(), baueMeldung());
    fokussiere(fokusziel, hatteFokus, optionenVorher);
    if (zustand.platz.contains(document.activeElement)) {
      halteFokusSichtbar();
    }
  }

  // Zeichnen andere Abschnitte erst nach dem Fokussieren (etwa die Herkunft nach derselben Meldung), wächst der Inhalt über dem Fokus und schiebt
  // ihn aus dem sichtbaren Ausschnitt; bis zur nächsten Eingabe des Benutzers holt der Abschnitt ihn nach jeder Größenänderung des Rasters zurück
  // (scrollIntoView mit „nearest“ ändert nichts, solange der Fokus sichtbar ist).
  function halteFokusSichtbar() {
    beendeFokusBeobachtung();
    const auftrag = zustand;
    const fokusDomElement = document.activeElement;
    const rasterDomElement = fokusDomElement.closest(".aufgabe-raster");
    if (rasterDomElement === null) {
      return;
    }

    const beobachter = new ResizeObserver(() => {
      if (zustand === auftrag && document.activeElement === fokusDomElement) {
        fokusDomElement.scrollIntoView({ block: "nearest" });
      }
    });
    const beendeBeiEingabe = () => beendeFokusBeobachtung();
    auftrag.beobachter = { beobachter: beobachter, beendeBeiEingabe: beendeBeiEingabe };
    beobachter.observe(rasterDomElement);
    for (const art of EINGABEN) {
      document.addEventListener(art, beendeBeiEingabe, { capture: true, passive: true });
    }
  }

  function beendeFokusBeobachtung() {
    const aktiv = zustand === null ? null : zustand.beobachter;
    if (aktiv === null) {
      return;
    }

    aktiv.beobachter.disconnect();
    for (const art of EINGABEN) {
      document.removeEventListener(art, aktiv.beendeBeiEingabe, { capture: true });
    }

    zustand.beobachter = null;
  }

  function baueListe() {
    if (zustand.signale.length === 0) {
      const leerDomElement = document.createElement("p");
      leerDomElement.className = "signale-leise";
      leerDomElement.textContent = WORTLAUT.leer;
      return leerDomElement;
    }

    const listeDomElement = document.createElement("ul");
    listeDomElement.className = "signale-liste";
    listeDomElement.setAttribute("role", "list");
    zustand.signale.forEach(function (signal) {
      listeDomElement.append(baueEintrag(signal));
    });
    return listeDomElement;
  }

  function baueEintrag(signal) {
    const eintragDomElement = document.createElement("li");
    eintragDomElement.className = "signale-eintrag";
    eintragDomElement.dataset.signal = signal.schluessel;
    eintragDomElement.append(baueWert(signal));
    if (zustand.darfBearbeiten) {
      eintragDomElement.append(baueZuruecknehmen(signal));
    }

    return eintragDomElement;
  }

  function baueWert(signal) {
    if (signal.bezeichnung === null) {
      const wertDomElement = document.createElement("span");
      wertDomElement.className = "signale-wert signale-entfernt";
      const schluesselDomElement = document.createElement("bdi");
      schluesselDomElement.className = "mono";
      schluesselDomElement.textContent = signal.schluessel;
      const zusatzDomElement = document.createElement("span");
      zusatzDomElement.className = "signale-leise";
      zusatzDomElement.textContent = WORTLAUT.nichtMehrEingerichtet;
      wertDomElement.append(schluesselDomElement, zusatzDomElement);
      return wertDomElement;
    }

    const wertDomElement = document.createElement("bdi");
    wertDomElement.className = "signale-wert";
    faerbe(wertDomElement, signal.farbe);
    wertDomElement.textContent = signal.bezeichnung;
    return wertDomElement;
  }

  function faerbe(elementDomElement, farbe) {
    if (farbe === null) {
      return;
    }

    elementDomElement.classList.add("signal-farbig");
    elementDomElement.style.setProperty("--signal-linie", "var(--kd-c-" + farbe + "-line)");
  }

  function baueZuruecknehmen(signal) {
    const knopfDomElement = baueKnopf(WORTLAUT.zuruecknehmen, function () {
      nimmZurueck(signal.schluessel);
    });
    knopfDomElement.classList.add("signale-zurueck");
    knopfDomElement.dataset.fokus = "zurueck:" + signal.schluessel;
    knopfDomElement.setAttribute("aria-label", WORTLAUT.zuruecknehmen + ": " + signalname(signal));
    // Gesperrt, aber fokussierbar (aria-disabled statt disabled): der Fokus bleibt bis zur Antwort am Auslöser.
    if (zustand.sendet !== null) {
      knopfDomElement.setAttribute("aria-disabled", "true");
    }

    return knopfDomElement;
  }

  function baueKnopf(text, beiKlick) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.className = "aufgabe-knopf";
    knopfDomElement.textContent = text;
    knopfDomElement.addEventListener("click", beiKlick);
    return knopfDomElement;
  }

  // Der Einstieg bleibt fokussierbar, auch wenn er nichts auslösen kann (aria-disabled statt disabled).
  function baueEinstieg() {
    const einstiegDomElement = baueKnopf(WORTLAUT.setzen, schalteMenue);
    einstiegDomElement.id = "aufgabe-signale-setzen";
    einstiegDomElement.classList.add("signale-setzen");
    einstiegDomElement.dataset.fokus = SETZEN;
    einstiegDomElement.setAttribute("aria-haspopup", "menu");
    einstiegDomElement.setAttribute("aria-expanded", String(zustand.menueOffen));
    einstiegDomElement.addEventListener("keydown", beiTasteAmEinstieg);
    const zierdeDomElement = document.createElement("span");
    zierdeDomElement.setAttribute("aria-hidden", "true");
    zierdeDomElement.textContent = " ▾";
    einstiegDomElement.append(zierdeDomElement);
    const beschreibung = [];
    const hinweis = hinweisZumAngebot();
    const teile = [einstiegDomElement];
    if (zustand.sendet !== null || angebot().length === 0) {
      einstiegDomElement.setAttribute("aria-disabled", "true");
    }

    if (hinweis !== "") {
      const hinweisDomElement = document.createElement("p");
      hinweisDomElement.className = "signale-leise";
      hinweisDomElement.id = "aufgabe-signale-hinweis";
      hinweisDomElement.textContent = hinweis;
      teile.push(hinweisDomElement);
      beschreibung.push(hinweisDomElement.id);
    }

    if (zustand.meldung !== null) {
      beschreibung.push("aufgabe-signale-meldung");
    }

    if (zustand.status.length > 0) {
      beschreibung.push("aufgabe-signale-status");
    }

    if (beschreibung.length > 0) {
      einstiegDomElement.setAttribute("aria-describedby", beschreibung.join(" "));
    }

    if (zustand.menueOffen) {
      einstiegDomElement.setAttribute("aria-controls", "aufgabe-signale-wahl");
      teile.push(baueMenue());
    }

    return teile;
  }

  function hinweisZumAngebot() {
    if (zustand.eingerichtete === null || zustand.sendet !== null) {
      return "";
    }

    if (zustand.eingerichtete.length === 0) {
      return WORTLAUT.keineEingerichtet;
    }

    if (angebot().length === 0) {
      return WORTLAUT.alleGesetzt;
    }

    return "";
  }

  // Angeboten wird jedes eingerichtete Signal, das die Aufgabe noch nicht trägt, in Anlegereihenfolge; „Fällig“ nie.
  function angebot() {
    if (zustand.eingerichtete === null) {
      return [];
    }

    const getragene = zustand.signale.map(signal => signal.schluessel);
    return zustand.eingerichtete.filter(signal => !getragene.includes(signal.schluessel));
  }

  function baueMenue() {
    const menueDomElement = document.createElement("div");
    menueDomElement.id = "aufgabe-signale-wahl";
    menueDomElement.className = "signale-auswahl";
    menueDomElement.setAttribute("role", "menu");
    menueDomElement.setAttribute("aria-label", WORTLAUT.setzen);
    menueDomElement.addEventListener("keydown", beiTasteImMenue);
    menueDomElement.addEventListener("focusout", beiFokusAusDemMenue);
    angebot().forEach(function (signal, platz) {
      const optionDomElement = document.createElement("button");
      optionDomElement.type = "button";
      optionDomElement.className = "aufgabe-knopf signale-option";
      optionDomElement.setAttribute("role", "menuitem");
      optionDomElement.dataset.fokus = "option:" + signal.schluessel;
      optionDomElement.tabIndex = -1;
      if (platz === 0) {
        optionDomElement.tabIndex = 0;
      }

      const nameDomElement = document.createElement("bdi");
      faerbe(nameDomElement, signal.farbe);
      nameDomElement.textContent = signal.bezeichnung;
      optionDomElement.append(nameDomElement);
      optionDomElement.addEventListener("click", function () {
        setze(signal);
      });
      optionDomElement.addEventListener("pointerdown", function (ereignis) {
        merkeDruck(ereignis, signal, optionDomElement);
      });
      menueDomElement.append(optionDomElement);
    });
    return menueDomElement;
  }

  // Zeichnet ein anderer Abschnitt (die Herkunft) zwischen Drücken und Loslassen, rutscht das Menü unter dem ruhenden Zeiger weg und der Klick
  // erreicht die Option nicht mehr (kein gemeinsames Ziel von Druck und Loslassen). Die Wahl gilt der Option, auf die der Druck traf: lässt der
  // Zeiger an derselben Stelle los und das Ziel ist nicht mehr diese Option, wählt das Loslassen sie. Ein Ziehen weg vom Druckpunkt wählt nichts.
  function merkeDruck(druck, signal, optionDomElement) {
    if (druck.button !== 0 || !druck.isPrimary) {
      return;
    }

    const auftrag = zustand;
    const beiEnde = function (ende) {
      document.removeEventListener("pointerup", beiEnde, true);
      document.removeEventListener("pointercancel", beiEnde, true);
      const wanderteNicht = Math.hypot(ende.clientX - druck.clientX, ende.clientY - druck.clientY) <= DRUCKTOLERANZ_IN_PIXELN;
      const verfehltDieOption = !(ende.target instanceof Node) || !optionDomElement.contains(ende.target);
      const istNochAngeboten = zustand === auftrag && zustand.menueOffen && angebot().some(eintrag => eintrag.schluessel === signal.schluessel);
      if (ende.type === "pointerup" && wanderteNicht && verfehltDieOption && istNochAngeboten) {
        setze(signal);
      }
    };
    document.addEventListener("pointerup", beiEnde, true);
    document.addEventListener("pointercancel", beiEnde, true);
  }

  function baueStatus() {
    const statusDomElement = document.createElement("p");
    statusDomElement.id = "aufgabe-signale-status";
    statusDomElement.className = "signale-leise";
    statusDomElement.setAttribute("role", "status");
    zustand.status.forEach(function (teil) {
      if (!teil.isoliert) {
        statusDomElement.append(teil.text);
        return;
      }

      const nameDomElement = document.createElement("bdi");
      nameDomElement.textContent = teil.text;
      statusDomElement.append(nameDomElement);
    });
    return statusDomElement;
  }

  function baueMeldung() {
    const meldungDomElement = document.createElement("p");
    meldungDomElement.id = "aufgabe-signale-meldung";
    meldungDomElement.className = "signale-hinweis aufgabe-fehler";
    meldungDomElement.setAttribute("role", "alert");
    meldungDomElement.hidden = zustand.meldung === null;
    if (zustand.meldung !== null) {
      meldungDomElement.textContent = zustand.meldung;
    }

    return meldungDomElement;
  }

  // Der Fokus folgt seinem Inhaltsschlüssel durch das Neuzeichnen, nie der Listenposition; fällt sein Ziel weg, nimmt ihn die nächste Wahl
  // des offenen Menüs, sonst der Einstieg.
  function fokussiere(fokusziel, hatteFokus, optionenVorher) {
    if (fokusziel === null) {
      if (hatteFokus && !zustand.platz.contains(document.activeElement)) {
        fokussiereSinnvoll();
      }

      return;
    }

    const zielDomElement = zustand.platz.querySelector('[data-fokus="' + CSS.escape(fokusziel) + '"]');
    if (zielDomElement === null) {
      fokussiereErsatz(fokusziel, optionenVorher);
      return;
    }

    zielDomElement.focus({ preventScroll: true });
    zielDomElement.scrollIntoView({ block: "nearest" });
  }

  function fokussiereErsatz(fokusziel, optionenVorher) {
    const warEineWahl = fokusziel.startsWith("option:");
    const wahlDomElement = naechsteWahl(fokusziel, optionenVorher);
    if (wahlDomElement !== null) {
      wahlDomElement.focus({ preventScroll: true });
      wahlDomElement.scrollIntoView({ block: "nearest" });
      return;
    }

    const einstiegDomElement = zustand.platz.querySelector(".signale-setzen");
    if (warEineWahl && einstiegDomElement !== null) {
      einstiegDomElement.focus({ preventScroll: true });
      einstiegDomElement.scrollIntoView({ block: "nearest" });
      return;
    }

    fokussiereSinnvoll();
  }

  // Fiel die fokussierte Wahl des offenen Menüs weg: die nächste noch angebotene danach, sonst die nächste davor.
  function naechsteWahl(fokusziel, optionenVorher) {
    const stelle = optionenVorher.indexOf(fokusziel);
    if (stelle < 0 || !zustand.menueOffen) {
      return null;
    }

    const jetzt = Array.from(zustand.platz.querySelectorAll(".signale-option"));
    const danach = optionenVorher.slice(stelle + 1);
    const davor = optionenVorher.slice(0, stelle).reverse();
    const schluessel = danach.concat(davor).find(kandidat => jetzt.some(option => option.dataset.fokus === kandidat));
    if (schluessel === undefined) {
      return null;
    }

    return jetzt.find(option => option.dataset.fokus === schluessel);
  }

  function fokussiereSinnvoll() {
    const zielDomElement = zustand.platz.querySelector(".signale-setzen, .signale-zurueck");
    if (zielDomElement !== null) {
      zielDomElement.focus({ preventScroll: true });
      zielDomElement.scrollIntoView({ block: "nearest" });
      return;
    }

    const titelDomElement = zustand.platz.querySelector("h3");
    titelDomElement.tabIndex = -1;
    titelDomElement.focus({ preventScroll: true });
    titelDomElement.scrollIntoView({ block: "nearest" });
  }

  function merkeFokus() {
    const aktivDomElement = document.activeElement;
    const liegtImAbschnitt = aktivDomElement !== null && zustand.platz.contains(aktivDomElement);
    if (!liegtImAbschnitt || !aktivDomElement.dataset.fokus) {
      return null;
    }

    return aktivDomElement.dataset.fokus;
  }

  // ---------- Menü ----------

  function schalteMenue() {
    if (zustand.menueOffen) {
      schliesseMenue();
      return;
    }

    // Vor dem ersten Laden der eingerichteten Signale merkt sich der Einstieg den Wunsch und öffnet danach.
    const wartetAufDasAngebot = zustand.eingerichtete === null && zustand.sendet === null;
    if (wartetAufDasAngebot) {
      zustand.menueGewuenscht = true;
      return;
    }

    const kannWaehlen = zustand.sendet === null && angebot().length > 0;
    if (!kannWaehlen) {
      return;
    }

    zustand.menueOffen = true;
    zustand.meldung = null;
    zeichne("option:" + angebot()[0].schluessel);
  }

  function schliesseMenue() {
    zustand.menueOffen = false;
    zeichne(SETZEN);
  }

  function beiTasteAmEinstieg(ereignis) {
    const oeffnetDasMenue = ereignis.key === "ArrowDown" && !zustand.menueOffen;
    if (oeffnetDasMenue) {
      ereignis.preventDefault();
      schalteMenue();
    }
  }

  function beiTasteImMenue(ereignis) {
    const optionen = Array.from(zustand.platz.querySelectorAll(".signale-option"));
    const platz = optionen.indexOf(document.activeElement);
    const ziel = zielDerTaste(ereignis.key, platz, optionen.length);
    if (ziel >= 0) {
      ereignis.preventDefault();
      optionen.forEach(function (optionDomElement, stelle) {
        optionDomElement.tabIndex = -1;
        if (stelle === ziel) {
          optionDomElement.tabIndex = 0;
        }
      });
      optionen[ziel].focus();
      return;
    }

    if (ereignis.key === "Tab") {
      ereignis.preventDefault();
      schliesseMenue();
    }
  }

  function zielDerTaste(taste, platz, anzahl) {
    switch (taste) {
      case "ArrowDown":
        return (platz + 1) % anzahl;
      case "ArrowUp":
        return (platz - 1 + anzahl) % anzahl;
      case "Home":
        return 0;
      case "End":
        return anzahl - 1;
      default:
        return -1;
    }
  }

  // Ein echter Fokusverlust schließt das Menü: der Fokus geht auf ein Element außerhalb des Menüs (relatedTarget). Ohne Ziel (Neuzeichnen,
  // Druck auf eine Option in einem Browser ohne Klickfokus, anderes Fenster) bleibt es offen — die Wahl darf nicht vor dem Klick verloren gehen.
  function beiFokusAusDemMenue(ereignis) {
    const neuesZiel = ereignis.relatedTarget;
    if (zustand === null || !zustand.menueOffen || !(neuesZiel instanceof Element)) {
      return;
    }

    if (neuesZiel.closest("#aufgabe-signale-wahl, #aufgabe-signale-setzen") === null) {
      schliesseMenueStill();
    }
  }

  // Ein Klick daneben schließt das Menü; der Fokus bleibt, wo der Klick ihn hingesetzt hat.
  function beiKlickAusserhalb(ereignis) {
    const liegtAusserhalb = ereignis.target instanceof Element && ereignis.target.closest("#aufgabe-signale-wahl, #aufgabe-signale-setzen") === null;
    if (zustand !== null && zustand.menueOffen && liegtAusserhalb) {
      schliesseMenueStill();
    }
  }

  // Schließt nur das Menü, ohne den Abschnitt neu zu zeichnen: ein Element, das den Fokus oder den Klick bekommt, bleibt dasselbe.
  function schliesseMenueStill() {
    zustand.menueOffen = false;
    const menueDomElement = zustand.platz.querySelector("#aufgabe-signale-wahl");
    if (menueDomElement !== null) {
      menueDomElement.remove();
    }

    const einstiegDomElement = zustand.platz.querySelector(".signale-setzen");
    if (einstiegDomElement !== null) {
      einstiegDomElement.setAttribute("aria-expanded", "false");
      einstiegDomElement.removeAttribute("aria-controls");
    }
  }

  // ---------- Senden ----------

  function setze(signal) {
    if (zustand.sendet !== null) {
      return;
    }

    zustand.menueOffen = false;
    sende({ art: "setzen", schluessel: signal.schluessel, name: signal.bezeichnung, methode: "PUT" }, SETZEN);
  }

  function nimmZurueck(schluessel) {
    const signal = zustand.signale.find(eintrag => eintrag.schluessel === schluessel);
    if (zustand.sendet !== null || signal === undefined) {
      return;
    }

    sende({ art: "zuruecknehmen", schluessel: schluessel, name: signalname(signal), methode: "DELETE" }, merkeFokus());
  }

  // Genau eine Signaländerung gleichzeitig; die Antwort zählt nur für denselben Abschnitt und Lauf (Kennungs-Wache).
  async function sende(wunsch, fokusziel) {
    const auftrag = zustand;
    const lauf = auftrag.lauf;
    const vorher = auftrag.signale.map(signal => signal.schluessel);
    auftrag.sendet = wunsch;
    auftrag.status = einTeil(WORTLAUT.sendet[wunsch.art]);
    auftrag.meldung = null;
    zeichne(fokusziel);
    const antwort = await seite.frage(signalweg(auftrag.kennung, wunsch.schluessel),
      { method: wunsch.methode, headers: { Accept: "application/json" } }, FRIST_IN_MILLISEKUNDEN);
    const istNochDerselbeAbschnitt = zustand === auftrag && auftrag.lauf === lauf;
    if (!istNochDerselbeAbschnitt) {
      return;
    }

    auftrag.sendet = null;
    auftrag.status = [];
    if (antwort.status === 200 && Array.isArray(antwort.inhalt.signale)) {
      uebernimmAntwort(antwort.inhalt);
      bestaetige(wunsch, vorher);
      return;
    }

    if (antwort.status === 401) {
      zeichne(null);
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    zeigeFehler(wunsch, vorher, antwort);
  }

  function bestaetige(wunsch, vorher) {
    if (wunsch.art === "setzen") {
      zustand.status = gesetztMeldung(wunsch.name);
      zeichne(SETZEN);
      return;
    }

    zustand.status = zurueckgenommenMeldung(wunsch.name);
    zeichne(naechstesZiel(vorher, wunsch.schluessel));
  }

  // Nach dem Zurücknehmen: das Zurücknehmen des nächsten Signals, beim letzten der Einstieg zum Setzen.
  function naechstesZiel(vorher, schluessel) {
    const jetzt = zustand.signale.map(signal => signal.schluessel);
    const folgende = vorher.slice(vorher.indexOf(schluessel) + 1);
    const ziel = folgende.find(eintrag => jetzt.includes(eintrag));
    if (ziel === undefined) {
      return SETZEN;
    }

    return "zurueck:" + ziel;
  }

  function uebernimmAntwort(aufgabe) {
    uebernimmStand(aufgabe);
    kanbanE.aufgabenfenster.uebernimmStand(aufgabe);
    liesKarteNach(aufgabe);
  }

  // Die eigene Sicht des Boards zeigt die Änderung ohne Neuladen: die Spalte der Karte wird neu gelesen (ADR-0048 Festlegung 7).
  function liesKarteNach(aufgabe) {
    const board = kanbanE.boardsicht.aktuellesBoard();
    if (board === null) {
      return;
    }

    // Ein nach dem Laden des Boards eingerichtetes Signal kennt die Karte nur durch die Aufgabe: Bezeichnung und Farbe gehen mit.
    kanbanE.boardsicht.uebernimmSignale(liesSignale(aufgabe.signale));
    if (!Array.isArray(aufgabe.boards)) {
      return;
    }

    const platz = aufgabe.boards.find(eintrag => eintrag !== null && eintrag.slug === board.slug);
    const hatSpalte = platz !== undefined && platz.spalte !== null && Number.isInteger(platz.spalte.id);
    if (hatSpalte) {
      kanbanE.boardsicht.aktualisiereSpalte(platz.spalte.id);
    }
  }

  // 400 signal.unbekannt heißt: inzwischen entfernt — das Angebot wird nachgeladen. 403 und 404 klären über das Nachlesen; bei 5xx,
  // Abbruch oder Frist gilt die Wahl als gespeichert, wenn der gelesene Stand ihr entspricht (PO #101).
  function zeigeFehler(wunsch, vorher, antwort) {
    const code = antwort.inhalt && antwort.inhalt.fehler;
    if (antwort.status === 400 && code === "signal.unbekannt") {
      zustand.meldung = WORTLAUT.entfernt;
      zeichne(SETZEN);
      ladeEingerichtete(zustand);
      liesNach(null);
      return;
    }

    if (antwort.status === 400 && code === "signal.zu-viele") {
      zustand.meldung = WORTLAUT.zuViele;
      zeichne(SETZEN);
      return;
    }

    if (antwort.status === 403) {
      zustand.meldung = WORTLAUT.ohneRecht;
      zeichne(merkeFokus());
      liesNach(null);
      return;
    }

    if (antwort.status === 404) {
      zustand.meldung = WORTLAUT.weg;
      zeichne(merkeFokus());
      kanbanE.aufgabenfenster.liesNachNichtGefunden();
      return;
    }

    zeichne(merkeFokus());
    liesNach(wunsch);
  }

  async function liesNach(wunsch) {
    const auftrag = zustand;
    const lauf = auftrag.lauf;
    const antwort = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, FRIST_IN_MILLISEKUNDEN);
    const istNochDerselbeAbschnitt = zustand === auftrag && auftrag.lauf === lauf;
    if (!istNochDerselbeAbschnitt) {
      return;
    }

    const istGelesen = antwort.status === 200 && Array.isArray(antwort.inhalt.signale);
    if (!istGelesen) {
      if (wunsch !== null) {
        zustand.meldung = WORTLAUT.unbestaetigt + " " + WORTLAUT.vielleichtGespeichert;
        zeichne(merkeFokus());
      }

      return;
    }

    const vorher = auftrag.signale.map(signal => signal.schluessel);
    const fokusziel = merkeFokus();
    uebernimmStand(antwort.inhalt);
    kanbanE.aufgabenfenster.uebernimmStand(antwort.inhalt);
    if (wunsch === null) {
      zeichne(fokusziel);
      return;
    }

    const traegtEs = zustand.signale.some(signal => signal.schluessel === wunsch.schluessel);
    const entsprichtDerWahl = traegtEs === (wunsch.art === "setzen");
    if (entsprichtDerWahl) {
      liesKarteNach(antwort.inhalt);
      bestaetige(wunsch, vorher);
      return;
    }

    zustand.meldung = WORTLAUT.unbestaetigt;
    zeichne(fokusziel);
  }

  function uebernimmStand(aufgabe) {
    zustand.signale = liesSignale(aufgabe.signale);
    zustand.version = aufgabe.version;
    const darfJetzt = aufgabe.darfBearbeiten === true;
    if (!darfJetzt) {
      zustand.menueOffen = false;
    }

    if (darfJetzt && !zustand.darfBearbeiten) {
      ladeEingerichtete(zustand);
    }

    zustand.darfBearbeiten = darfJetzt;
  }

  // Die eingerichteten Signale der Instanz, ohne das eingebaute „Fällig“; ein offenes Menü bleibt offen und zeigt das neue Angebot.
  async function ladeEingerichtete(auftrag) {
    const lauf = auftrag.lauf;
    const antwort = await seite.frage("/api/signale", { cache: "no-cache" }, FRIST_IN_MILLISEKUNDEN);
    const istNochDerselbeAbschnitt = zustand === auftrag && auftrag.lauf === lauf;
    if (!istNochDerselbeAbschnitt || antwort.status !== 200 || !Array.isArray(antwort.inhalt.signale)) {
      return;
    }

    let fokusziel = merkeFokus();
    auftrag.eingerichtete = liesSignale(antwort.inhalt.signale)
      .filter(signal => signal.bezeichnung !== null && !istEingebaut(antwort.inhalt.signale, signal.schluessel));
    const oeffnetGewuenscht = auftrag.menueGewuenscht && angebot().length > 0;
    auftrag.menueGewuenscht = false;
    if (oeffnetGewuenscht) {
      auftrag.menueOffen = true;
      fokusziel = "option:" + angebot()[0].schluessel;
    }

    if (auftrag.menueOffen && angebot().length === 0) {
      auftrag.menueOffen = false;
    }

    zeichne(fokusziel);
  }

  function istEingebaut(rohliste, schluessel) {
    return rohliste.some(signal => signal !== null && signal.schluessel === schluessel && signal.eingebaut === true);
  }

  // Meldung „aufgabe.geaendert“ oder Antwort eines anderen Abschnitts: Liste und Stand neu, ein offenes Menü bleibt offen.
  function beiNeuemStand(aufgabe) {
    if (zustand === null || aufgabe.version === zustand.version || zustand.sendet !== null) {
      return;
    }

    const fokusziel = merkeFokus();
    uebernimmStand(aufgabe);
    if (zustand.menueOffen && angebot().length === 0) {
      zustand.menueOffen = false;
    }

    zeichne(fokusziel);
  }

  // Esc in der offenen Auswahl schließt nur sie; sonst gehört Esc dem Fenster.
  function beiEsc() {
    if (zustand === null || !zustand.menueOffen) {
      return false;
    }

    const aktivDomElement = document.activeElement;
    const liegtImAbschnitt = aktivDomElement !== null && zustand.platz.contains(aktivDomElement);
    if (!liegtImAbschnitt) {
      return false;
    }

    schliesseMenue();
    return true;
  }

  document.addEventListener("click", beiKlickAusserhalb);
  kanbanE.aufgabenfenster.abschnitt({ name: "signale", ort: "daten", reihenfolge: 30, zeige: zeige, vergiss: vergiss, beiEsc: beiEsc,
    beiNeuemStand: beiNeuemStand });
  kanbanE.aufgabeSignale = { signalweg: signalweg, palettenfarbe: palettenfarbe };
}());
