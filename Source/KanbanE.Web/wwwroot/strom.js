(function () {
  "use strict";

  function oeffne(slug, beiOeffnungOderAbriss, beiInfo) {
    const strom = new EventSource("/api/ereignisse?board=" + encodeURIComponent(slug));
    let wurdeGeoeffnet = false;
    strom.addEventListener("open", function () {
      wurdeGeoeffnet = true;
      beiOeffnungOderAbriss();
    });
    strom.addEventListener("error", function () {
      if (!wurdeGeoeffnet) {
        wurdeGeoeffnet = true;
        beiOeffnungOderAbriss();
      }
    });
    strom.addEventListener("info.geaendert", beiInfo);
    return () => strom.close();
  }

  window.kanbanE.strom = { oeffne };
}());
