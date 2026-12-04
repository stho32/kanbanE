(function () {
  "use strict";

  const RECHTEEREIGNISSE = ["recht.gewaehrt", "recht.geaendert", "recht.entzogen"];

  // weitere.beiRechten: ein Rechteereignis des Boards; weitere.beiZugriffsende: der Schlussrahmen „zugriff.beendet“
  // oder ein endgültig geschlossener Strom nach erfolgreicher Öffnung (etwa 404 beim Wiederverbinden).
  function oeffne(slug, beiOeffnungOderAbriss, beiInfo, weitere = {}) {
    const strom = new EventSource("/api/ereignisse?board=" + encodeURIComponent(slug));
    let wurdeGeoeffnet = false;
    let warSchonOffen = false;
    strom.addEventListener("open", function () {
      wurdeGeoeffnet = true;
      warSchonOffen = true;
      beiOeffnungOderAbriss();
    });
    strom.addEventListener("error", function () {
      if (!wurdeGeoeffnet) {
        wurdeGeoeffnet = true;
        beiOeffnungOderAbriss();
      }

      const istEndgueltigZu = warSchonOffen && strom.readyState === EventSource.CLOSED;
      if (istEndgueltigZu && weitere.beiZugriffsende) {
        weitere.beiZugriffsende(false);
      }
    });
    strom.addEventListener("info.geaendert", beiInfo);
    strom.addEventListener("aufgabe.geaendert", function (ereignis) {
      if (!weitere.beiAufgabe) {
        return;
      }

      let daten = {};
      try {
        daten = JSON.parse(ereignis.data);
      } catch (fehler) {
        return;
      }

      if (typeof daten?.aufgabe === "string") {
        weitere.beiAufgabe(daten.aufgabe);
      }
    });
    strom.addEventListener("aufgabe.kommentiert", function (ereignis) {
      if (!weitere.beiKommentar) {
        return;
      }

      let daten = {};
      try {
        daten = JSON.parse(ereignis.data);
      } catch (fehler) {
        return;
      }

      if (typeof daten.aufgabe === "string") {
        weitere.beiKommentar(daten.aufgabe);
      }
    });
    strom.addEventListener("zugriff.beendet", function () {
      strom.close();
      if (weitere.beiZugriffsende) {
        weitere.beiZugriffsende(true);
      }
    });
    for (const art of RECHTEEREIGNISSE) {
      strom.addEventListener(art, function () {
        if (weitere.beiRechten) {
          weitere.beiRechten();
        }
      });
    }

    return () => strom.close();
  }

  window.kanbanE.strom = { oeffne };
}());
