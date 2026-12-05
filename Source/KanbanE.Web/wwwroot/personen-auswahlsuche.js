(function () {
  "use strict";

  function binde(zeigeAntwort) {
    let timer;
    let kennung = 0;

    function plane(suchtext) {
      verwirf();
      const aktuelleKennung = kennung;
      const eingabepauseInMillisekunden = 250;
      timer = window.setTimeout(function () {
        return sucheJetzt(suchtext, aktuelleKennung);
      }, eingabepauseInMillisekunden);
    }

    function verwirf() {
      kennung += 1;
      window.clearTimeout(timer);
    }

    async function sucheJetzt(suchtext, suchKennung) {
      const antwort = await window.kanbanE.seite.frage("/api/personen-suche?q=" + encodeURIComponent(suchtext));
      if (suchKennung === kennung) {
        zeigeAntwort(antwort);
      }
    }

    return { plane: plane, verwirf: verwirf };
  }

  window.kanbanE.personenAuswahlsuche = { binde: binde };
}());
