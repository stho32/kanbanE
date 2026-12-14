// Anzeige-Vorlieben des angemeldeten Benutzers im Browser (R00099, ADR-0060): der Server gewinnt, eine Wahl wirkt sofort und wird danach gesichert,
// scheitert das Sichern, kehrt die Anzeige auf den letzten bestätigten Stand zurück. Der Gerätespiegel hält nur eines der drei Wörter.
(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const thema = kanbanE.thema;
  const WEG = "/api/wer/vorlieben";
  const beobachter = [];
  const themen = reihe("thema", null, "system", liesSatz, wort => {
    thema.wendeAn(wort);
    schreibeSpiegel(wort);
  });
  const tasten = reihe("tastenkuerzel", true, true, liesTastenwahl, an => kanbanE.tasten.setzeZeichenkuerzel(an));

  function reihe(feld, vorgabe, rueckfall, lies, anzeigen) {
    let bestaetigt = null;
    let aktuell = vorgabe;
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
        beobachtet({ art, feld, [feld]: aktuell, bestaetigt: bestaetigt, ausstehend: istAusstehend() });
      });
    }

    function zeige(wort) {
      aktuell = wort;
      anzeigen(wort);
    }

    function anwenden(satz) {
      const wort = lies(satz);
      if (wort === null || istAusstehend()) return;
      bestaetigt = wort;
      zeige(wort);
      benachrichtige("angewendet");
    }

    // Schreibvorgänge desselben Tabs gehen in Wahlreihenfolge hinaus: eine Anfrage zur Zeit, danach nur die jüngste offene Wahl (Zwischenwahlen entfallen).
    // Die Anzeige wirkt sofort; was der Server zuletzt schreibt, ist so immer die letzte Wahl.
    async function sichere(auftrag) {
      inFlug = true;
      let antwort;
      try {
        antwort = await kanbanE.seite.frage(WEG, {
          method: "PATCH",
          headers: { "Accept": "application/json", "Content-Type": "application/json" },
          body: JSON.stringify({ [feld]: auftrag.wort })
        });
      } catch {
        antwort = { status: 0 };
      }
      // Die Sitzung endete während der Anfrage: die Antwort gehört dem alten Konto und berührt weder Anzeige noch Spiegel noch Meldung.
      if (auftrag.sitzung !== sitzung) {
        return;
      }

      inFlug = false;
      const gespeichert = antwort.status === 200 && lies(antwort.inhalt) === auftrag.wort;
      if (gespeichert) {
        bestaetigt = auftrag.wort;
        if (!istAusstehend()) {
          benachrichtige("gespeichert");
        }

        return;
      }

      // Eine jüngere Wahl gewinnt gegen den Fehlschlag einer früheren: nur die jüngste Sicherung nimmt zurück.
      if (auftrag.nummer === nummer) {
        let zurueck = bestaetigt;
        if (zurueck === null) zurueck = rueckfall;
        zeige(zurueck);
        benachrichtige("nicht-gespeichert");
      }

      if (antwort.status === 401) {
        kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      }
    }

    async function setze(wort) {
      offen = { nummer: ++nummer, wort: wort, sitzung: sitzung };
      zeige(wort);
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

    function spiegel(wort) {
      aktuell = wort;
      benachrichtige("angewendet");
    }

    return { anwenden, setze, beendeSitzung, istAusstehend, spiegel, aktuell: () => aktuell };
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

  function liesTastenwahl(satz) {
    if (typeof satz?.tastenkuerzel === "boolean") return satz.tastenkuerzel;
    return null;
  }

  function anwenden(satz) {
    themen.anwenden(satz);
    if (liesTastenwahl(satz) !== null) tasten.anwenden(satz);
  }

  function beendeSitzung() {
    themen.beendeSitzung();
    tasten.beendeSitzung();
    if (kanbanE.tasten) tasten.anwenden({ tastenkuerzel: true });
  }

  // Andere Tabs desselben Browsers folgen dem Spiegel; ein Ereignis löst nie eine Sicherung aus.
  window.addEventListener("storage", function (ereignis) {
    if (ereignis.key !== thema.SCHLUESSEL) {
      return;
    }

    const wort = thema.liesSpiegel(ereignis.newValue);
    if (wort === null || themen.istAusstehend()) {
      return;
    }

    thema.wendeAn(wort);
    themen.spiegel(wort);
  });

  kanbanE.vorlieben = {
    anwenden,
    setze(feld, wort) {
      if (feld === "thema" && thema.istWort(wort)) return themen.setze(wort);
    },
    beendeSitzung,
    thema: themen.aktuell,
    tastenkuerzel: tasten.aktuell,
    waehleTastenkuerzel(an) {
      if (typeof an === "boolean") return tasten.setze(an);
    },
    beobachte: function (beobachtet) { beobachter.push(beobachtet); }
  };
  window.kanbanE.sitzungsende.registriere("vorlieben", beendeSitzung);
}());
