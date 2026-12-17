/* =====================================================================
   DBS Credit Union - B7IS111 Object Oriented Programming (CA 2)
   Script 05 : OPTIONAL sample data for the demonstration.
   Skip this script to start with an empty accounts grid (REQ 5).
   Uses the same stored procedures as the application.
   ===================================================================== */
USE DBSCreditUnion;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

DECLARE @Id INT, @Bal DECIMAL(18,2), @Ref BIGINT, @Dt DATETIME2(0), @Int BIT;

IF NOT EXISTS (SELECT 1 FROM dbo.Accounts)
BEGIN
    EXEC dbo.usp_InsertAccount 20000001, 101010, N'Current', N'Aoife', N'Murphy', N'aoife.murphy@example.ie', N'0871234567',
         N'12 Main Street', N'Rathmines', N'Dublin', N'Dublin', 1500.00, 500.00, @Id OUTPUT;
    EXEC dbo.usp_InsertAccount 20000002, 101010, N'Savings', N'Ciaran', N'Byrne', N'ciaran.byrne@example.ie', N'0857654321',
         N'4 Shop Street', NULL, N'Galway', N'Galway', 5000.00, 0, @Id OUTPUT;
    EXEC dbo.usp_InsertAccount 20000003, 101010, N'Current', N'Niamh', N'Kelly', N'niamh.kelly@example.ie', N'0214567890',
         N'88 Patrick Street', N'Apartment 3', N'Cork', N'Cork', 250.00, 0, @Id OUTPUT;

    DECLARE @A1 INT = (SELECT AccountId FROM dbo.Accounts WHERE AccountNumber = 20000001);
    DECLARE @A2 INT = (SELECT AccountId FROM dbo.Accounts WHERE AccountNumber = 20000002);

    EXEC dbo.usp_Deposit  @A1, 200.00, N'Salary lodgement', @Bal OUTPUT;
    EXEC dbo.usp_Withdraw @A1, 75.50,  N'ATM withdrawal',   @Bal OUTPUT;
    EXEC dbo.usp_Transfer @A2, 101010, 20000003, 300.00, N'Rent contribution', @Ref OUTPUT, @Dt OUTPUT, @Int OUTPUT, @Bal OUTPUT;

    PRINT 'Sample accounts created.';
END
ELSE
    PRINT 'Accounts already exist - sample data skipped.';
GO
