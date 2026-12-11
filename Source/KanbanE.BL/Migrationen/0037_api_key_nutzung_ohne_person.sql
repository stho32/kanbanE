-- Der Zeitpunkt „zuletzt benutzt“ wird auch bei einer Abweisung nach gültigem Key vermerkt, die Person nur bei einem zugelassenen Aufruf (R00111 K15, PO 7):
-- der erste Aufruf eines Keys kann abgewiesen sein, dann steht ein Zeitpunkt ohne Person. Umgekehrt bleibt eine Person ohne Zeitpunkt verboten.
ALTER TABLE dbo.ApiKey
DROP CONSTRAINT CK_ApiKey_Nutzung;

ALTER TABLE dbo.ApiKey
ADD CONSTRAINT CK_ApiKey_Nutzung CHECK (ZuletztAlsPersonId IS NULL OR ZuletztBenutztAm IS NOT NULL);
