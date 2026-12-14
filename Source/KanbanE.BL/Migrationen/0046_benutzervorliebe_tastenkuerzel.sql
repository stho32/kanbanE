IF COL_LENGTH(N'dbo.Benutzervorliebe', N'Tastenkuerzel') IS NULL
BEGIN
    ALTER TABLE dbo.Benutzervorliebe
      ADD Tastenkuerzel BIT NOT NULL CONSTRAINT DF_Benutzervorliebe_Tastenkuerzel DEFAULT (1);
END;
