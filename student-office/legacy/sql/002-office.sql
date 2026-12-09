-- Additive migration. Existing students, applications and their history stay intact.
IF COL_LENGTH('dbo.Student','IIN') IS NULL ALTER TABLE dbo.Student ADD IIN nvarchar(12) NULL;
IF COL_LENGTH('dbo.Student','Course') IS NULL ALTER TABLE dbo.Student ADD Course tinyint NULL;
IF COL_LENGTH('dbo.Student','GroupID') IS NULL ALTER TABLE dbo.Student ADD GroupID int NULL;
IF COL_LENGTH('dbo.Student','StudyStatus') IS NULL ALTER TABLE dbo.Student ADD StudyStatus nvarchar(50) NULL;
IF COL_LENGTH('dbo.Student','IsDeleted') IS NULL ALTER TABLE dbo.Student ADD IsDeleted bit NOT NULL CONSTRAINT DF_Student_IsDeleted DEFAULT 0;
IF COL_LENGTH('dbo.Student','Version') IS NULL ALTER TABLE dbo.Student ADD Version rowversion;
IF COL_LENGTH('dbo.Application','Reason') IS NULL ALTER TABLE dbo.Application ADD Reason nvarchar(500) NULL;
IF COL_LENGTH('dbo.Application','Version') IS NULL ALTER TABLE dbo.Application ADD Version rowversion;
GO
IF NOT EXISTS(SELECT 1 FROM sys.foreign_keys WHERE name='FK_Student_Group')
 ALTER TABLE dbo.Student ADD CONSTRAINT FK_Student_Group FOREIGN KEY(GroupID) REFERENCES dbo.StudentGroup(GroupID);
IF NOT EXISTS(SELECT 1 FROM sys.check_constraints WHERE name='CK_Student_Course')
 ALTER TABLE dbo.Student ADD CONSTRAINT CK_Student_Course CHECK(Course IS NULL OR Course BETWEEN 1 AND 6);
IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='UX_Student_IIN' AND object_id=OBJECT_ID('dbo.Student'))
 CREATE UNIQUE INDEX UX_Student_IIN ON dbo.Student(IIN) WHERE IIN IS NOT NULL;
GO
IF OBJECT_ID('dbo.OfficeUser','U') IS NULL
 CREATE TABLE dbo.OfficeUser(
  UserID int IDENTITY PRIMARY KEY,
  Username nvarchar(40) NOT NULL UNIQUE,
  EmployeeID int NOT NULL REFERENCES dbo.Employee(EmployeeID),
  PasswordHash varbinary(32) NOT NULL,
  PasswordSalt varbinary(16) NOT NULL,
  PasswordIterations int NOT NULL,
  FailedLogins int NOT NULL CONSTRAINT DF_OfficeUser_Failures DEFAULT 0,
  LockedUntil datetime2 NULL,
  CreatedAt datetime2 NOT NULL CONSTRAINT DF_OfficeUser_Created DEFAULT SYSUTCDATETIME()
 );
IF OBJECT_ID('dbo.OfficeSession','U') IS NULL
 CREATE TABLE dbo.OfficeSession(
  TokenHash char(64) PRIMARY KEY,
  UserID int NOT NULL REFERENCES dbo.OfficeUser(UserID),
  ExpiresAt datetime2 NOT NULL
 );
GO
