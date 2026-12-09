-- Separate, fictional classroom database. Never modifies StudentTransferDB.
IF DB_ID(N'StudentTransferDemo_7Week') IS NULL
    CREATE DATABASE StudentTransferDemo_7Week;
GO
USE StudentTransferDemo_7Week;
GO
IF OBJECT_ID(N'dbo.Student', N'U') IS NULL
BEGIN
CREATE TABLE Faculty (FacultyID int IDENTITY PRIMARY KEY, FacultyName nvarchar(100) NOT NULL);
CREATE TABLE Specialty (SpecialtyID int IDENTITY PRIMARY KEY, SpecialtyName nvarchar(100) NOT NULL, FacultyID int REFERENCES Faculty(FacultyID));
CREATE TABLE Student (StudentID int IDENTITY PRIMARY KEY, FirstName nvarchar(50) NOT NULL, LastName nvarchar(50) NOT NULL, BirthDate date, Phone nvarchar(20), Email nvarchar(100), SpecialtyID int REFERENCES Specialty(SpecialtyID));
CREATE TABLE StudentGroup (GroupID int IDENTITY PRIMARY KEY, GroupName nvarchar(50) NOT NULL, SpecialtyID int REFERENCES Specialty(SpecialtyID));
CREATE TABLE Employee (EmployeeID int IDENTITY PRIMARY KEY, FullName nvarchar(100) NOT NULL, Position nvarchar(100), Phone nvarchar(20), Email nvarchar(100));
CREATE TABLE ApplicationType (TypeID int IDENTITY PRIMARY KEY, TypeName nvarchar(100) NOT NULL);
CREATE TABLE Application (ApplicationID int IDENTITY PRIMARY KEY, StudentID int NOT NULL REFERENCES Student(StudentID), TypeID int NOT NULL REFERENCES ApplicationType(TypeID), EmployeeID int REFERENCES Employee(EmployeeID), ApplicationDate date, Status nvarchar(50));
CREATE TABLE Decision (DecisionID int IDENTITY PRIMARY KEY, ApplicationID int NOT NULL REFERENCES Application(ApplicationID), EmployeeID int REFERENCES Employee(EmployeeID), DecisionDate date, DecisionStatus nvarchar(50), Comment nvarchar(255));
CREATE TABLE Document (DocumentID int IDENTITY PRIMARY KEY, StudentID int NOT NULL REFERENCES Student(StudentID), DocumentName nvarchar(100), DocumentNumber nvarchar(50), IssueDate date);
CREATE TABLE AcademicDebt (DebtID int IDENTITY PRIMARY KEY, StudentID int NOT NULL REFERENCES Student(StudentID), SubjectName nvarchar(100), Credits int, Status nvarchar(50));
CREATE TABLE StudentOrder (OrderID int IDENTITY PRIMARY KEY, StudentID int NOT NULL REFERENCES Student(StudentID), OrderNumber nvarchar(50), OrderDate date, OrderType nvarchar(100));
CREATE TABLE StudentTransfer (TransferID int IDENTITY PRIMARY KEY, StudentID int NOT NULL REFERENCES Student(StudentID), OldSpecialtyID int REFERENCES Specialty(SpecialtyID), NewSpecialtyID int REFERENCES Specialty(SpecialtyID), TransferDate date);
CREATE TABLE StudentRestoration (RestorationID int IDENTITY PRIMARY KEY, StudentID int NOT NULL REFERENCES Student(StudentID), RestorationDate date, Reason nvarchar(255), Status nvarchar(50));
CREATE TABLE University (UniversityID int IDENTITY PRIMARY KEY, UniversityName nvarchar(150) NOT NULL, City nvarchar(100), Address nvarchar(200));
CREATE TABLE TransferHistory (HistoryID int IDENTITY PRIMARY KEY, StudentID int NOT NULL REFERENCES Student(StudentID), FromUniversityID int REFERENCES University(UniversityID), ToUniversityID int REFERENCES University(UniversityID), TransferDate date);
CREATE INDEX IX_Application_Student ON Application(StudentID);
CREATE INDEX IX_Document_Student ON Document(StudentID);
END;
GO
IF NOT EXISTS (SELECT 1 FROM Faculty)
BEGIN
SET XACT_ABORT ON;
BEGIN TRANSACTION;
INSERT Faculty VALUES (N'Ақпараттық технологиялар'),(N'Бизнес және экономика'),(N'Педагогика'),(N'Инженерия'),(N'Гуманитарлық ғылымдар');
INSERT Specialty VALUES (N'Ақпараттық жүйелер',1),(N'Бағдарламалық инженерия',1),(N'Есеп және аудит',2),(N'Менеджмент',2),(N'Бастауыш оқыту педагогикасы',3),(N'Электр энергетикасы',4),(N'Қазақ тілі мен әдебиеті',5),(N'Информатика',3);
INSERT ApplicationType VALUES (N'Басқа мамандыққа ауысу'),(N'Басқа университетке ауысу'),(N'Басқа университеттен ауысып келу'),(N'Оқуға қайта қалпына келу');
INSERT Employee VALUES (N'Демо маман',N'Академиялық кеңсе маманы',NULL,N'demo@example.com');
INSERT Student (FirstName,LastName,BirthDate,Phone,Email,SpecialtyID) VALUES
(N'Аружан',N'Сейітова','2005-04-12',NULL,N'aruzhan@example.com',1),
(N'Әлихан',N'Омаров','2004-11-03',NULL,N'alikhan@example.com',2),
(N'Айша',N'Нұрланқызы','2005-02-19',NULL,N'aisha@example.com',3),
(N'Данияр',N'Төлеген','2003-08-08',NULL,N'daniyar@example.com',6),
(N'Мадина',N'Ермекова','2005-06-21',NULL,N'madina@example.com',5),
(N'Нұрасыл',N'Қасымов','2004-09-15',NULL,N'nurasyl@example.com',4),
(N'Әсем',N'Бекенова','2005-12-01',NULL,N'asem@example.com',7),
(N'Санжар',N'Мұратов','2004-07-27',NULL,N'sanzhar@example.com',1),
(N'Іңкәр',N'Жұмабек','2005-05-02',NULL,N'inkar@example.com',8),
(N'Ернар',N'Сәрсенов','2004-03-10',NULL,N'ernar@example.com',6),
(N'Томирис',N'Әбілова','2005-01-17',NULL,N'tomiris@example.com',2),
(N'Расул',N'Досанов','2003-10-09',NULL,N'rasul@example.com',3);
DECLARE @today date = CONVERT(date, DATEADD(hour, 5, SYSUTCDATETIME()));
INSERT Application (StudentID,TypeID,EmployeeID,ApplicationDate,Status) VALUES
(1,1,1,@today,N'Қабылданды'),(2,3,1,@today,N'Қаралуда'),
(3,4,1,DATEADD(day,-1,@today),N'Қаралуда'),(4,2,1,DATEADD(day,-1,@today),N'Қабылданды'),
(5,4,1,DATEADD(day,-2,@today),N'Қаралуда'),(6,1,1,DATEADD(day,-3,@today),N'Мақұлданды'),
(7,3,1,DATEADD(day,-4,@today),N'Қабылданды'),(8,1,1,DATEADD(day,-5,@today),N'Мақұлданды'),
(9,4,1,DATEADD(day,-6,@today),N'Қабылданбады'),(10,2,1,DATEADD(day,-7,@today),N'Қаралуда'),
(11,1,1,DATEADD(day,-8,@today),N'Мақұлданды'),(12,4,1,DATEADD(day,-9,@today),N'Мақұлданды');
INSERT Document (StudentID,DocumentName,DocumentNumber,IssueDate)
SELECT StudentID,N'Жеке куәлік көшірмесі',N'DEMO-ID-'+CAST(StudentID AS nvarchar),@today FROM Student WHERE StudentID NOT IN (4,7);
INSERT Document (StudentID,DocumentName,DocumentNumber,IssueDate)
SELECT StudentID,N'Транскрипт',N'DEMO-TR-'+CAST(StudentID AS nvarchar),@today FROM Student WHERE StudentID IN (2,3,5,6,8,10,11,12);
INSERT Document (StudentID,DocumentName,DocumentNumber,IssueDate)
SELECT StudentID,N'Өтініш',N'DEMO-AP-'+CAST(StudentID AS nvarchar),@today FROM Student WHERE StudentID IN (2,3,6,8,11,12);
INSERT Decision (ApplicationID,EmployeeID,DecisionDate,DecisionStatus,Comment)
SELECT ApplicationID,1,ApplicationDate,Status,N'Оқу жобасына арналған үлгі шешім' FROM Application WHERE Status IN (N'Мақұлданды',N'Қабылданбады');
INSERT AcademicDebt VALUES (3,N'Математика',3,N'Өтелмеген'),(5,N'Педагогика',4,N'Өтелмеген'),(9,N'Информатика',3,N'Өтелген');
INSERT StudentGroup VALUES (N'АЖ-23-1',1),(N'БИ-23-1',2),(N'ЕА-23-1',3),(N'МН-23-1',4),(N'БО-23-1',5),(N'ЭЭ-23-1',6),(N'ҚТ-23-1',7),(N'ИН-23-1',8);
INSERT University VALUES (N'Демо университет',N'Қызылорда',NULL),(N'Үлгі университеті',N'Алматы',NULL);
COMMIT;
END;
