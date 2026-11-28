IF OBJECT_ID(N'dbo.Schemamigration', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Schemamigration
    (
        Id            INT             NOT NULL,
        Name          NVARCHAR(200)   NOT NULL,
        Pruefsumme    CHAR(64)        NOT NULL,
        EingespieltAm DATETIMEOFFSET  NOT NULL,
        DauerMs       INT             NOT NULL,
        CONSTRAINT PK_Schemamigration PRIMARY KEY (Id),
        CONSTRAINT UQ_Schemamigration_Name UNIQUE (Name)
    );
END;
