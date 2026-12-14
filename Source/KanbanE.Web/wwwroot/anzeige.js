// Der Eintrag „Anzeige“ im Kontomenü (R00099, Artboard D0018 #anzeige): eine nicht-modale Fläche am Kontoknopf mit der Radiogruppe „Thema“.
// Jede Wahl wirkt sofort (kanbanE.vorlieben.setze); die Fläche kennt nur die vier festen Texte, nie Text oder Wert vom Server.
(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const TEXT_SPEICHERT = "Thema wird gespeichert …";
  const panel = document.getElementById("anzeige-panel");
  const eintrag = document.getElementById("anzeige-oeffnen");
  const kontoknopf = document.getElementById("kontoknopf");
  const speicher = document.getElementById("anzeige-speicher");
  const meldung = document.getElementById("anzeige-meldung");
  const streifen = document.getElementById("anzeige-streifen");
  const radios = Array.from(panel.querySelectorAll("input[name=anzeige-thema]"));
  let nichtGespeichert = false;
  const hilfe = document.getElementById("kuerzelhilfe");
  const schalter = document.querySelectorAll(".zeichentasten");
  const kurzbefehle = Array.from(document.querySelectorAll("[aria-keyshortcuts]"))
    .filter(element => element.ariaKeyShortcuts.length === 1)
    .map(element => [element, element.ariaKeyShortcuts]);
  let tastenfehler = false;

  function istOffen() {
    return !panel.hidden;
  }

  function zeigeWahl() {
    const wort = kanbanE.vorlieben.thema() === null ? "system" : kanbanE.vorlieben.thema();
    radios.forEach(function (radio) {
      radio.checked = radio.value === wort;
    });
  }

  function aktualisiereMeldungen() {
    zeigeTastenfehler();
    meldung.hidden = !(nichtGespeichert && istOffen());
    streifen.hidden = !(nichtGespeichert && !istOffen());
  }

  function oeffne() {
    kanbanE.anmeldung.schliesseKontomenue();
    zeigeWahl();
    panel.hidden = false;
    eintrag.setAttribute("aria-expanded", "true");
    aktualisiereMeldungen();
    const gewaehlt = radios.find(function (radio) { return radio.checked; });
    gewaehlt.focus();
  }

  function schliesse(mitFokus) {
    if (!istOffen()) {
      return;
    }

    panel.hidden = true;
    eintrag.setAttribute("aria-expanded", "false");
    aktualisiereMeldungen();
    if (mitFokus) {
      kontoknopf.focus();
    }
  }

  function zeigeTastenfehler() {
    let ziel = document.querySelector(".streifen.tastenfehler");
    if (istOffen()) ziel = panel.querySelector(".tastenfehler");
    if (hilfe.open) ziel = hilfe.querySelector(".tastenfehler");
    document.querySelectorAll(".tastenfehler").forEach(element => {
      element.hidden = !tastenfehler || element !== ziel;
      if (!element.hidden) {
        let text = "Tastenkürzel bleiben aus.";
        if (kanbanE.vorlieben.tastenkuerzel()) text = "Tastenkürzel bleiben an.";
        element.querySelector("span").textContent = text;
      }
    });
  }

  function zeigeTastenwahl(ereignis) {
    const an = kanbanE.vorlieben.tastenkuerzel();
    let wort = "aus";
    if (an) wort = "an";
    for (const knopf of schalter) {
      knopf.setAttribute("aria-checked", String(an));
      knopf.querySelector("span").textContent = wort;
    }
    for (const [element, taste] of kurzbefehle) {
      if (an) element.setAttribute("aria-keyshortcuts", taste);
      else element.removeAttribute("aria-keyshortcuts");
    }
    let name = "Tastenkürzel";
    if (an) name += ", Kürzel ?";
    document.getElementById("kuerzelhilfe-oeffnen").setAttribute("aria-label", name);
    tastenfehler = ereignis.art === "nicht-gespeichert";
    zeigeTastenfehler();
  }

  function beiVorlieben(ereignis) {
    if (ereignis.feld === "tastenkuerzel") return zeigeTastenwahl(ereignis);
    const hatFokusInDerGruppe = radios.includes(document.activeElement);
    if (ereignis.art === "speichert") {
      nichtGespeichert = false;
      speicher.textContent = TEXT_SPEICHERT;
    }

    if (ereignis.art === "gespeichert") {
      speicher.textContent = "";
    }

    if (ereignis.art === "nicht-gespeichert") {
      nichtGespeichert = true;
      speicher.textContent = "";
    }

    zeigeWahl();
    aktualisiereMeldungen();
    const mussFokusNachfuehren = ereignis.art === "nicht-gespeichert" && hatFokusInDerGruppe && radios.every(function (radio) { return radio !== document.activeElement || !radio.checked; });
    if (mussFokusNachfuehren) {
      radios.find(function (radio) { return radio.checked; }).focus();
    }
  }

  eintrag.addEventListener("click", oeffne);
  document.getElementById("anzeige-schliessen").addEventListener("click", function () {
    schliesse(true);
  });
  panel.addEventListener("keydown", function (ereignis) {
    if (ereignis.key === "Escape") {
      ereignis.preventDefault();
      schliesse(true);
    }
  });
  radios.forEach(function (radio) {
    radio.addEventListener("change", function () {
      kanbanE.vorlieben.setze("thema", radio.value);
    });
  });
  kontoknopf.addEventListener("click", function () {
    schliesse(false);
  });
  document.addEventListener("click", function (ereignis) {
    const liegtImKonto = document.getElementById("konto").contains(ereignis.target);
    if (!liegtImKonto) {
      schliesse(false);
    }
  });
  for (const knopf of schalter) {
    knopf.addEventListener("click", () => kanbanE.vorlieben.waehleTastenkuerzel(!kanbanE.vorlieben.tastenkuerzel()));
  }
  hilfe.addEventListener("toggle", zeigeTastenfehler);
  kanbanE.vorlieben.beobachte(beiVorlieben);
}());
