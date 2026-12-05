(function () {
  "use strict";

  function amCursor(feldtext, cursor) {
    const anfang = feldtext.slice(0, cursor).lastIndexOf(",") + 1;
    let ende = feldtext.indexOf(",", cursor);
    if (ende === -1) {
      ende = feldtext.length;
    }

    const text = feldtext.slice(anfang, ende).trim();
    const hoechstlaenge = 64;
    if (text.length === 0 || text.length > hoechstlaenge) {
      return null;
    }
    return { text: text, anfang: anfang, ende: ende };
  }

  function ersetze(feldtext, stueck, kuerzel) {
    const davor = feldtext.slice(0, stueck.anfang);
    const danach = feldtext.slice(stueck.ende);
    const andereKuerzel = (davor + danach).split(",").map(function (eintrag) {
      return eintrag.trim();
    });
    if (andereKuerzel.includes(kuerzel)) {
      if (danach === "") {
        return { text: davor + " ", cursor: davor.length + 1 };
      }
      return { text: davor + danach.slice(1), cursor: davor.length };
    }

    let bisZurWahl = kuerzel;
    if (davor !== "") {
      bisZurWahl = davor + " " + kuerzel;
    }
    if (danach === "") {
      const mitWeiteremStueck = bisZurWahl + ", ";
      return { text: mitWeiteremStueck, cursor: mitWeiteremStueck.length };
    }
    return { text: bisZurWahl + danach, cursor: bisZurWahl.length };
  }

  window.kanbanE.kuerzelstueck = { amCursor: amCursor, ersetze: ersetze };
}());
