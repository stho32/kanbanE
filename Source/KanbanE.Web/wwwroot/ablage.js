(function () {
  "use strict";

  const kanbanE = window.kanbanE;
  const seite = kanbanE.seite;
  const formular = document.getElementById("ablage-formular");
  const feld = document.getElementById("ablagepfad");
  const knopf = document.getElementById("ablage-speichern");
  const hilfe = document.getElementById("ablage-hilfe");
  const meldung = document.getElementById("ablage-meldung");
  const feldfehler = document.getElementById("ablage-fehler");
  const PFADHILFE = "Absoluter Pfad auf dem Server, zum Beispiel /srv/kanbane/ablage.";

  let kennung = 0;
  let ablageFehlt = false;
  let fuerSuperadmin = false;
  let sendet = false;

  function merkeOffen(fehlt) {
    ablageFehlt = fehlt;
  }

  function zeige(anmeldename) {
    verwirf();
    merkeOffen(true);
    fuerSuperadmin = anmeldename === "superadmin";
    kanbanE.anmeldung.zeigeKonto(anmeldename, true);
    seite.zeigeNur(["kopf-einrichtung", "schritte", "weg"]);
    zeigeSchritte(false);
    formular.hidden = false;
    seite.setzeSichtbar("ablage-fertig", false);
    seite.setzeTitel("Erster Start");
    seite.setzeZustand("ablage");

    if (!fuerSuperadmin) {
      zeigeFehlendesRecht();
    } else if (window.matchMedia("(pointer: coarse)").matches) {
      // Auf Touch landet der Fokus auf der Überschrift des Schritts: ein Feld öffnete die Bildschirmtastatur.
      document.getElementById("schritt2-titel").focus();
    } else {
      feld.focus();
    }
  }

  function verwirf() {
    kennung += 1;
    feld.value = "";
    fordereNeueEingabe();
    zeigeSendend(false);
    sperreAblageOhneRecht(false);
  }

  async function sende(ereignis) {
    ereignis.preventDefault();
    if (sendet || !ablageFehlt || !fuerSuperadmin) {
      return;
    }

    const nummer = ++kennung;
    fordereNeueEingabe();
    zeigeSendend(true);
    const antwort = await seite.frage("/api/einrichtung/ablage", {
      method: "POST",
      headers: { "Content-Type": "application/json", Accept: "application/json" },
      body: JSON.stringify({ pfad: feld.value })
    }, 15000);

    if (nummer !== kennung) {
      return;
    }
    zeigeSendend(false);
    zeigeAusgang(antwort);
  }

  function zeigeAusgang(antwort) {
    const code = antwort.inhalt.fehler;
    if (antwort.status === 200 || code === "ablage.bereits-festgelegt") {
      zeigeErfolg(antwort.inhalt.pfad);
      return;
    }
    if (antwort.status === 401) {
      kanbanE.anmeldung.zeigeSitzungAbgelaufen();
      return;
    }
    if (code === "recht.fehlt") {
      zeigeFehlendesRecht();
      return;
    }

    const gruende = {
      "ablage.pfad-ungueltig": "Ungültiger Pfad: Nenne einen absoluten Ordnerpfad auf dem Server, zum Beispiel /srv/kanbane/ablage.",
      "ablage.nicht-vorhanden": "Nicht vorhanden: Diesen Ordner gibt es auf dem Server nicht. Lege ihn vorher an.",
      "ablage.kein-ordner": "Kein Ordner: Dieser Pfad zeigt auf eine Datei. Nenne einen Ordner.",
      "ablage.nicht-erlaubt": "Nicht erlaubt: Diesen Ordner darfst du nicht als Ablage wählen. Nimm einen anderen.",
      "ablage.nicht-schreibbar": "Nicht beschreibbar: kanbanE kann in diesem Ordner nicht anlegen, schreiben oder löschen. Prüfe die Rechte des Ordners und ob der Datenträger erreichbar ist."
    };
    if (antwort.status === 400 && Object.hasOwn(gruende, code)) {
      feldfehler.textContent = gruende[code];
      feldfehler.hidden = false;
      feld.setAttribute("aria-invalid", "true");
      feld.setAttribute("aria-describedby", "ablage-hilfe ablage-fehler");
    } else {
      meldung.textContent = "Das Festlegen hat nicht geklappt. Bitte erneut versuchen.";
      meldung.hidden = false;
    }
    feld.focus();
  }

  function fordereNeueEingabe() {
    feldfehler.hidden = true;
    meldung.hidden = true;
    feld.removeAttribute("aria-invalid");
    feld.setAttribute("aria-describedby", "ablage-hilfe");
  }

  function zeigeSendend(laeuft) {
    sendet = laeuft;
    kanbanE.maskenbausteine.sperreBeimSenden(formular, sendet);
    if (sendet) {
      knopf.textContent = "Wird geprüft …";
      hilfe.textContent = "kanbanE prüft den Ordner: Es legt eine Probedatei an, liest sie und löscht sie wieder. Das dauert höchstens 10 Sekunden.";
    } else {
      knopf.textContent = "Speichern und loslegen";
      hilfe.textContent = PFADHILFE;
    }
  }

  function zeigeFehlendesRecht() {
    meldung.textContent = "Nur der Superadmin legt den Ablageordner fest. Melde dich als superadmin an, um die Einrichtung abzuschließen.";
    meldung.hidden = false;
    sperreAblageOhneRecht(true);
    meldung.focus();
  }

  function sperreAblageOhneRecht(istGesperrt) {
    feld.disabled = istGesperrt;
    knopf.disabled = istGesperrt;
  }

  function zeigeErfolg(pfad) {
    merkeOffen(false);
    window.history.replaceState(null, "", "#/");
    kanbanE.anmeldung.zeigeKonto("superadmin", false, true, null, true);
    zeigeSchritte(true);
    formular.hidden = true;
    seite.setzeSichtbar("ablage-fertig", true);
    document.getElementById("ablage-vermerk").textContent = pfad || "";
    let status = "Der Ablageordner ist bereits festgelegt.";
    if (pfad) {
      status = "Ablageordner festgelegt: " + pfad;
    }
    document.getElementById("ablage-status-text").textContent = status;
    seite.setzeSichtbar("ablage-status", true);
    seite.setzeSichtbar("startseite", true);
    seite.setzeZustand("ablage-erledigt");
    document.getElementById("startseite-titel").focus();
  }

  function zeigeSchritte(fertig) {
    const kopf = document.getElementById("kopfzusatz");
    kopf.textContent = "erster Start";
    kopf.hidden = false;
    const lead = document.getElementById("lead");
    if (fertig) {
      lead.textContent = "Die Einrichtung ist abgeschlossen.";
    } else {
      lead.textContent = "Das Passwort ist festgelegt. Jetzt fehlt der Ordner, in dem kanbanE Anhänge und Transkripte ablegt.";
    }
    lead.hidden = false;
    seite.setzeSichtbar("einrichtung", false);
    seite.setzeSichtbar("fertig", true);
    document.getElementById("schritt1-nr").textContent = "Schritt 1 · erledigt";
    document.getElementById("schritt1-stand").classList.remove("an");
    const erster = document.getElementById("schritt1-zusatz");
    erster.textContent = "erledigt";
    erster.classList.add("ok");

    document.getElementById("schritt2").classList.remove("wartet");
    document.getElementById("schritt2").removeAttribute("aria-disabled");
    document.getElementById("schritt2-chip").hidden = true;
    document.getElementById("schritt2-stand").classList.toggle("an", !fertig);
    const zweiter = document.getElementById("schritt2-zusatz");
    zweiter.classList.toggle("ok", fertig);
    if (fertig) {
      zweiter.textContent = "erledigt";
      document.getElementById("schritt2-nr").textContent = "Schritt 2 · erledigt";
    } else {
      zweiter.textContent = "in Arbeit";
      document.getElementById("schritt2-nr").textContent = "Schritt 2";
    }
  }

  formular.addEventListener("submit", sende);
  kanbanE.ablage = { zeige, verwirf, merkeOffen, istOffen: () => ablageFehlt };
  window.kanbanE.sitzungsende.registriere("ablage", verwirf);
}());
