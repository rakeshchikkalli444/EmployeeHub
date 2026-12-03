/* =====================================================================
   EmployeeHub - SQL Server version of the schema + interview queries.
   The running app uses SQLite through EF Core (free hosting). This script
   is the same model in SQL Server so you can practise in SSMS.
   ===================================================================== */

CREATE TABLE Departments (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    Name         NVARCHAR(100) NOT NULL UNIQUE,
    Description  NVARCHAR(500) NULL,
    CreatedOn    DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

CREATE TABLE Employees (
    Id           INT IDENTITY(1,1) PRIMARY KEY,
    FirstName    NVARCHAR(100) NOT NULL,
    LastName     NVARCHAR(100) NOT NULL,
    Email        NVARCHAR(200) NOT NULL,
    Phone        NVARCHAR(20)  NULL,
    JobTitle     NVARCHAR(100) NOT NULL,
    Salary       DECIMAL(12,2) NOT NULL CHECK (Salary >= 0),
    HireDate     DATE NOT NULL,
    IsActive     BIT NOT NULL DEFAULT 1,
    DepartmentId INT NOT NULL REFERENCES Departments(Id),          -- NO ACTION: can't delete a dept with employees
    ManagerId    INT NULL REFERENCES Employees(Id),                -- self-reference
    RowVersion   ROWVERSION,                                       -- optimistic concurrency
    CreatedOn    DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME()
);

-- Foreign keys are NOT indexed automatically in SQL Server.
CREATE INDEX IX_Employees_DepartmentId ON Employees(DepartmentId) INCLUDE (Salary);
CREATE INDEX IX_Employees_Name ON Employees(LastName, FirstName);
-- Filtered unique index: email unique among active employees only (soft delete friendly).
CREATE UNIQUE INDEX UX_Employees_Email_Active ON Employees(Email) WHERE IsActive = 1;
GO

INSERT INTO Departments (Name) VALUES ('Engineering'), ('Human Resources'), ('Finance'), ('Sales');
INSERT INTO Employees (FirstName, LastName, Email, JobTitle, Salary, HireDate, DepartmentId, ManagerId) VALUES
 ('Arjun','Mehta','arjun@x.dev','Engineering Manager',3200000,'2020-05-08',1,NULL),
 ('Sneha','Patil','sneha@x.dev','Senior Software Engineer',2100000,'2023-08-21',1,1),
 ('Amit','Kulkarni','amit@x.dev','Software Engineer',1200000,'2024-12-01',1,1),
 ('Kiran','Reddy','kiran@x.dev','Software Engineer',1200000,'2025-10-01',1,1),
 ('Priya','Sharma','priya@x.dev','HR Manager',1900000,'2021-01-10',2,NULL),
 ('Rahul','Verma','rahul@x.dev','Finance Manager',2600000,'2019-11-02',3,NULL),
 ('Neha','Kapoor','neha@x.dev','Sales Manager',2300000,'2022-02-14',4,NULL);
GO

-- 1. Second highest salary (handles ties with DENSE_RANK)
SELECT DISTINCT Salary FROM (
    SELECT Salary, DENSE_RANK() OVER (ORDER BY Salary DESC) AS rnk FROM Employees WHERE IsActive = 1
) t WHERE rnk = 2;

-- 2. Highest paid employee in each department
WITH Ranked AS (
    SELECT e.*, ROW_NUMBER() OVER (PARTITION BY DepartmentId ORDER BY Salary DESC) AS rn
    FROM Employees e WHERE IsActive = 1
)
SELECT d.Name AS Department, r.FirstName, r.LastName, r.Salary
FROM Ranked r JOIN Departments d ON d.Id = r.DepartmentId
WHERE r.rn = 1;

-- 3. Department headcount and average salary, including empty departments (LEFT JOIN)
SELECT d.Name, COUNT(e.Id) AS Headcount, AVG(e.Salary) AS AvgSalary
FROM Departments d
LEFT JOIN Employees e ON e.DepartmentId = d.Id AND e.IsActive = 1
GROUP BY d.Name
ORDER BY Headcount DESC;

-- 4. Employee with manager name (SELF JOIN)
SELECT e.FirstName + ' ' + e.LastName AS Employee,
       ISNULL(m.FirstName + ' ' + m.LastName, '-') AS Manager
FROM Employees e
LEFT JOIN Employees m ON m.Id = e.ManagerId;

-- 5. Employees earning more than their department average (correlated subquery)
SELECT e.FirstName, e.Salary
FROM Employees e
WHERE e.Salary > (SELECT AVG(x.Salary) FROM Employees x WHERE x.DepartmentId = e.DepartmentId);

-- 6. Find duplicate emails
SELECT Email, COUNT(*) AS Cnt FROM Employees GROUP BY Email HAVING COUNT(*) > 1;

-- 7. Hired in the last 90 days
SELECT * FROM Employees WHERE HireDate >= DATEADD(DAY, -90, CAST(GETDATE() AS DATE));
GO

-- 8. Stored procedure: server-side paging + search (same contract as GET /api/employees)
CREATE OR ALTER PROCEDURE dbo.usp_SearchEmployees
    @Search NVARCHAR(100) = NULL,
    @DepartmentId INT = NULL,
    @Page INT = 1,
    @PageSize INT = 10
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @Pattern NVARCHAR(102) = '%' + @Search + '%';

    SELECT COUNT(*) AS TotalCount
    FROM Employees
    WHERE IsActive = 1
      AND (@Search IS NULL OR FirstName LIKE @Pattern OR LastName LIKE @Pattern OR Email LIKE @Pattern)
      AND (@DepartmentId IS NULL OR DepartmentId = @DepartmentId);

    SELECT e.Id, e.FirstName, e.LastName, e.Email, e.Salary, d.Name AS Department
    FROM Employees e
    JOIN Departments d ON d.Id = e.DepartmentId
    WHERE e.IsActive = 1
      AND (@Search IS NULL OR e.FirstName LIKE @Pattern OR e.LastName LIKE @Pattern OR e.Email LIKE @Pattern)
      AND (@DepartmentId IS NULL OR e.DepartmentId = @DepartmentId)
    ORDER BY e.LastName, e.FirstName
    OFFSET (@Page - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END
GO

-- 9. Transaction: move all employees between departments atomically
CREATE OR ALTER PROCEDURE dbo.usp_MoveDepartment @FromId INT, @ToId INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;      -- any error rolls back the whole transaction
    BEGIN TRY
        BEGIN TRANSACTION;
        UPDATE Employees SET DepartmentId = @ToId WHERE DepartmentId = @FromId;
        DELETE FROM Departments WHERE Id = @FromId;
        COMMIT;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK;
        THROW;
    END CATCH
END
GO

EXEC dbo.usp_SearchEmployees @Search = 'a', @Page = 1, @PageSize = 5;
