(function () {
  "use strict";

  // Fenster „Neue Aufgabe“ über dem Board: Titel tippen, Strg+Enter legt an, Umschalt+Strg+Enter lässt es für die nächste offen.
  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const tasten = kanbanE.tasten;
  const ORT = "aufgabe-neu";
  const FRIST_IN_MILLISEKUNDEN = 15000;
  const fensterDomElement = document.getElementById("aufgabe-neu");
  const formularDomElement = document.getElementById("aufgabe-neu-formular");
  const titelDomElement = document.getElementById("aufgabe-titel");
  const zustaendigeDomElement = document.getElementById("aufgabe-zustaendige");
  const anlegenDomElement = document.getElementById("aufgabe-anlegen");
  const naechsteDomElement = document.getElementById("aufgabe-naechste");
  const abbrechenDomElement = document.getElementById("aufgabe-abbrechen");
  const statusDomElement = document.getElementById("aufgabe-status");
  const meldungDomElement = document.getElementById("aufgabe-meldung");
  let anlegeort = null;
  let ausloeser = null;
  let laeuft = false;
  let letzterWunschIstOffenLassen = false;
  let kuerzelDerAnlegenden = null;
  let laufendeWerFrage = null;
  let sitzungsgeneration = 0;

  function oeffne(spalteId) {
    const board = kanbanE.boardsicht.aktuellesBoard();
    const darfAnlegen = board !== null && board.recht !== "eingeladen";
    if (!darfAnlegen || fensterDomElement.open) {
      return;
    }

    anlegeort = bestimmeAnlegeort(board, spalteId);
    ausloeser = { element: document.activeElement, spalteId: spalteId };
    document.getElementById("aufgabe-neu-ort").textContent = board.titel + " · " + anlegeort.spaltenname;
    titelDomElement.value = "";
    zustaendigeDomElement.value = "";
    leereAusgang();
    belegeZustaendigeVor();
    fensterDomElement.showModal();
    tasten.oeffneFenster(ORT);
    titelDomElement.focus();
  }

  function bestimmeAnlegeort(board, spalteId) {
    const gewaehlte = board.spalten.find(function (spalte) {
      return spalte.id === spalteId;
    });
    if (gewaehlte === undefined) {
      return { slug: board.slug, titel: board.titel, spalteId: null, spaltenname: board.spalten[0].name, ersteSpalteId: board.spalten[0].id };
    }

    return { slug: board.slug, titel: board.titel, spalteId: gewaehlte.id, spaltenname: gewaehlte.name, ersteSpalteId: gewaehlte.id };
  }

  // Das Kürzel der Anlegenden (F19, nicht der Anmeldename): bekannt, sobald /api/wer es einmal nannte; sonst null.
  // Eine gescheiterte Frage bleibt nicht hängen, die nächste Anlage stellt sie neu.
  function frageNachDemKuerzel() {
    if (kuerzelDerAnlegenden !== null) {
      return Promise.resolve(kuerzelDerAnlegenden);
    }

    if (laufendeWerFrage === null) {
      const generation = sitzungsgeneration;
      laufendeWerFrage = seite.frage("/api/wer", undefined, FRIST_IN_MILLISEKUNDEN).then(function (antwort) {
        const hatKuerzel = antwort.status === 200 && typeof antwort.inhalt.kuerzel === "string" && antwort.inhalt.kuerzel !== "";
        if (generation !== sitzungsgeneration) {
          return null;
        }

        laufendeWerFrage = null;
        if (!hatKuerzel) {
          return null;
        }

        kuerzelDerAnlegenden = antwort.inhalt.kuerzel;
        return kuerzelDerAnlegenden;
      });
    }

    return laufendeWerFrage;
  }

  function belegeZustaendigeVor() {
    frageNachDemKuerzel().then(function (kuerzel) {
      const istUnberuehrt = zustaendigeDomElement.value === "" && zustaendigeDomElement.dataset.beruehrt !== "ja";
      if (kuerzel !== null && istUnberuehrt) {
        zustaendigeDomElement.value = kuerzel;
      }
    });
    delete zustaendigeDomElement.dataset.beruehrt;
  }

  function vergiss() {
    sitzungsgeneration += 1;
    kuerzelDerAnlegenden = null;
    laufendeWerFrage = null;
    schliesse();
  }

  // Ohne eigene Eingabe gilt die Vorbelegung: fehlt sie, geht nie still „niemand“ hinaus (null). Wer das Feld selbst anfasst, entscheidet selbst.
  async function bestimmeZustaendige() {
    const hatEigeneEingabe = zustaendigeDomElement.value !== "" || zustaendigeDomElement.dataset.beruehrt === "ja";
    if (!hatEigeneEingabe) {
      const kuerzel = await frageNachDemKuerzel();
      if (kuerzel === null) {
        return null;
      }

      zustaendigeDomElement.value = kuerzel;
    }

    return zerlegeKuerzel(zustaendigeDomElement.value);
  }

  async function sende(offenLassen) {
    if (laeuft || !fensterDomElement.open) {
      return;
    }

    laeuft = true;
    letzterWunschIstOffenLassen = offenLassen;
    zeigeSenden(true);
    const zustaendige = await bestimmeZustaendige();
    if (zustaendige === null) {
      laeuft = false;
      zeigeSenden(false);
      zeigeFeldfehler(zustaendigeDomElement, "aufgabe-zustaendige-fehler", "Dein Kürzel konnte nicht geladen werden. Wähle „Anlegen“, um es erneut zu versuchen, oder trage die Kürzel der Zuständigen selbst ein.");
      return;
    }

    const titel = titelDomElement.value;
    const anfrage = { titel: titel, board: anlegeort.slug, zustaendige: zustaendige };
    if (anlegeort.spalteId !== null) {
      anfrage.spalte = anlegeort.spalteId;
    }

    const antwort = await seite.frage("/api/aufgaben", {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify(anfrage)
    }, FRIST_IN_MILLISEKUNDEN);
    laeuft = false;
    zeigeSenden(false);
    zeigeAusgang(antwort, offenLassen);
  }

  function zerlegeKuerzel(text) {
    return text.split(",").map(function (kuerzel) {
      return kuerzel.trim();
    }).filter(function (kuerzel) {
      return kuerzel !== "";
    });
  }

  function zeigeAusgang(antwort, offenLassen) {
    if (antwort.status === 201) {
      zeigeAngelegt(antwort.inhalt, offenLassen);
      return;
    }

    if (antwort.status === 401) {
      schliesse();
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const fehler = antwort.inhalt.fehler;
    if (antwort.status === 400 && fehler === "titel.ungueltig") {
      zeigeFeldfehler(titelDomElement, "aufgabe-titel-fehler", "Der Titel braucht 1 bis 200 Zeichen.");
      return;
    }

    if (antwort.status === 400 && fehler === "zustaendige.unbekannt") {
      zeigeFeldfehler(zustaendigeDomElement, "aufgabe-zustaendige-fehler", "Mindestens ein Kürzel ist unbekannt.");
      return;
    }

    if (antwort.status === 400 && fehler === "zustaendige.ungueltig") {
      zeigeFeldfehler(zustaendigeDomElement, "aufgabe-zustaendige-fehler", "Höchstens 20 Kürzel.");
      return;
    }

    if (antwort.status === 0) {
      zeigeMeldung("Die Aufgabe konnte nicht bestätigt werden.", "Sie kann trotzdem angelegt worden sein.", meldungDomElement);
      return;
    }

    zeigeMeldung("Die Aufgabe konnte nicht angelegt werden.", "", document.getElementById("aufgabe-erneut"));
  }

  function zeigeAngelegt(aufgabe, offenLassen) {
    const gelesen = kanbanE.boardsicht.aktualisiereSpalte(spalteDerAntwort(aufgabe), true);
    if (!offenLassen) {
      schliesse();
      return;
    }

    titelDomElement.value = "";
    const status = nummerFuerDieKarte(aufgabe) + " „" + aufgabe.titel + "“ angelegt. Das Fenster ist offen für die nächste.";
    statusDomElement.textContent = status;
    statusDomElement.hidden = false;
    titelDomElement.focus();
    // Das Board hinter dem Fenster ist für den Menschen nicht erreichbar: scheitert das Nachlesen, sagt es das Fenster selbst.
    gelesen.then(function (istGelesen) {
      const steht = fensterDomElement.open && statusDomElement.textContent === status;
      if (!istGelesen && steht) {
        statusDomElement.textContent = status + " Die Spalte konnte nicht neu geladen werden. Nach dem Schließen kannst du die Spalte neu laden.";
      }
    });
  }

  function spalteDerAntwort(aufgabe) {
    if (aufgabe.spalte !== null && typeof aufgabe.spalte === "object") {
      return aufgabe.spalte.id;
    }

    return anlegeort.ersteSpalteId;
  }

  function nummerFuerDieKarte(aufgabe) {
    return kanbanE.boardsicht.nummerAlsText(aufgabe.nummer, anlegeort.slug);
  }

  function zeigeFeldfehler(feldDomElement, fehlerId, text) {
    const fehlerDomElement = document.getElementById(fehlerId);
    fehlerDomElement.textContent = text;
    fehlerDomElement.hidden = false;
    feldDomElement.setAttribute("aria-invalid", "true");
    feldDomElement.setAttribute("aria-describedby", fehlerId);
    feldDomElement.focus();
  }

  function zeigeMeldung(titel, text, fokusDomElement) {
    document.getElementById("aufgabe-meldung-titel").textContent = titel;
    document.getElementById("aufgabe-meldung-text").textContent = text;
    meldungDomElement.hidden = false;
    fokusDomElement.focus();
  }

  // Beim erneuten Senden bleibt die Meldung stehen, solange sie den Fokus trägt („Erneut versuchen“); sonst fiele der Fokus auf BODY.
  function leereAusgang() {
    statusDomElement.textContent = "";
    statusDomElement.hidden = true;
    const meldungBleibtFuerDenFokus = laeuft && meldungDomElement.contains(document.activeElement);
    if (!meldungBleibtFuerDenFokus) {
      meldungDomElement.hidden = true;
    }
    [["aufgabe-titel-fehler", titelDomElement, "aufgabe-titel-hilfe"], ["aufgabe-zustaendige-fehler", zustaendigeDomElement, "aufgabe-zustaendige-hilfe"]].forEach(function (paar) {
      document.getElementById(paar[0]).hidden = true;
      paar[1].removeAttribute("aria-invalid");
      paar[1].setAttribute("aria-describedby", paar[2]);
    });
  }

  function zeigeSenden(sendet) {
    kanbanE.maskenbausteine.sperreBeimSenden(formularDomElement, sendet);
    if (sendet) {
      leereAusgang();
      anlegenDomElement.textContent = "Wird angelegt …";
      statusDomElement.textContent = "Aufgabe wird angelegt …";
      statusDomElement.hidden = false;
      return;
    }

    anlegenDomElement.textContent = "Anlegen";
    statusDomElement.textContent = "";
    statusDomElement.hidden = true;
    // Die Antwort zeigt gleich ihren eigenen Ausgang mit eigenem Fokusziel; die gehaltene Meldung des Vorversuchs weicht ihm.
    meldungDomElement.hidden = true;
  }

  // Das Nachlesen ersetzt den Spaltenknopf, der das Fenster geöffnet hat; der Browser gibt den Fokus an den alten Knopf zurück, der dann nicht mehr
  // im Dokument steht. Dann geht er an den neuen Knopf derselben Spalte, es sei denn, der Mensch hat den Fokus schon selbst gesetzt
  // (das gerade geschlossene Fenster verliert den Fokus erst beim nächsten Zeichnen und zählt als frei).
  function gibDenFokusZurueck() {
    const verwaist = ausloeser !== null && ausloeser.spalteId !== null && !ausloeser.element.isConnected;
    const aktiv = document.activeElement;
    const istFokusFrei = aktiv === null || aktiv === document.body || fensterDomElement.contains(aktiv);
    if (verwaist && istFokusFrei) {
      kanbanE.boardsicht.fokussierePlus(ausloeser.spalteId);
    }
  }

  function schliesse() {
    if (fensterDomElement.open) {
      fensterDomElement.close();
    }
  }

  function bindeFenster() {
    fensterDomElement.addEventListener("cancel", function (ereignis) {
      if (laeuft) {
        ereignis.preventDefault();
      }
    });
    // Das close-Ereignis kommt als eigene Aufgabe nach close(): wurde das Fenster inzwischen wieder geöffnet, gehört das Register dem neuen Öffnen.
    fensterDomElement.addEventListener("close", function () {
      if (fensterDomElement.open) {
        return;
      }

      tasten.schliesseFenster();
      gibDenFokusZurueck();
    });
    formularDomElement.addEventListener("submit", function (ereignis) {
      ereignis.preventDefault();
      sende(false);
    });
    naechsteDomElement.addEventListener("click", function () {
      sende(true);
    });
    abbrechenDomElement.addEventListener("click", schliesse);
    document.getElementById("aufgabe-erneut").addEventListener("click", function () {
      sende(letzterWunschIstOffenLassen);
    });
    zustaendigeDomElement.addEventListener("input", function () {
      zustaendigeDomElement.dataset.beruehrt = "ja";
    });
  }

  function registriereTasten() {
    tasten.registriere({ ort: "board", kombination: "n", text: "Neue Aufgabe", aktion: function () { oeffne(null); } });
    tasten.registriere({ ort: ORT, kombination: "Strg+Enter", text: "Anlegen", aktion: function () { sende(false); } });
    tasten.registriere({ ort: ORT, kombination: "Umschalt+Strg+Enter", text: "Anlegen und nächste", aktion: function () { sende(true); } });
  }

  bindeFenster();
  registriereTasten();
  kanbanE.aufgabeNeu = { oeffne: oeffne, vergiss: vergiss };
}());
