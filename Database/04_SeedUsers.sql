/* =====================================================================
   DBS Credit Union - B7IS111 Object Oriented Programming (CA 2)
   Script 04 : Seed staff login accounts (REQ 3)

   Login details for testing / the demonstration:
       Username: admin      Password: Admin@123
       Username: staff      Password: Staff@123

   The hash is SHA-256 over NVARCHAR (UTF-16LE) Salt + Password, which is
   exactly what DBSCU.Business.PasswordHasher computes in C#.
   ===================================================================== */
USE DBSCreditUnion;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

DECLARE @Salt1 NVARCHAR(32) = N'8f2c1a9e4b7d4c3a',
        @Salt2 NVARCHAR(32) = N'1d6e9b3f0a2c4e8b';

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'admin')
    INSERT INTO dbo.Users (Username, FullName, PasswordHash, Salt)
    VALUES (N'admin', N'System Administrator', HASHBYTES('SHA2_256', @Salt1 + N'Admin@123'), @Salt1);

IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'staff')
    INSERT INTO dbo.Users (Username, FullName, PasswordHash, Salt)
    VALUES (N'staff', N'Counter Staff', HASHBYTES('SHA2_256', @Salt2 + N'Staff@123'), @Salt2);

PRINT 'Staff users seeded.';
GO
