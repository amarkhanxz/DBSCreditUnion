/* =====================================================================
   DBS Credit Union - B7IS111 Object Oriented Programming (CA 2)
   Script 03 : Stored procedures used by the Data Tier (DBSCU.DataAccess)
   All procedures use CREATE OR ALTER so the script is re-runnable.
   Business-rule errors are raised with THROW 5xxxx so that the Data Tier
   can show the message to the user.
   ===================================================================== */
USE DBSCreditUnion;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

/* ============================ USERS ================================== */

CREATE OR ALTER PROCEDURE dbo.usp_GetUserByUsername
    @Username NVARCHAR(50)
AS
BEGIN
    SET NOCOUNT ON;
    SELECT UserId, Username, FullName, PasswordHash, Salt, IsActive
    FROM dbo.Users
    WHERE Username = @Username;
END
GO

/* ============================ ACCOUNTS =============================== */

CREATE OR ALTER PROCEDURE dbo.usp_GetAllAccounts
AS
BEGIN
    SET NOCOUNT ON;
    SELECT AccountId, AccountNumber, SortCode, AccountType, FirstName, Surname, Email, Phone,
           AddressLine1, AddressLine2, City, County, InitialBalance, Balance, OverdraftLimit, DateCreated
    FROM dbo.Accounts
    ORDER BY AccountNumber;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetAccountById
    @AccountId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT AccountId, AccountNumber, SortCode, AccountType, FirstName, Surname, Email, Phone,
           AddressLine1, AddressLine2, City, County, InitialBalance, Balance, OverdraftLimit, DateCreated
    FROM dbo.Accounts
    WHERE AccountId = @AccountId;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetAccountByNumber
    @SortCode      INT,
    @AccountNumber INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT AccountId, AccountNumber, SortCode, AccountType, FirstName, Surname, Email, Phone,
           AddressLine1, AddressLine2, City, County, InitialBalance, Balance, OverdraftLimit, DateCreated
    FROM dbo.Accounts
    WHERE SortCode = @SortCode AND AccountNumber = @AccountNumber;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_AccountNumberExists
    @SortCode      INT,
    @AccountNumber INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT CAST(CASE WHEN EXISTS (SELECT 1 FROM dbo.Accounts
                                  WHERE SortCode = @SortCode AND AccountNumber = @AccountNumber)
                     THEN 1 ELSE 0 END AS BIT);
END
GO

/* Inserts a new account and, if an initial deposit was made, records it
   as an "Opening Deposit" transaction (REQ 6 / REQ 10). */
CREATE OR ALTER PROCEDURE dbo.usp_InsertAccount
    @AccountNumber  INT,
    @SortCode       INT,
    @AccountType    NVARCHAR(10),
    @FirstName      NVARCHAR(50),
    @Surname        NVARCHAR(50),
    @Email          NVARCHAR(100),
    @Phone          NVARCHAR(20),
    @AddressLine1   NVARCHAR(100),
    @AddressLine2   NVARCHAR(100),
    @City           NVARCHAR(50),
    @County         NVARCHAR(30),
    @InitialBalance DECIMAL(18,2),
    @OverdraftLimit DECIMAL(18,2),
    @AccountId      INT OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @AccountType = N'Savings' AND @OverdraftLimit <> 0
        THROW 50010, 'A savings account cannot have an overdraft limit.', 1;

    IF EXISTS (SELECT 1 FROM dbo.Accounts WHERE SortCode = @SortCode AND AccountNumber = @AccountNumber)
        THROW 50011, 'An account with this sort code and account number already exists.', 1;

    BEGIN TRANSACTION;

        INSERT INTO dbo.Accounts
            (AccountNumber, SortCode, AccountType, FirstName, Surname, Email, Phone,
             AddressLine1, AddressLine2, City, County, InitialBalance, Balance, OverdraftLimit)
        VALUES
            (@AccountNumber, @SortCode, @AccountType, @FirstName, @Surname, @Email, @Phone,
             @AddressLine1, @AddressLine2, @City, @County, @InitialBalance, @InitialBalance, @OverdraftLimit);

        SET @AccountId = CAST(SCOPE_IDENTITY() AS INT);

        IF @InitialBalance > 0
            INSERT INTO dbo.Transactions (AccountId, TransactionType, Amount, BalanceAfter, Description)
            VALUES (@AccountId, N'Opening Deposit', @InitialBalance, @InitialBalance, N'Initial deposit on account opening');

    COMMIT TRANSACTION;
END
GO

/* Updates the editable details of an account (REQ 7).
   Name, initial balance, type, account number and sort code are read-only
   and therefore are not parameters of this procedure. */
CREATE OR ALTER PROCEDURE dbo.usp_UpdateAccount
    @AccountId      INT,
    @Email          NVARCHAR(100),
    @Phone          NVARCHAR(20),
    @AddressLine1   NVARCHAR(100),
    @AddressLine2   NVARCHAR(100),
    @City           NVARCHAR(50),
    @County         NVARCHAR(30),
    @OverdraftLimit DECIMAL(18,2)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE @Type NVARCHAR(10), @Balance DECIMAL(18,2);
    SELECT @Type = AccountType, @Balance = Balance FROM dbo.Accounts WHERE AccountId = @AccountId;

    IF @Type IS NULL
        THROW 50020, 'The account does not exist.', 1;
    IF @Type = N'Savings' AND @OverdraftLimit <> 0
        THROW 50010, 'A savings account cannot have an overdraft limit.', 1;
    IF @Balance < -@OverdraftLimit
        THROW 50021, 'The overdraft limit cannot be reduced below the amount the account is currently overdrawn.', 1;

    UPDATE dbo.Accounts
    SET Email = @Email,
        Phone = @Phone,
        AddressLine1 = @AddressLine1,
        AddressLine2 = @AddressLine2,
        City = @City,
        County = @County,
        OverdraftLimit = @OverdraftLimit
    WHERE AccountId = @AccountId;
END
GO

/* ========================== TRANSACTIONS ============================= */

/* Lodges funds into an account and records the transaction (REQ 8 / REQ 10). */
CREATE OR ALTER PROCEDURE dbo.usp_Deposit
    @AccountId   INT,
    @Amount      DECIMAL(18,2),
    @Description NVARCHAR(200),
    @NewBalance  DECIMAL(18,2) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Amount <= 0
        THROW 50030, 'The amount must be greater than zero.', 1;

    BEGIN TRANSACTION;

        UPDATE dbo.Accounts WITH (UPDLOCK, ROWLOCK)
        SET @NewBalance = Balance = Balance + @Amount
        WHERE AccountId = @AccountId;

        IF @@ROWCOUNT = 0
            THROW 50020, 'The account does not exist.', 1;

        INSERT INTO dbo.Transactions (AccountId, TransactionType, Amount, BalanceAfter, Description)
        VALUES (@AccountId, N'Deposit', @Amount, @NewBalance, ISNULL(@Description, N'Lodgement'));

    COMMIT TRANSACTION;
END
GO

/* Withdraws funds from an account, enforcing balance + overdraft (REQ 8 / REQ 10). */
CREATE OR ALTER PROCEDURE dbo.usp_Withdraw
    @AccountId   INT,
    @Amount      DECIMAL(18,2),
    @Description NVARCHAR(200),
    @NewBalance  DECIMAL(18,2) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Amount <= 0
        THROW 50030, 'The amount must be greater than zero.', 1;

    BEGIN TRANSACTION;

        DECLARE @Balance DECIMAL(18,2), @Overdraft DECIMAL(18,2);
        SELECT @Balance = Balance, @Overdraft = OverdraftLimit
        FROM dbo.Accounts WITH (UPDLOCK, ROWLOCK)
        WHERE AccountId = @AccountId;

        IF @Balance IS NULL
            THROW 50020, 'The account does not exist.', 1;
        IF @Amount > @Balance + @Overdraft
            THROW 50031, 'Insufficient funds: the amount exceeds the balance plus the overdraft limit.', 1;

        SET @NewBalance = @Balance - @Amount;
        UPDATE dbo.Accounts SET Balance = @NewBalance WHERE AccountId = @AccountId;

        INSERT INTO dbo.Transactions (AccountId, TransactionType, Amount, BalanceAfter, Description)
        VALUES (@AccountId, N'Withdrawal', @Amount, @NewBalance, ISNULL(@Description, N'Withdrawal'));

    COMMIT TRANSACTION;
END
GO

/* Transfers funds from one account to another (REQ 9 / REQ 10).
   - Funds are always debited from the source account.
   - If the destination is an internal DBS CU account it is credited.
   - Savings accounts may only transfer to internal accounts.
   - A unique transfer reference and the system date/time are returned. */
CREATE OR ALTER PROCEDURE dbo.usp_Transfer
    @SourceAccountId          INT,
    @DestinationSortCode      INT,
    @DestinationAccountNumber INT,
    @Amount                   DECIMAL(18,2),
    @Description              NVARCHAR(200),
    @TransferReference        BIGINT        OUTPUT,
    @TransferDate             DATETIME2(0)  OUTPUT,
    @IsInternal               BIT           OUTPUT,
    @SourceBalanceAfter       DECIMAL(18,2) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @Amount <= 0
        THROW 50030, 'The amount must be greater than zero.', 1;

    BEGIN TRANSACTION;

        DECLARE @SrcBalance DECIMAL(18,2), @SrcOverdraft DECIMAL(18,2), @SrcType NVARCHAR(10),
                @SrcSortCode INT, @SrcNumber INT, @DestAccountId INT, @DestBalance DECIMAL(18,2);

        SELECT @SrcBalance = Balance, @SrcOverdraft = OverdraftLimit, @SrcType = AccountType,
               @SrcSortCode = SortCode, @SrcNumber = AccountNumber
        FROM dbo.Accounts WITH (UPDLOCK, ROWLOCK)
        WHERE AccountId = @SourceAccountId;

        IF @SrcBalance IS NULL
            THROW 50020, 'The source account does not exist.', 1;

        SELECT @DestAccountId = AccountId
        FROM dbo.Accounts WITH (UPDLOCK, ROWLOCK)
        WHERE SortCode = @DestinationSortCode AND AccountNumber = @DestinationAccountNumber;

        IF @DestAccountId = @SourceAccountId
            THROW 50040, 'The destination account cannot be the same as the source account.', 1;
        IF @DestAccountId IS NULL AND @DestinationSortCode = @SrcSortCode
            THROW 50041, 'No DBS Credit Union account exists with that account number.', 1;
        IF @DestAccountId IS NULL AND @SrcType = N'Savings'
            THROW 50042, 'Funds can only be transferred from a savings account to another DBS Credit Union account.', 1;
        IF @Amount > @SrcBalance + @SrcOverdraft
            THROW 50031, 'Insufficient funds: the amount exceeds the balance plus the overdraft limit.', 1;

        SET @TransferReference = NEXT VALUE FOR dbo.TransferReferenceSeq;
        SET @TransferDate = SYSDATETIME();
        SET @IsInternal = CASE WHEN @DestAccountId IS NULL THEN 0 ELSE 1 END;
        SET @SourceBalanceAfter = @SrcBalance - @Amount;

        -- Debit the source account.
        UPDATE dbo.Accounts SET Balance = @SourceBalanceAfter WHERE AccountId = @SourceAccountId;

        INSERT INTO dbo.Transactions
            (AccountId, TransactionType, Amount, BalanceAfter, Description, TransferReference,
             CounterpartySortCode, CounterpartyAccountNumber, TransactionDate)
        VALUES
            (@SourceAccountId, N'Transfer Out', @Amount, @SourceBalanceAfter,
             ISNULL(@Description, N'Transfer out'), @TransferReference,
             @DestinationSortCode, @DestinationAccountNumber, @TransferDate);

        -- Credit the destination account only if it is held in DBS CU.
        IF @DestAccountId IS NOT NULL
        BEGIN
            UPDATE dbo.Accounts
            SET @DestBalance = Balance = Balance + @Amount
            WHERE AccountId = @DestAccountId;

            INSERT INTO dbo.Transactions
                (AccountId, TransactionType, Amount, BalanceAfter, Description, TransferReference,
                 CounterpartySortCode, CounterpartyAccountNumber, TransactionDate)
            VALUES
                (@DestAccountId, N'Transfer In', @Amount, @DestBalance,
                 ISNULL(@Description, N'Transfer in'), @TransferReference,
                 @SrcSortCode, @SrcNumber, @TransferDate);
        END

    COMMIT TRANSACTION;
END
GO

CREATE OR ALTER PROCEDURE dbo.usp_GetTransactionsByAccount
    @AccountId INT
AS
BEGIN
    SET NOCOUNT ON;
    SELECT TransactionId, AccountId, TransactionType, Amount, BalanceAfter, Description,
           TransferReference, CounterpartySortCode, CounterpartyAccountNumber, TransactionDate
    FROM dbo.Transactions
    WHERE AccountId = @AccountId
    ORDER BY TransactionDate DESC, TransactionId DESC;
END
GO

PRINT 'Stored procedures created.';
GO
