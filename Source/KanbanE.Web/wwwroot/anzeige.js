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

  function beiVorlieben(ereignis) {
    const hatFokusInDerGruppe = panel.contains(document.activeElement);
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
  kanbanE.vorlieben.beobachte(beiVorlieben);
}());
