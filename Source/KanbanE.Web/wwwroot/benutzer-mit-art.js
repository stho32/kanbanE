(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const bausteine = kanbanE.maskenbausteine;
  const element = id => document.getElementById(`personen-${id}`);
  const personenAnlegepfad = "/api/personen";
  const sitzungErforderlich = "anmeldung.sitzung-erforderlich";
  const kuerzelVergeben = "Dieses Kürzel ist bereits vergeben. Auch frühere Kürzel bleiben vergeben.";
  // Der Ausweg steht nur bei benutzer.kuerzel-vergeben (Art „Mensch mit Anmeldung“, nur der Superadmin): bedingt formuliert, für jedes vergebene Kürzel gleich,
  // ohne zu nennen, wem es gehört (R00059, PO 2026-12-07).
  const kuerzelVergebenMitAusweg = `${kuerzelVergeben} Gehört das Kürzel einem Menschen ohne Anmeldung, richte die Anmeldung in seiner Zeile mit „Anmeldung einrichten“ ein.`;
  const meldungen = new Map([
    ["kuerzel.ungueltig", ["kuerzel", "Das Kürzel braucht 1 bis 8 Kleinbuchstaben oder Ziffern (a–z, 0–9)."]],
    ["name.ungueltig", ["name", "Gib einen Namen mit 1 bis 200 Zeichen ohne Steuerzeichen ein."]],
    ["art.ungueltig", ["art", "Wähle „Mensch ohne Anmeldung“ oder „Agent“."]],
    ["anmeldename.ungueltig", ["anmeldename", "Verwende 1 bis 64 Zeichen: A–Z, a–z, 0–9, Punkt, Unterstrich oder Bindestrich. Beginne und ende mit einem Buchstaben oder einer Ziffer."]],
    ["passwort.zu-kurz", ["passwort", "Das Passwort ist zu kurz. Verwende mindestens 12 Zeichen."]],
    ["passwort.zu-lang", ["passwort", "Das Passwort ist zu lang. Verwende höchstens 128 Zeichen."]],
    ["benutzer.kuerzel-vergeben", ["kuerzel", kuerzelVergebenMitAusweg]],
    ["person.kuerzel-vergeben", ["kuerzel", kuerzelVergeben]],
    ["benutzer.anmeldename-vergeben", ["anmeldename", "Dieser Anmeldename ist bereits vergeben. Auch gelöschte Anmeldenamen bleiben vergeben."]],
    ["anfrage.ungueltig", ["", "Die Angaben konnten nicht verarbeitet werden. Prüfe deine Eingaben und versuche es erneut."]],
    ["anfrage.zu-langsam", ["", "Die Übertragung hat zu lange gedauert. Sende die Angaben erneut."]],
    ["person.zu-viele", ["", "Es gibt bereits 1.000 oder mehr Personen. Über diese Maske kann keine weitere Person angelegt werden."]],
    ["anfrage.zu-gross", ["", "Die Angaben sind zu umfangreich. Kürze den Namen und versuche es erneut."]],
    ["anfrage.kein-json", ["", "Die Angaben konnten nicht gelesen werden. Versuche es erneut."]],
    ["recht.fehlt", ["", "Nur der Superadmin darf Benutzer mit Anmeldung anlegen."]],
    [sitzungErforderlich, ["", "Melde dich an, um eine Anmeldung anzulegen."]]
  ]);
  const felder = ["kuerzel", "name", "art", "anmeldename", "passwort"];

  function binde(nachErfolg) {
    const dialogDomElement = element("anlegen-dialog");
    const formularDomElement = dialogDomElement.querySelector("form");
    const ausloeserDomElement = element("neu");
    const artDomElement = element("art");
    const vorschlag = bausteine.baueVorschlagsfeld({
      feldDomElement: element("passwort"),
      hilfeDomElement: element("passwort-hilfe"),
      erzeugenDomElement: element("vorschlag-erzeugen"),
      kopierenDomElement: element("vorschlag-kopieren"),
      statusDomElement: element("vorschlag-status")
    });
    let sendet = false;
    let dialogkennung = 0;
    let darfAnmeldungAnlegen = false;

    formularDomElement.addEventListener("submit", sende);
    artDomElement.addEventListener("change", wechsleArt);
    dialogDomElement.addEventListener("keydown", sendeMitEnter);
    dialogDomElement.addEventListener("cancel", brichAb);
    element("abbrechen").addEventListener("click", brichAb);
    window.addEventListener("pagehide", verwirf);
    bausteine.halteFokusImDialog(dialogDomElement);
    return { oeffne, verwirf };

    function oeffne(darf) {
      if (dialogDomElement.open) {
        return;
      }

      darfAnmeldungAnlegen = darf;
      element("art-mit-wahl").hidden = !darf;
      leereDialog();
      bausteine.oeffneDialog(dialogDomElement, element("art-ohne"));
    }

    function verwirf() {
      dialogkennung += 1;
      leereDialog();
      bausteine.schliesseDialog(dialogDomElement, null);
    }

    function leereDialog() {
      setzeSendend(false);
      element("anlegen").hidden = false;
      element("abbrechen").textContent = "Abbrechen";
      formularDomElement.reset();
      wechsleArt();
    }

    function wechsleArt() {
      const art = gewaehlteArt()?.value;
      const hatAnmeldung = art === "mit" && darfAnmeldungAnlegen;
      element("agent-hilfe").hidden = art !== "agent";
      element("anmeldefelder").hidden = !hatAnmeldung;
      if (!hatAnmeldung) {
        element("anmeldename").value = "";
        vorschlag.leere();
      }

      leereMeldungen();
    }

    function gewaehlteArt() {
      return artDomElement.querySelector("input:checked");
    }

    function brichAb(ereignis) {
      ereignis.preventDefault();
      if (sendet) {
        return;
      }

      verwirf();
      ausloeserDomElement.focus();
    }

    function sendeMitEnter(ereignis) {
      if (ereignis.key !== "Enter") {
        return;
      }

      if (ereignis.repeat) {
        ereignis.preventDefault();
        return;
      }

      if (artDomElement.contains(ereignis.target)) {
        ereignis.preventDefault();
        formularDomElement.requestSubmit();
      }
    }

    async function sende(ereignis) {
      ereignis.preventDefault();
      if (sendet || !dialogDomElement.open || element("anlegen").hidden) {
        return;
      }

      const anfrage = baueAnfrage(gewaehlteArt()?.value);
      if (!anfrage) {
        zeigeAbweisung(meldungen.get("art.ungueltig"));
        return;
      }

      const kennung = dialogkennung;
      leereMeldungen();
      setzeSendend(true);
      const antwort = await kanbanE.seite.frage(anfrage.pfad, anfrage.optionen);
      if (kennung !== dialogkennung || !dialogDomElement.open || !kanbanE.personen.istRoute()) {
        return;
      }

      setzeSendend(false);
      wendeAntwortAn(antwort, anfrage.pfad);
    }

    function baueAnfrage(art) {
      const kuerzel = element("kuerzel").value;
      const name = element("name").value;
      switch (art) {
        case "mit":
          if (!darfAnmeldungAnlegen) {
            return null;
          }
          return post("/api/benutzer", { kuerzel, name, anmeldename: element("anmeldename").value, passwort: element("passwort").value });
        case "human":
        case "agent":
          return post(personenAnlegepfad, { kuerzel, name, art });
        default:
          return null;
      }
    }

    function wendeAntwortAn(antwort, pfad) {
      switch (antwort.status) {
        case 201:
          verwirf();
          ausloeserDomElement.focus();
          nachErfolg(antwort.inhalt);
          return;
        case 401:
          verwirf();
          kanbanE.anmeldung.zeigeSitzungAbgelaufen();
          return;
        default:
          zeigeAnlegefehler(antwort, pfad);
          return;
      }
    }

    function zeigeAnlegefehler(antwort, pfad) {
      const behaeltPasswort = antwort.status === 400 || antwort.status === 408;
      if (!behaeltPasswort) {
        vorschlag.leere();
      }

      const fehltSitzung = antwort.status === 403 && antwort.inhalt.fehler === sitzungErforderlich;
      if (fehltSitzung && pfad === personenAnlegepfad) {
        zeigeAbweisung(["", "Melde dich im Browser an, um eine Person anzulegen."]);
        return;
      }

      zeigeAbweisung(meldungFuer(antwort));
      const fehltRecht = antwort.status === 403 && antwort.inhalt.fehler === "recht.fehlt";
      if (fehltRecht || fehltSitzung) {
        element("anlegen").hidden = true;
        element("abbrechen").textContent = "Schließen";
      }
    }

    function zeigeAbweisung([feld, text]) {
      if (feld === "") {
        const meldungDomElement = element("dialogmeldung");
        zeigeText(meldungDomElement, text);
        meldungDomElement.focus();
        return;
      }

      zeigeText(element(`${feld}-fehler`), text);
      const eingabeDomElement = eingabeFuer(feld);
      eingabeDomElement.setAttribute("aria-invalid", "true");
      eingabeDomElement.focus();
    }

    function eingabeFuer(feld) {
      if (feld === "art") {
        const radioDomElement = gewaehlteArt();
        if (radioDomElement && !radioDomElement.closest("[hidden]")) {
          return radioDomElement;
        }
        return element("art-ohne");
      }

      return element(feld);
    }

    function leereMeldungen() {
      element("dialogmeldung").hidden = true;
      for (const feld of felder) {
        element(`${feld}-fehler`).hidden = true;
        eingabeFuer(feld).removeAttribute("aria-invalid");
      }
      artDomElement.querySelectorAll("input[aria-invalid]").forEach(radioDomElement => radioDomElement.removeAttribute("aria-invalid"));
    }

    function setzeSendend(laeuft) {
      sendet = laeuft;
      bausteine.sperreBeimSenden(formularDomElement, laeuft);
      vorschlag.sperre(laeuft);
      const statusDomElement = element("sendestatus");
      if (laeuft) {
        statusDomElement.textContent = "Wird angelegt …";
        return;
      }
      statusDomElement.textContent = "";
    }
  }

  function post(pfad, eingaben) {
    return { pfad, optionen: {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify(eingaben)
    } };
  }

  function meldungFuer(antwort) {
    if (antwort.status === 0 || antwort.status >= 500) {
      return ["", "Das Anlegen ist fehlgeschlagen. Prüfe bei einem Verbindungsabbruch zuerst, ob die Person schon in der Liste steht."];
    }

    const bekannt = meldungen.get(antwort.inhalt.fehler);
    if (bekannt) {
      return bekannt;
    }

    return ["", "Das Anlegen ist fehlgeschlagen."];
  }

  function zeigeText(meldungDomElement, text) {
    meldungDomElement.textContent = text;
    meldungDomElement.hidden = false;
  }

  kanbanE.benutzerMitArt = { binde };
}());
