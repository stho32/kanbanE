(function () {
  "use strict";

  const kanbanE = window.kanbanE = window.kanbanE || {};
  const TITEL_DER_ANWENDUNG = "kanbanE";
  const PFLICHTCODE = "passwort.wechsel-erforderlich";
  const INHALTE_DER_SEITE = ["angemeldet", "ablage-status", "kopf-einrichtung", "laden", "ladefehler", "schritte", "weg", "startseite", "board-bereich", "anmelden", "passwort-aendern", "instanz-signale", "keys", "ablageordner-ohne-recht", "rechte", "allgemein", "spalten", "board-klassen", "board-berichte", "passwortpflicht"];

  function init() {
    bindeSeiteNeuLaden();
    bindePasswortAnzeigen();
    window.addEventListener("pageshow", function (ereignis) {
      if (ereignis.persisted) {
        window.location.reload();
      }
    });
    starte();
  }

  async function starte() {
    const instanz = await frage("/api/instanz");
    const einrichtungIstOffen = instanz.status === 200 && instanz.inhalt.einrichtung === "offen";
    if (einrichtungIstOffen) {
      kanbanE.einrichtung.zeigeLeer();
      return;
    }

    kanbanE.ablage.merkeOffen(instanz.status === 200 && instanz.inhalt.einrichtung === "ablage");
    zeigeAdresseDerInstanz(instanz);
    const wer = await frage("/api/wer");
    entscheideNachWer(wer);
  }

  function entscheideNachWer(wer) {
    if (wer.status === 200) {
      kanbanE.vorlieben.anwenden(wer.inhalt.vorlieben);
    }

    const mussPasswortWechseln = wer.status === 200 && wer.inhalt.mussPasswortAendern === true;
    if (mussPasswortWechseln) {
      kanbanE.passwortpflicht.zeige(wer.inhalt.anmeldename);
      return;
    }

    if (wer.status === 200) {
      kanbanE.anmeldung.zeigeAngemeldet(wer.inhalt.anmeldename, wer.inhalt.darfSignalePflegen === true, wer.inhalt.kuerzel,
        wer.inhalt.darfKuerzelAendern === true);
      return;
    }

    if (wer.status === 401) {
      kanbanE.anmeldung.zeigeAnmeldeseite();
      return;
    }

    const einrichtungIstOffen = wer.status === 409 && wer.inhalt.fehler === "einrichtung.offen";
    if (einrichtungIstOffen) {
      zeigeLadefehler("Die Einrichtung konnte nicht geladen werden.");
      return;
    }

    zeigeLadefehler("kanbanE konnte nicht geladen werden.");
  }

  function zeigeAdresseDerInstanz(instanz) {
    if (instanz.status !== 200) {
      return;
    }

    const zusatz = document.getElementById("kopfzusatz");
    zusatz.textContent = instanz.inhalt.adresse.replace("https://", "");
    zusatz.hidden = false;
  }

  function zeigeLadefehler(titel) {
    document.getElementById("ladefehler-titel").textContent = titel;
    zeigeNur(["ladefehler"]);
    setzeZustand("ladefehler");
    document.querySelector("#ladefehler [data-neu-laden]").focus();
  }

  // Eine Frage gehört der Sitzung, in der sie gestellt wurde (I0255, ADR-0095 Nachtrag): beim Sitzungsende bekommt ihr fetch das Abbruchsignal, und kehrt sie trotzdem zurück,
  // wird die Antwort nie an den Aufrufer gegeben — weder als Inhalt noch als status 0 (der zeichnete eine Fehlermeldung), wie beim Haken der Passwortpflicht.
  async function frage(pfad, optionen, fristInMillisekunden = 10000) {
    const sitzungsende = kanbanE.sitzungsende;
    const epoche = sitzungsende.epoche();
    const abbruch = new AbortController();
    const beiSitzungsende = function () {
      abbruch.abort();
    };
    const sitzungssignal = sitzungsende.abbruchsignal();
    sitzungssignal.addEventListener("abort", beiSitzungsende, { once: true });
    const frist = window.setTimeout(function () {
      abbruch.abort();
    }, fristInMillisekunden);
    const anfrage = Object.assign({ headers: { Accept: "application/json" } }, optionen, { signal: abbruch.signal });
    let antwort;
    let inhalt;
    try {
      antwort = await fetch(pfad, anfrage);
      inhalt = await liesInhalt(antwort);
    } catch (fehler) {
      if (epoche !== sitzungsende.epoche()) {
        return new Promise(function () {});
      }

      return { status: 0, inhalt: {}, kopf: new Headers() };
    } finally {
      window.clearTimeout(frist);
      sitzungssignal.removeEventListener("abort", beiSitzungsende);
    }

    if (epoche !== sitzungsende.epoche()) {
      return new Promise(function () {});
    }

    // Zentraler Haken (ADR-0045): sperrt der Server wegen der Passwortpflicht, erscheint die Pflichtseite. Der Aufrufer
    // bekommt keine Antwort, damit kein Fehlerbild des gesperrten Weges die Pflichtseite überdeckt.
    const sperrtDiePasswortpflicht = antwort.status === 403 && inhalt.fehler === PFLICHTCODE;
    if (sperrtDiePasswortpflicht) {
      // Der Kopf nennt auf der Rechte-Seite das Kürzel; die Pflichtseite braucht den Anmeldenamen.
      kanbanE.passwortpflicht.zeige(kanbanE.anmeldung.anmeldename());
      return new Promise(function () {});
    }

    return { status: antwort.status, inhalt: inhalt, kopf: antwort.headers };
  }

  async function liesInhalt(antwort) {
    try {
      const inhalt = await antwort.json();
      if (inhalt === null || typeof inhalt !== "object") {
        return {};
      }

      return inhalt;
    } catch (fehler) {
      return {};
    }
  }

  function zeigeNur(ids) {
    INHALTE_DER_SEITE.forEach(function (id) {
      setzeSichtbar(id, ids.includes(id));
    });
    setzeSichtbar("boards-seite", ids.includes("boards-seite"));
  }

  function bindeSeiteNeuLaden() {
    document.querySelectorAll("[data-neu-laden]").forEach(function (knopfDomElement) {
      knopfDomElement.addEventListener("click", function () {
        window.location.reload();
      });
    });
  }

  function bindePasswortAnzeigen() {
    document.querySelectorAll(".btn-sicht").forEach(function (knopfDomElement) {
      knopfDomElement.addEventListener("click", function (ereignis) {
        const knopf = ereignis.currentTarget;
        const wirdAngezeigt = knopf.getAttribute("aria-pressed") !== "true";
        setzePasswortAnzeige(knopf.getAttribute("aria-controls"), wirdAngezeigt);
      });
    });
  }

  function setzePasswortAnzeige(feldId, wirdAngezeigt) {
    const feld = document.getElementById(feldId);
    const knopf = document.querySelector('.btn-sicht[aria-controls="' + feldId + '"]');
    knopf.setAttribute("aria-pressed", String(wirdAngezeigt));
    if (wirdAngezeigt) {
      feld.type = "text";
      return;
    }

    feld.type = "password";
  }

  function sage(text) {
    document.getElementById("ansage").textContent = text;
  }

  function setzeSichtbar(id, sichtbar) {
    document.getElementById(id).hidden = !sichtbar;
  }

  function setzeZustand(zustand) {
    document.body.dataset.zustand = zustand;
  }

  // Der Seitentitel nennt die Anwendung und, wenn es eine gibt, die Ansicht („kanbanE – Entwicklung“).
  function setzeTitel(ansicht) {
    if (ansicht) {
      document.title = TITEL_DER_ANWENDUNG + " – " + ansicht;
      return;
    }

    document.title = TITEL_DER_ANWENDUNG;
  }

  kanbanE.seite = { frage: frage, setzeTitel: setzeTitel, zeigeNur: zeigeNur, setzeSichtbar: setzeSichtbar, setzeZustand: setzeZustand, setzePasswortAnzeige: setzePasswortAnzeige, sage: sage };
  document.addEventListener("DOMContentLoaded", init);
}());
