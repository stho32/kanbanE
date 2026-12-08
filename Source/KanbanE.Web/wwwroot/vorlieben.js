// Anzeige-Vorlieben des angemeldeten Benutzers im Browser (R00099, ADR-0060): der Server gewinnt, eine Wahl wirkt sofort und wird danach gesichert,
// scheitert das Sichern, kehrt die Anzeige auf den letzten bestätigten Stand zurück. Der Gerätespiegel hält nur eines der drei Wörter.
(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const thema = kanbanE.thema;
  const WEG = "/api/wer/vorlieben";
  const beobachter = [];
  let bestaetigt = null;
  let bestaetigtNummer = 0;
  let aktuell = null;
  let nummer = 0;
  let ausstehend = 0;

  function benachrichtige(art) {
    beobachter.forEach(function (beobachtet) {
      beobachtet({ art: art, thema: aktuell, bestaetigt: bestaetigt, ausstehend: ausstehend });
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
    if (wort === null || ausstehend > 0) {
      return;
    }

    bestaetigt = wort;
    zeige(wort);
    schreibeSpiegel(wort);
    benachrichtige("angewendet");
  }

  async function setze(feld, wort) {
    if (feld !== "thema" || !thema.istWort(wort)) {
      return;
    }

    const meine = ++nummer;
    ausstehend++;
    zeige(wort);
    schreibeSpiegel(wort);
    benachrichtige("speichert");
    const antwort = await kanbanE.seite.frage(WEG, {
      method: "PATCH",
      headers: { "Accept": "application/json", "Content-Type": "application/json" },
      body: JSON.stringify({ thema: wort })
    });
    ausstehend--;
    const gespeichert = antwort.status === 200 && liesSatz(antwort.inhalt) === wort;
    if (gespeichert) {
      if (meine > bestaetigtNummer) {
        bestaetigtNummer = meine;
        bestaetigt = wort;
      }

      if (ausstehend === 0) {
        benachrichtige("gespeichert");
      }

      return;
    }

    // Eine spätere Wahl gewinnt gegen den späten Fehlschlag einer früheren: nur die jüngste Sicherung nimmt zurück.
    const istJuengste = meine === nummer;
    if (istJuengste) {
      const zurueck = bestaetigt === null ? "system" : bestaetigt;
      zeige(zurueck);
      schreibeSpiegel(zurueck);
      benachrichtige("nicht-gespeichert");
    }

    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
    }
  }

  // Andere Tabs desselben Browsers folgen dem Spiegel; ein Ereignis löst nie eine Sicherung aus.
  window.addEventListener("storage", function (ereignis) {
    if (ereignis.key !== thema.SCHLUESSEL) {
      return;
    }

    const wort = thema.liesSpiegel(ereignis.newValue);
    if (wort === null || ausstehend > 0) {
      return;
    }

    zeige(wort);
    benachrichtige("angewendet");
  });

  kanbanE.vorlieben = {
    anwenden: anwenden,
    setze: setze,
    thema: function () { return aktuell; },
    beobachte: function (beobachtet) { beobachter.push(beobachtet); }
  };
}());
