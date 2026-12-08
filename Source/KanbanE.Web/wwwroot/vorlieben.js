// Anzeige-Vorlieben des angemeldeten Benutzers im Browser (R00099, ADR-0060): der Server gewinnt, eine Wahl wirkt sofort und wird danach gesichert,
// scheitert das Sichern, kehrt die Anzeige auf den letzten bestätigten Stand zurück. Der Gerätespiegel hält nur eines der drei Wörter.
(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const thema = kanbanE.thema;
  const WEG = "/api/wer/vorlieben";
  const beobachter = [];
  let bestaetigt = null;
  let aktuell = null;
  let nummer = 0;
  let inFlug = false;
  let offen = null;
  let laeuft = false;
  let sitzung = 0;

  function istAusstehend() {
    return inFlug || offen !== null;
  }

  function benachrichtige(art) {
    beobachter.forEach(function (beobachtet) {
      beobachtet({ art: art, thema: aktuell, bestaetigt: bestaetigt, ausstehend: istAusstehend() });
    });
  }

  function zeige(wort) {
    aktuell = wort;
    thema.wendeAn(wort);
  }

  function schreibeSpiegel(wort) {
    try {
      window.localStorage.setItem(thema.SCHLUESSEL, JSON.stringify({ thema: wort }));
    } catch (fehler) {
      // Privatmodus oder volle Quota: die Anzeige bleibt für die offene Sicht wirksam, nur der erste Zug nach dem Neuladen fehlt.
    }
  }

  // Der Satz kommt vom Server (GET /api/wer): nur ein Satz, der zum Vertrag passt, ändert etwas. Sonst bleibt alles, wie es war.
  function liesSatz(satz) {
    const hatGestalt = satz !== null && typeof satz === "object" && !Array.isArray(satz) && Object.prototype.hasOwnProperty.call(satz, "thema");
    if (hatGestalt && thema.istWort(satz.thema)) {
      return satz.thema;
    }

    return null;
  }

  function anwenden(satz) {
    const wort = liesSatz(satz);
    if (wort === null || istAusstehend()) {
      return;
    }

    bestaetigt = wort;
    zeige(wort);
    schreibeSpiegel(wort);
    benachrichtige("angewendet");
  }

  // Schreibvorgänge desselben Tabs gehen in Wahlreihenfolge hinaus: eine Anfrage zur Zeit, danach nur die jüngste offene Wahl (Zwischenwahlen entfallen).
  // Die Anzeige wirkt sofort; was der Server zuletzt schreibt, ist so immer die letzte Wahl.
  async function sichere(auftrag) {
    inFlug = true;
    const antwort = await kanbanE.seite.frage(WEG, {
      method: "PATCH",
      headers: { "Accept": "application/json", "Content-Type": "application/json" },
      body: JSON.stringify({ thema: auftrag.wort })
    });
    // Die Sitzung endete während der Anfrage: die Antwort gehört dem alten Konto und berührt weder Anzeige noch Spiegel noch Meldung.
    if (auftrag.sitzung !== sitzung) {
      return;
    }

    inFlug = false;
    const gespeichert = antwort.status === 200 && liesSatz(antwort.inhalt) === auftrag.wort;
    if (gespeichert) {
      bestaetigt = auftrag.wort;
      if (!istAusstehend()) {
        benachrichtige("gespeichert");
      }

      return;
    }

    // Eine jüngere Wahl gewinnt gegen den Fehlschlag einer früheren: nur die jüngste Sicherung nimmt zurück.
    if (auftrag.nummer === nummer) {
      const zurueck = bestaetigt === null ? "system" : bestaetigt;
      zeige(zurueck);
      schreibeSpiegel(zurueck);
      benachrichtige("nicht-gespeichert");
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
    }
  }

  async function setze(feld, wort) {
    if (feld !== "thema" || !thema.istWort(wort)) {
      return;
    }

    offen = { nummer: ++nummer, wort: wort, sitzung: sitzung };
    zeige(wort);
    schreibeSpiegel(wort);
    benachrichtige("speichert");
    if (laeuft) {
      return;
    }

    const meine = sitzung;
    laeuft = true;
    try {
      while (sitzung === meine && offen !== null) {
        const auftrag = offen;
        offen = null;
        await sichere(auftrag);
      }
    } finally {
      if (sitzung === meine) {
        laeuft = false;
      }
    }
  }

  // Die Sitzung endet (Abmelden, abgelaufen): jede wartende Wahl entfällt, eine noch unterwegs befindliche Antwort wird nicht mehr beachtet.
  // Die nächste Sitzung beginnt mit leerer Reihe und ohne bestätigten Stand; ihr Satz kommt vom Server (anwenden).
  function beendeSitzung() {
    sitzung++;
    offen = null;
    inFlug = false;
    laeuft = false;
    bestaetigt = null;
  }

  // Andere Tabs desselben Browsers folgen dem Spiegel; ein Ereignis löst nie eine Sicherung aus.
  window.addEventListener("storage", function (ereignis) {
    if (ereignis.key !== thema.SCHLUESSEL) {
      return;
    }

    const wort = thema.liesSpiegel(ereignis.newValue);
    if (wort === null || istAusstehend()) {
      return;
    }

    zeige(wort);
    benachrichtige("angewendet");
  });

  kanbanE.vorlieben = {
    anwenden: anwenden,
    setze: setze,
    beendeSitzung: beendeSitzung,
    thema: function () { return aktuell; },
    beobachte: function (beobachtet) { beobachter.push(beobachtet); }
  };
}());
