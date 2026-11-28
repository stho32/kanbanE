CREATE TABLE dbo.Benutzer
(
    Id                  INT             NOT NULL IDENTITY(1, 1),
    Anmeldename         NVARCHAR(64)    NOT NULL,
    Kuerzel             NVARCHAR(8)     NOT NULL,
    Name                NVARCHAR(200)   NOT NULL,
    PasswortHash        VARCHAR(200)    NOT NULL,
    IstSuperadmin       BIT             NOT NULL,
    MussPasswortAendern BIT             NOT NULL,
    AngelegtAm          DATETIMEOFFSET  NOT NULL,
    CONSTRAINT PK_Benutzer PRIMARY KEY (Id),
    CONSTRAINT UQ_Benutzer_Anmeldename UNIQUE (Anmeldename)
);

CREATE UNIQUE INDEX UX_Benutzer_EinSuperadmin
    ON dbo.Benutzer (IstSuperadmin)
 WHERE IstSuperadmin = 1;

CREATE TABLE dbo.Sitzung
(
    IdHash         CHAR(64)        NOT NULL,
    BenutzerId     INT             NOT NULL,
    Beginn         DATETIMEOFFSET  NOT NULL,
    ZuletztGesehen DATETIMEOFFSET  NOT NULL,
    Ablauf         DATETIMEOFFSET  NOT NULL,
    CONSTRAINT PK_Sitzung PRIMARY KEY (IdHash),
    CONSTRAINT FK_Sitzung_Benutzer FOREIGN KEY (BenutzerId) REFERENCES dbo.Benutzer (Id)
);
