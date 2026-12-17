/* =====================================================================
   DBS Credit Union - B7IS111 Object Oriented Programming (CA 2)
   Script 01 : Create the database
   ===================================================================== */
USE master;
GO

IF DB_ID(N'DBSCreditUnion') IS NULL
BEGIN
    CREATE DATABASE DBSCreditUnion;
    PRINT 'Database DBSCreditUnion created.';
END
ELSE
    PRINT 'Database DBSCreditUnion already exists.';
GO
