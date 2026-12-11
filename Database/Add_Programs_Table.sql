/* Run once on an existing SimsDb: adds the Programs table used by "Programs" management. */
USE SimsDb;
GO
IF OBJECT_ID(N'dbo.Programs', N'U') IS NULL
    CREATE TABLE dbo.Programs (
        Name      NVARCHAR(50) NOT NULL CONSTRAINT PK_Programs PRIMARY KEY,
        CreatedAt DATETIME2    NOT NULL CONSTRAINT DF_Programs_CreatedAt DEFAULT SYSDATETIME()
    );
GO
INSERT INTO dbo.Programs (Name)
SELECT d.Name FROM (VALUES (N'Computing'), (N'Business'), (N'Graphic Design'), (N'Hospitality Management')) AS d(Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Programs p WHERE p.Name = d.Name);
GO
INSERT INTO dbo.Programs (Name)
SELECT DISTINCT x.Program FROM (SELECT Program FROM dbo.Students UNION SELECT Program FROM dbo.Courses) AS x
WHERE NOT EXISTS (SELECT 1 FROM dbo.Programs p WHERE p.Name = x.Program);
GO
