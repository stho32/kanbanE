(function () {
  "use strict";

  const EINRICHTUNGSPFAD = "/api/einrichtung/superadmin";
  const FEHLSCHLAG_TEXT = "Das Festlegen hat nicht geklappt. Bitte erneut versuchen.";

  let laufendeKennung = 0;
  let festlegenLaeuft = false;

  function init() {
    bindeSeiteNeuLaden();
    bindePasswortAnzeigen();
    document.getElementById("einrichtung").addEventListener("submit", beimAbsenden);
    ladeInstanz();
  }

  async function ladeInstanz() {
    const instanz = await frageInstanz();
    if (instanz === null) {
      zeigeLadefehler();
      return;
    }

    const einrichtungIstOffen = instanz.einrichtung === "offen";
    if (einrichtungIstOffen) {
      zeigeEinrichtungLeer();
      return;
    }

    await zeigeStartseite();
  }

  async function frageInstanz() {
    try {
      const antwort = await fetch("/api/instanz", { headers: { Accept: "application/json" } });
      if (!antwort.ok) {
        return null;
      }

      return await antwort.json();
    } catch (fehler) {
      return null;
    }
  }

  async function frageAngemeldetenBenutzer() {
    try {
      const antwort = await fetch("/api/wer", { headers: { Accept: "application/json" } });
      if (!antwort.ok) {
        return "";
      }

      const wer = await antwort.json();
      return wer.anmeldename || "";
    } catch (fehler) {
      return "";
    }
  }

  function beimAbsenden(ereignis) {
    ereignis.preventDefault();
    if (festlegenLaeuft) {
      return;
    }

    setzeFeldmeldungenZurueck();
    const passwort = document.getElementById("passwort").value;
    const wiederholung = document.getElementById("wiederholung").value;
    const laengenfehler = pruefeLaenge(passwort);
    if (laengenfehler !== null) {
      zeigeFeldfehler("passwort", laengenfehler.text, laengenfehler.zustand);
      return;
    }

    const eingabenStimmenUeberein = passwort === wiederholung;
    if (!eingabenStimmenUeberein) {
      zeigeFeldfehler("wiederholung", "Die Eingaben stimmen nicht überein.", "ungleich");
      return;
    }

    legeSuperadminFest(passwort);
  }

  function pruefeLaenge(passwort) {
    const MINDESTANZAHL_ZEICHEN = 12;
    const HOECHSTANZAHL_ZEICHEN = 128;
    const anzahlZeichen = [...passwort].length;
    if (anzahlZeichen < MINDESTANZAHL_ZEICHEN) {
      return { zustand: "zu-kurz", text: "Zu kurz: " + anzahlZeichen + " Zeichen. Nötig sind mindestens " + MINDESTANZAHL_ZEICHEN + "." };
    }

    if (anzahlZeichen > HOECHSTANZAHL_ZEICHEN) {
      return { zustand: "zu-lang", text: "Zu lang: " + anzahlZeichen + " Zeichen. Erlaubt sind höchstens " + HOECHSTANZAHL_ZEICHEN + "." };
    }

    return null;
  }

  async function legeSuperadminFest(passwort) {
    laufendeKennung += 1;
    const kennung = laufendeKennung;
    zeigeSendend(true);

    const ausgang = await sendeFestlegung(passwort);

    const antwortIstVeraltet = kennung !== laufendeKennung || document.body.dataset.zustand !== "sendet";
    if (antwortIstVeraltet) {
      return;
    }

    zeigeSendend(false);
    wendeAusgangAn(ausgang, passwort);
  }

  async function sendeFestlegung(passwort) {
    try {
      const antwort = await fetch(EINRICHTUNGSPFAD, {
        method: "POST",
        headers: { "Content-Type": "application/json", Accept: "application/json" },
        body: JSON.stringify({ passwort: passwort })
      });
      return await deuteAntwort(antwort);
    } catch (fehler) {
      return { art: "fehlgeschlagen" };
    }
  }

  async function deuteAntwort(antwort) {
    if (antwort.status === 200) {
      return { art: "festgelegt" };
    }

    const istRegelverstossOderKonflikt = antwort.status === 400 || antwort.status === 409;
    if (!istRegelverstossOderKonflikt) {
      return { art: "fehlgeschlagen" };
    }

    const fehlercode = await liesFehlercode(antwort);
    if (fehlercode === "einrichtung.abgeschlossen") {
      return { art: "abgeschlossen" };
    }

    if (fehlercode === "passwort.zu-kurz" || fehlercode === "passwort.zu-lang") {
      return { art: "regelverstoss" };
    }

    return { art: "fehlgeschlagen" };
  }

  async function liesFehlercode(antwort) {
    try {
      const inhalt = await antwort.json();
      return inhalt.fehler || "";
    } catch (fehler) {
      return "";
    }
  }

  function wendeAusgangAn(ausgang, passwort) {
    switch (ausgang.art) {
      case "festgelegt":
        zeigeErledigt();
        return;
      case "abgeschlossen":
        zeigeBereitsFestgelegt();
        return;
      case "regelverstoss":
        zeigeRegelverstossDesServers(passwort);
        return;
      case "fehlgeschlagen":
        zeigeFehlgeschlagen();
        return;
      default:
        throw new Error("Unbekannter Ausgang der Einrichtung: " + ausgang.art);
    }
  }

  function zeigeRegelverstossDesServers(passwort) {
    const laengenfehler = pruefeLaenge(passwort);
    if (laengenfehler === null) {
      zeigeFehlgeschlagen();
      return;
    }

    zeigeFeldfehler("passwort", laengenfehler.text, laengenfehler.zustand);
  }

  function zeigeLadefehler() {
    setzeSichtbar("laden", false);
    setzeSichtbar("ladefehler", true);
    setzeZustand("ladefehler");
    document.querySelector("#ladefehler [data-neu-laden]").focus();
  }

  function zeigeEinrichtungLeer() {
    setzeSichtbar("laden", false);
    zeigeSchritte("leer");
    setzeSichtbar("weg", true);
    setzeZustand("leer");
    document.getElementById("passwort").focus();
  }

  function zeigeSendend(sendet) {
    festlegenLaeuft = sendet;
    const knopf = document.getElementById("anlegen");
    knopf.disabled = sendet;
    document.getElementById("einrichtung").setAttribute("aria-busy", String(sendet));
    if (sendet) {
      knopf.textContent = "Wird festgelegt …";
      setzeSichtbar("festlegemeldung", false);
      setzeZustand("sendet");
      return;
    }

    knopf.textContent = "Superadmin anlegen";
  }

  function zeigeFehlgeschlagen() {
    zeigeFestlegemeldung("", FEHLSCHLAG_TEXT);
    setzeZustand("fehlgeschlagen");
    document.getElementById("passwort").focus();
  }

  function zeigeBereitsFestgelegt() {
    zeigeFestlegemeldung("Der Superadmin ist bereits festgelegt.", "Diese Einrichtung ist abgeschlossen. Das eingegebene Passwort wurde nicht übernommen.");
    zeigeSchritte("bereits-festgelegt");
    sperreFormular();
    setzeZustand("bereits-festgelegt");
    document.getElementById("neu-laden-nach-abschluss").focus();
  }

  function zeigeErledigt() {
    zeigeAngemeldet("superadmin");
    zeigeSchritte("erledigt");
    setzeSichtbar("einrichtung", false);
    setzeSichtbar("fertig", true);
    document.getElementById("schritt1-nr").textContent = "Schritt 1 · erledigt";
    setzeSichtbar("startseite", true);
    setzeZustand("erledigt");
    document.getElementById("fertig-titel").focus();
  }

  async function zeigeStartseite() {
    const anmeldename = await frageAngemeldetenBenutzer();
    setzeSichtbar("laden", false);
    setzeSichtbar("kopf-einrichtung", false);
    setzeSichtbar("kopfzusatz", false);
    setzeSichtbar("startseite", true);
    if (anmeldename === "") {
      setzeZustand("startseite");
      return;
    }

    zeigeAngemeldet(anmeldename);
    setzeZustand("angemeldet");
  }

  function zeigeAngemeldet(anmeldename) {
    document.getElementById("angemeldet-text").textContent = "Angemeldet als " + anmeldename;
    setzeSichtbar("angemeldet", true);
  }

  function zeigeSchritte(zustand) {
    const schritte = {
      "leer": { lead: "Bevor kanbanE sonst etwas zulässt, braucht es den einen Superadmin.", schritt1: "in Arbeit", schritt1Fertig: false, schritt2: "wartet", chip: "wartet auf Schritt 1" },
      "bereits-festgelegt": { lead: "Diese Einrichtung ist bereits abgeschlossen. Ein zweites Festlegen ist nicht möglich.", schritt1: "abgeschlossen", schritt1Fertig: true, schritt2: "folgt", chip: "folgt" },
      "erledigt": { lead: "Die Einrichtung ist abgeschlossen.", schritt1: "erledigt", schritt1Fertig: true, schritt2: "als nächstes", chip: "als nächstes" }
    }[zustand];

    document.getElementById("lead").textContent = schritte.lead;
    setzeSichtbar("lead", true);
    const zusatzSchritt1 = document.getElementById("schritt1-zusatz");
    zusatzSchritt1.textContent = schritte.schritt1;
    zusatzSchritt1.classList.toggle("ok", schritte.schritt1Fertig);
    document.getElementById("schritt1-stand").classList.toggle("an", !schritte.schritt1Fertig);
    document.getElementById("schritt2-zusatz").textContent = schritte.schritt2;
    document.getElementById("schritt2-chip").textContent = schritte.chip;
    setzeSichtbar("schritte", true);
  }

  function zeigeFestlegemeldung(titel, text) {
    document.getElementById("festlegemeldung-titel").textContent = titel;
    document.getElementById("festlegemeldung-text").textContent = text;
    setzeSichtbar("festlegemeldung", true);
  }

  function sperreFormular() {
    document.querySelectorAll("#einrichtung input, #einrichtung .btn-sicht").forEach(function (elementDomElement) {
      elementDomElement.disabled = true;
    });
    const knopf = document.getElementById("anlegen");
    knopf.disabled = true;
    knopf.hidden = true;
    setzeSichtbar("neu-laden-nach-abschluss", true);
  }

  function zeigeFeldfehler(feldId, text, zustand) {
    const feld = document.getElementById(feldId);
    const meldung = document.getElementById(feldId + "-fehler");
    meldung.textContent = text;
    meldung.hidden = false;
    feld.setAttribute("aria-invalid", "true");
    setzeZustand(zustand);
    feld.focus();
  }

  function setzeFeldmeldungenZurueck() {
    ["passwort", "wiederholung"].forEach(function (feldId) {
      document.getElementById(feldId).removeAttribute("aria-invalid");
      const meldung = document.getElementById(feldId + "-fehler");
      meldung.hidden = true;
      meldung.textContent = "";
    });
    setzeSichtbar("festlegemeldung", false);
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
        const feld = document.getElementById(knopf.getAttribute("aria-controls"));
        const wirdAngezeigt = knopf.getAttribute("aria-pressed") !== "true";
        knopf.setAttribute("aria-pressed", String(wirdAngezeigt));
        if (wirdAngezeigt) {
          feld.type = "text";
          return;
        }

        feld.type = "password";
      });
    });
  }

  function setzeSichtbar(id, sichtbar) {
    document.getElementById(id).hidden = !sichtbar;
  }

  function setzeZustand(zustand) {
    document.body.dataset.zustand = zustand;
  }

  init();
}());
