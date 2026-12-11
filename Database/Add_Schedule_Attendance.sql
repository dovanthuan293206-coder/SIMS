/* =====================================================================
   Run once on SimsDb (after SIMS_Database.sql, or on an existing database).
   Adds: Courses.FacultyId (lecturer of the course), ClassSessions (weekly timetable), Attendance.
   Safe to run again: every step checks whether it was already done.
   ===================================================================== */
USE SimsDb;
GO

-- 1) lecturer of a course (NULL = not assigned)
IF COL_LENGTH(N'dbo.Courses', N'FacultyId') IS NULL
    ALTER TABLE dbo.Courses ADD FacultyId INT NULL;
GO
IF OBJECT_ID(N'FK_Courses_Users', N'F') IS NULL
    ALTER TABLE dbo.Courses ADD CONSTRAINT FK_Courses_Users
        FOREIGN KEY (FacultyId) REFERENCES dbo.Users (Id) ON DELETE SET NULL;
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Courses_FacultyId' AND object_id = OBJECT_ID(N'dbo.Courses'))
    CREATE INDEX IX_Courses_FacultyId ON dbo.Courses (FacultyId);
GO

-- 2) weekly timetable: DayOfWeek uses the .NET numbering (0 = Sunday ... 6 = Saturday)
IF OBJECT_ID(N'dbo.ClassSessions', N'U') IS NULL
    CREATE TABLE dbo.ClassSessions (
        Id        INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_ClassSessions PRIMARY KEY,
        CourseId  NVARCHAR(10) NOT NULL CONSTRAINT FK_ClassSessions_Courses REFERENCES dbo.Courses (CourseId) ON DELETE CASCADE,
        DayOfWeek INT          NOT NULL CONSTRAINT CK_ClassSessions_Day CHECK (DayOfWeek BETWEEN 0 AND 6),
        StartTime TIME(0)      NOT NULL,
        EndTime   TIME(0)      NOT NULL,
        Room      NVARCHAR(30) NULL,
        CONSTRAINT CK_ClassSessions_Time CHECK (EndTime > StartTime)
    );
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_ClassSessions_CourseId' AND object_id = OBJECT_ID(N'dbo.ClassSessions'))
    CREATE INDEX IX_ClassSessions_CourseId ON dbo.ClassSessions (CourseId);
GO

-- 3) attendance: one row per student, course and date. Status = Present | Absent | Late | Excused
IF OBJECT_ID(N'dbo.Attendance', N'U') IS NULL
    CREATE TABLE dbo.Attendance (
        Id             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Attendance PRIMARY KEY,
        CourseId       NVARCHAR(10)  NOT NULL CONSTRAINT FK_Attendance_Courses  REFERENCES dbo.Courses  (CourseId) ON DELETE CASCADE,
        StudentId      NVARCHAR(10)  NOT NULL CONSTRAINT FK_Attendance_Students REFERENCES dbo.Students (StudentId) ON DELETE CASCADE,
        [Date]         DATE          NOT NULL,
        Status         NVARCHAR(10)  NOT NULL CONSTRAINT CK_Attendance_Status CHECK (Status IN (N'Present', N'Absent', N'Late', N'Excused')),
        Note           NVARCHAR(200) NULL,
        MarkedByUserId INT           NULL,
        MarkedAt       DATETIME2     NOT NULL CONSTRAINT DF_Attendance_MarkedAt DEFAULT SYSDATETIME(),
        CONSTRAINT UQ_Attendance UNIQUE (CourseId, StudentId, [Date])
    );
GO

-- 4) sample data (only when nothing is assigned yet): faculty1 teaches C001-C005, faculty2 teaches C006-C010
DECLARE @f1 INT = (SELECT Id FROM dbo.Users WHERE Username = N'faculty1');
DECLARE @f2 INT = (SELECT Id FROM dbo.Users WHERE Username = N'faculty2');
IF NOT EXISTS (SELECT 1 FROM dbo.Courses WHERE FacultyId IS NOT NULL) AND @f1 IS NOT NULL AND @f2 IS NOT NULL
BEGIN
    UPDATE dbo.Courses SET FacultyId = @f1 WHERE CourseId IN (N'C001', N'C002', N'C003', N'C004', N'C005');
    UPDATE dbo.Courses SET FacultyId = @f2 WHERE CourseId IN (N'C006', N'C007', N'C008', N'C009', N'C010');
END
IF NOT EXISTS (SELECT 1 FROM dbo.ClassSessions)
    INSERT INTO dbo.ClassSessions (CourseId, DayOfWeek, StartTime, EndTime, Room)
    SELECT v.CourseId, v.Day, v.StartTime, v.EndTime, v.Room
    FROM (VALUES
        (N'C001', 1, CAST('08:00' AS TIME(0)), CAST('10:00' AS TIME(0)), N'A101'),
        (N'C001', 3, CAST('08:00' AS TIME(0)), CAST('10:00' AS TIME(0)), N'A101'),
        (N'C002', 2, CAST('13:00' AS TIME(0)), CAST('15:00' AS TIME(0)), N'A102'),
        (N'C003', 4, CAST('08:00' AS TIME(0)), CAST('10:00' AS TIME(0)), N'A103'),
        (N'C004', 5, CAST('10:00' AS TIME(0)), CAST('12:00' AS TIME(0)), N'A104'),
        (N'C005', 3, CAST('13:00' AS TIME(0)), CAST('15:00' AS TIME(0)), N'A105'),
        (N'C006', 1, CAST('13:00' AS TIME(0)), CAST('15:00' AS TIME(0)), N'B201'),
        (N'C007', 3, CAST('13:00' AS TIME(0)), CAST('15:00' AS TIME(0)), N'B202'),
        (N'C008', 2, CAST('08:00' AS TIME(0)), CAST('10:00' AS TIME(0)), N'B203'),
        (N'C009', 4, CAST('13:00' AS TIME(0)), CAST('15:00' AS TIME(0)), N'B204'),
        (N'C010', 5, CAST('08:00' AS TIME(0)), CAST('10:00' AS TIME(0)), N'B205')
    ) AS v(CourseId, Day, StartTime, EndTime, Room)
    WHERE EXISTS (SELECT 1 FROM dbo.Courses c WHERE c.CourseId = v.CourseId);
GO
