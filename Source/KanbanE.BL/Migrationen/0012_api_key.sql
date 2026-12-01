CREATE TABLE dbo.ApiKey
(
    Id              INT IDENTITY(1, 1) NOT NULL,
    KeyId           UNIQUEIDENTIFIER   NOT NULL,
    BenutzerId      INT                NOT NULL,
    Name            NVARCHAR(64)       NOT NULL,
    SchluesselHash  CHAR(64) COLLATE Latin1_General_100_BIN2 NOT NULL,
    AngelegtAm      DATETIMEOFFSET     NOT NULL,
    WiderrufenAm    DATETIMEOFFSET     NULL,
    CONSTRAINT PK_ApiKey PRIMARY KEY CLUSTERED (Id),
    CONSTRAINT UQ_ApiKey_KeyId UNIQUE (KeyId),
    CONSTRAINT UQ_ApiKey_SchluesselHash UNIQUE (SchluesselHash),
    CONSTRAINT FK_ApiKey_Benutzer FOREIGN KEY (BenutzerId) REFERENCES dbo.Benutzer (Id)
);

CREATE UNIQUE INDEX UX_ApiKey_AktiverName ON dbo.ApiKey (BenutzerId, Name)
WHERE WiderrufenAm IS NULL;

CREATE INDEX IX_ApiKey_BenutzerId ON dbo.ApiKey (BenutzerId);
