(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const istGueltigerSlug = kanbanE.boardEintrag.istGueltigerSlug;

  function binde(praefix, { istOffen, beiErfolg, beiGeschlossenemFehler }) {
    const element = id => document.getElementById(praefix + id);
    const formularDomElement = element("anlegen");
    const titelDomElement = element("titel");
    const meldungDomElement = element("fehler");
    const absendenDomElement = element("absenden");
    const ansageDomElement = element("ansage");
    let anfrageLaeuft = false;
    let laufendeKennung = 0;

    async function beimAbsenden(ereignis) {
      ereignis.preventDefault();
      if (anfrageLaeuft || !istOffen()) {
        return;
      }

      laufendeKennung += 1;
      const kennung = laufendeKennung;
      const titel = titelDomElement.value;
      leereFehler();
      zeigeLaufendeAnfrage(true);
      const antwort = await fordereBoardAn(titel);
      if (kennung !== laufendeKennung) {
        return;
      }

      zeigeLaufendeAnfrage(false);
      zeigeAnlegeausgang(antwort);
    }

    function fordereBoardAn(titel) {
      const FRIST_IN_MILLISEKUNDEN = 15000;
      return kanbanE.seite.frage("/api/boards", {
        method: "POST",
        headers: { "Content-Type": "application/json", Accept: "application/json" },
        body: JSON.stringify({ titel: titel })
      }, FRIST_IN_MILLISEKUNDEN);
    }

    function zeigeLaufendeAnfrage(laeuft) {
      anfrageLaeuft = laeuft;
      kanbanE.maskenbausteine.sperreBeimSenden(formularDomElement, laeuft, true);
      if (laeuft) {
        absendenDomElement.textContent = "Wird angelegt …";
        ansageDomElement.textContent = "Board wird angelegt …";
      } else {
        absendenDomElement.textContent = "Anlegen";
        ansageDomElement.textContent = "";
      }
    }

    function zeigeAnlegeausgang(antwort) {
      const { status, inhalt } = antwort;
      const warOffen = istOffen();
      if (status === 201 && istGueltigesBoard(inhalt)) {
        beiErfolg(inhalt, warOffen);
        return;
      }

      if (status === 401 && inhalt.fehler === "anmeldung.erforderlich") {
        kanbanE.anmeldung.zeigeAnmeldeseite();
        return;
      }

      const meldung = beurteileFehler(status, inhalt);
      zeigeFehler(meldung, warOffen);
    }

    function zeigeFehler(meldung, warOffen) {
      meldungDomElement.hidden = false;
      meldungDomElement.classList.toggle("neutral", meldung.neutral === true);
      meldungDomElement.textContent = meldung.text;
      if (meldung.slug) {
        const slugDomElement = document.createElement("span");
        slugDomElement.className = "mono";
        slugDomElement.textContent = meldung.slug;
        meldungDomElement.append(slugDomElement, ".");
      }

      if (meldung.amFeld) {
        titelDomElement.setAttribute("aria-invalid", "true");
        titelDomElement.setAttribute("aria-describedby", praefix + "titel-hilfe " + meldungDomElement.id);
      }

      if (!warOffen) {
        beiGeschlossenemFehler?.();
        return;
      }

      (meldung.amFeld ? titelDomElement : meldungDomElement).focus();
    }

    function leereFehler() {
      meldungDomElement.hidden = true;
      meldungDomElement.classList.remove("neutral");
      meldungDomElement.textContent = "";
      titelDomElement.removeAttribute("aria-invalid");
      titelDomElement.setAttribute("aria-describedby", praefix + "titel-hilfe");
    }

    function verwirf() {
      laufendeKennung++;
      zeigeLaufendeAnfrage(false);
      titelDomElement.value = "";
      leereFehler();
    }

    formularDomElement.addEventListener("submit", beimAbsenden);
    titelDomElement.addEventListener("input", leereFehler);
    return { verwirf, leereFehler, sendet: () => anfrageLaeuft };
  }

  function istGueltigesBoard(board) {
    return istGueltigerSlug(board.slug) && typeof board.titel === "string" && board.titel.length > 0;
  }

  function beurteileFehler(status, inhalt) {
    const adresseVergeben = status === 409 && inhalt.fehler === "board.adresse-vergeben" && istGueltigerSlug(inhalt.slug);
    if (adresseVergeben) {
      return { text: "Es gibt schon ein Board unter der Adresse ", slug: inhalt.slug, amFeld: true };
    }

    if (status === 400) {
      return titelFehler(inhalt.fehler);
    }

    if ([403, 409, 413, 415].includes(status)) {
      return bestaetigterFehlschlag();
    }

    return {
      text: "Das Anlegen konnte nicht bestätigt werden. Das Board kann trotzdem angelegt worden sein.",
      amFeld: false,
      neutral: true
    };
  }

  function titelFehler(grund) {
    switch (grund) {
      case "board.titel-leer":
        return { text: "Bitte einen Titel eingeben.", amFeld: true };
      case "board.titel-zu-lang":
        return { text: "Der Titel ist zu lang — höchstens 100 Zeichen.", amFeld: true };
      case "board.titel-ohne-adresse":
        return { text: "Aus diesem Titel entsteht keine Adresse — er braucht mindestens einen der Buchstaben a–z, ä, ö, ü, ß oder eine Ziffer.", amFeld: true };
      case "board.titel-ungueltig":
        return { text: "Gib einen Titel mit 1 bis 100 Zeichen ohne Steuerzeichen ein.", amFeld: true };
      default:
        return bestaetigterFehlschlag();
    }
  }

  function bestaetigterFehlschlag() {
    return { text: "Das Anlegen hat nicht geklappt. Bitte erneut versuchen.", amFeld: false };
  }

  kanbanE.anlegeformular = { binde, titelFehler, istGueltigesBoard };
}());
