/* =====================================================================
   DBS Credit Union - B7IS111 Object Oriented Programming (CA 2)
   Script 02 : Create tables, constraints and the transfer reference sequence
   Re-runnable: drops existing objects first (ALL DATA IS LOST).
   ===================================================================== */
USE DBSCreditUnion;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF OBJECT_ID(N'dbo.Transactions', N'U') IS NOT NULL DROP TABLE dbo.Transactions;
IF OBJECT_ID(N'dbo.Accounts', N'U')     IS NOT NULL DROP TABLE dbo.Accounts;
IF OBJECT_ID(N'dbo.Users', N'U')        IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID(N'dbo.TransferReferenceSeq', N'SO') IS NOT NULL DROP SEQUENCE dbo.TransferReferenceSeq;
GO

/* ---------------------------------------------------------------------
   Users : internal DBS CU staff who may log in (REQ 3).
   Passwords are stored as SHA-256( Salt + Password ) using UTF-16 text,
   identical to the hashing performed by DBSCU.Business.PasswordHasher.
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Users
(
    UserId       INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Username     NVARCHAR(50)      NOT NULL CONSTRAINT UQ_Users_Username UNIQUE,
    FullName     NVARCHAR(100)     NOT NULL,
    PasswordHash VARBINARY(32)     NOT NULL,
    Salt         NVARCHAR(32)      NOT NULL,
    IsActive     BIT               NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1)
);
GO

/* ---------------------------------------------------------------------
   Accounts : bank accounts (REQ 6 / REQ 7).
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Accounts
(
    AccountId      INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Accounts PRIMARY KEY,
    AccountNumber  INT               NOT NULL,
    SortCode       INT               NOT NULL,
    AccountType    NVARCHAR(10)      NOT NULL,
    FirstName      NVARCHAR(50)      NOT NULL,
    Surname        NVARCHAR(50)      NOT NULL,
    Email          NVARCHAR(100)     NOT NULL,
    Phone          NVARCHAR(20)      NOT NULL,
    AddressLine1   NVARCHAR(100)     NOT NULL,
    AddressLine2   NVARCHAR(100)     NULL,
    City           NVARCHAR(50)      NOT NULL,
    County         NVARCHAR(30)      NOT NULL,
    InitialBalance DECIMAL(18,2)     NOT NULL,
    Balance        DECIMAL(18,2)     NOT NULL,
    OverdraftLimit DECIMAL(18,2)     NOT NULL CONSTRAINT DF_Accounts_Overdraft DEFAULT (0),
    DateCreated    DATETIME2(0)      NOT NULL CONSTRAINT DF_Accounts_DateCreated DEFAULT (SYSDATETIME()),

    CONSTRAINT UQ_Accounts_SortCode_AccountNumber UNIQUE (SortCode, AccountNumber),
    CONSTRAINT CK_Accounts_AccountNumber  CHECK (AccountNumber BETWEEN 10000000 AND 99999999),
    CONSTRAINT CK_Accounts_SortCode       CHECK (SortCode BETWEEN 100000 AND 999999),
    CONSTRAINT CK_Accounts_AccountType    CHECK (AccountType IN (N'Current', N'Savings')),
    CONSTRAINT CK_Accounts_InitialBalance CHECK (InitialBalance >= 0),
    CONSTRAINT CK_Accounts_Overdraft      CHECK (OverdraftLimit >= 0),
    -- A savings account does not have an overdraft.
    CONSTRAINT CK_Accounts_SavingsNoOverdraft CHECK (AccountType = N'Current' OR OverdraftLimit = 0),
    -- The balance can never go beyond the account limit.
    CONSTRAINT CK_Accounts_WithinLimit    CHECK (Balance >= -OverdraftLimit)
);
GO

/* ---------------------------------------------------------------------
   Transactions : audit of all funds entering and leaving an account (REQ 10).
   --------------------------------------------------------------------- */
CREATE TABLE dbo.Transactions
(
    TransactionId             INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Transactions PRIMARY KEY,
    AccountId                 INT               NOT NULL
        CONSTRAINT FK_Transactions_Accounts REFERENCES dbo.Accounts(AccountId),
    TransactionType           NVARCHAR(20)      NOT NULL,
    Amount                    DECIMAL(18,2)     NOT NULL,
    BalanceAfter              DECIMAL(18,2)     NOT NULL,
    Description               NVARCHAR(200)     NULL,
    TransferReference         BIGINT            NULL,
    CounterpartySortCode      INT               NULL,
    CounterpartyAccountNumber INT               NULL,
    TransactionDate           DATETIME2(0)      NOT NULL CONSTRAINT DF_Transactions_Date DEFAULT (SYSDATETIME()),

    CONSTRAINT CK_Transactions_Amount CHECK (Amount > 0),
    CONSTRAINT CK_Transactions_Type   CHECK (TransactionType IN
        (N'Opening Deposit', N'Deposit', N'Withdrawal', N'Transfer In', N'Transfer Out'))
);
GO

CREATE INDEX IX_Transactions_AccountId ON dbo.Transactions(AccountId, TransactionDate DESC);
CREATE INDEX IX_Transactions_TransferReference ON dbo.Transactions(TransferReference) WHERE TransferReference IS NOT NULL;
GO

/* ---------------------------------------------------------------------
   Sequence providing a unique transfer reference number (REQ 9).
   --------------------------------------------------------------------- */
CREATE SEQUENCE dbo.TransferReferenceSeq AS BIGINT START WITH 50000001 INCREMENT BY 1;
GO

PRINT 'Tables created.';
GO
