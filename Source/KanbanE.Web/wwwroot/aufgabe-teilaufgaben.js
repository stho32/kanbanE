(function () {
  "use strict";

  // Abschnitt „Teilaufgaben“ im Aufgabenfenster (R00051, Artboard D0011 #teilaufgaben-*, PO #104): schnell anlegen, abhaken, Text bearbeiten
  // und ordnen. Alle schreibenden Aktionen eines Fensters gehen strikt nacheinander in Bedienreihenfolge an den Server (Sendereihe);
  // die Zeile steht sofort da. Fremdtext nur über die eine Senke (Zeilenform) und textContent/Attribute; beide Kennungen im Pfad
  // sind geprüfte GUIDs, der Text steht nie in einer Adresse (Angriffsmatrix I0104 G1–G6, F1–F6).
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const fremdtext = kanbanE.fremdtext;
  const HOECHSTENS = 100;
  const HOECHSTENS_CODEPUNKTE = 500;
  const KENNUNG = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/;
  const AUSBLENDSCHALTER = "aufgabe-teilaufgaben-ausblenden";
  const AUSBLENDHINWEIS = "aufgabe-teilaufgaben-ausblendhinweis";
  const EINBLENDEN = "aufgabe-teilaufgaben-einblenden";
  const RUECKGAENGIG = "aufgabe-teilaufgaben-entfernt-rueckgaengig";
  const HINWEIS_SCHLIESSEN = "aufgabe-teilaufgaben-entfernt-schliessen";
  const WERKZEUGE = "aufgabe-teilaufgaben-werkzeuge";
  const SAMMELN = "aufgabe-teilaufgaben-sammeln";
  const SAMMELPLATZ = "aufgabe-teilaufgaben-sammelplatz";
  const SAMMELMELDUNG = "aufgabe-teilaufgaben-sammeln-meldung";
  const HINWEIS_KOEPFE = 60;
  const WORTLAUT = {
    titel: "Teilaufgaben",
    leer: "Noch keine Teilaufgaben.",
    neu: "Neue Teilaufgabe",
    neuHilfe: "Teilaufgabe, Enter legt die nächste an.",
    ordnenHilfe: "Am Griff ziehen, den Griff antippen oder Alt+↑ / Alt+↓ drücken.",
    wirdGespeichert: "Wird gespeichert …",
    wartet: "Wartet",
    unbestaetigt: "Das Speichern konnte nicht bestätigt werden. Die Sendereihe ist angehalten.",
    erneut: "Erneut versuchen",
    editorHilfe: "Enter speichert · Esc verwirft",
    verwerfen: "Verwerfen",
    speichern: "Speichern",
    textSendet: "Text wird gespeichert …",
    entwurfBleibt: "Der Entwurf bleibt bis zur Antwort sichtbar.",
    abgewiesen: "Gib eine Zeile mit 1 bis 500 Zeichen ohne Steuer- oder Richtungszeichen ein.",
    konflikt: "Der Text dieser Teilaufgabe wurde inzwischen geändert. Wenn du deine Fassung speicherst, ersetzt sie den neueren Text.",
    aktuell: "Aktuell: ",
    deinEntwurf: "Dein Entwurf (Markdown)",
    waehle: "Wähle, welche Fassung du behalten möchtest.",
    neuLaden: "Neu laden",
    meineFassung: "Meine Fassung speichern",
    gegriffen: "Gegriffen",
    grenze: "Höchstens 100 Teilaufgaben. Die Liste ist voll.",
    nurLesen: "Nur lesen",
    offen: "Offen",
    erledigt: "Erledigt",
    ohneRecht: "Du darfst Teilaufgaben dieser Aufgabe nicht mehr ändern.",
    aufgabeWeg: "Die Aufgabe ist nicht mehr verfügbar.",
    teilaufgabeWeg: "Diese Teilaufgabe gibt es nicht mehr.",
    anfrageUngueltig: "Die Anfrage war ungültig. Bitte versuche es erneut.",
    entwurfBleibt2: " Dein Entwurf bleibt erhalten.",
    geaendert: "Die Teilaufgaben wurden inzwischen geändert. Dein Entwurf bleibt erhalten.",
    rueckfrage: "Entwurf verwerfen?",
    rueckfrageEntwurf: "Deine Änderungen sind noch nicht gespeichert.",
    rueckfrageAktion: "Ungesendete Änderungen gehen verloren.",
    weiter: "Weiter bearbeiten",
    entwurfVerwerfen: "Entwurf verwerfen",
    linkzusatz: "(öffnet in einem neuen Tab)",
    anlegen: "Anlegen",
    abgewiesenVerwerfen: "Verwerfen",
    verschiebenEntfaellt: "Das Verschieben wurde nicht gesendet, weil die Zeile, hinter die sie verschoben werden sollte, abgewiesen wurde.",
    zielWeg: "Das Verschieben wurde nicht gesendet, weil die Zeile, neben die sie verschoben werden sollte, nicht mehr da ist.",
    nachOben: "nach oben",
    nachUnten: "nach unten",
    entfernen: "Entfernen",
    rueckgaengig: "Rückgängig",
    hinweisSchliessen: "Hinweis schließen",
    hinweisGruppe: "Hinweis zur Entfernung",
    entferntGeaendert: "Die Teilaufgabe wurde inzwischen geändert. Es wurde nichts entfernt.",
    schonEntfernt: "Diese Teilaufgabe wurde inzwischen entfernt.",
    sammeln: "Erledigte entfernen",
    sammelnGeaendert: "Die Teilaufgaben wurden inzwischen geändert. Es wurde nichts entfernt.",
    sammelnSchonEntfernt: "Die Teilaufgaben wurden inzwischen entfernt.",
    entfernenUnbestaetigt: "Das Entfernen konnte nicht bestätigt werden. Die Sendereihe ist angehalten.",
    wiederherstellenUnbestaetigt: "Das Wiederherstellen konnte nicht bestätigt werden. Die Sendereihe ist angehalten.",
    nichtWiederherstellbar: "Die Teilaufgaben ließen sich nicht wiederherstellen.",
    ausgliedern: "Als Aufgabe ausgliedern",
    wirdAusgegliedert: "Wird ausgegliedert …",
    hinweisAusgliederung: "Hinweis zur Ausgliederung",
    ausgliedernGeaendert: "Die Teilaufgabe wurde inzwischen geändert. Es wurde nichts ausgegliedert.",
    ausgliedernBoardWeg: "Board nicht gefunden. Es wurde nichts ausgegliedert.",
    ausgliedernUnbestaetigt: "Das Ausgliedern konnte nicht bestätigt werden. Die Teilaufgabe kann trotzdem als Aufgabe ausgegliedert worden sein.",
    nichtMehrVorhanden: "Diese Teilaufgabe ist nicht mehr vorhanden.",
    nichtMehrVorhandenFolge: "Diese Teilaufgabe ist nicht mehr vorhanden. Sie kann bereits ausgegliedert oder entfernt worden sein.",
    bereitsAusgegliedert: "Diese Teilaufgabe wurde bereits als Aufgabe ausgegliedert und kann nicht wiederhergestellt werden."
  };
  const BOARDADRESSE = /^#\/board\/([a-z0-9-]+)\/aufgabe\/([0-9a-fA-F-]{36})$/;
  const BOARDSLUG = /^[a-z0-9-]+$/;
  // Verbotene Zeichen und Füllzeichen wie die Einzeilerregel des Servers (Einzeiler, Zeichenklasse); eine Eingabetabelle prüft beide Seiten.
  const VERBOTEN = /[\p{Cc}\p{Cf}\p{Zl}\p{Zp}]/u;
  const SICHTBAR = /[\p{L}\p{N}\p{P}\p{S}]/u;
  const KOMBINATIONSZEICHEN = /[\u034F\u17B4\u17B5\u180B-\u180D\u180F\uFE00-\uFE0F\u{E0100}-\u{E01EF}]/u;
  let zustand = null;

  // Die Regel in zwei Sprachen: null heißt ungültig, sonst die Speicherform (NFC, getrimmt). Gezählt wird in Codepunkten.
  function pruefeText(roh) {
    if (typeof roh !== "string" || !roh.isWellFormed()) {
      return null;
    }

    const zeichen = Array.from(roh);
    const traeger = z => !/^\p{White_Space}$/u.test(z) && !fremdtext.istFuellzeichen(z) && !VERBOTEN.test(z) && !KOMBINATIONSZEICHEN.test(z);
    for (let stelle = 0; stelle < zeichen.length; stelle += 1) {
      const aktuell = zeichen[stelle];
      if (KOMBINATIONSZEICHEN.test(aktuell)) {
        if (stelle === 0 || !traeger(zeichen[stelle - 1])) {
          return null;
        }
      } else if (VERBOTEN.test(aktuell) && !istVerbinderZwischenTraegern(zeichen, stelle, traeger)) {
        return null;
      }
    }

    const text = fremdtext.entferneFuellrand(roh.normalize("NFC"));
    if (!SICHTBAR.test(Array.from(text).filter(z => !fremdtext.istFuellzeichen(z)).join("")) || Array.from(text).length > HOECHSTENS_CODEPUNKTE) {
      return null;
    }

    return text;
  }

  function istVerbinderZwischenTraegern(zeichen, stelle, traeger) {
    const istVerbinder = zeichen[stelle] === "\u200D" || zeichen[stelle] === "\u200C";
    if (!istVerbinder || stelle === 0 || stelle === zeichen.length - 1) {
      return false;
    }

    const links = zeichen[stelle - 1];
    const rechts = zeichen[stelle + 1];
    if (KOMBINATIONSZEICHEN.test(links)) {
      return stelle > 1 && traeger(zeichen[stelle - 2]) && SICHTBAR.test(rechts);
    }

    return traeger(links) && traeger(rechts);
  }

  function neueKennung() {
    if (window.crypto && typeof window.crypto.randomUUID === "function") {
      return window.crypto.randomUUID();
    }

    if (window.crypto && typeof window.crypto.getRandomValues === "function") {
      const bytes = window.crypto.getRandomValues(new Uint8Array(16));
      bytes[6] = (bytes[6] & 0x0f) | 0x40;
      bytes[8] = (bytes[8] & 0x3f) | 0x80;
      const hex = Array.from(bytes, byte => byte.toString(16).padStart(2, "0")).join("");
      return hex.slice(0, 8) + "-" + hex.slice(8, 12) + "-" + hex.slice(12, 16) + "-" + hex.slice(16, 20) + "-" + hex.slice(20);
    }

    return null;
  }

  function weg(kennung, id) {
    let pfad = "/api/aufgaben/" + kennung + "/teilaufgaben";
    if (id) {
      pfad += "/" + id;
    }

    return pfad;
  }

  function liesZeilen(aufgabe) {
    if (!Array.isArray(aufgabe.teilaufgaben)) {
      return [];
    }

    return aufgabe.teilaufgaben.filter(istZeile).map(function (eintrag) {
      return { id: eintrag.id, text: eintrag.text, erledigt: eintrag.erledigt, version: eintrag.version, ausstehend: false };
    });
  }

  // Die Boards, auf denen die Aufgabe liegt (nur Kennungen, nie Titel): nur an der Adresse eines dieser Boards lässt sich ausgliedern.
  function liesBoardSlugs(aufgabe) {
    if (!Array.isArray(aufgabe.boards)) {
      return [];
    }

    return aufgabe.boards.filter(board => board !== null && typeof board === "object" && typeof board.slug === "string" && BOARDSLUG.test(board.slug))
      .map(board => board.slug);
  }

  // Das Board kommt aus der Adresse des Fensters (`#/board/<slug>/aufgabe/<guid>`), nie aus Text oder Attributen der Zeilen; es gilt nur, wenn die Adresse diese
  // Aufgabe nennt und das Board eines ihrer Boards ist.
  function boardDerAdresse() {
    const treffer = BOARDADRESSE.exec(window.location.hash);
    if (treffer === null || treffer[2].toLowerCase() !== zustand.kennung || !zustand.boardSlugs.includes(treffer[1])) {
      return "";
    }

    return treffer[1];
  }

  // Was die Teilaufgaben eines Standes ausmacht (Kennung, Text, Haken, Version, Reihenfolge); der Titel und alles andere der Aufgabe gehört nicht dazu.
  function lageVon(zeilen) {
    return JSON.stringify(zeilen.map(zeile => [zeile.id, zeile.text, zeile.erledigt, zeile.version]));
  }

  function istZeile(eintrag) {
    return eintrag !== null && typeof eintrag === "object" && typeof eintrag.id === "string" && KENNUNG.test(eintrag.id)
      && typeof eintrag.text === "string" && typeof eintrag.erledigt === "boolean" && Number.isInteger(eintrag.version);
  }

  function zeige(platzDomElement, aufgabe) {
    vergiss();
    const kennung = kanbanE.aufgabenfenster.pruefeKennung(aufgabe.id);
    zustand = {
      kennung: kennung,
      blendetErledigteAus: kanbanE.teilaufgabenlage.lade(kennung),
      platz: platzDomElement,
      darfBearbeiten: aufgabe.darfBearbeiten === true,
      boardSlugs: liesBoardSlugs(aufgabe),
      zeilen: liesZeilen(aufgabe),
      reihe: [],
      bestaetigt: 0,
      uebernommeneStaende: 0,
      uebernommeneLage: lageVon(liesZeilen(aufgabe)),
      liestNach: false,
      liestNochmal: false,
      angehaltenAktion: null,
      abgewiesene: [],
      imFlug: null,
      ordnenId: null,
      zogGerade: false,
      laeuft: false,
      angehalten: false,
      entwurf: null,
      rueckfrage: null,
      ziehen: null,
      standNachDemZiehen: null,
      zugBestaetigt: false,
      geaendertHinweis: false,
      klickschutzBis: 0,
      hinweis: null,
      hinweisSignatur: "",
      abweisung: "",
      entfernteIds: new Set(),
      grenzeAktiv: false,
      feldMeldung: "",
      lauf: 0
    };
    platzDomElement.className = "teilaufgaben-modul";
    platzDomElement.setAttribute("aria-labelledby", "aufgabe-teilaufgaben-titel");
    baueGeruest();
    zeichne(null);
  }

  function vergiss() {
    if (zustand !== null) {
      zustand.lauf += 1;
      zustand.reihe = [];
    }

    zustand = null;
  }

  function baueGeruest() {
    const platz = zustand.platz;
    const kopfDomElement = document.createElement("div");
    kopfDomElement.className = "teilaufgaben-kopf";
    const titelDomElement = document.createElement("h3");
    titelDomElement.id = "aufgabe-teilaufgaben-titel";
    titelDomElement.textContent = WORTLAUT.titel;
    // Sichtbar „2/4“, im Barrierefreiheitsbaum „2 von 4 erledigt“.
    const zaehlerDomElement = document.createElement("span");
    zaehlerDomElement.className = "teilaufgaben-zaehler";
    zaehlerDomElement.id = "aufgabe-teilaufgaben-zaehler";
    const zaehlerKurzDomElement = document.createElement("span");
    zaehlerKurzDomElement.setAttribute("aria-hidden", "true");
    const zaehlerLangDomElement = document.createElement("span");
    zaehlerLangDomElement.className = "nur-ansage";
    zaehlerDomElement.append(zaehlerKurzDomElement, zaehlerLangDomElement);
    kopfDomElement.append(titelDomElement, zaehlerDomElement);
    if (!zustand.darfBearbeiten) {
      const nurLesenDomElement = document.createElement("span");
      nurLesenDomElement.className = "teilaufgaben-leise teilaufgaben-nurlesen";
      nurLesenDomElement.textContent = WORTLAUT.nurLesen;
      kopfDomElement.append(nurLesenDomElement);
    }
    const hinweisDomElement = document.createElement("p");
    hinweisDomElement.className = "teilaufgaben-hinweis";
    hinweisDomElement.id = "aufgabe-teilaufgaben-hinweis";
    hinweisDomElement.setAttribute("role", "status");
    const rueckfrageplatzDomElement = document.createElement("div");
    rueckfrageplatzDomElement.id = "aufgabe-teilaufgaben-rueckfrageplatz";
    const abweisungDomElement = document.createElement("p");
    abweisungDomElement.className = "teilaufgaben-fehler teilaufgaben-abweisung";
    abweisungDomElement.id = "aufgabe-teilaufgaben-abweisung";
    abweisungDomElement.hidden = true;
    const entferntplatzDomElement = document.createElement("div");
    entferntplatzDomElement.id = "aufgabe-teilaufgaben-entferntplatz";
    const listeplatzDomElement = document.createElement("div");
    listeplatzDomElement.id = "aufgabe-teilaufgaben-listenplatz";
    const hilfeDomElement = document.createElement("p");
    hilfeDomElement.className = "teilaufgaben-leise";
    hilfeDomElement.id = "aufgabe-teilaufgaben-ordnenhilfe";
    const ansageDomElement = document.createElement("p");
    ansageDomElement.className = "nur-ansage";
    ansageDomElement.id = "aufgabe-teilaufgaben-ansage";
    ansageDomElement.setAttribute("role", "status");
    // Sendestatus mit Zeilenbezug: einzelne Einträge kommen und gehen, nur Neues wird angesagt (aria-atomic=false), UX #104.
    const sendeansageDomElement = document.createElement("div");
    sendeansageDomElement.className = "nur-ansage";
    sendeansageDomElement.id = "aufgabe-teilaufgaben-sendeansage";
    sendeansageDomElement.setAttribute("role", "status");
    sendeansageDomElement.setAttribute("aria-atomic", "false");
    platz.replaceChildren(kopfDomElement, hinweisDomElement, rueckfrageplatzDomElement, ...baueAusblendung(), abweisungDomElement, listeplatzDomElement,
      hilfeDomElement, entferntplatzDomElement, ansageDomElement, sendeansageDomElement);
    platz.tabIndex = -1;
    // Ein Doppelklick auf „Entfernen“ schickt seinen zweiten Klick an das, was nach dem Entfernen an dieser Stelle steht: dieser Klick ist verbraucht.
    if (platz.dataset.klickschutz !== "1") {
      platz.dataset.klickschutz = "1";
      // Auch der zweite Tastendruck der Maus (er würde die Zeile darunter fokussieren) ist verbraucht.
      ["mousedown", "click"].forEach(function (art) {
        platz.addEventListener(art, function (ereignis) {
          if (zustand !== null && ereignis.detail > 1 && performance.now() < zustand.klickschutzBis) {
            ereignis.preventDefault();
            ereignis.stopPropagation();
          }
        }, true);
      });
    }
    if (zustand.darfBearbeiten) {
      platz.append(baueEingabe());
    }
  }

  function baueAusblendung() {
    const werkzeugeDomElement = document.createElement("div");
    werkzeugeDomElement.id = WERKZEUGE;
    werkzeugeDomElement.className = "teilaufgaben-werkzeuge";
    const schalterDomElement = baueTextknopf(AUSBLENDSCHALTER, "Erledigte ausblenden", () => aendereAusblendung(!zustand.blendetErledigteAus));
    schalterDomElement.classList.add("teilaufgaben-ausblendschalter");
    schalterDomElement.setAttribute("role", "switch");
    const spurDomElement = document.createElement("span");
    spurDomElement.className = "teilaufgaben-ausblendspur";
    spurDomElement.setAttribute("aria-hidden", "true");
    schalterDomElement.prepend(spurDomElement);
    werkzeugeDomElement.append(schalterDomElement);

    const hinweisDomElement = document.createElement("div");
    hinweisDomElement.id = AUSBLENDHINWEIS;
    hinweisDomElement.className = "teilaufgaben-ausblendhinweis";
    const sammelplatzDomElement = document.createElement("div");
    sammelplatzDomElement.id = SAMMELPLATZ;
    return [werkzeugeDomElement, sammelplatzDomElement, hinweisDomElement];
  }

  function aendereAusblendung(istAusgeblendet) {
    zustand.blendetErledigteAus = istAusgeblendet;
    kanbanE.teilaufgabenlage.speichere(zustand.kennung, istAusgeblendet);
    zeichne({ art: "element", kennung: AUSBLENDSCHALTER });
  }

  function baueEingabe() {
    const formDomElement = document.createElement("div");
    formDomElement.className = "teilaufgaben-neu";
    const labelDomElement = document.createElement("label");
    labelDomElement.htmlFor = "aufgabe-teilaufgaben-eingabe";
    labelDomElement.textContent = WORTLAUT.neu;
    const eingabeDomElement = document.createElement("input");
    eingabeDomElement.type = "text";
    eingabeDomElement.id = "aufgabe-teilaufgaben-eingabe";
    eingabeDomElement.autocomplete = "off";
    eingabeDomElement.setAttribute("aria-describedby", "aufgabe-teilaufgaben-eingabehilfe aufgabe-teilaufgaben-eingabemeldung");
    eingabeDomElement.addEventListener("keydown", function (ereignis) {
      // Eine gehaltene Taste, die eine Aktion davor ausgelöst hat (Menüpunkt, Hinweisknopf), legt hier nichts an: nur ein neuer Druck zählt.
      if (ereignis.key === "Enter" && !ereignis.isComposing && !ereignis.repeat) {
        ereignis.preventDefault();
        legeAn(eingabeDomElement.value);
      }
    });
    eingabeDomElement.addEventListener("input", function () {
      if (zustand !== null && zustand.feldMeldung !== "") {
        zustand.feldMeldung = "";
        zeichneEingabemeldung();
      }
    });
    const hilfeDomElement = document.createElement("p");
    hilfeDomElement.className = "teilaufgaben-leise";
    hilfeDomElement.id = "aufgabe-teilaufgaben-eingabehilfe";
    hilfeDomElement.textContent = WORTLAUT.neuHilfe;
    const meldungDomElement = document.createElement("p");
    meldungDomElement.className = "teilaufgaben-fehler";
    meldungDomElement.id = "aufgabe-teilaufgaben-eingabemeldung";
    meldungDomElement.hidden = true;
    const eingabezeileDomElement = document.createElement("div");
    eingabezeileDomElement.className = "teilaufgaben-eingabezeile";
    const anlegenDomElement = baueTextknopf("aufgabe-teilaufgaben-anlegen", WORTLAUT.anlegen, () => legeAn(eingabeDomElement.value));
    anlegenDomElement.classList.add("teilaufgaben-anlegen");
    eingabezeileDomElement.append(eingabeDomElement, anlegenDomElement);
    formDomElement.append(labelDomElement, eingabezeileDomElement, hilfeDomElement, meldungDomElement);
    return formDomElement;
  }

  function teil(id) {
    return zustand.platz.querySelector("#" + id);
  }

  function zeichneEingabemeldung() {
    const meldungDomElement = teil("aufgabe-teilaufgaben-eingabemeldung");
    const eingabeDomElement = teil("aufgabe-teilaufgaben-eingabe");
    if (meldungDomElement === null || eingabeDomElement === null) {
      return;
    }

    meldungDomElement.textContent = zustand.feldMeldung;
    meldungDomElement.hidden = zustand.feldMeldung === "";
    if (zustand.feldMeldung === "") {
      meldungDomElement.removeAttribute("role");
      eingabeDomElement.removeAttribute("aria-invalid");
      return;
    }

    meldungDomElement.setAttribute("role", "alert");
    eingabeDomElement.setAttribute("aria-invalid", "true");
  }

  // Zeichnet Zähler, Hinweis, Liste und Hilfe neu; der Fokus bleibt am beschriebenen Ziel (nie auf BODY, PO #101).
  function zeichne(fokusziel) {
    if (zustand === null) {
      return;
    }

    // Während einer aktiven Ziehgeste bleibt die Liste stehen: ein Neuzeichnen würde den Griff samt Zeigerfang austauschen und das Ziel unter dem Zeiger verschieben.
    // Jedes Ende der Geste (Ablegen, Abbrechen) zeichnet selbst neu.
    if (zustand.ziehen !== null && zustand.ziehen.aktiv) {
      return;
    }

    const sichtbare = sichtbareZeilen();
    const ziel = fokusNachAusblenden(fokusziel || merkeFokus(), sichtbare);
    if (!zustand.darfBearbeiten) {
      const eingabeplatzDomElement = zustand.platz.querySelector(".teilaufgaben-neu");
      if (eingabeplatzDomElement !== null) {
        eingabeplatzDomElement.remove();
      }
    }

    // Ein Entwurf an einer fremd entfernten Zeile bleibt stehen, zählt aber nicht mehr mit.
    const zaehlbare = zustand.zeilen.filter(zeile => !zeile.fremdEntfernt);
    const erledigte = zaehlbare.filter(zeile => zeile.erledigt).length;
    const zaehlerDomElement = teil("aufgabe-teilaufgaben-zaehler");
    zaehlerDomElement.firstElementChild.textContent = erledigte + "/" + zaehlbare.length;
    zaehlerDomElement.lastElementChild.textContent = erledigte + " von " + zaehlbare.length + " erledigt";
    zeichneEntwurfshinweis();
    zeichneAbweisung();
    zeichneEntferntHinweis();
    zeichneAusblendung(zustand.zeilen.length - sichtbare.length);
    zeichneSammelmeldung();
    zeichneSammeln();
    const listeplatzDomElement = teil("aufgabe-teilaufgaben-listenplatz");
    listeplatzDomElement.replaceChildren(baueListe(sichtbare));
    const hilfeDomElement = teil("aufgabe-teilaufgaben-ordnenhilfe");
    hilfeDomElement.textContent = "";
    if (zustand.darfBearbeiten && sichtbare.length > 0) {
      hilfeDomElement.textContent = WORTLAUT.ordnenHilfe;
    }

    hilfeDomElement.hidden = hilfeDomElement.textContent === "";
    zeichneSendeansage();
    zeichneEingabemeldung();
    zeichneGrenze();
    setzeFokus(ziel);
  }

  function sichtbareZeilen() {
    return zustand.zeilen.filter(zeile => !wirdAusgeblendet(zeile));
  }

  // Eine Zeile mit Meldung (nicht bestätigtes Abhaken) bleibt stehen: nur an ihr sind Meldung und „Erneut versuchen“ erreichbar.
  function wirdAusgeblendet(zeile) {
    return zustand.blendetErledigteAus && zeile.erledigt && zustand.entwurf?.id !== zeile.id && !zeile.meldung;
  }

  function zeichneEntwurfshinweis() {
    const hinweisDomElement = teil("aufgabe-teilaufgaben-hinweis");
    if (zustand.blendetErledigteAus) {
      hinweisDomElement.setAttribute("aria-live", "off");
    } else {
      hinweisDomElement.removeAttribute("aria-live");
    }

    const zeigtHinweis = zustand.geaendertHinweis && zustand.entwurf !== null;
    let text = "";
    if (zeigtHinweis) {
      text = WORTLAUT.geaendert;
    }

    if (hinweisDomElement.textContent !== text) {
      hinweisDomElement.textContent = text;
    }

    hinweisDomElement.hidden = !zeigtHinweis;
  }

  function zeichneAusblendung(anzahl) {
    teil(AUSBLENDSCHALTER).setAttribute("aria-checked", String(zustand.blendetErledigteAus));
    const hinweisDomElement = teil(AUSBLENDHINWEIS);
    hinweisDomElement.hidden = anzahl === 0;
    if (anzahl === 0) {
      hinweisDomElement.replaceChildren();
      return;
    }

    if (hinweisDomElement.firstElementChild === null) {
      const anzahlDomElement = document.createElement("p");
      const einblendenDomElement = baueTextknopf(EINBLENDEN, "Einblenden", () => aendereAusblendung(false));
      hinweisDomElement.append(anzahlDomElement, einblendenDomElement);
    }

    hinweisDomElement.firstElementChild.textContent = anzahl + " erledigte ausgeblendet";
  }

  // Eine Meldung je Zeile mit Sendestatus („A: Wartet“); vorhandene Einträge bleiben stehen, damit nur Neues angesagt wird.
  function zeichneSendeansage() {
    const regionDomElement = teil("aufgabe-teilaufgaben-sendeansage");
    const soll = new Map();
    zustand.zeilen.forEach(function (zeile) {
      const stand = standDe(zeile);
      if (stand !== "") {
        soll.set(zeile.id, kanbanE.markdownSenke.klartext(zeile.text) + ": " + stand);
      }
    });
    Array.from(regionDomElement.children).forEach(function (eintragDomElement) {
      if (!soll.has(eintragDomElement.dataset.teilaufgabe)) {
        eintragDomElement.remove();
      }
    });
    soll.forEach(function (text, id) {
      let eintragDomElement = Array.from(regionDomElement.children).find(kind => kind.dataset.teilaufgabe === id);
      if (eintragDomElement === undefined) {
        eintragDomElement = document.createElement("p");
        eintragDomElement.dataset.teilaufgabe = id;
        regionDomElement.append(eintragDomElement);
      }

      if (eintragDomElement.textContent !== text) {
        eintragDomElement.textContent = text;
      }
    });
  }

  function zeichneGrenze() {
    const eingabeDomElement = teil("aufgabe-teilaufgaben-eingabe");
    if (eingabeDomElement === null) {
      return;
    }

    const istVoll = zustand.zeilen.length >= HOECHSTENS;
    eingabeDomElement.readOnly = istVoll;
    const anlegenDomElement = teil("aufgabe-teilaufgaben-anlegen");
    if (istVoll) {
      anlegenDomElement.setAttribute("aria-disabled", "true");
    } else {
      anlegenDomElement.removeAttribute("aria-disabled");
    }

    if (istVoll && zustand.feldMeldung === "") {
      zustand.feldMeldung = WORTLAUT.grenze;
      zustand.grenzeAktiv = true;
      zeichneEingabemeldung();
    } else if (!istVoll && zustand.grenzeAktiv) {
      zustand.feldMeldung = "";
      zustand.grenzeAktiv = false;
      zeichneEingabemeldung();
    }
  }

  function baueListe(sichtbare) {
    const huelleDomElement = document.createElement("div");
    if (zustand.zeilen.length === 0 && zustand.abgewiesene.length === 0) {
      const leerDomElement = document.createElement("p");
      leerDomElement.className = "teilaufgaben-leer";
      leerDomElement.textContent = WORTLAUT.leer;
      huelleDomElement.append(leerDomElement);
      return huelleDomElement;
    }

    const listeDomElement = document.createElement("ul");
    listeDomElement.className = "teilaufgaben-liste";
    const ordenbare = sichtbare.filter(zeile => !zeile.fremdEntfernt);
    sichtbare.forEach(function (zeile) {
      listeDomElement.append(baueZeile(zeile, ordenbare.indexOf(zeile), ordenbare.length));
    });
    zustand.abgewiesene.forEach(function (eintrag) {
      listeDomElement.append(baueAbgewieseneZeile(eintrag));
    });
    huelleDomElement.append(listeDomElement);
    return huelleDomElement;
  }

  // Eine vom Server abgewiesene Anlage bleibt mit ihrem Text und der Meldung an ihrer Zeile stehen; sie ist nicht angelegt und lässt sich nur verwerfen.
  function baueAbgewieseneZeile(eintrag) {
    const eintragDomElement = document.createElement("li");
    eintragDomElement.className = "teilaufgaben-zeile ist-abgewiesen";
    eintragDomElement.dataset.teilaufgabe = eintrag.id;
    const textDomElement = baueText(eintrag, kanbanE.markdownSenke.klartext(eintrag.text));
    const meldungDomElement = document.createElement("div");
    meldungDomElement.className = "teilaufgaben-meldung";
    const fehlerDomElement = document.createElement("p");
    fehlerDomElement.className = "teilaufgaben-fehler";
    fehlerDomElement.id = idDe(eintrag, "meldung");
    fehlerDomElement.setAttribute("role", "alert");
    fehlerDomElement.textContent = eintrag.meldung;
    const verwerfenDomElement = baueTextknopf(idDe(eintrag, "abgewiesen"), WORTLAUT.abgewiesenVerwerfen, () => verwirfAbgewiesene(eintrag.id));
    verwerfenDomElement.setAttribute("aria-label", "Abgewiesene Teilaufgabe " + kanbanE.markdownSenke.klartext(eintrag.text) + " verwerfen");
    meldungDomElement.append(fehlerDomElement, verwerfenDomElement);
    eintragDomElement.append(textDomElement, meldungDomElement);
    return eintragDomElement;
  }

  function verwirfAbgewiesene(id) {
    zustand.abgewiesene = zustand.abgewiesene.filter(eintrag => eintrag.id !== id);
    zeichne({ art: "eingabe" });
  }

  function idDe(zeile, rolle) {
    return "aufgabe-teilaufgabe-" + zeile.id + "-" + rolle;
  }

  function baueZeile(zeile, index, sichtbareAnzahl) {
    const eintragDomElement = document.createElement("li");
    eintragDomElement.className = "teilaufgaben-zeile";
    eintragDomElement.dataset.teilaufgabe = zeile.id;
    eintragDomElement.tabIndex = -1;
    if (zeile.erledigt) {
      eintragDomElement.classList.add("ist-erledigt");
    }

    if (zustand.ziehen !== null && zustand.ziehen.id === zeile.id) {
      eintragDomElement.classList.add("ist-gegriffen");
    }

    if (zeile.fremdEntfernt) {
      eintragDomElement.classList.add("ist-fremd-entfernt");
      eintragDomElement.append(baueEditor(zeile));
      return eintragDomElement;
    }

    const klartext = kanbanE.markdownSenke.klartext(zeile.text);
    const textDomElement = baueText(zeile, klartext);
    // Eine Zeile, deren Entfernen noch nicht bestätigt ist (Sendereihe angehalten), zeigt nur ihre Meldung und „Erneut versuchen“.
    if (!zustand.darfBearbeiten || istInEntfernung(zeile.id) || istInAusgliederung(zeile.id)) {
      eintragDomElement.append(baueLesemarke(zeile), textDomElement);
      if (zeile.meldung) {
        eintragDomElement.append(baueZeilenmeldung(zeile));
      } else if (istInAusgliederung(zeile.id)) {
        // Die Zeile bleibt bis zur Antwort stehen (R00088 K12), außer Reihe: nichts an ihr lässt sich mehr ändern.
        eintragDomElement.append(baueAusgliederungsstand());
      }

      // Nach entzogenem Recht bleibt ein ungespeicherter Entwurf mit seiner Meldung lesbar stehen (kein Speichern mehr).
      if (zustand.entwurf !== null && zustand.entwurf.id === zeile.id) {
        eintragDomElement.append(baueEditor(zeile));
      }

      return eintragDomElement;
    }

    const griffDomElement = baueKnopf("griff", "⠿", "Teilaufgabe " + klartext + " verschieben", zeile);
    griffDomElement.addEventListener("keydown", ereignis => beiGriffTaste(ereignis, zeile));
    griffDomElement.addEventListener("pointerdown", ereignis => beginneZiehen(ereignis, zeile, eintragDomElement));
    griffDomElement.addEventListener("click", () => beiGriffKlick(zeile));
    const kaestchenDomElement = document.createElement("input");
    kaestchenDomElement.type = "checkbox";
    kaestchenDomElement.id = idDe(zeile, "kaestchen");
    kaestchenDomElement.className = "teilaufgaben-kaestchen";
    kaestchenDomElement.checked = zeile.erledigt;
    kaestchenDomElement.setAttribute("aria-label", klartext);
    kaestchenDomElement.addEventListener("change", () => hake(zeile, kaestchenDomElement.checked));
    const stiftDomElement = baueKnopf("stift", "✎", "Teilaufgabe " + klartext + " bearbeiten", zeile);
    stiftDomElement.addEventListener("click", () => oeffneEditor(zeile));
    textDomElement.addEventListener("click", ereignis => beiTextKlick(ereignis, zeile));
    eintragDomElement.append(griffDomElement, kaestchenDomElement, textDomElement, stiftDomElement);
    ergaenzeZeilenstand(eintragDomElement, zeile);
    if (zustand.ordnenId === zeile.id) {
      eintragDomElement.append(baueOrdnenmenue(zeile, index, sichtbareAnzahl));
    }

    if (zustand.entwurf !== null && zustand.entwurf.id === zeile.id) {
      eintragDomElement.append(baueEditor(zeile));
    }

    return eintragDomElement;
  }

  // Ordnen ohne Ziehen (WCAG 2.5.7): ein Tipp oder Enter am Griff zeigt „nach oben“ und „nach unten“ für diese Zeile.
  function baueOrdnenmenue(zeile, index, sichtbareAnzahl) {
    const klartext = kanbanE.markdownSenke.klartext(zeile.text);
    const menueDomElement = document.createElement("div");
    menueDomElement.className = "teilaufgaben-ordnen";
    menueDomElement.setAttribute("role", "group");
    menueDomElement.setAttribute("aria-label", "Teilaufgabe " + klartext + " ordnen");
    const hochDomElement = baueTextknopf(idDe(zeile, "hoch"), "↑ " + WORTLAUT.nachOben, () => verschiebeInRichtung(zeile, -1, "hoch"));
    hochDomElement.setAttribute("aria-label", "Teilaufgabe " + klartext + " " + WORTLAUT.nachOben + " verschieben");
    const runterDomElement = baueTextknopf(idDe(zeile, "runter"), "↓ " + WORTLAUT.nachUnten, () => verschiebeInRichtung(zeile, 1, "runter"));
    runterDomElement.setAttribute("aria-label", "Teilaufgabe " + klartext + " " + WORTLAUT.nachUnten + " verschieben");
    if (index === 0) {
      hochDomElement.setAttribute("aria-disabled", "true");
    }

    if (index === sichtbareAnzahl - 1) {
      runterDomElement.setAttribute("aria-disabled", "true");
    }

    menueDomElement.append(hochDomElement, runterDomElement);
    if (darfEntfernen(zeile)) {
      const entfernenDomElement = baueTextknopf(idDe(zeile, "entfernen"), WORTLAUT.entfernen, () => entferne(zeile));
      entfernenDomElement.classList.add("teilaufgaben-entfernen");
      entfernenDomElement.setAttribute("aria-label", "Teilaufgabe " + klartext + " entfernen");
      menueDomElement.append(entfernenDomElement);
    }

    // Zuletzt „Als Aufgabe ausgliedern“: nur wo „Entfernen“ erscheint, an bestätigter Anlage und an der Adresse eines Boards der Aufgabe.
    if (darfAusgliedern(zeile)) {
      const ausgliedernDomElement = baueTextknopf(idDe(zeile, "ausgliedern"), WORTLAUT.ausgliedern, () => gliedereAus(zeile));
      ausgliedernDomElement.classList.add("teilaufgaben-ausgliedern");
      ausgliedernDomElement.setAttribute("aria-label", "Teilaufgabe " + klartext + " als Aufgabe ausgliedern");
      menueDomElement.append(ausgliedernDomElement);
    }

    // Pfeiltasten wandern durch die Einträge des Menüs (Tab geht ebenso hindurch).
    menueDomElement.addEventListener("keydown", function (ereignis) {
      const richtung = { ArrowUp: -1, ArrowDown: 1 }[ereignis.key];
      if (richtung === undefined || ereignis.altKey || ereignis.ctrlKey || ereignis.metaKey) {
        return;
      }

      const knoepfe = Array.from(menueDomElement.querySelectorAll("button"));
      const stelle = knoepfe.indexOf(document.activeElement);
      if (stelle === -1) {
        return;
      }

      ereignis.preventDefault();
      knoepfe[(stelle + richtung + knoepfe.length) % knoepfe.length].focus();
    });
    return menueDomElement;
  }

  function beiGriffKlick(zeile) {
    if (zustand.zogGerade) {
      zustand.zogGerade = false;
      return;
    }

    zustand.ordnenId = zustand.ordnenId === zeile.id ? null : zeile.id;
    zeichne({ art: "griff", id: zeile.id });
  }

  function baueText(zeile, klartext) {
    const textDomElement = document.createElement("span");
    textDomElement.className = "teilaufgaben-text";
    textDomElement.id = idDe(zeile, "text");
    textDomElement.dataset.teilaufgabe = zeile.id;
    kanbanE.markdownSenke.zeigeZeile(textDomElement, zeile.text);
    if (klartext === "") {
      textDomElement.title = "";
    }

    return textDomElement;
  }

  function baueAusgliederungsstand() {
    const standDomElement = document.createElement("p");
    standDomElement.className = "teilaufgaben-stand ausgliederung-status";
    standDomElement.setAttribute("role", "status");
    standDomElement.textContent = WORTLAUT.wirdAusgegliedert;
    return standDomElement;
  }

  function baueLesemarke(zeile) {
    const markeDomElement = document.createElement("span");
    markeDomElement.className = "teilaufgaben-lesemarke";
    markeDomElement.textContent = zeile.erledigt ? WORTLAUT.erledigt : WORTLAUT.offen;
    return markeDomElement;
  }

  function baueKnopf(rolle, zeichen, name, zeile) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.className = "aufgabe-knopf teilaufgaben-" + rolle;
    knopfDomElement.id = idDe(zeile, rolle);
    knopfDomElement.dataset.teilaufgabe = zeile.id;
    knopfDomElement.textContent = zeichen;
    knopfDomElement.setAttribute("aria-label", name);
    return knopfDomElement;
  }

  function standDe(zeile) {
    const aktion = zustand.reihe.find(eintrag => betrifft(eintrag, zeile.id));
    if (!zeile.ausstehend || aktion === undefined) {
      return "";
    }

    if (aktion === zustand.reihe[0] && zustand.laeuft) {
      return WORTLAUT.wirdGespeichert;
    }

    return WORTLAUT.wartet;
  }

  function ergaenzeZeilenstand(eintragDomElement, zeile) {
    const standDomElement = document.createElement("span");
    standDomElement.className = "teilaufgaben-stand";
    standDomElement.textContent = standDe(zeile);
    eintragDomElement.append(standDomElement);
    if (zeile.meldung) {
      eintragDomElement.append(baueZeilenmeldung(zeile));
    }
  }

  function baueZeilenmeldung(zeile) {
    const meldungDomElement = document.createElement("div");
    meldungDomElement.className = "teilaufgaben-meldung";
    const textDomElement = document.createElement("p");
    textDomElement.className = "teilaufgaben-fehler";
    textDomElement.id = idDe(zeile, "meldung");
    textDomElement.setAttribute("role", "alert");
    textDomElement.textContent = zeile.meldung;
    meldungDomElement.append(textDomElement);
    if (zustand.angehalten && zeile.angehaltenHier) {
      const erneutDomElement = document.createElement("button");
      erneutDomElement.type = "button";
      erneutDomElement.className = "aufgabe-knopf teilaufgaben-erneut";
      erneutDomElement.id = idDe(zeile, "erneut");
      erneutDomElement.textContent = WORTLAUT.erneut;
      erneutDomElement.addEventListener("click", versucheErneut);
      meldungDomElement.append(erneutDomElement);
    }

    return meldungDomElement;
  }

  function beiTextKlick(ereignis, zeile) {
    const trifftEinenLink = ereignis.target instanceof Element && ereignis.target.closest("a") !== null;
    if (trifftEinenLink) {
      return;
    }

    oeffneEditor(zeile);
  }

  // ---------- Anlegen ----------

  function legeAn(roh) {
    if (zustand === null || !zustand.darfBearbeiten || roh.trim() === "") {
      return;
    }

    const text = pruefeText(roh);
    if (text === null) {
      zustand.feldMeldung = WORTLAUT.abgewiesen;
      zeichneEingabemeldung();
      return;
    }

    const istVoll = zustand.zeilen.length >= HOECHSTENS;
    if (istVoll) {
      zeichneGrenze();
      return;
    }

    const id = neueKennung();
    const zeile = { id: id, text: text, erledigt: false, version: 1, ausstehend: true };
    zustand.zeilen.push(zeile);
    zustand.reihe.push({ art: "anlegen", id: id, text: text });
    teil("aufgabe-teilaufgaben-eingabe").value = "";
    zeichne({ art: "eingabe" });
    arbeiteAb();
  }

  // Die Zeile, die das Ereignis meint, ist die heutige dieses Namens: ein Nachlesen ersetzt die Objekte, nie die Kennung.
  function aktuell(zeile) {
    return zustand.zeilen.find(eintrag => eintrag.id === zeile.id) || zeile;
  }

  function hake(alteZeile, erledigt) {
    const zeile = aktuell(alteZeile);
    const bisherErledigt = zeile.erledigt;
    zeile.erledigt = erledigt;
    zustand.reihe.push({ art: "haken", id: zeile.id, erledigt: erledigt, bisherErledigt: bisherErledigt });
    if (wirdAusgeblendet(zeile)) {
      sageTeilaufgabenaktionAn(zeile, " erledigt, ausgeblendet");
    }

    zeichne({ art: "kaestchen", id: zeile.id });
    arbeiteAb();
  }

  function sageTeilaufgabenaktionAn(zeile, aktion) {
    teil("aufgabe-teilaufgaben-ansage").textContent = kanbanE.markdownSenke.klartext(zeile.text) + aktion;
  }

  // ---------- Entfernen und Rückgängig ----------

  // Eine Aktion „entfernen“ trägt eine Liste {id, zeile, stelle}: das Zeilenmenü eine Zeile, der Sammelknopf (`sammeln`) alle erledigten beim Druck.
  // Kennung und Zeile je Mitglied stehen beim Wählen fest, der Stand wird beim Senden gelesen.
  function betrifft(aktion, id) {
    if (aktion.art === "entfernen") {
      return aktion.liste.some(mitglied => mitglied.id === id);
    }

    return aktion.id === id;
  }

  // Die angehaltene Sammelaktion zeigt ihre Zeilen wieder an ihrer Stelle (Artboard D0011 „Sammelentfernen nicht bestätigt“); sie steht noch in der Reihe.
  function angehalteneSammlung() {
    const aktion = zustand.angehaltenAktion;
    return zustand.angehalten && aktion !== null && aktion.art === "entfernen" && aktion.sammeln && zustand.reihe.includes(aktion) ? aktion : null;
  }

  function hatEntfernenAktion(id) {
    return zustand.reihe.some(aktion => aktion.art === "entfernen" && betrifft(aktion, id));
  }

  function istInEntfernung(id) {
    const angehalten = angehalteneSammlung();
    return zustand.reihe.some(aktion => aktion.art === "entfernen" && aktion !== angehalten && betrifft(aktion, id));
  }

  // Eine Zeile, deren Ausgliedern in der Reihe steht (wartend, unterwegs oder angehalten): sie bleibt stehen, bis die Antwort da ist.
  function istInAusgliederung(id) {
    return zustand.reihe.some(aktion => aktion.art === "ausgliedern" && aktion.id === id);
  }

  function sammelnUnterwegs() {
    return zustand.reihe.some(aktion => aktion.art === "entfernen" && aktion.sammeln);
  }

  function rueckgaengigUnterwegs() {
    return zustand.reihe.some(aktion => aktion.art === "wiederherstellen");
  }

  // Eine Zeile, deren Entfernen in der Sendereihe steht, ist aus der Liste, aber ihre Antworten (Anlage, Haken, Text) gehören noch ihr.
  function findeMitglied(auftrag, id) {
    for (const aktion of auftrag.reihe) {
      const mitglied = aktion.art === "entfernen" ? aktion.liste.find(eintrag => eintrag.id === id) : undefined;
      if (mitglied !== undefined) {
        return mitglied;
      }
    }

    return undefined;
  }

  function findeZeile(auftrag, id) {
    const mitglied = findeMitglied(auftrag, id);
    return auftrag.zeilen.find(eintrag => eintrag.id === id) || (mitglied === undefined ? undefined : mitglied.zeile);
  }

  function darfEntfernen(zeile) {
    return zustand.darfBearbeiten && !zeile.fremdEntfernt && zustand.entwurf?.id !== zeile.id && !hatEntfernenAktion(zeile.id) && !istInAusgliederung(zeile.id);
  }

  // Wo „Entfernen“ erscheint, dazu eine bestätigte Anlage und die Adresse eines Boards der Aufgabe; nie an einer Zeile mit offenem Entwurf.
  function darfAusgliedern(zeile) {
    return darfEntfernen(zeile) && !zeile.ausstehend && boardDerAdresse() !== "";
  }

  // Die Menge des Sammelknopfs: alle erledigten Zeilen, die sich einzeln entfernen ließen, auch die ausgeblendeten (PO #233: Unsichtbares wird nie entfernt,
  // ohne dass die Zahl es zeigt). Eine Zeile mit eigenem Entwurf (PO 2026-12-07) und eine mit offener Meldung zählen nicht; der Haken, der noch aussteht, zählt.
  function sammelMenge() {
    return zustand.zeilen.filter(zeile => zeile.erledigt && !zeile.meldung && darfEntfernen(zeile));
  }

  function sammelAnzahl() {
    const angehalten = angehalteneSammlung();
    return angehalten === null ? sammelMenge().length : angehalten.liste.length;
  }

  function nimmZeileHeraus(zeile) {
    zustand.zeilen = zustand.zeilen.filter(eintrag => eintrag !== zeile && eintrag.id !== zeile.id);
  }

  // Die Wiederholung nimmt die Zeilen der Menge heraus, nur die mit dem Entwurf der Person nicht: sie bleibt (gesperrt) stehen, bis die Antwort da ist.
  function nimmZeileOhneEntwurfHeraus(zeile) {
    if (zustand.entwurf === null || zustand.entwurf.id !== zeile.id) {
      nimmZeileHeraus(zeile);
    }
  }

  function setzeMitgliedZurueck(auftrag, mitglied) {
    if (auftrag.zeilen.some(eintrag => eintrag.id === mitglied.id)) {
      return;
    }

    auftrag.zeilen.splice(Math.min(mitglied.stelle, auftrag.zeilen.length), 0, mitglied.zeile);
  }

  // Von vorn nach hinten, damit jede Zeile an ihrer alten Stelle landet (die Stellen gelten für die Liste vor dem Entfernen).
  function setzeZurueck(auftrag, aktion) {
    aktion.liste.slice().sort((links, rechts) => links.stelle - rechts.stelle).forEach(mitglied => setzeMitgliedZurueck(auftrag, mitglied));
  }

  // Der Fokus geht nur dann an eine Meldung, wenn dort nicht gerade getippt wird (ein Feld mit Text behält ihn).
  function fokusAnbieten(ziel) {
    const aktivDomElement = document.activeElement;
    if (aktivDomElement === null || aktivDomElement === document.body) {
      return ziel;
    }

    if (!zustand.platz.contains(aktivDomElement)) {
      return null;
    }

    const tippt = aktivDomElement instanceof HTMLInputElement && aktivDomElement.type === "text" && aktivDomElement.value !== "";
    return tippt ? null : ziel;
  }

  // „Entfernen“ im Zeilenmenü: ohne Rückfrage, die Zeile ist sofort fort; Kennung und Zeile beim Wählen, der Stand wird beim Senden gelesen.
  function entferne(alteZeile) {
    if (zustand === null) {
      return;
    }

    const zeile = aktuell(alteZeile);
    const stelle = zustand.zeilen.indexOf(zeile);
    if (stelle === -1 || !darfEntfernen(zeile)) {
      return;
    }

    // Trägt die Zeile „Erneut versuchen“ einer früheren Aktion, bleibt sie mit ihm stehen (die angehaltene Sendereihe bliebe sonst unerreichbar);
    // die Wiederholung nimmt sie heraus.
    if (!(zustand.angehalten && zeile.angehaltenHier)) {
      nimmZeileHeraus(zeile);
    }

    zustand.ordnenId = null;
    zustand.abweisung = "";
    zustand.klickschutzBis = performance.now() + 700;
    zustand.reihe.push({ art: "entfernen", sammeln: false, liste: [{ id: zeile.id, zeile: zeile, stelle: stelle }], wiederholt: false });
    zeichne({ art: "eingabe" });
    arbeiteAb();
  }

  // „Als Aufgabe ausgliedern“ im Zeilenmenü: ohne Rückfrage, genau eine Aktion in der Sendereihe. Kennung und Zeile beim Wählen, das Board aus der Adresse, der Stand wird
  // beim Senden gelesen. Anders als beim Entfernen bleibt die Zeile bis zur Antwort stehen.
  function gliedereAus(alteZeile) {
    if (zustand === null) {
      return;
    }

    const zeile = aktuell(alteZeile);
    if (!zustand.zeilen.includes(zeile) || !darfAusgliedern(zeile)) {
      return;
    }

    zustand.ordnenId = null;
    zustand.abweisung = "";
    zustand.reihe.push({ art: "ausgliedern", id: zeile.id, board: boardDerAdresse(), wiederholt: false });
    zeichne({ art: "zeile", id: zeile.id });
    arbeiteAb();
  }

  // „Erledigte entfernen (n)“: die Menge steht beim Druck fest, ohne Rückfrage sind die Zeilen sofort fort; die Stände liest das Senden (nach den Antworten
  // der Aktionen davor). Nie ein Befehl „alle erledigten“: der Körper nennt Kennungen aus dem Modell.
  function sammle() {
    if (zustand === null || sammelnUnterwegs()) {
      return;
    }

    const menge = sammelMenge();
    if (menge.length === 0) {
      return;
    }

    const liste = menge.map(zeile => ({ id: zeile.id, zeile: zeile, stelle: zustand.zeilen.indexOf(zeile) }));
    menge.forEach(nimmZeileHeraus);
    zustand.ordnenId = null;
    zustand.abweisung = "";
    zustand.klickschutzBis = performance.now() + 700;
    zustand.reihe.push({ art: "entfernen", sammeln: true, liste: liste, wiederholt: false });
    zeichne({ art: "eingabe" });
    arbeiteAb();
  }

  // Der Knopf trägt die Zahl der Zeilen, die er entfernt; ohne Recht oder ohne erledigte Zeile gibt es ihn nicht (er wird entfernt, nicht versteckt).
  // Solange eine Sammelaktion in der Reihe steht, ist er gesperrt, bleibt aber fokussierbar.
  function zeichneSammeln() {
    const werkzeugeDomElement = teil(WERKZEUGE);
    let knopfDomElement = teil(SAMMELN);
    const anzahl = sammelAnzahl();
    if (!zustand.darfBearbeiten || anzahl === 0) {
      if (knopfDomElement !== null) {
        knopfDomElement.remove();
      }

      return;
    }

    if (knopfDomElement === null) {
      knopfDomElement = baueTextknopf(SAMMELN, "", sammle);
      knopfDomElement.classList.add("teilaufgaben-sammeln");
      werkzeugeDomElement.append(knopfDomElement);
    }

    const text = WORTLAUT.sammeln + " (" + anzahl + ")";
    if (knopfDomElement.textContent !== text) {
      knopfDomElement.textContent = text;
    }

    if (sammelnUnterwegs()) {
      knopfDomElement.setAttribute("aria-disabled", "true");
    } else {
      knopfDomElement.removeAttribute("aria-disabled");
    }

    if (angehalteneSammlung() === null) {
      knopfDomElement.removeAttribute("aria-describedby");
    } else {
      knopfDomElement.setAttribute("aria-describedby", SAMMELMELDUNG);
    }
  }

  // Meldung und „Erneut versuchen“ einer nicht bestätigten Sammelaktion stehen am Sammelknopf, einmal für die ganze Menge (PO #233, 2026-12-07).
  function zeichneSammelmeldung() {
    const angehalten = angehalteneSammlung();
    const text = angehalten === null ? "" : WORTLAUT.entfernenUnbestaetigt;
    const platzDomElement = teil(SAMMELPLATZ);
    if (text === (platzDomElement.dataset.meldung || "")) {
      return;
    }

    platzDomElement.dataset.meldung = text;
    platzDomElement.replaceChildren();
    if (text === "") {
      return;
    }

    const meldungDomElement = document.createElement("div");
    meldungDomElement.className = "teilaufgaben-meldung teilaufgaben-sammelmeldung";
    const textDomElement = document.createElement("p");
    textDomElement.className = "teilaufgaben-fehler";
    textDomElement.id = SAMMELMELDUNG;
    textDomElement.setAttribute("role", "alert");
    textDomElement.textContent = text;
    const erneutDomElement = baueTextknopf(SAMMELN + "-erneut", WORTLAUT.erneut, versucheErneut);
    erneutDomElement.classList.add("teilaufgaben-erneut");
    erneutDomElement.setAttribute("aria-describedby", SAMMELMELDUNG);
    meldungDomElement.append(textDomElement, erneutDomElement);
    platzDomElement.append(meldungDomElement);
  }

  function verarbeiteEntfernen(auftrag, aktion, antwort) {
    if (antwort.status === 200) {
      bestaetigeEntfernen(auftrag, antwort.inhalt);
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const code = antwort.inhalt && antwort.inhalt.fehler;
    if (antwort.status === 403) {
      setzeZurueck(auftrag, aktion);
      auftrag.darfBearbeiten = false;
      auftrag.abweisung = WORTLAUT.ohneRecht;
      zeichne(fokusAnbieten({ art: "element", kennung: AUSBLENDSCHALTER }));
      return;
    }

    if (antwort.status === 404 && code === "aufgabe.nicht-gefunden") {
      auftrag.abweisung = WORTLAUT.aufgabeWeg;
      zeichne(null);
      kanbanE.aufgabenfenster.liesNachNichtGefunden();
      return;
    }

    if (aktion.sammeln && (antwort.status === 404 || antwort.status === 409)) {
      // Alles oder nichts: es wurde nichts entfernt, alle Zeilen der Menge stehen wieder da; das Fenster liest nach und zeigt, was der Server noch kennt.
      setzeZurueck(auftrag, aktion);
      auftrag.abweisung = WORTLAUT.sammelnGeaendert;
      if (antwort.status === 404 && aktion.wiederholt) {
        auftrag.abweisung = WORTLAUT.sammelnSchonEntfernt;
      }

      zeichne(fokusAnbieten({ art: "element", kennung: SAMMELN }));
      liesNach();
      return;
    }

    const mitglied = aktion.liste[0];
    if (antwort.status === 404 || antwort.status === 409) {
      // Nichts wurde entfernt oder es war schon fort: das Fenster liest nach und zeigt den Stand des Servers, ohne neuen Rückgängig-Hinweis.
      let fokusziel = { art: "eingabe" };
      if (antwort.status === 409) {
        setzeZurueck(auftrag, aktion);
        fokusziel = { art: "griff", id: mitglied.id };
      }

      auftrag.abweisung = WORTLAUT.entferntGeaendert;
      if (antwort.status === 404 && aktion.wiederholt) {
        auftrag.abweisung = WORTLAUT.schonEntfernt;
      }

      zeichne(fokusAnbieten(fokusziel));
      liesNach();
      return;
    }

    setzeZurueck(auftrag, aktion);
    auftrag.abweisung = WORTLAUT.anfrageUngueltig;
    let fokusziel = { art: "griff", id: mitglied.id };
    if (aktion.sammeln) {
      fokusziel = { art: "element", kennung: SAMMELN };
    }

    zeichne(fokusAnbieten(fokusziel));
  }

  // Die Antworten auf „Als Aufgabe ausgliedern“: erst 201 nimmt die Zeile heraus; jede Abweisung lässt sie stehen und liest nach (ohne Konfliktwahl, PO 2026-12-07).
  function verarbeiteAusgliedern(auftrag, aktion, antwort) {
    if (antwort.status === 201) {
      bestaetigeAusgliedern(auftrag, aktion, antwort.inhalt);
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const zeile = auftrag.zeilen.find(eintrag => eintrag.id === aktion.id);
    const code = antwort.inhalt && antwort.inhalt.fehler;
    if (antwort.status === 403) {
      if (zeile !== undefined) {
        zeile.meldung = WORTLAUT.ohneRecht;
      }

      auftrag.darfBearbeiten = false;
      zeichne(fokusAnbieten({ art: "element", kennung: AUSBLENDSCHALTER }));
      return;
    }

    if (antwort.status === 404 && code === "aufgabe.nicht-gefunden") {
      auftrag.abweisung = WORTLAUT.aufgabeWeg;
      zeichne(null);
      kanbanE.aufgabenfenster.liesNachNichtGefunden();
      return;
    }

    if (antwort.status === 404 && code === "board.nicht-gefunden") {
      // Ein Satz für alle Gründe, keine Angaben zum Board.
      auftrag.abweisung = WORTLAUT.ausgliedernBoardWeg;
      zeichne(fokusAnbieten({ art: "griff", id: aktion.id }));
      liesNach();
      return;
    }

    if (antwort.status === 404) {
      // Die Teilaufgabe gibt es nicht mehr (fremd entfernt oder ausgegliedert, oder die erste Anfrage kam an): die Zeile geht, ohne Erfolgshinweis.
      if (zeile !== undefined) {
        nimmZeileHeraus(zeile);
        auftrag.entfernteIds.add(aktion.id);
      }

      auftrag.abweisung = aktion.wiederholt ? WORTLAUT.nichtMehrVorhandenFolge : WORTLAUT.nichtMehrVorhanden;
      zeichne(fokusAnbieten({ art: "eingabe" }));
      liesNach();
      return;
    }

    if (antwort.status === 409) {
      auftrag.abweisung = WORTLAUT.ausgliedernGeaendert;
    } else {
      auftrag.abweisung = WORTLAUT.anfrageUngueltig;
    }

    zeichne(fokusAnbieten({ art: "griff", id: aktion.id }));
    liesNach();
  }

  // Die neue Aufgabe aus der Antwort: Nummer und Titel als Text, der Verweis aus Board und Kennung der Antwort (nie aus Titel oder Text der Teilaufgabe).
  function liesNeueAufgabe(inhalt, boardDerAnfrage) {
    const kennung = kanbanE.aufgabenfenster.pruefeKennung(inhalt?.id);
    const nummer = inhalt?.nummer?.anzeige;
    if (kennung === "" || typeof nummer !== "string" || nummer === "" || typeof inhalt.titel !== "string") {
      return null;
    }

    let board = boardDerAnfrage;
    if (typeof inhalt.board === "string" && BOARDSLUG.test(inhalt.board)) {
      board = inhalt.board;
    }

    return { nummer: nummer, titel: inhalt.titel, verweis: "#/board/" + encodeURIComponent(board) + "/aufgabe/" + kennung };
  }

  // Erst die bestätigte Antwort nimmt die Zeile heraus und zeigt den Hinweis mit Verweis (ohne „Rückgängig“); der Fokus geht an die nächste sichtbare Zeile,
  // sonst die vorige, sonst ins Feld. Ein Entwurf an dieser Zeile geht nie verloren: die Zeile bleibt dann mit ihm als „schon entfernt“ stehen.
  function bestaetigeAusgliedern(auftrag, aktion, inhalt) {
    const alteZeilen = auftrag.zeilen;
    auftrag.bestaetigt += 1;
    kanbanE.aufgabenfenster.meldeEigenenStand();
    auftrag.entfernteIds.add(aktion.id);
    auftrag.zeilen = auftrag.zeilen.filter(function (zeile) {
      if (zeile.id !== aktion.id) {
        return true;
      }

      if (auftrag.entwurf !== null && auftrag.entwurf.id === zeile.id) {
        zeile.fremdEntfernt = true;
        return true;
      }

      return false;
    });
    auftrag.abweisung = "";
    const neu = liesNeueAufgabe(inhalt, aktion.board);
    if (neu !== null) {
      auftrag.hinweis = { art: "ausgegliedert", nummer: neu.nummer, titel: neu.titel, verweis: neu.verweis, meldung: "", angehalten: false };
    }

    zeichne(fokusAnbieten(fokusNachFremdEntfernen(alteZeilen, aktion.id)));
    liesNach();
  }

  // Erst die bestätigte Antwort zeigt den Hinweis; er hält die Kennungen aus der Antwort des Servers (nie aus Text oder Adresse).
  function bestaetigeEntfernen(auftrag, inhalt) {
    const eintraege = Array.isArray(inhalt?.entfernt) ? inhalt.entfernt.filter(istZeile) : [];
    auftrag.bestaetigt += 1;
    kanbanE.aufgabenfenster.meldeEigenenStand();
    eintraege.forEach(eintrag => auftrag.entfernteIds.add(eintrag.id));
    // Hat der Server mehr entfernt, als hier angefordert war, verschwinden auch diese Zeilen.
    // Ein Entwurf, den die Person im Halt an einer dieser Zeilen begonnen hat, geht nie verloren: die Zeile bleibt mit ihm als „schon entfernt“ stehen
    // (nur „Verwerfen“, der Text bleibt kopierbar); das Verwerfen nimmt sie dann heraus.
    auftrag.zeilen = auftrag.zeilen.filter(function (zeile) {
      if (!eintraege.some(eintrag => eintrag.id === zeile.id)) {
        return true;
      }

      if (auftrag.entwurf !== null && auftrag.entwurf.id === zeile.id) {
        zeile.fremdEntfernt = true;
        return true;
      }

      return false;
    });
    auftrag.abweisung = "";
    if (eintraege.length > 0) {
      auftrag.hinweis = { eintraege: eintraege.map(eintrag => ({ id: eintrag.id, text: eintrag.text })), meldung: "", angehalten: false };
    }

    zeichne(null);
    liesNach();
  }

  // Die Meldung zu einem Rückgängig gehört an den Hinweis, den die Person sieht: ersetzte ihn inzwischen ein neuerer (ein späteres Entfernen), trägt dieser sie.
  function sichtbarerHinweis(auftrag, aktion) {
    if (auftrag.hinweis === null) {
      auftrag.hinweis = aktion.hinweis;
    }

    return auftrag.hinweis;
  }

  function macheRueckgaengig() {
    const hinweis = zustand.hinweis;
    if (hinweis === null || hinweis.art === "ausgegliedert" || hinweis.ohneRueckgaengig || rueckgaengigUnterwegs()) {
      return;
    }

    hinweis.meldung = "";
    hinweis.angehalten = false;
    zustand.abweisung = "";
    zustand.reihe.push({ art: "wiederherstellen", ids: hinweis.eintraege.map(eintrag => eintrag.id), hinweis: hinweis });
    zeichne(null);
    arbeiteAb();
  }

  async function verarbeiteWiederherstellen(auftrag, aktion, antwort) {
    const hinweis = aktion.hinweis;
    if (antwort.status === 200) {
      auftrag.bestaetigt += 1;
      kanbanE.aufgabenfenster.meldeEigenenStand();
      aktion.ids.forEach(id => auftrag.entfernteIds.delete(id));
      auftrag.hinweis = auftrag.hinweis === hinweis ? null : auftrag.hinweis;
      const stand = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, 15000);
      if (zustand !== auftrag) {
        return;
      }

      if (stand.status === 200 && Array.isArray(stand.inhalt?.teilaufgaben)) {
        beiNeuemStand(stand.inhalt);
      } else {
        liesNach();
      }

      zeichne(fokusAnbieten(fokusNachWiederherstellen(aktion.ids)));
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    // Der Hinweis bleibt stehen (kein stilles Verschwinden): mit dem Grund an ihm und „Rückgängig“ für einen neuen Versuch.
    if (antwort.status === 403) {
      sichtbarerHinweis(auftrag, aktion).meldung = WORTLAUT.ohneRecht;
      auftrag.darfBearbeiten = false;
      zeichne(fokusAnbieten({ art: "element", kennung: AUSBLENDSCHALTER }));
      return;
    }

    // Eine Teilaufgabe, die als Aufgabe ausgegliedert wurde, lässt sich nie wiederherstellen: der Satz steht am Hinweis, ein neuer Versuch wird nicht angeboten.
    if (antwort.status === 409 && antwort.inhalt?.fehler === "teilaufgabe.ausgegliedert") {
      const sichtbar = sichtbarerHinweis(auftrag, aktion);
      sichtbar.meldung = WORTLAUT.bereitsAusgegliedert;
      if (sichtbar === hinweis) {
        sichtbar.ohneRueckgaengig = true;
      }

      zeichne(fokusAnbieten({ art: "element", kennung: HINWEIS_SCHLIESSEN }));
      liesNach();
      return;
    }

    sichtbarerHinweis(auftrag, aktion).meldung = WORTLAUT.nichtWiederherstellbar;
    zeichne(fokusAnbieten({ art: "element", kennung: RUECKGAENGIG }));
    liesNach();
  }

  // Das Kästchen der ersten wiederhergestellten Zeile; ist sie durch den Filter ausgeblendet, „Einblenden“ (der Filter bleibt unverändert).
  function fokusNachWiederherstellen(ids) {
    const zeile = zustand.zeilen.find(eintrag => ids.includes(eintrag.id));
    if (zeile === undefined) {
      return { art: "eingabe" };
    }

    if (wirdAusgeblendet(zeile)) {
      return { art: "element", kennung: EINBLENDEN };
    }

    return { art: "kaestchen", id: zeile.id };
  }

  function schliesseHinweis() {
    if (zustand.hinweis === null || rueckgaengigUnterwegs()) {
      return;
    }

    zustand.hinweis = null;
    zeichne({ art: "eingabe" });
  }

  function zeichneAbweisung() {
    const abweisungDomElement = teil("aufgabe-teilaufgaben-abweisung");
    if (abweisungDomElement.textContent !== zustand.abweisung) {
      abweisungDomElement.textContent = zustand.abweisung;
    }

    abweisungDomElement.hidden = zustand.abweisung === "";
    if (zustand.abweisung === "") {
      abweisungDomElement.removeAttribute("role");
    } else {
      abweisungDomElement.setAttribute("role", "alert");
    }
  }

  // „Teilaufgabe „<Text>“ entfernt.“ (ein Eintrag; Text ohne Markdown-Zeichen, sichtbar bis 60 Codepunkte) oder „n Teilaufgaben entfernt.“.
  function hinweisText(hinweis, gekuerzt) {
    if (hinweis.eintraege.length !== 1) {
      return hinweis.eintraege.length + " Teilaufgaben entfernt.";
    }

    let name = kanbanE.markdownSenke.klartext(hinweis.eintraege[0].text);
    const codepunkte = Array.from(name);
    if (gekuerzt && codepunkte.length > HINWEIS_KOEPFE) {
      name = codepunkte.slice(0, HINWEIS_KOEPFE).join("") + "…";
    }

    return "Teilaufgabe „" + name + "“ entfernt.";
  }

  // Der Hinweis wird nur neu gebaut, wenn sich sein Inhalt ändert (eine neue Ansage nur bei neuem Inhalt, der Fokus bleibt an den Knöpfen).
  function zeichneEntferntHinweis() {
    const hinweis = zustand.hinweis;
    let signatur = "";
    if (hinweis !== null && hinweis.art === "ausgegliedert") {
      signatur = JSON.stringify([hinweis.nummer, hinweis.titel, hinweis.verweis, hinweis.meldung, hinweis.angehalten, zustand.angehalten]);
    } else if (hinweis !== null) {
      signatur = JSON.stringify([hinweis.eintraege.map(eintrag => [eintrag.id, eintrag.text]), hinweis.meldung, hinweis.angehalten, hinweis.ohneRueckgaengig === true,
        rueckgaengigUnterwegs(), zustand.angehalten]);
    }

    if (signatur === zustand.hinweisSignatur) {
      return;
    }

    zustand.hinweisSignatur = signatur;
    const platzDomElement = teil("aufgabe-teilaufgaben-entferntplatz");
    platzDomElement.replaceChildren();
    if (hinweis === null) {
      return;
    }

    if (hinweis.art === "ausgegliedert") {
      zeichneAusgegliedertHinweis(platzDomElement, hinweis);
      return;
    }

    const gruppeDomElement = document.createElement("div");
    gruppeDomElement.className = "teilaufgaben-entfernt";
    gruppeDomElement.setAttribute("role", "group");
    gruppeDomElement.setAttribute("aria-label", WORTLAUT.hinweisGruppe);
    const statusDomElement = document.createElement("p");
    statusDomElement.id = "aufgabe-teilaufgaben-entfernt-text";
    statusDomElement.setAttribute("role", "status");
    const voll = hinweisText(hinweis, false);
    const kurz = hinweisText(hinweis, true);
    statusDomElement.setAttribute("aria-label", voll);
    const sichtbarDomElement = document.createElement("span");
    sichtbarDomElement.className = "teilaufgaben-entfernt-text";
    sichtbarDomElement.textContent = kurz;
    statusDomElement.append(sichtbarDomElement);
    if (kurz !== voll) {
      sichtbarDomElement.setAttribute("aria-hidden", "true");
      const langDomElement = document.createElement("span");
      langDomElement.className = "nur-ansage";
      langDomElement.textContent = voll;
      statusDomElement.append(langDomElement);
    }

    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "teilaufgaben-entfernt-aktionen";
    const rueckgaengigDomElement = baueTextknopf(RUECKGAENGIG, WORTLAUT.rueckgaengig, macheRueckgaengig);
    rueckgaengigDomElement.setAttribute("aria-describedby", statusDomElement.id);
    if (rueckgaengigUnterwegs()) {
      rueckgaengigDomElement.setAttribute("aria-disabled", "true");
    }

    const schliessenDomElement = baueTextknopf(HINWEIS_SCHLIESSEN, WORTLAUT.hinweisSchliessen, schliesseHinweis);
    // Eine bereits ausgegliederte Teilaufgabe lässt sich nie wiederherstellen: kein neuer Versuch.
    if (hinweis.ohneRueckgaengig === true) {
      aktionenDomElement.append(schliessenDomElement);
    } else {
      aktionenDomElement.append(rueckgaengigDomElement, schliessenDomElement);
    }

    gruppeDomElement.append(statusDomElement, aktionenDomElement);
    platzDomElement.append(gruppeDomElement);
    if (hinweis.meldung !== "") {
      const meldungDomElement = baueHinweismeldung(hinweis);
      platzDomElement.append(meldungDomElement);
      rueckgaengigDomElement.setAttribute("aria-describedby", statusDomElement.id + " " + meldungDomElement.firstElementChild.id);
    }
  }

  // Grund, warum ein Rückgängig nicht ging (oder nicht bestätigt ist), am sichtbaren Hinweis; „Erneut versuchen“ nur im Halt.
  function baueHinweismeldung(hinweis) {
    const meldungDomElement = document.createElement("div");
    meldungDomElement.className = "teilaufgaben-meldung";
    const textDomElement = document.createElement("p");
    textDomElement.className = "teilaufgaben-fehler";
    textDomElement.id = "aufgabe-teilaufgaben-entfernt-meldung";
    textDomElement.setAttribute("role", "alert");
    textDomElement.textContent = hinweis.meldung;
    meldungDomElement.append(textDomElement);
    if (hinweis.angehalten && zustand.angehalten) {
      const erneutDomElement = baueTextknopf("aufgabe-teilaufgaben-entfernt-erneut", WORTLAUT.erneut, versucheErneut);
      erneutDomElement.classList.add("teilaufgaben-erneut");
      meldungDomElement.append(erneutDomElement);
    }

    return meldungDomElement;
  }

  // „Als Aufgabe <Nummer> ausgegliedert.“ mit Verweis auf die neue Aufgabe und dem Titel dabei, ohne „Rückgängig“ (PO #234); Nummer und Titel stehen als Text, der Name des
  // Verweises nennt beide, der Titel steht nur einmal im Zugänglichkeitsbaum.
  function zeichneAusgegliedertHinweis(platzDomElement, hinweis) {
    const gruppeDomElement = document.createElement("div");
    gruppeDomElement.className = "teilaufgaben-entfernt teilaufgaben-ausgegliedert";
    gruppeDomElement.setAttribute("role", "group");
    gruppeDomElement.setAttribute("aria-label", WORTLAUT.hinweisAusgliederung);
    const statusDomElement = document.createElement("p");
    statusDomElement.id = "aufgabe-teilaufgaben-entfernt-text";
    statusDomElement.setAttribute("role", "status");
    const satz = "Als Aufgabe " + hinweis.nummer + " ausgegliedert.";
    const titel = "„" + hinweis.titel + "“";
    const verweisDomElement = document.createElement("a");
    verweisDomElement.id = "aufgabe-teilaufgaben-ausgegliedert-verweis";
    verweisDomElement.href = hinweis.verweis;
    verweisDomElement.setAttribute("aria-label", satz + " " + titel);
    verweisDomElement.textContent = satz;
    const titelDomElement = document.createElement("span");
    titelDomElement.className = "teilaufgaben-ausgegliedert-titel";
    titelDomElement.setAttribute("aria-hidden", "true");
    titelDomElement.textContent = titel;
    statusDomElement.append(verweisDomElement, " ", titelDomElement);
    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "teilaufgaben-entfernt-aktionen";
    aktionenDomElement.append(baueTextknopf(HINWEIS_SCHLIESSEN, WORTLAUT.hinweisSchliessen, schliesseHinweis));
    gruppeDomElement.append(statusDomElement, aktionenDomElement);
    platzDomElement.append(gruppeDomElement);
    if (hinweis.meldung !== "") {
      platzDomElement.append(baueHinweismeldung(hinweis));
    }
  }

  // ---------- Sendereihe ----------

  async function arbeiteAb() {
    const auftrag = zustand;
    if (auftrag.laeuft || auftrag.angehalten) {
      return;
    }

    auftrag.laeuft = true;
    const lauf = auftrag.lauf;
    while (auftrag.reihe.length > 0) {
      const aktion = auftrag.reihe[0];
      if (istVerworfen(auftrag, aktion)) {
        auftrag.reihe.shift();
        continue;
      }

      zeichne(null);
      auftrag.imFlug = aktion;
      const antwort = await sende(auftrag, aktion, lauf);
      if (zustand !== auftrag || auftrag.lauf !== lauf) {
        return;
      }

      auftrag.imFlug = null;
      const unbestaetigt = antwort.status === 0 || antwort.status >= 500 || antwort.status === 408;
      if (unbestaetigt) {
        haltAn(auftrag, aktion);
        return;
      }

      const stelle = auftrag.reihe.indexOf(aktion);
      if (stelle >= 0) {
        auftrag.reihe.splice(stelle, 1);
      }

      await verarbeite(auftrag, aktion, antwort);
      if (zustand !== auftrag || auftrag.lauf !== lauf) {
        return;
      }

      if (auftrag.angehalten) {
        return;
      }
    }

    auftrag.laeuft = false;
    zeichne(null);
    // Nach bestätigten Zügen gilt die Reihenfolge des Servers, nicht die Vorschau: ein Nachlesen am Ende der Sendereihe.
    if (auftrag.zugBestaetigt) {
      auftrag.zugBestaetigt = false;
      liesNach();
    }
  }

  // Ein Ordnen-Zug trägt nur den gewählten sichtbaren Nachbarn (Kennung, davor/dahinter). Sein Vorgänger (`nach`) wird erst hier, am Kopf der Sendereihe,
  // aus der zuletzt bestätigten vollen Liste des Servers bestimmt: weder die Vorschau noch ein früherer Stand gehen in den PATCH ein.
  async function sende(auftrag, aktion, lauf) {
    const optionen = { headers: { Accept: "application/json", "Content-Type": "application/json" } };
    if (aktion.art === "anlegen") {
      optionen.method = "POST";
      optionen.body = JSON.stringify({ id: aktion.id, text: aktion.text });
      return seite.frage(weg(auftrag.kennung), optionen, 15000);
    }

    if (aktion.art === "entfernen") {
      // Kennungen aus dem Modell der Zeilen, Stände beim Senden (nach den Antworten der Aktionen davor): eine Kennung ist ein DELETE ohne Körper, mehrere
      // sind die Liste am Mengenweg (ADR-0055 Entscheidung 2).
      if (aktion.liste.length === 1) {
        const mitglied = aktion.liste[0];
        return seite.frage(weg(auftrag.kennung, mitglied.id) + "?version=" + mitglied.zeile.version, { method: "DELETE", headers: { Accept: "application/json" } }, 15000);
      }

      optionen.method = "POST";
      optionen.body = JSON.stringify({ teilaufgaben: aktion.liste.map(mitglied => ({ id: mitglied.id, version: mitglied.zeile.version })) });
      return seite.frage(weg(auftrag.kennung, "entfernen"), optionen, 15000);
    }

    if (aktion.art === "ausgliedern") {
      // Der Körper trägt nur das Board aus der Adresse und den Stand der Zeile beim Senden (nach den Antworten der Aktionen davor), nie Text oder Spalte.
      const zeile = auftrag.zeilen.find(eintrag => eintrag.id === aktion.id);
      if (zeile === undefined) {
        return { status: 404, inhalt: { fehler: "teilaufgabe.nicht-gefunden" } };
      }

      optionen.method = "POST";
      optionen.body = JSON.stringify({ board: aktion.board, version: zeile.version });
      return seite.frage(weg(auftrag.kennung, aktion.id) + "/ausgliedern", optionen, 15000);
    }

    if (aktion.art === "wiederherstellen") {
      optionen.method = "POST";
      optionen.body = JSON.stringify({ teilaufgaben: aktion.ids });
      return seite.frage(weg(auftrag.kennung, "wiederherstellen"), optionen, 15000);
    }

    optionen.method = "PATCH";
    const koerper = {};
    if (aktion.art === "verschieben") {
      const stand = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, 15000);
      if (zustand !== auftrag || auftrag.lauf !== lauf || stand.status !== 200) {
        return stand;
      }

      if (!Array.isArray(stand.inhalt?.teilaufgaben)) {
        return { status: 502, inhalt: null };
      }

      const nach = bestimmeVorgaenger(liesZeilen(stand.inhalt), aktion);
      if (nach === undefined) {
        return { status: 200, inhalt: null, zielWeg: true };
      }

      koerper.nach = nach;
    }

    if (aktion.art === "haken") {
      koerper.erledigt = aktion.erledigt;
    } else if (aktion.art === "text") {
      koerper.text = aktion.text;
      koerper.version = aktion.version;
    }

    optionen.body = JSON.stringify(koerper);
    return seite.frage(weg(auftrag.kennung, aktion.id), optionen, 15000);
  }

  // Der Vorgänger, hinter den der Server die Zeile setzen muss, damit sie unmittelbar vor/hinter dem gewählten Nachbarn steht; `undefined`, wenn der Nachbar fehlt.
  function bestimmeVorgaenger(zeilen, zug) {
    const ohne = zeilen.filter(eintrag => eintrag.id !== zug.id);
    const nachbar = ohne.findIndex(eintrag => eintrag.id === zug.anker.id);
    if (nachbar === -1) {
      return undefined;
    }

    const stelle = zug.anker.davor ? nachbar : nachbar + 1;
    return stelle > 0 ? ohne[stelle - 1].id : null;
  }

  // Eine Textaktion gehört zu ihrem Entwurf: wurde er verworfen (oder ein neuer für dieselbe Zeile geöffnet), geht sie nie hinaus.
  function istVerworfen(auftrag, aktion) {
    return aktion.art === "text" && aktion.entwurf !== auftrag.entwurf;
  }

  function haltAn(auftrag, aktion) {
    auftrag.laeuft = false;
    auftrag.angehalten = true;
    auftrag.angehaltenAktion = aktion;
    if (aktion.art === "wiederherstellen") {
      const hinweis = sichtbarerHinweis(auftrag, aktion);
      hinweis.meldung = WORTLAUT.wiederherstellenUnbestaetigt;
      hinweis.angehalten = true;
      zeichne(fokusAnbieten({ art: "element", kennung: RUECKGAENGIG }));
      return;
    }

    if (aktion.art === "ausgliedern") {
      // Die Zeile bleibt mit Meldung und „Erneut versuchen“ stehen; die Wiederholung sendet dasselbe Ausgliedern und lässt offen, ob das erste angekommen ist.
      const zeile = auftrag.zeilen.find(eintrag => eintrag.id === aktion.id);
      if (zeile !== undefined) {
        zeile.meldung = WORTLAUT.ausgliedernUnbestaetigt;
        zeile.angehaltenHier = true;
      }

      zeichne(fokusAnbieten({ art: "zeile-oder-stift", id: aktion.id }));
      return;
    }

    if (aktion.art === "entfernen" && aktion.sammeln) {
      // Alle Zeilen der Menge stehen unverändert da; die eine Meldung und „Erneut versuchen“ stehen am Sammelknopf, die Wiederholung sendet dieselbe Menge.
      setzeZurueck(auftrag, aktion);
      zeichne(fokusAnbieten({ art: "element", kennung: SAMMELN }));
      return;
    }

    if (aktion.art === "entfernen") {
      // Die Zeile steht mit Meldung und „Erneut versuchen“ wieder da; die Wiederholung nimmt sie wieder heraus.
      const mitglied = aktion.liste[0];
      setzeZurueck(auftrag, aktion);
      mitglied.zeile.meldung = WORTLAUT.entfernenUnbestaetigt;
      mitglied.zeile.angehaltenHier = true;
      zeichne(fokusAnbieten({ art: "zeile-oder-stift", id: mitglied.id }));
      return;
    }

    // Wurde die Zeile inzwischen entfernt (ihr Entfernen steht hinter dieser Aktion in der Reihe), steht sie mit Meldung und „Erneut versuchen“ wieder da:
    // nur an ihr ist die Wiederholung erreichbar; die Wiederholung bestätigt zuerst diese Aktion und nimmt die Zeile dann wieder heraus.
    const entfernen = findeMitglied(auftrag, aktion.id);
    if (entfernen !== undefined) {
      setzeMitgliedZurueck(auftrag, entfernen);
    }

    const zeile = auftrag.zeilen.find(eintrag => eintrag.id === aktion.id);
    if (zeile !== undefined) {
      zeile.meldung = WORTLAUT.unbestaetigt;
      zeile.angehaltenHier = true;
    }

    zeichne(entfernen === undefined ? null : fokusAnbieten({ art: "zeile-oder-stift", id: aktion.id }));
  }

  function loescheHaltmarken() {
    zustand.angehalten = false;
    zustand.angehaltenAktion = null;
    zustand.zeilen.forEach(function (zeile) {
      delete zeile.meldung;
      delete zeile.angehaltenHier;
    });
    if (zustand.hinweis !== null && zustand.hinweis.angehalten) {
      zustand.hinweis.meldung = "";
      zustand.hinweis.angehalten = false;
    }
  }

  function versucheErneut() {
    const erste = zustand.reihe.length > 0 ? zustand.reihe[0] : null;
    loescheHaltmarken();
    let fokusziel = { art: "zeile-oder-stift", id: erste === null ? null : erste.id };
    if (erste !== null && erste.art === "entfernen") {
      erste.wiederholt = true;
      erste.liste.forEach(mitglied => nimmZeileOhneEntwurfHeraus(mitglied.zeile));
      fokusziel = { art: "eingabe" };
    } else if (erste !== null && erste.art === "wiederherstellen") {
      fokusziel = { art: "element", kennung: RUECKGAENGIG };
    } else if (erste !== null && erste.art === "ausgliedern") {
      erste.wiederholt = true;
      fokusziel = { art: "zeile", id: erste.id };
    }

    // Jede Zeile, deren Entfernen noch in der Reihe wartet, ist wieder aus der Liste (haltAn hatte sie für die Wiederholung zurückgestellt).
    const entfernend = zustand.reihe.filter(aktion => aktion.art === "entfernen");
    entfernend.forEach(aktion => aktion.liste.forEach(mitglied => nimmZeileOhneEntwurfHeraus(mitglied.zeile)));
    if (entfernend.some(aktion => betrifft(aktion, fokusziel.id))) {
      fokusziel = { art: "eingabe" };
    }

    zeichne(fokusziel);
    arbeiteAb();
  }

  // Fiel die angehaltene Aktion weg (Entwurf verworfen), hält die Reihe an der nächsten wartenden an; ohne Rest ist nichts mehr unbestätigt.
  function ordneHaltNeu() {
    if (!zustand.angehalten || zustand.reihe.includes(zustand.angehaltenAktion)) {
      return;
    }

    loescheHaltmarken();
    if (zustand.reihe.length > 0) {
      haltAn(zustand, zustand.reihe[0]);
    }
  }

  async function verarbeite(auftrag, aktion, antwort) {
    if (aktion.art === "entfernen") {
      verarbeiteEntfernen(auftrag, aktion, antwort);
      return;
    }

    if (aktion.art === "wiederherstellen") {
      await verarbeiteWiederherstellen(auftrag, aktion, antwort);
      return;
    }

    if (aktion.art === "ausgliedern") {
      verarbeiteAusgliedern(auftrag, aktion, antwort);
      return;
    }

    const zeile = findeZeile(auftrag, aktion.id);
    if (antwort.zielWeg) {
      if (zeile !== undefined) {
        zeile.meldung = WORTLAUT.zielWeg;
      }

      liesNach();
      zeichne(null);
      return;
    }

    if ((antwort.status === 200 || antwort.status === 201) && aktion.art === "verschieben") {
      auftrag.zugBestaetigt = true;
    }

    if (antwort.status === 200 || antwort.status === 201) {
      uebernimmAntwort(auftrag, aktion, zeile, antwort.inhalt);
      return;
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    if (antwort.status === 409 && aktion.art === "text") {
      await loeseTextkonflikt(auftrag, aktion);
      return;
    }

    if (antwort.status === 409 && aktion.art === "anlegen") {
      await klaereVergebeneKennung(auftrag, aktion);
      return;
    }

    weiseAb(auftrag, aktion, zeile, antwort);
  }

  // Die Antwort bringt den Stand des Servers mit, nicht nur die Version. Weicht ihr Erledigt-Status von dem ab, den diese Aktion hinterlässt (ein Haken setzt
  // seinen Wert, alles andere lässt ihn unberührt), hat eine zweite Sitzung die Zeile inzwischen geändert: die Version wird dann nicht übernommen, denn sie
  // würde dem Entfernen einen Stand tragen, den der Browser der Zeile gar nicht kennt. Die Zeile behält ihre alte Version (der Server weist mit 409 ab), und
  // das Nachlesen holt den Stand des Servers, sobald keine Aktion mehr an der Zeile wartet.
  // Dasselbe gilt für den Text: Nur die Aktion „text“ und die Anlage (die Zeile kennt den Server-Text erst aus dieser Antwort) bringen einen anderen Text mit; ein
  // fremd geänderter Text hinter einem Haken oder Zug ist ein Stand, den der Browser nie gesehen hat und den er nicht ausgliedern oder entfernen darf.
  function aenderteFremd(aktion, zeile, inhalt) {
    if (aktion.art === "text") {
      return false;
    }

    const erwartet = aktion.art === "haken" ? aktion.erledigt : zeile.erledigt;
    if (inhalt.erledigt !== erwartet) {
      return true;
    }

    return aktion.art !== "anlegen" && inhalt.text !== zeile.text;
  }

  function uebernimmAntwort(auftrag, aktion, zeile, inhalt) {
    if (zeile === undefined || !istZeile(inhalt)) {
      return;
    }

    const fremd = aenderteFremd(aktion, zeile, inhalt);
    kanbanE.aufgabenfenster.meldeEigenenStand();
    zeile.ausstehend = false;
    if (fremd) {
      liesNach();
      return;
    }

    auftrag.bestaetigt += 1;
    zeile.version = inhalt.version;
    if (aktion.art === "text") {
      zeile.text = inhalt.text;
      zeile.erledigt = inhalt.erledigt;
      if (aktion.entwurf === auftrag.entwurf) {
        beendeEntwurf(zeile.id);
      }

      return;
    }

    if (aktion.art === "anlegen") {
      zeile.text = inhalt.text;
    }
  }

  function beendeEntwurf(id) {
    if (zustand.entwurf !== null && zustand.entwurf.id === id) {
      zustand.entwurf = null;
      zustand.geaendertHinweis = false;
      zustand.zeilen = zustand.zeilen.filter(zeile => !(zeile.id === id && zeile.fremdEntfernt));
      zeichne({ art: "stift", id: id });
    }
  }

  // 400, 403 und 404 nehmen nur diese Aktion aus der Reihe und melden an ihrer Zeile; abhängige Aktionen einer verworfenen Anlage entfallen.
  function weiseAb(auftrag, aktion, zeile, antwort) {
    const code = antwort.inhalt && antwort.inhalt.fehler;
    const meldung = abweisungswortlaut(antwort.status, code);
    const mitEntwurf = aktion.art === "text" && aktion.entwurf === auftrag.entwurf;
    if (aktion.art === "anlegen") {
      verwirfAnlage(auftrag, aktion, meldung);
    } else if (mitEntwurf) {
      auftrag.entwurf.sendet = false;
      auftrag.entwurf.meldung = meldung + WORTLAUT.entwurfBleibt2;
      if (antwort.status === 400) {
        auftrag.entwurf.meldung = WORTLAUT.abgewiesen;
      }
    } else if (zeile !== undefined) {
      stelleAbgewiesenenHakenZurueck(auftrag, aktion, zeile);
      zeile.meldung = meldung;
      liesNach();
    }

    if (antwort.status === 403) {
      auftrag.darfBearbeiten = false;
    }

    if (antwort.status === 404 && code === "aufgabe.nicht-gefunden") {
      kanbanE.aufgabenfenster.liesNachNichtGefunden();
    }

    zeichne(null);
  }

  function stelleAbgewiesenenHakenZurueck(auftrag, aktion, zeile) {
    if (aktion.art !== "haken") {
      return;
    }

    const folgehaken = auftrag.reihe.find(eintrag => eintrag.art === "haken" && eintrag.id === zeile.id);
    if (folgehaken) {
      folgehaken.bisherErledigt = aktion.bisherErledigt;
    } else {
      zeile.erledigt = aktion.bisherErledigt;
    }
  }

  // Die abgewiesene Anlage bleibt mit Text und Meldung an ihrer Zeile; was an ihr hing (Haken, Text) oder hinter sie verschoben wurde, entfällt
  // (Code-Review #104 B5), die betroffene Zeile meldet das Entfallene.
  function verwirfAnlage(auftrag, aktion, meldung) {
    auftrag.zeilen = auftrag.zeilen.filter(eintrag => eintrag.id !== aktion.id);
    const warSchonEntfernt = auftrag.reihe.some(eintrag => eintrag.art === "entfernen" && betrifft(eintrag, aktion.id));
    const abhaengige = auftrag.reihe.filter(eintrag => (eintrag.art !== "entfernen" || !eintrag.sammeln ? betrifft(eintrag, aktion.id) : false)
      || (eintrag.art === "verschieben" && eintrag.anker.id === aktion.id));
    auftrag.reihe = auftrag.reihe.filter(eintrag => !abhaengige.includes(eintrag));
    // Eine Sammelaktion verliert nur diese Zeile; bleibt nichts, entfällt sie.
    auftrag.reihe.filter(eintrag => eintrag.art === "entfernen" && eintrag.sammeln).forEach(function (eintrag) {
      eintrag.liste = eintrag.liste.filter(mitglied => mitglied.id !== aktion.id);
    });
    auftrag.reihe = auftrag.reihe.filter(eintrag => eintrag.art !== "entfernen" || eintrag.liste.length > 0);
    const bewegungen = abhaengige.filter(eintrag => eintrag.art === "verschieben" && eintrag.id !== aktion.id);
    bewegungen.forEach(function (bewegung) {
      const betroffene = auftrag.zeilen.find(eintrag => eintrag.id === bewegung.id);
      if (betroffene !== undefined) {
        betroffene.meldung = WORTLAUT.verschiebenEntfaellt;
      }
    });
    if (!warSchonEntfernt) {
      auftrag.abgewiesene.push({ id: aktion.id, text: aktion.text, meldung: meldung });
    }

    if (bewegungen.length > 0) {
      liesNach();
    }
  }

  function abweisungswortlaut(status, code) {
    if (status === 403) {
      return WORTLAUT.ohneRecht;
    }

    if (status === 404 && code === "teilaufgabe.nicht-gefunden") {
      return WORTLAUT.teilaufgabeWeg;
    }

    if (status === 404) {
      return WORTLAUT.aufgabeWeg;
    }

    if (code === "teilaufgabe.ungueltig") {
      return WORTLAUT.abgewiesen;
    }

    if (code === "teilaufgabe.zu-viele") {
      return WORTLAUT.grenze;
    }

    return WORTLAUT.anfrageUngueltig;
  }

  // Eine Wiederholung mit derselben Kennung, die als vergeben gilt, ist bestätigt, wenn die Kennung an dieser Aufgabe steht (E10).
  async function klaereVergebeneKennung(auftrag, aktion) {
    const stand = await ladeStand();
    if (zustand !== auftrag) {
      return;
    }

    if (stand === null) {
      auftrag.reihe.unshift(aktion);
      haltAn(auftrag, aktion);
      return;
    }

    const serverZeile = stand.find(eintrag => eintrag.id === aktion.id);
    if (serverZeile !== undefined) {
      uebernimmAntwort(auftrag, aktion, auftrag.zeilen.find(eintrag => eintrag.id === aktion.id), serverZeile);
      return;
    }

    weiseAb(auftrag, aktion, auftrag.zeilen.find(eintrag => eintrag.id === aktion.id), { status: 409, inhalt: {} });
  }

  async function ladeStand() {
    const auftrag = zustand;
    const antwort = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, 15000);
    if (zustand !== auftrag || antwort.status !== 200 || !Array.isArray(antwort.inhalt.teilaufgaben)) {
      return null;
    }

    return liesZeilen(antwort.inhalt);
  }

  // ---------- Text bearbeiten ----------

  function oeffneEditor(alteZeile) {
    if (zustand === null || !zustand.darfBearbeiten) {
      return;
    }

    const zeile = aktuell(alteZeile);
    if (zeile.fremdEntfernt || istInEntfernung(zeile.id)) {
      return;
    }

    const hatSchonEinenEntwurf = zustand.entwurf !== null;
    if (hatSchonEinenEntwurf) {
      zeichne({ art: "entwurf" });
      return;
    }

    zustand.entwurf = { id: zeile.id, original: zeile.text, text: zeile.text, version: zeile.version, sendet: false, meldung: "", konflikt: null };
    zeichne({ art: "entwurf" });
  }

  function baueEditor(zeile) {
    const entwurf = zustand.entwurf;
    const editorDomElement = document.createElement("div");
    editorDomElement.className = "teilaufgaben-editor";
    editorDomElement.dataset.teilaufgabe = zeile.id;
    const buchstabe = String.fromCharCode(65 + (zustand.zeilen.indexOf(zeile) % 26));
    const labelDomElement = document.createElement("label");
    labelDomElement.htmlFor = idDe(zeile, "entwurf");
    labelDomElement.textContent = "Teilaufgabe " + buchstabe + " (Markdown)";
    const feldDomElement = document.createElement("input");
    feldDomElement.type = "text";
    feldDomElement.id = idDe(zeile, "entwurf");
    feldDomElement.autocomplete = "off";
    feldDomElement.value = entwurf.text;
    const nurVerwerfen = !zustand.darfBearbeiten || zeile.fremdEntfernt === true || istInEntfernung(zeile.id);
    feldDomElement.readOnly = entwurf.sendet || entwurf.konflikt !== null || nurVerwerfen;
    feldDomElement.setAttribute("aria-describedby", idDe(zeile, "editorhilfe") + " " + idDe(zeile, "editormeldung"));
    feldDomElement.addEventListener("input", function () {
      entwurf.text = feldDomElement.value;
    });
    feldDomElement.addEventListener("keydown", function (ereignis) {
      if (ereignis.key === "Enter" && !ereignis.isComposing && entwurf.konflikt === null) {
        ereignis.preventDefault();
        speichereEntwurf();
      }
    });
    const hilfeDomElement = document.createElement("p");
    hilfeDomElement.className = "teilaufgaben-leise";
    hilfeDomElement.id = idDe(zeile, "editorhilfe");
    hilfeDomElement.textContent = WORTLAUT.editorHilfe;
    const meldungDomElement = document.createElement("p");
    meldungDomElement.className = "teilaufgaben-fehler";
    meldungDomElement.id = idDe(zeile, "editormeldung");
    const meldung = zeile.fremdEntfernt ? WORTLAUT.schonEntfernt : entwurf.meldung;
    meldungDomElement.textContent = meldung;
    meldungDomElement.hidden = meldung === "";
    if (meldung !== "") {
      meldungDomElement.setAttribute("role", "alert");
      feldDomElement.setAttribute("aria-invalid", "true");
    }

    editorDomElement.append(labelDomElement, feldDomElement, hilfeDomElement, meldungDomElement);
    if (nurVerwerfen) {
      const verwerfenAllein = document.createElement("div");
      verwerfenAllein.className = "teilaufgaben-editoraktionen";
      verwerfenAllein.append(baueTextknopf(idDe(zeile, "verwerfen"), WORTLAUT.verwerfen, () => verwirfEntwurf()));
      editorDomElement.append(verwerfenAllein);
      return editorDomElement;
    }

    if (entwurf.sendet) {
      editorDomElement.append(baueSendehinweis());
    }

    if (entwurf.konflikt !== null) {
      editorDomElement.append(baueKonflikt(zeile, entwurf));
      return editorDomElement;
    }

    const aktionenDomElement = document.createElement("div");
    aktionenDomElement.className = "teilaufgaben-editoraktionen";
    const verwerfenDomElement = baueTextknopf(idDe(zeile, "verwerfen"), WORTLAUT.verwerfen, () => verwirfEntwurf());
    const speichernDomElement = baueTextknopf(idDe(zeile, "speichern"), WORTLAUT.speichern, () => speichereEntwurf());
    if (entwurf.sendet) {
      speichernDomElement.setAttribute("aria-disabled", "true");
    }

    aktionenDomElement.append(verwerfenDomElement, speichernDomElement);
    editorDomElement.append(aktionenDomElement);
    return editorDomElement;
  }

  function baueSendehinweis() {
    const sendetDomElement = document.createElement("p");
    sendetDomElement.className = "teilaufgaben-leise";
    sendetDomElement.setAttribute("role", "status");
    sendetDomElement.textContent = WORTLAUT.textSendet + " " + WORTLAUT.entwurfBleibt;
    return sendetDomElement;
  }

  function baueTextknopf(id, text, beiKlick) {
    const knopfDomElement = document.createElement("button");
    knopfDomElement.type = "button";
    knopfDomElement.className = "aufgabe-knopf";
    knopfDomElement.id = id;
    knopfDomElement.textContent = text;
    knopfDomElement.addEventListener("click", function () {
      if (knopfDomElement.getAttribute("aria-disabled") === "true") {
        return;
      }

      beiKlick();
    });
    return knopfDomElement;
  }

  function speichereEntwurf() {
    const entwurf = zustand.entwurf;
    const zeile = entwurf === null ? undefined : zustand.zeilen.find(eintrag => eintrag.id === entwurf.id);
    // Die Schreibsperre des Feldes (baueEditor) gilt für jeden Speicherweg: Enter, Speichern-Knopf und alles, was künftig hierher führt.
    if (entwurf === null || entwurf.sendet || entwurf.konflikt !== null || !zustand.darfBearbeiten || zeile === undefined || zeile.fremdEntfernt || istInEntfernung(zeile.id)) {
      return;
    }

    const text = pruefeText(entwurf.text);
    if (text === null) {
      entwurf.meldung = WORTLAUT.abgewiesen;
      zeichne({ art: "entwurf" });
      return;
    }

    if (text === zeile.text) {
      beendeEntwurf(entwurf.id);
      return;
    }

    entwurf.meldung = "";
    entwurf.sendet = true;
    zustand.reihe.push({ art: "text", id: zeile.id, text: text, version: entwurf.version, entwurf: entwurf });
    zeichne(null);
    arbeiteAb();
  }

  // Verworfen wird alles, was zu diesem Entwurf noch nicht hinausging; nur ein tatsächlich laufender Aufruf lässt sich nicht zurückholen.
  function verwirfEntwurf() {
    const entwurf = zustand.entwurf;
    if (entwurf === null) {
      return;
    }

    zustand.reihe = zustand.reihe.filter(aktion => !(aktion.art === "text" && aktion.entwurf === entwurf && aktion !== zustand.imFlug));
    ordneHaltNeu();
    beendeEntwurf(entwurf.id);
  }

  // 409: nachlesen; hat sich der Text dieser Teilaufgabe seit Beginn des Entwurfs nicht geändert, sendet das Fenster ohne Rückfrage erneut,
  // sonst bleibt der Entwurf mit der Konfliktwahl (Konflikt-Linie wie D0011 „Felder“, R00045).
  async function loeseTextkonflikt(auftrag, aktion) {
    const stand = await ladeStand();
    if (zustand !== auftrag || istVerworfen(auftrag, aktion)) {
      return;
    }

    if (stand === null) {
      auftrag.reihe.unshift(aktion);
      haltAn(auftrag, aktion);
      return;
    }

    const serverZeile = stand.find(eintrag => eintrag.id === aktion.id);
    const zeile = auftrag.zeilen.find(eintrag => eintrag.id === aktion.id);
    if (serverZeile === undefined || zeile === undefined) {
      weiseAb(auftrag, aktion, zeile, { status: 404, inhalt: { fehler: "teilaufgabe.nicht-gefunden" } });
      return;
    }

    zeile.version = serverZeile.version;
    zeile.erledigt = serverZeile.erledigt;
    const istTextUnveraendert = serverZeile.text === auftrag.entwurf.original;
    if (istTextUnveraendert) {
      auftrag.reihe.unshift({ art: "text", id: aktion.id, text: aktion.text, version: serverZeile.version, entwurf: aktion.entwurf });
      return;
    }

    zeile.aktuellerText = serverZeile.text;
    auftrag.entwurf.sendet = false;
    auftrag.entwurf.konflikt = { aktuell: serverZeile.text, version: serverZeile.version };
    zeichne({ art: "konflikt" });
  }

  function baueKonflikt(zeile, entwurf) {
    const konfliktDomElement = document.createElement("div");
    konfliktDomElement.className = "teilaufgaben-konflikt";
    konfliktDomElement.setAttribute("role", "group");
    konfliktDomElement.setAttribute("aria-labelledby", idDe(zeile, "konfliktmeldung"));
    const meldungDomElement = document.createElement("p");
    meldungDomElement.id = idDe(zeile, "konfliktmeldung");
    meldungDomElement.tabIndex = -1;
    meldungDomElement.setAttribute("role", "alert");
    meldungDomElement.textContent = WORTLAUT.konflikt;
    const aktuellDomElement = document.createElement("p");
    aktuellDomElement.className = "teilaufgaben-aktuell";
    aktuellDomElement.textContent = WORTLAUT.aktuell + entwurf.konflikt.aktuell;
    const entwurfDomElement = document.createElement("p");
    entwurfDomElement.className = "teilaufgaben-leise";
    entwurfDomElement.textContent = WORTLAUT.deinEntwurf + ": " + entwurf.text;
    const waehleDomElement = document.createElement("p");
    waehleDomElement.textContent = WORTLAUT.waehle;
    const neuLadenDomElement = baueTextknopf(idDe(zeile, "neuladen"), WORTLAUT.neuLaden, () => ladeNeu(zeile, entwurf));
    const meineDomElement = baueTextknopf(idDe(zeile, "meinefassung"), WORTLAUT.meineFassung, () => speichereMeineFassung(zeile, entwurf));
    konfliktDomElement.append(meldungDomElement, aktuellDomElement, entwurfDomElement, waehleDomElement, neuLadenDomElement, meineDomElement);
    return konfliktDomElement;
  }

  function ladeNeu(zeile, entwurf) {
    zeile.text = entwurf.konflikt.aktuell;
    zeile.version = entwurf.konflikt.version;
    beendeEntwurf(zeile.id);
  }

  function speichereMeineFassung(zeile, entwurf) {
    const version = entwurf.konflikt.version;
    entwurf.konflikt = null;
    entwurf.sendet = true;
    zeile.version = version;
    zustand.reihe.push({ art: "text", id: zeile.id, text: pruefeText(entwurf.text), version: version, entwurf: entwurf });
    zeichne({ art: "entwurf" });
    arbeiteAb();
  }

  // ---------- Ordnen ----------

  function beiGriffTaste(ereignis, alteZeile) {
    const richtung = { ArrowUp: -1, ArrowDown: 1 }[ereignis.key];
    if (richtung !== undefined && !ereignis.altKey && !ereignis.ctrlKey && !ereignis.metaKey && zustand.ordnenId === alteZeile.id) {
      const knoepfe = zustand.platz.querySelectorAll('li[data-teilaufgabe="' + alteZeile.id + '"] .teilaufgaben-ordnen button');
      if (knoepfe.length > 0) {
        ereignis.preventDefault();
        knoepfe[richtung > 0 ? 0 : knoepfe.length - 1].focus();
      }

      return;
    }

    if (!ereignis.altKey || richtung === undefined) {
      return;
    }

    ereignis.preventDefault();
    verschiebeInRichtung(alteZeile, richtung, "griff");
  }

  function verschiebeInRichtung(alteZeile, richtung, fokusart) {
    const zeile = aktuell(alteZeile);
    const sichtbare = sichtbareZeilen().filter(eintrag => !eintrag.fremdEntfernt);
    const von = sichtbare.indexOf(zeile);
    const nachbar = sichtbare[von + richtung];
    if (von === -1 || nachbar === undefined) {
      return;
    }

    verschiebeNeben(zeile, nachbar.id, richtung < 0, { art: fokusart, id: zeile.id });
  }

  function verschiebeNeben(zeile, nachbarId, davor, fokus) {
    const ohne = zustand.zeilen.filter(eintrag => eintrag !== zeile);
    const nachbar = ohne.findIndex(eintrag => eintrag.id === nachbarId && !wirdAusgeblendet(eintrag));
    if (nachbar === -1) {
      zeichne(fokus);
      return;
    }

    let nach = nachbar;
    if (!davor) {
      nach += 1;
    }

    if (nach === zustand.zeilen.indexOf(zeile)) {
      zeichne(fokus);
      return;
    }

    ohne.splice(nach, 0, zeile);
    zustand.zeilen = ohne;
    zustand.reihe.push({ art: "verschieben", id: zeile.id, anker: { id: nachbarId, davor: davor } });
    const sichtbare = sichtbareZeilen();
    const stelle = sichtbare.indexOf(zeile) + 1;
    sageTeilaufgabenaktionAn(zeile, " an Stelle " + stelle + " von " + sichtbare.length);
    zeichne(fokus);
    arbeiteAb();
  }

  function beginneZiehen(ereignis, zeile, zeileDomElement) {
    if (ereignis.button !== 0 || zustand.ziehen !== null) {
      return;
    }

    const griffDomElement = ereignis.currentTarget;
    const start = { x: ereignis.clientX, y: ereignis.clientY };
    zustand.ziehen = { id: zeile.id, aktiv: false, ziel: null };
    griffDomElement.setPointerCapture(ereignis.pointerId);
    const bewege = function (bewegung) {
      if (zustand === null || zustand.ziehen === null) {
        return;
      }

      const istZug = Math.abs(bewegung.clientY - start.y) > 4 || Math.abs(bewegung.clientX - start.x) > 4;
      if (!istZug && !zustand.ziehen.aktiv) {
        return;
      }

      zustand.ziehen.aktiv = true;
      zeileDomElement.classList.add("ist-gegriffen");
      const standDomElement = zeileDomElement.querySelector(".teilaufgaben-stand");
      if (standDomElement !== null) {
        standDomElement.textContent = WORTLAUT.gegriffen;
      }

      zeigeZiel(bewegung.clientY, zeile);
    };
    const beende = function (ende) {
      griffDomElement.removeEventListener("pointermove", bewege);
      griffDomElement.removeEventListener("pointerup", beende);
      griffDomElement.removeEventListener("pointercancel", abbrechen);
      schliesseZiehen(zeile, ende.type === "pointerup");
    };
    const abbrechen = function () {
      griffDomElement.removeEventListener("pointermove", bewege);
      griffDomElement.removeEventListener("pointerup", beende);
      griffDomElement.removeEventListener("pointercancel", abbrechen);
      schliesseZiehen(zeile, false);
    };
    griffDomElement.addEventListener("pointermove", bewege);
    griffDomElement.addEventListener("pointerup", beende);
    griffDomElement.addEventListener("pointercancel", abbrechen);
  }

  // Obere Hälfte einer Zeile heißt davor, untere dahinter; eine Einfügemarke zeigt die Zielstelle.
  function zeigeZiel(y, gezogene) {
    zustand.platz.querySelectorAll(".ziel-davor, .ziel-dahinter").forEach(el => el.classList.remove("ziel-davor", "ziel-dahinter"));
    zustand.ziehen.ziel = null;
    const zeilenDomElemente = zustand.platz.querySelectorAll(".teilaufgaben-zeile:not(.ist-abgewiesen)");
    for (const zeileDomElement of zeilenDomElemente) {
      const rechteck = zeileDomElement.getBoundingClientRect();
      const liegtDrin = y >= rechteck.top && y <= rechteck.bottom;
      if (!liegtDrin || zeileDomElement.dataset.teilaufgabe === gezogene.id) {
        continue;
      }

      const davor = y < rechteck.top + rechteck.height / 2;
      zeileDomElement.classList.add(davor ? "ziel-davor" : "ziel-dahinter");
      zustand.ziehen.ziel = { id: zeileDomElement.dataset.teilaufgabe, davor: davor };
      return;
    }
  }

  function schliesseZiehen(alteZeile, istAbgelegt) {
    const zeile = aktuell(alteZeile);
    const ziehen = zustand.ziehen;
    zustand.ziehen = null;
    const ziel = ziehen === null ? null : ziehen.ziel;
    if (ziehen !== null && !ziehen.aktiv) {
      uebernimmStandNachDemZiehen();
      return;
    }

    zustand.zogGerade = ziehen !== null && ziehen.aktiv;
    setTimeout(function () {
      if (zustand !== null) {
        zustand.zogGerade = false;
      }
    }, 0);
    if (istAbgelegt && ziehen !== null && ziehen.aktiv && ziel !== null) {
      verschiebeNeben(zeile, ziel.id, ziel.davor, { art: "griff", id: zeile.id });
      uebernimmStandNachDemZiehen();
      return;
    }

    uebernimmStandNachDemZiehen();
    zeichne({ art: "griff", id: zeile.id });
  }

  // Ein bestätigter Fremdstand, der während der Geste ankam, verschob das Zeigerziel nicht; nach pointerup/pointercancel gilt er.
  function uebernimmStandNachDemZiehen() {
    const stand = zustand.standNachDemZiehen;
    zustand.standNachDemZiehen = null;
    if (stand !== null) {
      beiNeuemStand(stand);
    }
  }

  // ---------- Zustand von außen ----------

  function beiNeuemStand(aufgabe) {
    if (zustand === null || kanbanE.aufgabenfenster.pruefeKennung(aufgabe.id) !== zustand.kennung) {
      return;
    }

    zustand.darfBearbeiten = zustand.darfBearbeiten && aufgabe.darfBearbeiten === true;
    zustand.boardSlugs = liesBoardSlugs(aufgabe);
    const serverRoh = liesZeilen(aufgabe);
    // Was wir entfernt haben (Aktion in der Reihe oder bestätigt), kommt aus einem noch älteren Stand nicht zurück; fehlt es in einem Stand, ist es vergessen.
    zustand.entfernteIds.forEach(function (id) {
      if (!serverRoh.some(eintrag => eintrag.id === id)) {
        zustand.entfernteIds.delete(id);
      }
    });
    const server = serverRoh.filter(eintrag => !istInEntfernung(eintrag.id) && !zustand.entfernteIds.has(eintrag.id));
    // Nur ein Stand, der die Teilaufgaben ändert, überholt eine laufende Lesung und merkt eine Folgelesung vor (eine reine Titeländerung nicht).
    const lage = lageVon(server);
    if (lage !== zustand.uebernommeneLage) {
      zustand.uebernommeneLage = lage;
      zustand.uebernommeneStaende += 1;
      if (zustand.liestNach) {
        zustand.liestNochmal = true;
      }
    }

    const hatReihe = zustand.reihe.length > 0;
    const istFremd = server.some(function (eintrag) {
      const lokal = zustand.zeilen.find(zeile => zeile.id === eintrag.id);
      if (lokal === undefined) {
        return true;
      }

      const hatAktion = zustand.reihe.some(aktion => betrifft(aktion, eintrag.id));
      return !hatAktion && !lokal.ausstehend && eintrag.version > lokal.version;
    });
    const hatZug = zustand.reihe.some(aktion => aktion.art === "verschieben");
    if (zustand.ziehen !== null) {
      zustand.standNachDemZiehen = aufgabe;
    }

    const behalteReihenfolge = hatZug || zustand.ziehen !== null || zustand.zeilen.some(zeile => istInEntfernung(zeile.id) || istInAusgliederung(zeile.id));
    const neu = server.map(function (eintrag) {
      const lokal = zustand.zeilen.find(zeile => zeile.id === eintrag.id);
      const hatAktion = zustand.reihe.some(aktion => betrifft(aktion, eintrag.id));
      if (lokal !== undefined && (hatAktion || eintrag.version < lokal.version)) {
        return lokal;
      }

      const zusammen = Object.assign({}, lokal, eintrag);
      delete zusammen.fremdEntfernt;
      return zusammen;
    });
    const ausstehende = zustand.zeilen.filter(zeile => (zeile.ausstehend || istInEntfernung(zeile.id) || istInAusgliederung(zeile.id))
      && !server.some(eintrag => eintrag.id === zeile.id));
    let reihenfolge = neu.concat(ausstehende);
    if (behalteReihenfolge) {
      const bekannte = zustand.zeilen.filter(zeile => reihenfolge.some(eintrag => eintrag.id === zeile.id)).map(zeile => reihenfolge.find(eintrag => eintrag.id === zeile.id));
      const neuHinzu = reihenfolge.filter(eintrag => !bekannte.includes(eintrag));
      reihenfolge = bekannte.concat(neuHinzu);
    }

    const fokus = merkeFokus();
    const alteZeilen = zustand.zeilen;
    reihenfolge = behalteEntwurfAnFremdEntfernterZeile(alteZeilen, reihenfolge);
    zustand.zeilen = reihenfolge;
    let fokusziel = null;
    if (fokus !== null && fokus.id && !reihenfolge.some(zeile => zeile.id === fokus.id)) {
      fokusziel = fokusNachFremdEntfernen(alteZeilen, fokus.id);
    }

    if (istFremd && zustand.entwurf !== null) {
      zustand.geaendertHinweis = true;
    }

    if (hatReihe && zustand.angehalten) {
      zustand.geaendertHinweis = zustand.geaendertHinweis && zustand.entwurf !== null;
    }

    zeichne(fokusziel);
  }

  // Ein Entwurf an einer Zeile, die ein anderer entfernt hat, bleibt mit seinem Text stehen (Meldung, nur „Verwerfen“); die Zeile zählt nicht mehr mit.
  function behalteEntwurfAnFremdEntfernterZeile(alteZeilen, reihenfolge) {
    const entwurf = zustand.entwurf;
    if (entwurf === null) {
      return reihenfolge;
    }

    const alt = alteZeilen.findIndex(zeile => zeile.id === entwurf.id);
    if (alt === -1 || reihenfolge.some(zeile => zeile.id === entwurf.id) || alteZeilen[alt].ausstehend || istInEntfernung(entwurf.id)) {
      return reihenfolge;
    }

    const zeile = alteZeilen[alt];
    zeile.fremdEntfernt = true;
    const danach = alteZeilen.slice(alt + 1).map(eintrag => reihenfolge.findIndex(neu => neu.id === eintrag.id)).find(stelle => stelle !== -1);
    const stelle = danach === undefined ? reihenfolge.length : danach;
    return reihenfolge.slice(0, stelle).concat([zeile], reihenfolge.slice(stelle));
  }

  // Fiel die fokussierte Zeile weg: die nächste, sonst die vorige, sonst das Feld „Neue Teilaufgabe“ (ohne Ansage; ausgeblendete Zeilen überspringt das Zeichnen).
  function fokusNachFremdEntfernen(alteZeilen, id) {
    const stelle = alteZeilen.findIndex(zeile => zeile.id === id);
    if (stelle === -1) {
      return { art: "eingabe" };
    }

    const kandidaten = alteZeilen.slice(stelle + 1).concat(alteZeilen.slice(0, stelle).reverse());
    const nachbar = kandidaten.find(zeile => zustand.zeilen.some(eintrag => eintrag.id === zeile.id) && !wirdAusgeblendet(zeile));
    if (nachbar === undefined) {
      return { art: "eingabe" };
    }

    return { art: "kaestchen-oder-zeile", id: nachbar.id, sichtbarMachen: true };
  }

  // Nachlesen nach dem Muster des Aufgabenfensters (R00084/#104): eine Lesung überschreibt nie einen Stand, der während ihres Wegs übernommen wurde
  // (Fremdmeldung des Fensters, jüngere Lesung) oder eine bestätigte Antwort überholt hat. Während sie läuft, merkt jede weitere Anforderung und jeder
  // Stand mit anderen Teilaufgaben nur vor; danach folgt höchstens eine weitere Lesung, nie eine je überholter Antwort.
  async function liesNach() {
    const auftrag = zustand;
    if (auftrag.liestNach) {
      auftrag.liestNochmal = true;
      return;
    }

    auftrag.liestNach = true;
    const bestaetigt = auftrag.bestaetigt;
    const uebernommen = auftrag.uebernommeneStaende;
    const antwort = await seite.frage("/api/aufgaben/" + auftrag.kennung, undefined, 15000);
    auftrag.liestNach = false;
    const warVorgemerkt = auftrag.liestNochmal;
    auftrag.liestNochmal = false;
    if (zustand !== auftrag || antwort.status !== 200) {
      return;
    }

    const istUeberholt = auftrag.bestaetigt !== bestaetigt || auftrag.uebernommeneStaende !== uebernommen;
    if (!istUeberholt) {
      beiNeuemStand(antwort.inhalt);
    }

    if (istUeberholt || warVorgemerkt) {
      liesNach();
    }
  }

  // ---------- Fokus ----------

  function fokusNachAusblenden(ziel, sichtbare) {
    // Fehlt der Sammelknopf (keine erledigte Zeile mehr, Recht entzogen), geht der Fokus an den Schalter, nie auf BODY.
    if (ziel?.kennung === SAMMELN && (!zustand.darfBearbeiten || sammelAnzahl() === 0)) {
      return { art: "element", kennung: AUSBLENDSCHALTER, sichtbarMachen: true };
    }

    if (ziel?.kennung === EINBLENDEN && zustand.zeilen.length === sichtbare.length) {
      return { art: "element", kennung: AUSBLENDSCHALTER };
    }

    if (!ziel?.id) {
      return ziel;
    }

    const stelle = zustand.zeilen.findIndex(zeile => zeile.id === ziel.id);
    if (stelle === -1 || sichtbare.includes(zustand.zeilen[stelle])) {
      return ziel;
    }

    const nachbarn = zustand.zeilen.slice(stelle + 1).concat(zustand.zeilen.slice(0, stelle).reverse());
    const nachbar = nachbarn.find(zeile => sichtbare.includes(zeile));
    if (nachbar) {
      return { art: "kaestchen-oder-zeile", id: nachbar.id, sichtbarMachen: true };
    }

    return { art: "element", kennung: AUSBLENDSCHALTER, sichtbarMachen: true };
  }

  // Merkt das Ziel des Fokus so, dass es nach dem Neuzeichnen wieder gefunden wird: Eingabefeld und Entwurf mit Auswahl, Links nach ihrer Stelle im Text,
  // jedes andere Element mit Kennung (Kästchen, Griff, Stift, Knöpfe) nach dieser Kennung samt Zeile — nie fällt der Fokus auf BODY.
  function merkeFokus() {
    const aktivDomElement = document.activeElement;
    if (aktivDomElement === null || !zustand.platz.contains(aktivDomElement)) {
      return null;
    }

    if (aktivDomElement.id === "aufgabe-teilaufgaben-eingabe") {
      return { art: "eingabe", auswahl: [aktivDomElement.selectionStart, aktivDomElement.selectionEnd] };
    }

    const zeilenDomElement = aktivDomElement.closest("[data-teilaufgabe]");
    const id = zeilenDomElement === null ? null : zeilenDomElement.dataset.teilaufgabe;
    const hatEditor = aktivDomElement.closest(".teilaufgaben-editor") !== null;
    if (hatEditor && aktivDomElement.tagName === "INPUT") {
      return { art: "entwurf", id: id, auswahl: [aktivDomElement.selectionStart, aktivDomElement.selectionEnd] };
    }

    if (aktivDomElement.tagName === "A" && zeilenDomElement !== null) {
      const links = Array.from(zeilenDomElement.querySelectorAll("a"));
      return { art: "link", id: id, index: links.indexOf(aktivDomElement) };
    }

    if (aktivDomElement.id !== "") {
      return { art: "element", kennung: aktivDomElement.id, id: id };
    }

    if (aktivDomElement.matches("li[data-teilaufgabe]")) {
      return { art: "kaestchen-oder-zeile", id: id };
    }

    return null;
  }

  function findeFokusziel(ziel) {
    const platz = zustand.platz;
    const zeileDomElement = ziel.id ? platz.querySelector('li[data-teilaufgabe="' + ziel.id + '"]') : null;
    let domElement = null;
    if (ziel.art === "eingabe") {
      domElement = teil("aufgabe-teilaufgaben-eingabe");
    } else if (ziel.art === "entwurf") {
      domElement = platz.querySelector(".teilaufgaben-editor input[type=text]");
    } else if (ziel.art === "konflikt") {
      domElement = platz.querySelector(".teilaufgaben-konflikt [role=alert]");
    } else if (ziel.art === "link") {
      domElement = zeileDomElement === null ? null : zeileDomElement.querySelectorAll("a")[ziel.index] || null;
    } else if (ziel.art === "element") {
      domElement = teil(ziel.kennung);
    } else if (ziel.art === "zeile") {
      domElement = zeileDomElement;
    } else if (ziel.art === "kaestchen-oder-zeile" && zeileDomElement !== null) {
      domElement = zeileDomElement.querySelector(".teilaufgaben-kaestchen") || zeileDomElement;
    } else if (ziel.art === "zeile-oder-stift") {
      domElement = zeileDomElement === null ? null : zeileDomElement.querySelector(".teilaufgaben-erneut") || zeileDomElement.querySelector(".teilaufgaben-stift")
        || zeileDomElement.querySelector(".teilaufgaben-kaestchen");
    } else if (ziel.id) {
      domElement = teil(idDe({ id: ziel.id }, ziel.art));
    }

    if (domElement === null && zeileDomElement !== null) {
      domElement = zeileDomElement.querySelector(".teilaufgaben-stift") || zeileDomElement.querySelector(".teilaufgaben-editor input")
        || zeileDomElement.querySelector(".teilaufgaben-kaestchen") || zeileDomElement.querySelector(".teilaufgaben-griff")
        || zeileDomElement.querySelector("button, a");
    }

    return domElement;
  }

  function setzeFokus(ziel) {
    if (ziel === null || ziel === undefined) {
      return;
    }

    const platz = zustand.platz;
    const domElement = findeFokusziel(ziel) || teil("aufgabe-teilaufgaben-eingabe") || platz.querySelector("button, a, input") || platz;
    domElement.focus({ preventScroll: true });
    if (ziel.sichtbarMachen) {
      // Ein Fokus, der wegen einer verschwundenen Zeile wandert, muss sichtbar unter der haftenden Reiterleiste ankommen (WCAG 2.4.7, 2.4.11);
      // der scrollende Bereich hält dafür scroll-padding-top in der Höhe der Leiste.
      domElement.scrollIntoView({ block: "nearest", inline: "nearest" });
    }

    if (ziel.auswahl && typeof domElement.setSelectionRange === "function") {
      domElement.setSelectionRange(ziel.auswahl[0], ziel.auswahl[1]);
    }
  }

  // ---------- Esc, Schließen ----------

  function beiEsc() {
    if (zustand === null) {
      return false;
    }

    const aktivDomElement = document.activeElement;
    const liegtImAbschnitt = aktivDomElement !== null && zustand.platz.contains(aktivDomElement);
    if (!liegtImAbschnitt) {
      return false;
    }

    if (zustand.rueckfrage !== null) {
      bearbeiteWeiter();
      return true;
    }

    if (zustand.ziehen !== null) {
      zustand.ziehen = null;
      zeichne(null);
      return true;
    }

    if (aktivDomElement.closest(".teilaufgaben-entfernt") !== null) {
      schliesseHinweis();
      return true;
    }

    if (zustand.ordnenId !== null && aktivDomElement.closest(".teilaufgaben-ordnen, .teilaufgaben-griff") !== null) {
      const id = zustand.ordnenId;
      zustand.ordnenId = null;
      zeichne({ art: "griff", id: id });
      return true;
    }

    const imEditor = aktivDomElement.closest(".teilaufgaben-editor") !== null;
    if (imEditor && zustand.entwurf !== null) {
      if (zustand.entwurf.konflikt !== null) {
        ladeNeu(zustand.zeilen.find(zeile => zeile.id === zustand.entwurf.id), zustand.entwurf);
        return true;
      }

      verwirfEntwurf();
      return true;
    }

    return false;
  }

  function hatUngesendetes() {
    return zustand !== null && zustand.reihe.length > 0;
  }

  // ✕, Zurück-Taste und Aufgabenwechsel: ein Entwurf oder ungesendete Aktionen halten das Fenster mit „Entwurf verwerfen?“ auf.
  function haeltAuf(weiter) {
    if (zustand === null) {
      return false;
    }

    const hatEntwurf = zustand.entwurf !== null && (zustand.entwurf.text !== zustand.entwurf.original || zustand.entwurf.sendet);
    if (!hatEntwurf && !hatUngesendetes()) {
      return false;
    }

    zustand.rueckfrage = weiter;
    const entscheidungDomElement = document.createElement("div");
    entscheidungDomElement.className = "beschr-entscheidung teilaufgaben-entscheidung";
    entscheidungDomElement.setAttribute("role", "group");
    entscheidungDomElement.setAttribute("aria-labelledby", "aufgabe-teilaufgaben-rueckfrage");
    const frageDomElement = document.createElement("h4");
    frageDomElement.id = "aufgabe-teilaufgaben-rueckfrage";
    frageDomElement.textContent = WORTLAUT.rueckfrage;
    const textDomElement = document.createElement("p");
    textDomElement.textContent = hatUngesendetes() ? WORTLAUT.rueckfrageAktion : WORTLAUT.rueckfrageEntwurf;
    const weiterDomElement = baueTextknopf("aufgabe-teilaufgaben-weiter", WORTLAUT.weiter, bearbeiteWeiter);
    const verwerfenDomElement = baueTextknopf("aufgabe-teilaufgaben-verwerfen", WORTLAUT.entwurfVerwerfen, fuehreWunschAus);
    entscheidungDomElement.append(frageDomElement, textDomElement, weiterDomElement, verwerfenDomElement);
    teil("aufgabe-teilaufgaben-rueckfrageplatz").replaceChildren(entscheidungDomElement);
    weiterDomElement.focus();
    return true;
  }

  function bearbeiteWeiter() {
    zustand.rueckfrage = null;
    teil("aufgabe-teilaufgaben-rueckfrageplatz").replaceChildren();
    setzeFokus(zustand.entwurf !== null ? { art: "entwurf" } : { art: "eingabe" });
  }

  function fuehreWunschAus() {
    const weiter = zustand.rueckfrage;
    zustand.lauf += 1;
    zustand.reihe = [];
    zustand.entwurf = null;
    zustand.rueckfrage = null;
    weiter();
  }

  kanbanE.aufgabenfenster.abschnitt({ name: "teilaufgaben",
    kuerzel: { taste: "s", text: "Teilaufgabe anlegen", aktion: () => teil("aufgabe-teilaufgaben-eingabe").focus(),
      angeboten: () => zustand !== null && zustand.darfBearbeiten && zustand.zeilen.length < HOECHSTENS },
    reihenfolge: 20, zeige: zeige, vergiss: vergiss, beiEsc: beiEsc, haeltAuf: haeltAuf,
    beiNeuemStand: beiNeuemStand });
  kanbanE.aufgabeTeilaufgaben = { pruefeText: pruefeText };
}());
