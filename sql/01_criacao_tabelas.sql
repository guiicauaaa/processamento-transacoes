CREATE TABLE Merchants (
    Id              INT            IDENTITY(1,1) PRIMARY KEY,
    MerchantId      VARCHAR(50)    NOT NULL UNIQUE,
    Name            VARCHAR(200)   NOT NULL,
    AnticipationFee DECIMAL(5,4)   NOT NULL,
    CreatedAt       DATETIME2      NOT NULL DEFAULT GETDATE()
);

CREATE TABLE MerchantFees (
    Id            INT            IDENTITY(1,1) PRIMARY KEY,
    MerchantId    VARCHAR(50)    NOT NULL,
    PaymentMethod VARCHAR(20)    NOT NULL,
    Brand         VARCHAR(20)    NOT NULL,
    Fee           DECIMAL(5,4)   NOT NULL,
    CreatedAt     DATETIME2      NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_MerchantFees_Merchant FOREIGN KEY (MerchantId)
        REFERENCES Merchants(MerchantId),
    CONSTRAINT UQ_MerchantFees UNIQUE (MerchantId, PaymentMethod, Brand)
);

CREATE TABLE ProcessedTransactions (
    Id            INT            IDENTITY(1,1) PRIMARY KEY,
    Nsu           VARCHAR(50)    NOT NULL,
    MerchantId    VARCHAR(50)    NOT NULL,
    PaymentDate   DATETIME2      NOT NULL,
    PaymentMethod VARCHAR(20)    NOT NULL,
    Brand         VARCHAR(20)    NOT NULL,
    OriginalValue INT            NOT NULL,
    NetValue      INT            NOT NULL,
    IsAnticipated BIT            NOT NULL,
    ProcessedAt   DATETIME2      NOT NULL DEFAULT GETDATE(),
    CONSTRAINT FK_ProcTrans_Merchant FOREIGN KEY (MerchantId)
        REFERENCES Merchants(MerchantId),
    CONSTRAINT UQ_ProcTrans_Nsu UNIQUE (Nsu)
);
