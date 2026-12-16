(function () {
  "use strict";

  const RECHTEEREIGNISSE = ["recht.gewaehrt", "recht.geaendert", "recht.entzogen"];
  const SPALTENEREIGNISSE = ["spalte.angelegt", "spalte.umbenannt", "spalte.geordnet", "spalte.entfernt", "spalte.eingestellt"];
  const KLASSENEREIGNISSE = ["klassen.quelle-gesetzt", "klasse.angelegt", "klasse.geaendert", "klasse.entfernt"];
  const BERICHTSEREIGNIS = "board.berichtsbasis-geaendert";
  const TERMINEREIGNISSE = ["board.termin-gesetzt", "board.termin-geaendert", "board.termin-entfernt"];
  const FEVEREREIGNIS = "board.fever-geaendert";
  const ANWENDUNGSEREIGNISSE = ["board.anwendung-gebunden", "board.anwendung-geloest"];
  const TRANSKRIPTEREIGNIS = "board.transkripte-geaendert";
  const KENNUNGSFORM = /^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$/;
  const GROESSTE_SPALTENID = 2147483647;

  // Die Tür für Rahmenwerte (Angriffsmatrix I0070 N3): ein Rahmen ist ein Weckruf, seine Werte sind Form und nie Text, den die Sicht einsetzt.
  // Erst was hier besteht, darf Adresse, Selektor oder Vergleich erreichen.
  function pruefeKennung(roh) {
    return typeof roh === "string" && KENNUNGSFORM.test(roh) ? roh.toLowerCase() : "";
  }

  function istSpaltenId(roh) {
    return typeof roh === "number" && Number.isInteger(roh) && roh >= 1 && roh <= GROESSTE_SPALTENID;
  }

  function leseRahmen(ereignis) {
    try {
      const daten = JSON.parse(ereignis.data);
      return daten !== null && typeof daten === "object" && !Array.isArray(daten) ? daten : null;
    } catch (fehler) {
      return null;
    }
  }

  // Ein Zug nennt Aufgabe und Spalte(n); jedes vorhandene Feld muss gültig sein, sonst ist der ganze Rahmen verworfen (still, ohne Ausnahme).
  // Alle anderen Felder des Rahmens (Art, Board, Zeit, Unbekanntes) bleiben ungelesen.
  function leseZug(ereignis) {
    const daten = leseRahmen(ereignis);
    if (daten === null) {
      return null;
    }

    const aufgabe = pruefeKennung(daten.aufgabe);
    const hatVonSpalte = Object.hasOwn(daten, "vonSpalte");
    const vonSpalteIstGueltig = !hatVonSpalte || istSpaltenId(daten.vonSpalte);
    const istGueltig = aufgabe !== "" && istSpaltenId(daten.spalte) && vonSpalteIstGueltig;
    if (!istGueltig) {
      return null;
    }

    return { art: ereignis.type, aufgabe, spalte: daten.spalte, vonSpalte: hatVonSpalte ? daten.vonSpalte : null };
  }

  // weitere.beiRechten: ein Rechteereignis des Boards; weitere.beiZugriffsende: der Schlussrahmen „zugriff.beendet“
  // oder ein endgültig geschlossener Strom nach erfolgreicher Öffnung (etwa 404 beim Wiederverbinden).
  function oeffne(slug, beiOeffnungOderAbriss, beiInfo, weitere = {}) {
    const strom = new EventSource("/api/ereignisse?board=" + encodeURIComponent(slug));
    // Ein Strom gehört der Sitzung, in der er geöffnet wurde (I0255, ADR-0095 Nachtrag): beim Sitzungsende wird er geschlossen, und ein Rahmen, der dennoch eintrifft, ruft nichts mehr.
    const sitzungsende = window.kanbanE.sitzungsende;
    const epoche = sitzungsende.epoche();
    const schliesseBeimSitzungsende = () => strom.close();
    sitzungsende.abbruchsignal().addEventListener("abort", schliesseBeimSitzungsende, { once: true });
    const hoere = (art, zuhoerer) => strom.addEventListener(art, function (ereignis) {
      if (sitzungsende.epoche() === epoche) {
        zuhoerer(ereignis);
      }
    });
    let wurdeGeoeffnet = false;
    let warSchonOffen = false;
    hoere("open", function () {
      wurdeGeoeffnet = true;
      warSchonOffen = true;
      beiOeffnungOderAbriss();
    });
    hoere("error", function () {
      if (!wurdeGeoeffnet) {
        wurdeGeoeffnet = true;
        beiOeffnungOderAbriss();
      }

      const istEndgueltigZu = warSchonOffen && strom.readyState === EventSource.CLOSED;
      if (istEndgueltigZu && weitere.beiZugriffsende) {
        weitere.beiZugriffsende(false);
      }
    });
    hoere("info.geaendert", beiInfo);
    if (weitere.beiTitel) hoere("board.umbenannt", weitere.beiTitel);
    if (weitere.beiPlatzentfernung) hoere("board.platz-entfernt", weitere.beiPlatzentfernung);
    // Der Weckruf eines Sammelaufrufs (I0036): Board und Zahl, nie eine Kennung. Die Zahl wird nicht gebraucht; der Weckruf heißt „lies das Board einmal neu“, auch bei kaputten Daten.
    if (weitere.beiAufgabenmenge) {
      // Zwei Arten, ein Weckruf: Änderung vieler Aufgaben (I0036) und Anlage einer Liste (I0096). Die Anlage trägt ebenso nur Board und Zahl.
      for (const art of ["aufgaben.geaendert", "aufgaben.angelegt"]) {
        hoere(art, () => weitere.beiAufgabenmenge());
      }
    }
    // Nur diese fünf Arten der Spalten laden die Spaltenstruktur nach; „spalte.archiviert“ (I0058) ist ein anderer Vorgang. Der Rahmen trägt nie einen Namen.
    for (const art of SPALTENEREIGNISSE) {
      hoere(art, function () {
        if (weitere.beiSpalten) weitere.beiSpalten();
      });
    }
    // Die vier Arten der Klassen des Boards: ein Weckruf ohne Inhalt, der Reiter und die Sicht lesen den Stand nach. Der Rahmen trägt nie eine Bezeichnung.
    for (const art of KLASSENEREIGNISSE) {
      hoere(art, function () {
        if (weitere.beiKlassen) weitere.beiKlassen();
      });
    }
    // Der Weckruf der Berichtsbasis („Rechnen ab“, „Erledigt heißt“): ohne Inhalt, der Reiter liest Stand und Spalten nach.
    hoere(BERICHTSEREIGNIS, function () {
      if (weitere.beiBerichte) weitere.beiBerichte();
    });
    // Die drei Arten der Termine des Boards: ein Weckruf ohne Inhalt, der Reiter liest den Stand nach. Der Rahmen trägt nie Name oder Datum.
    for (const art of TERMINEREIGNISSE) {
      hoere(art, function () {
        if (weitere.beiTermine) weitere.beiTermine();
      });
    }
    // Der Weckruf der Fever-Einstellungen: ohne Inhalt, der Abschnitt liest den Stand nach.
    hoere(FEVEREREIGNIS, function () {
      if (weitere.beiFever) weitere.beiFever();
    });
    // Die zwei Arten der Anwendungen des Boards: ein Weckruf ohne Inhalt, der Reiter und der Kopf lesen den Stand nach. Der Rahmen trägt nie ein Kürzel oder einen Namen.
    for (const art of ANWENDUNGSEREIGNISSE) {
      hoere(art, function () {
        if (weitere.beiAnwendungen) weitere.beiAnwendungen();
      });
    }
    // Der Weckruf der Transkripterfassung des Boards: ohne Inhalt, der Reiter liest den Stand nach.
    hoere(TRANSKRIPTEREIGNIS, function () {
      if (weitere.beiTranskripten) weitere.beiTranskripten();
    });
    hoere("aufgabe.fortschritt", function (ereignis) {
      const kennung = pruefeKennung(leseRahmen(ereignis)?.aufgabe);
      if (kennung !== "" && weitere.beiFortschritt) {
        weitere.beiFortschritt(kennung);
      }
    });
    hoere("aufgabe.geaendert", function (ereignis) {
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
    for (const art of ["aufgabe.bewegt", "aufgabe.umgeordnet"]) {
      hoere(art, function (ereignis) {
        const zug = weitere.beiZug ? leseZug(ereignis) : null;
        if (zug !== null) {
          weitere.beiZug(zug);
        }
      });
    }
    hoere("aufgabe.angelegt", function (ereignis) {
      const anlage = weitere.beiAnlage ? leseZug(ereignis) : null;
      if (anlage !== null) {
        weitere.beiAnlage({ aufgabe: anlage.aufgabe, spalte: anlage.spalte });
      }
    });
    hoere("aufgabe.kommentiert", function (ereignis) {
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
    hoere("zugriff.beendet", function (ereignis) {
      strom.close();
      if (weitere.beiZugriffsende) {
        weitere.beiZugriffsende(true, ereignis.data === "{}");
      }
    });
    for (const art of RECHTEEREIGNISSE) {
      hoere(art, function () {
        if (weitere.beiRechten) {
          weitere.beiRechten();
        }
      });
    }

    return () => strom.close();
  }

  window.kanbanE.strom = { oeffne, pruefeKennung, istSpaltenId };
}());
