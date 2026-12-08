ALTER TABLE dbo.ApiKey
ADD ZuletztBenutztAm DATETIMEOFFSET(0) NULL,
    ZuletztAlsPersonId INT NULL,
    CONSTRAINT FK_ApiKey_ZuletztAlsPerson FOREIGN KEY (ZuletztAlsPersonId) REFERENCES dbo.Person (Id),
    CONSTRAINT CK_ApiKey_Nutzung CHECK
    (
        (ZuletztBenutztAm IS NULL AND ZuletztAlsPersonId IS NULL)
        OR (ZuletztBenutztAm IS NOT NULL AND ZuletztAlsPersonId IS NOT NULL)
    );
