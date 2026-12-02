(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const formular = document.getElementById("passwort-aendern-formular");
  const felder = Array.from(formular.querySelectorAll(".inp"));
  const beschreibungenOhneFehler = felder.map(feld => feld.getAttribute("aria-describedby"));
  const feldfehler = {
    "passwort.bisheriges-falsch": ["bisheriges", "Das bisherige Passwort stimmt nicht. Bitte prüfe es."],
    "passwort.zu-kurz": ["neues", "Das neue Passwort ist zu kurz. Verwende mindestens 12 Zeichen."],
    "passwort.zu-lang": ["neues", "Das neue Passwort ist zu lang. Verwende höchstens 128 Zeichen."],
    "passwort.ungleich": ["wiederholung", "Die Wiederholung stimmt nicht mit dem neuen Passwort überein."]
  };
  let sendet = false;
  let ansichtskennung = 0;

  function istRoute() {
    return window.location.hash === "#/konto/passwort";
  }

  function zeige() {
    verwirf();
    seite.zeigeNur(["passwort-aendern"]);
    document.title = "kanbanE – Passwort ändern";
    seite.setzeZustand("passwort-eingabe");
    fokussiereTitel();
  }

  function verwirf() {
    ansichtskennung += 1;
    formular.reset();
    felder.forEach(feld => seite.setzePasswortAnzeige(feld.id, false));
    loescheFehlermeldungen();
    zeigeSendet(false);
    seite.setzeSichtbar(formular.id, true);
    seite.setzeSichtbar("passwort-erfolg", false);
  }

  function fokussiereTitel() {
    document.getElementById("passwort-aendern-titel").focus();
  }

  async function beimAbsenden(ereignis) {
    ereignis.preventDefault();
    if (sendet) {
      return;
    }

    loescheFehlermeldungen();
    const [bisheriges, neues, wiederholung] = felder.map(feld => feld.value);
    const fehler = pruefeEingabe(neues, wiederholung);
    if (fehler) {
      zeigeFeldfehler(fehler);
      return;
    }

    await sendeAenderung(bisheriges, neues);
  }

  function pruefeEingabe(neues, wiederholung) {
    if (neues !== wiederholung) {
      return "passwort.ungleich";
    }

    const codepunkte = Array.from(neues).length;
    if (codepunkte < 12) {
      return "passwort.zu-kurz";
    }

    if (codepunkte > 128) {
      return "passwort.zu-lang";
    }

    return "";
  }

  async function sendeAenderung(bisheriges, neues) {
    const kennung = ansichtskennung;
    zeigeSendet(true);
    const antwort = await seite.frage("/api/wer/passwort", {
      method: "PUT",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ bisheriges, neues })
    });
    if (kennung !== ansichtskennung || !istRoute()) {
      sageErfolgNachRoutenwechsel(antwort);
      return;
    }

    zeigeSendet(false);
    zeigeAusgang(antwort);
  }

  // Verlässt der Nutzer die Seite, während die Anfrage läuft, ist das Passwort trotzdem geändert: Das sagt die Seite an.
  function sageErfolgNachRoutenwechsel(antwort) {
    if (antwort.status === 204) {
      seite.sage(erfolgstext());
    }
  }

  function erfolgstext() {
    return document.querySelector("#passwort-erfolg .meldung").textContent.trim();
  }

  function fokusLiegtImKopf() {
    return document.activeElement !== null && document.activeElement.closest("header.kz") !== null;
  }

  // Hat der Nutzer während der Anfrage das Kontomenü oder das Board-Popover geöffnet, sitzt der Fokus im Kopf:
  // Der Ausgang erscheint dann ohne Fokuswechsel und wird angesagt, damit das offene Menü bedienbar bleibt.
  function setzeAusgangsfokus(element, ansagetext) {
    if (fokusLiegtImKopf()) {
      document.getElementById("passwort-sendeansage").textContent = ansagetext;
      return;
    }

    element.focus();
  }

  // Erfolgszustand der Seite ohne eigene Anfrage, auch nach dem Wechsel unter der Passwortpflicht (R00039).
  function zeigeErfolg() {
    verwirf();
    seite.setzeSichtbar(formular.id, false);
    seite.setzeSichtbar("passwort-erfolg", true);
    seite.setzeZustand("passwort-geaendert");
  }

  function zeigeAusgang(antwort) {
    if (antwort.status === 204) {
      zeigeErfolg();
      const warImKopf = fokusLiegtImKopf();
      setzeAusgangsfokus(document.getElementById("passwort-aendern-titel"), erfolgstext());
      if (!warImKopf) {
        seite.sage(erfolgstext());
      }
      return;
    }

    if (antwort.status === 401 && antwort.inhalt.fehler === "anmeldung.erforderlich") {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }

    if (antwort.status === 400 && Object.hasOwn(feldfehler, antwort.inhalt.fehler)) {
      zeigeFeldfehler(antwort.inhalt.fehler);
      return;
    }

    seite.setzeSichtbar("passwort-ausfall", true);
    seite.setzeZustand("passwort-nicht-geklappt");
    const ausfall = document.getElementById("passwort-ausfall");
    setzeAusgangsfokus(ausfall, ausfall.textContent.trim());
  }

  function zeigeSendet(laeuft) {
    sendet = laeuft;
    formular.setAttribute("aria-busy", String(laeuft));
    felder.forEach(feld => { feld.readOnly = laeuft; });
    formular.querySelectorAll("button").forEach(knopf => { knopf.disabled = laeuft; });
    const knopf = document.getElementById("passwort-aendern-knopf");
    const ansage = document.getElementById("passwort-sendeansage");
    if (laeuft) {
      felder.forEach(feld => seite.setzePasswortAnzeige(feld.id, false));
      knopf.textContent = "Wird gesendet …";
      ansage.textContent = "Die Passwortänderung wird gesendet …";
      seite.setzeZustand("passwort-sendet");
      return;
    }

    knopf.textContent = "Passwort ändern";
    ansage.textContent = "";
  }

  function zeigeFeldfehler(fehler) {
    const [feldname, text] = feldfehler[fehler];
    const feld = document.getElementById("passwort-" + feldname);
    const meldung = document.getElementById(feld.id + "-fehler");
    meldung.textContent = text;
    meldung.hidden = false;
    const beschreibung = [feld.getAttribute("aria-describedby"), meldung.id].filter(Boolean).join(" ");
    feld.setAttribute("aria-describedby", beschreibung);
    feld.setAttribute("aria-invalid", "true");
    seite.setzeZustand(fehler.replace(".", "-"));
    setzeAusgangsfokus(feld, text);
  }

  function loescheFehlermeldungen() {
    seite.setzeSichtbar("passwort-ausfall", false);
    felder.forEach(function (feld, index) {
      seite.setzeSichtbar(feld.id + "-fehler", false);
      feld.removeAttribute("aria-invalid");
      const beschreibung = beschreibungenOhneFehler[index];
      if (beschreibung) {
        feld.setAttribute("aria-describedby", beschreibung);
        return;
      }

      feld.removeAttribute("aria-describedby");
    });
  }

  formular.addEventListener("submit", beimAbsenden);
  window.addEventListener("pagehide", verwirf);
  kanbanE.passwortAendern = { istRoute, zeige, verwirf, fokussiereTitel, zeigeErfolg };
}());
