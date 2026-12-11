using Microsoft.Playwright;

namespace KanbanE.AcceptanceTests.Treiber;

internal sealed partial class BoardwechselImBrowser
{
    public Task KeinBildInOptionenAsync() => Assertions.Expect(Popover.Locator("[role=option] img")).ToHaveCountAsync(0);

    public Task<bool> LangeAdresseBrichtOhneUeberlaufUmAsync(string slug) => Popover.EvaluateAsync<bool>("""
        (popover, slug) => {
          const wurzel = document.documentElement;
          const liste = popover.querySelector('[role=listbox]');
          const adresse = [...liste.querySelectorAll('.board-adresse')].find(element => element.lastChild.textContent === slug);
          const bereich = document.createRange();
          bereich.selectNode(adresse.lastChild);
          const teile = [...bereich.getClientRects()];
          const rahmen = liste.getBoundingClientRect();
          const allesImRahmen = teile.every(teil => teil.left >= rahmen.left && teil.right <= rahmen.right);
          return teile.length > 1 && allesImRahmen && wurzel.clientWidth === 360 && wurzel.scrollWidth === 360
            && popover.scrollWidth === popover.clientWidth && liste.scrollWidth === liste.clientWidth;
        }
        """, slug);

    public async Task AdressenHabenKontrastAsync()
    {
        var kontraste = await Popover.EvaluateAsync<double[]>("""
            popover => {
              const canvas = document.createElement('canvas');
              canvas.width = canvas.height = 1;
              const pixel = canvas.getContext('2d', { willReadFrequently: true });
              function farbe(cssFarbe) {
                pixel.clearRect(0, 0, 1, 1);
                pixel.fillStyle = cssFarbe;
                pixel.fillRect(0, 0, 1, 1);
                return [...pixel.getImageData(0, 0, 1, 1).data];
              }
              function hintergrund(element) {
                for (let el = element; el; el = el.parentElement) {
                  const rgba = farbe(getComputedStyle(el).backgroundColor);
                  if (rgba[3] === 255) return rgba;
                }
                throw new Error('Kein deckender Hintergrund');
              }
              function luminanz(rgba) {
                const lineareKanaele = rgba.slice(0, 3).map(wert => {
                  const kanal = wert / 255;
                  if (kanal <= 0.04045) return kanal / 12.92;
                  return ((kanal + 0.055) / 1.055) ** 2.4;
                });
                const [rot, gruen, blau] = lineareKanaele;
                return 0.2126 * rot + 0.7152 * gruen + 0.0722 * blau;
              }
              return [...popover.querySelectorAll('.board-adresse')].map(adresse => {
                const text = luminanz(farbe(getComputedStyle(adresse).color));
                const flaeche = luminanz(hintergrund(adresse));
                return (Math.max(text, flaeche) + 0.05) / (Math.min(text, flaeche) + 0.05);
              });
            }
            """);
        Assert.That(kontraste, Has.Length.EqualTo(2));
        const double mindestkontrastFuerNormalenText = 4.5;
        Assert.That(kontraste, Is.All.GreaterThanOrEqualTo(mindestkontrastFuerNormalenText));
    }
}
