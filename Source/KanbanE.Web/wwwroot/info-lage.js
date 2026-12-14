(function () {
  "use strict";

  const seiten = ["oben", "unten", "links", "rechts"];
  const kanbanE = window.kanbanE;

  function lade(slug) {
    const vorgabe = { sichtbar: false, seite: "rechts", groesse: 320 };
    try {
      const roh = window.localStorage.getItem(schluessel(slug));
      if (!roh || roh.length > 256) return vorgabe;
      const lage = JSON.parse(roh);
      if (!lage || typeof lage !== "object") return vorgabe;
      if (seiten.includes(lage.seite)) vorgabe.seite = lage.seite;
      if (Number.isFinite(lage.groesse)) vorgabe.groesse = lage.groesse;
      vorgabe.sichtbar = lage.sichtbar === true;
      return vorgabe;
    } catch (fehler) {
      return vorgabe;
    }
  }

  function speichere(slug, lage) {
    try {
      window.localStorage.setItem(schluessel(slug), JSON.stringify(lage));
    } catch (fehler) {
      // Auf diesem Gerät bleibt die Lage für die Dauer der offenen Sicht wirksam.
    }
  }

  function schluessel(slug) {
    return "kanbanE.info." + slug;
  }

  kanbanE.infolage = { lade, speichere };
  // Das Sitzungsende (I0255, ADR-0095): die Lage je Gerät und Board gehört der Sitzung und wird mit dem Präfix geräumt.
  kanbanE.sitzungsende.registriereSpeicher("kanbanE.info.");
}());
