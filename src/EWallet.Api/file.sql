-- SELECT cc.name AS ConstraintName,
--        cc.definition AS ConstraintDefinition
-- FROM   sys.check_constraints AS cc
--        INNER JOIN
--        sys.tables AS t
--        ON cc.parent_object_id = t.object_id
-- WHERE  t.name = 'Wallets';
-- ALTER TABLE Wallets DROP CONSTRAINT Ck_Wallets_Balance;
-- ALTER TABLE Wallets
--        ADD CONSTRAINT Ck_Wallets_Balance CHECK (Balance >= 0);
-- SELECT COLUMN_NAME,
--        IS_NULLABLE,
--        DATA_TYPE
-- FROM   INFORMATION_SCHEMA.COLUMNS
-- WHERE  TABLE_NAME = 'Transactions'
--        AND COLUMN_NAME = 'Description';
-- ALTER TABLE Transactions ALTER COLUMN Description NVARCHAR (250) NULL;
-- -- Standard ANSI Query
-- SELECT TABLE_NAME,
--        TABLE_TYPE
-- FROM   INFORMATION_SCHEMA.TABLES;
-- -- T-SQL System Views Query
SELECT COUNT(*) AS TotalUsers
FROM   dbo.Users;

SELECT COUNT(*) AS TotalWallets
FROM   dbo.Wallets;

SELECT name AS ObjectName,
       type_desc AS ObjectType
FROM   sys.objects
WHERE  type IN ('U', 'V'); -- 'U' = User Table, 'V' = View

SELECT table_name
FROM   information_schema.tables
WHERE  table_type = 'BASE TABLE';

DBCC CHECKIDENT ('Users', RESEED, 0);

DELETE Users;

DBCC CHECKIDENT ('Wallets', RESEED, 0);

DELETE Wallets;

SELECT *
FROM   Users;

SELECT *
FROM   Wallets;

SELECT *
FROM   Transactions;

SELECT *
FROM   WalletMutations;

SELECT *
FROM   PaymentMethods;

SELECT *
FROM   TopUpRequests;

SELECT *
FROM   AuditLogs;

SELECT (SELECT COUNT(*)
        FROM   Transactions) AS TotalTransactions,
       (SELECT COUNT(*)
        FROM   AuditLogs) AS TotalAuditLogs;

SELECT ReferenceNo,
       Id,
       Status
FROM   Transactions
WHERE  ReferenceNo LIKE 'SEED-%';

-- Reset DATABASE
BEGIN TRANSACTION;

DELETE AuditLogs;

DELETE WalletMutations;

DELETE TopUpRequests;

DELETE Transactions;

DELETE Wallets;

DELETE PaymentMethods;

DELETE Users;

COMMIT TRANSACTION;

SELECT   Id,
         Code,
         Name,
         IsActive
FROM     PaymentMethods
ORDER BY Id;

SELECT   *
FROM     Transactions
ORDER BY Id DESC;

SELECT   *
FROM     TopUpRequests
ORDER BY Id DESC;

SELECT fk.name AS ForeignKeyName,
       OBJECT_NAME(fk.parent_object_id) AS TableName,
       COL_NAME(fkc.parent_object_id, fkc.parent_column_id) AS ColumnName,
       OBJECT_NAME(fk.referenced_object_id) AS ReferencedTable,
       COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) AS ReferencedColumn
FROM   sys.foreign_keys AS fk
       INNER JOIN
       sys.foreign_key_columns AS fkc
       ON fk.object_id = fkc.constraint_object_id
WHERE  OBJECT_NAME(fk.parent_object_id) = 'TopUpRequests';

SELECT COLUMN_NAME,
       DATA_TYPE,
       IS_NULLABLE,
       COLUMNPROPERTY(OBJECT_ID('dbo.PaymentMethods'), COLUMN_NAME, 'IsIdentity') AS IsIdentity
FROM   INFORMATION_SCHEMA.COLUMNS
WHERE  TABLE_NAME = 'PaymentMethods';

SELECT *
FROM   dbo.__EFMigrationsHistory
WHERE  MigrationId LIKE '%UpdatePaymentMethodFixedIds%';

SELECT   *
FROM     dbo.PaymentMethods
ORDER BY Id;

SELECT   Id,
         TransactionId,
         WalletId,
         PaymentMethodId,
         Amount,
         Status
FROM     dbo.TopUpRequests
ORDER BY Id;

SELECT *
FROM   AuditLogs
WHERE  Action = 'TRANSFER';

SELECT   Action,
         COUNT(*) AS Total
FROM     AuditLogs
GROUP BY Action;

SELECT   Id,
         Action,
         Type,
         Outcome,
         Description,
         TransactionId
FROM     AuditLogs
ORDER BY Id;

SELECT   Action,
         COUNT(*) AS Total
FROM     AuditLogs
GROUP BY Action;

-- Update Audit log based on new auditType
BEGIN TRANSACTION;

UPDATE AuditLogs
SET    Action = CASE Id WHEN 1 THEN 'TOPUP_PAID' WHEN 2 THEN 'TOPUP_REQUESTED' WHEN 3 THEN 'TOPUP_REQUESTED' WHEN 4 THEN 'TRANSFER_CREATED' WHEN 5 THEN 'TRANSFER_REJECTED' END
WHERE  Id IN (1, 2, 3, 4, 5);

SELECT   Id,
         Action,
         Outcome,
         Description
FROM     AuditLogs
ORDER BY Id;

COMMIT TRANSACTION;

SELECT   Action,
         COUNT(*) AS Total
FROM     dbo.AuditLogs
GROUP BY Action;

-- Buat akun SQL Server
CREATE LOGIN Kairn WITH PASSWORD = 'Admin#0506';
GO

USE EWalletDb;
GO

CREATE USER Kairn FOR LOGIN Kairn;
GO

ALTER ROLE db_datareader ADD MEMBER Kairn;
ALTER ROLE db_datawriter ADD MEMBER Kairn;
GO

-- Kairn
-- Admin#0506

SELECT
    SERVERPROPERTY('ProductVersion') AS ProductVersion,
    SERVERPROPERTY('Edition') AS Edition,
    SERVERPROPERTY('IsIntegratedSecurityOnly') AS IsIntegratedSecurityOnly;


    SELECT SERVERPROPERTY('IsIntegratedSecurityOnly') AS IsIntegratedSecurityOnly;

USE master;
GO

CREATE LOGIN Kairn1
WITH PASSWORD = 'Admin#0506',
     CHECK_POLICY = ON;
GO

USE EWalletDb;
GO

CREATE USER ewallet_app FOR LOGIN ewallet_app;
GO

ALTER ROLE db_owner ADD MEMBER ewallet_app;
GO

SELECT
    SYSTEM_USER AS CurrentLogin,
    IS_SRVROLEMEMBER('sysadmin') AS IsSysAdmin;


USE master;
GO

CREATE LOGIN ewallet_app
WITH PASSWORD = 'GantiDenganPasswordKuat123!',
     CHECK_POLICY = ON;
GO



SELECT name, is_disabled
FROM sys.sql_logins
WHERE name = 'ewallet_app';



USE EWalletDb;
GO

CREATE USER ewallet_app FOR LOGIN ewallet_app;
GO

ALTER ROLE db_owner ADD MEMBER ewallet_app;
GO


USE EWalletDb;
GO

SELECT
    dp.name AS DatabaseUser,
    dp.type_desc
FROM sys.database_principals dp
WHERE dp.name = 'ewallet_app';


SELECT SERVERPROPERTY('IsIntegratedSecurityOnly') AS IsWindowsAuthOnly;

SELECT name, is_disabled
FROM sys.sql_logins
WHERE name IN ('ewallet_app', 'Kairn1');

-- Cek
USE master;
GO

SELECT
    name,
    type_desc,
    is_disabled
FROM sys.server_principals
WHERE name = 'ewallet_app';
GO

USE EWalletDb;
GO

SELECT
    dp.name AS DatabaseUser,
    dp.type_desc,
    sp.name AS MappedLogin
FROM sys.database_principals dp
LEFT JOIN sys.server_principals sp
    ON dp.sid = sp.sid
WHERE dp.name = 'ewallet_app';
GO

-- Tes Login
SELECT
    SYSTEM_USER AS CurrentLogin,
    DB_NAME() AS CurrentDatabase;


-- RESET
USE master;
GO

ALTER LOGIN ewallet_app
WITH PASSWORD = 'Admin@0506';
GO