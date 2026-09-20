/*
    Complete bill/loan-payment workflow.
    A bill source is unique by SourceType + SourceNo + SourceAccountId.
*/

SET XACT_ABORT ON;

IF COL_LENGTH('dbo.Payin', 'SourceType') IS NULL
    ALTER TABLE dbo.Payin ADD SourceType varchar(20) NULL;

IF COL_LENGTH('dbo.Payin', 'SourceNo') IS NULL
    ALTER TABLE dbo.Payin ADD SourceNo varchar(50) NULL;

IF COL_LENGTH('dbo.Payin', 'SourceAccountId') IS NULL
    ALTER TABLE dbo.Payin ADD SourceAccountId int NULL;

IF COL_LENGTH('dbo.Bill', 'Cancel_Remark') IS NULL
    ALTER TABLE dbo.Bill ADD Cancel_Remark varchar(255) NULL;

IF COL_LENGTH('dbo.Bill', 'Cancel_By') IS NULL
    ALTER TABLE dbo.Bill ADD Cancel_By int NULL;

IF COL_LENGTH('dbo.Bill', 'Cancel_Date') IS NULL
    ALTER TABLE dbo.Bill ADD Cancel_Date datetime NULL;

/* Repair dates that were converted from Gregorian text by the Thai calendar twice. */
UPDATE B
SET BillDate = X.IntendedBillDate
FROM dbo.Bill B
CROSS APPLY (
    SELECT TRY_CONVERT(date, CONVERT(char(8), B.BillingDate - 5430000), 112) AS IntendedBillDate
) X
WHERE YEAR(B.BillDate) < 1900
  AND X.IntendedBillDate IS NOT NULL;

/* Repair legacy counters that are behind numbers already used in the tables. */
UPDATE R
SET LastRunning = X.MaxRunning
FROM dbo.Running R
INNER JOIN dbo.RunningConfiguration RC ON RC.Code = R.Code
CROSS APPLY (
    SELECT MAX(TRY_CONVERT(int, SUBSTRING(B.BillNumber, 4, 20))) AS MaxRunning
    FROM dbo.Bill B
    WHERE R.Code = 'K'
      AND B.BillNumber LIKE 'K' + RIGHT('00' + CONVERT(varchar(2), R.YearCode), 2) + '%'
      AND LEN(B.BillNumber) = 3 + RC.NumberDigit
) X
WHERE R.Code = 'K'
  AND X.MaxRunning > ISNULL(R.LastRunning, 0);

UPDATE R
SET LastRunning = X.MaxRunning
FROM dbo.Running R
INNER JOIN dbo.RunningConfiguration RC ON RC.Code = R.Code
CROSS APPLY (
    SELECT MAX(TRY_CONVERT(int, SUBSTRING(P.Code, 4, 20))) AS MaxRunning
    FROM dbo.Payin P
    WHERE R.Code = 'S'
      AND P.Code LIKE RIGHT('00' + CONVERT(varchar(2), R.YearCode), 2) + '-%'
      AND LEN(P.Code) = 3 + RC.NumberDigit
) X
WHERE R.Code = 'S'
  AND X.MaxRunning > ISNULL(R.LastRunning, 0);
GO

IF EXISTS (
    SELECT 1
    FROM dbo.Payin
    WHERE PayType = 'D'
      AND (SourceType IS NULL OR SourceNo IS NULL OR SourceAccountId IS NULL)
)
    THROW 50001, N'พบรายการหักหนี้เดิมที่ยังไม่มี Source Key กรุณาตรวจสอบข้อมูลก่อนติดตั้ง', 1;
GO

IF NOT EXISTS (
    SELECT 1
    FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.Payin')
      AND name = 'UX_Payin_BillSource'
)
BEGIN
    CREATE UNIQUE NONCLUSTERED INDEX UX_Payin_BillSource
        ON dbo.Payin (SourceType, SourceNo, SourceAccountId)
        WHERE SourceType IS NOT NULL
          AND SourceNo IS NOT NULL
          AND SourceAccountId IS NOT NULL;
END;
GO

CREATE OR ALTER PROCEDURE dbo.RunningNumber_Reserve
    @Code varchar(5),
    @FullYear int = 0,
    @WithSeparator bit = 0,
    @Number varchar(50) OUTPUT
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @IsCode varchar(1);
    DECLARE @IsYear varchar(1);
    DECLARE @NumberDigit int;
    DECLARE @YearCode int;
    DECLARE @NextNumber int;
    DECLARE @Prefix varchar(20) = '';

    SELECT @IsCode = IsCode,
           @IsYear = IsYear,
           @NumberDigit = NumberDigit
    FROM dbo.RunningConfiguration WITH (UPDLOCK, HOLDLOCK)
    WHERE Code = @Code;

    IF @NumberDigit IS NULL
        THROW 50010, N'ยังไม่ได้กำหนดค่า Running Number', 1;

    IF @FullYear <= 0
        SET @FullYear = YEAR(GETDATE()) + 543;
    ELSE IF @FullYear < 2500
        SET @FullYear = @FullYear + 543;

    SET @YearCode = CASE WHEN @IsYear = 'Y' THEN @FullYear % 100 ELSE 0 END;

    SELECT @NextNumber = ISNULL(LastRunning, 0) + 1
    FROM dbo.Running WITH (UPDLOCK, HOLDLOCK)
    WHERE Code = @Code
      AND YearCode = @YearCode;

    IF @NextNumber IS NULL
    BEGIN
        SET @NextNumber = 1;
        INSERT INTO dbo.Running (Code, YearCode, LastRunning)
        VALUES (@Code, @YearCode, @NextNumber);
    END
    ELSE
    BEGIN
        UPDATE dbo.Running
        SET LastRunning = @NextNumber
        WHERE Code = @Code
          AND YearCode = @YearCode;
    END;

    IF @IsCode = 'Y'
        SET @Prefix = @Code;

    IF @IsYear = 'Y'
        SET @Prefix = @Prefix + RIGHT('00' + CONVERT(varchar(2), @YearCode), 2);

    IF @WithSeparator = 1
        SET @Prefix = @Prefix + '-';

    SET @Number = @Prefix
        + REPLICATE('0', CASE WHEN @NumberDigit > LEN(CONVERT(varchar(20), @NextNumber))
                              THEN @NumberDigit - LEN(CONVERT(varchar(20), @NextNumber))
                              ELSE 0 END)
        + CONVERT(varchar(20), @NextNumber);
END;
GO

CREATE OR ALTER PROCEDURE dbo.BillLoanPayment_Sync
    @BillNumber varchar(10),
    @CustomerUID int,
    @AccountId int,
    @NewAmount decimal(18, 2),
    @PayDate varchar(10),
    @CUser int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

    IF @AccountId NOT IN (4, 5)
        THROW 50002, N'AccountId ไม่ใช่บัญชีเงินกู้หรือบัญชีเช่าซื้อรถ', 1;

    IF @NewAmount < 0
        THROW 50003, N'ยอดหักหนี้ต้องไม่น้อยกว่า 0', 1;

    SET @NewAmount = ROUND(@NewAmount, 2);

    DECLARE @AgreementType varchar(1) = CASE WHEN @AccountId = 4 THEN '1' ELSE '2' END;
    DECLARE @AccountName varchar(255) = CASE WHEN @AccountId = 4
                                             THEN N'รับชำระเงินกู้'
                                             ELSE N'รับชำระค่าเช่า-ซื้อรถ' END;
    DECLARE @PayinUID bigint;
    DECLARE @OldAccNo varchar(10);
    DECLARE @OldAmount decimal(18, 2) = 0;
    DECLARE @OldAppliedAmount decimal(18, 2) = 0;
    DECLARE @OldStatus varchar(1);
    DECLARE @NewAccNo varchar(10);
    DECLARE @ActiveAccountCount int = 0;
    DECLARE @CustomerName varchar(255) = '';
    DECLARE @Descriptions varchar(2000);
    DECLARE @Delta decimal(18, 2) = 0;
    DECLARE @CardBalance decimal(18, 2) = 0;
    DECLARE @DetailBalance decimal(18, 2) = 0;
    DECLARE @CardUID int;
    DECLARE @OldCardUID int;
    DECLARE @PayinCode varchar(50);
    DECLARE @RunningYear int = TRY_CONVERT(int, LEFT(@PayDate, 4));

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @PayinUID = UID,
               @OldAccNo = AccNo,
               @OldAmount = ROUND(ISNULL(Pay_Amount, 0), 2),
               @OldStatus = StatusFlag
        FROM dbo.Payin WITH (UPDLOCK, HOLDLOCK)
        WHERE SourceType = 'BILL'
          AND SourceNo = @BillNumber
          AND SourceAccountId = @AccountId;

        SET @OldAppliedAmount = CASE WHEN @OldStatus = 'A' THEN @OldAmount ELSE 0 END;

        ;WITH Reversed AS (
            SELECT CardDetailUID, SUM(ROUND(ISNULL(Amount, 0), 2)) AS Amount
            FROM dbo.CardDetailPayin WITH (UPDLOCK, HOLDLOCK)
            WHERE PayUID = @PayinUID
              AND StatusFlag = 'A'
            GROUP BY CardDetailUID
        )
        UPDATE CD
        SET CD.Loan_Balance = ROUND(ISNULL(CD.Loan_Balance, 0) + R.Amount, 2),
            CD.CloseDate = NULL,
            CD.MUser = @CUser,
            CD.MWhen = GETDATE()
        FROM dbo.CardDetail CD
        INNER JOIN Reversed R ON R.CardDetailUID = CD.UID;

        IF @NewAmount = 0
        BEGIN
            DELETE FROM dbo.CardDetailPayin
            WHERE PayUID = @PayinUID;
        END
        ELSE
        BEGIN
            UPDATE dbo.CardDetailPayin
            SET StatusFlag = 'D'
            WHERE PayUID = @PayinUID
              AND StatusFlag = 'A';
        END;

        IF @NewAmount > 0
        BEGIN
            SELECT @ActiveAccountCount = COUNT(*),
                   @NewAccNo = MIN(CA.AccNo)
            FROM dbo.Cards CA WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.Agreement A ON A.Code = CA.AgreementNo
            WHERE CA.CustomerUID = @CustomerUID
              AND CA.CardStatus = 'A'
              AND A.AgreementType = @AgreementType;

            IF @ActiveAccountCount = 0
                THROW 50004, N'ไม่พบบัญชีเงินกู้/เช่าซื้อที่ Active สำหรับลูกค้ารายนี้', 1;

            IF @ActiveAccountCount > 1
                THROW 50005, N'พบบัญชีเงินกู้/เช่าซื้อที่ Active มากกว่าหนึ่งบัญชี ไม่สามารถเลือกบัญชีอัตโนมัติได้', 1;

            SELECT @CardBalance = ROUND(ISNULL(Balance, 0), 2),
                   @CardUID = UID
            FROM dbo.Cards WITH (UPDLOCK, HOLDLOCK)
            WHERE AccNo = @NewAccNo;

            SELECT @DetailBalance = ROUND(ISNULL(SUM(ROUND(ISNULL(Loan_Balance, 0), 2)), 0), 2)
            FROM dbo.CardDetail WITH (UPDLOCK, HOLDLOCK)
            WHERE AccNo = @NewAccNo
              AND StatusFlag = 'A';

            SELECT @CustomerName = ISNULL(P.PrefixName, '') + ISNULL(C.FirstName, '') + ' ' + ISNULL(C.LastName, '')
            FROM dbo.Customer C
            LEFT JOIN dbo.Prefix P ON P.PrefixID = C.Prefix
            WHERE C.UID = @CustomerUID;

            SET @Descriptions = @AccountName + ' ' + ISNULL(@CustomerName, '')
                + N' เลขที่บัญชี ' + @NewAccNo
                + N' จำนวนเงิน ' + CONVERT(varchar(50), CONVERT(money, @NewAmount), 1)
                + N' บาท โดยหักหนี้จาก ' + @BillNumber;
        END;

        IF @PayinUID IS NULL AND @NewAmount = 0
        BEGIN
            COMMIT TRANSACTION;
            RETURN;
        END;

        IF @OldAppliedAmount > 0 AND (@NewAmount = 0 OR @OldAccNo <> @NewAccNo)
        BEGIN
            SELECT @OldCardUID = UID
            FROM dbo.Cards WITH (UPDLOCK, HOLDLOCK)
            WHERE AccNo = @OldAccNo;

            IF @OldCardUID IS NULL
                THROW 50007, N'ไม่พบบัญชีเดิมของรายการหักหนี้ จึงไม่สามารถคืนยอดได้', 1;

            UPDATE dbo.Cards
            SET Balance = ROUND(ISNULL(Balance, 0) + @OldAppliedAmount, 2),
                MUser = @CUser,
                MWhen = GETDATE()
            WHERE AccNo = @OldAccNo;

            INSERT INTO dbo.CardTransaction
                (TypeID, CardDate, CardUID, CardDetailUID, Amount,
                 Descriptions, Remark, CUser, CWhen)
            VALUES
                (9, TRY_CONVERT(int, @PayDate), @OldCardUID, CONVERT(int, @PayinUID),
                 @OldAppliedAmount, N'คืนยอดจากการแก้ไข/ยกเลิกรายการหักหนี้ในบิล', @BillNumber, @CUser, GETDATE());
        END;

        IF @NewAmount > 0 AND @OldAccNo = @NewAccNo AND @OldAppliedAmount > 0
        BEGIN
            SET @Delta = @NewAmount - @OldAppliedAmount;

            IF @Delta > @CardBalance
                THROW 50006, N'ยอดหักหนี้มากกว่ายอดหนี้คงเหลือ', 1;

            IF @NewAmount > @DetailBalance
                THROW 50008, N'ยอดหักหนี้มากกว่ายอดคงเหลือในรายละเอียดสัญญา', 1;

            IF @Delta <> 0
            BEGIN
                UPDATE dbo.Cards
                SET Balance = ROUND(ISNULL(Balance, 0) - @Delta, 2),
                    MUser = @CUser,
                    MWhen = GETDATE()
                WHERE AccNo = @NewAccNo;

                INSERT INTO dbo.CardTransaction
                    (TypeID, CardDate, CardUID, CardDetailUID, Amount,
                     Descriptions, Remark, CUser, CWhen)
                VALUES
                    (CASE WHEN @Delta > 0 THEN 1 ELSE 9 END,
                     TRY_CONVERT(int, @PayDate), @CardUID, CONVERT(int, @PayinUID),
                     ABS(@Delta), N'ปรับยอดชำระจากการแก้ไขบิล', @BillNumber, @CUser, GETDATE());
            END;
        END
        ELSE IF @NewAmount > 0
        BEGIN
            IF @NewAmount > @CardBalance
                THROW 50006, N'ยอดหักหนี้มากกว่ายอดหนี้คงเหลือ', 1;

            IF @NewAmount > @DetailBalance
                THROW 50008, N'ยอดหักหนี้มากกว่ายอดคงเหลือในรายละเอียดสัญญา', 1;

            UPDATE dbo.Cards
            SET Balance = ROUND(ISNULL(Balance, 0) - @NewAmount, 2),
                MUser = @CUser,
                MWhen = GETDATE()
            WHERE AccNo = @NewAccNo;
        END;

        IF @PayinUID IS NULL
        BEGIN
            EXEC dbo.RunningNumber_Reserve
                 @Code = 'S',
                 @FullYear = @RunningYear,
                 @WithSeparator = 1,
                 @Number = @PayinCode OUTPUT;

            WHILE EXISTS (SELECT 1 FROM dbo.Payin WITH (UPDLOCK, HOLDLOCK) WHERE Code = @PayinCode)
            BEGIN
                EXEC dbo.RunningNumber_Reserve
                     @Code = 'S',
                     @FullYear = @RunningYear,
                     @WithSeparator = 1,
                     @Number = @PayinCode OUTPUT;
            END;

            SELECT @PayinUID = ISNULL(MAX(UID), 0) + 1
            FROM dbo.Payin WITH (UPDLOCK, HOLDLOCK);

            IF @PayinUID > 2147483647
                THROW 50009, N'เลข UID ของ Payin เกินขอบเขตที่ CardDetailPayin รองรับ', 1;

            INSERT INTO dbo.Payin
                (UID, Code, AccNo, CardType, PayType, PayDate, Pay_Amount,
                 Card_Desc, SlipPath, BankAccount, Descriptions, Remark,
                 CWhen, CUser, StatusFlag, SourceType, SourceNo, SourceAccountId)
            VALUES
                (@PayinUID, @PayinCode, @NewAccNo, '1', 'D', @PayDate, @NewAmount,
                 @AccountName, '', '', @Descriptions, @BillNumber,
                 GETDATE(), @CUser, 'A', 'BILL', @BillNumber, @AccountId);

        END
        ELSE IF @NewAmount = 0
        BEGIN
            DELETE FROM dbo.Payin
            WHERE UID = @PayinUID;
        END
        ELSE
        BEGIN
            UPDATE dbo.Payin
            SET AccNo = @NewAccNo,
                PayDate = @PayDate,
                Pay_Amount = @NewAmount,
                Card_Desc = @AccountName,
                Descriptions = @Descriptions,
                Remark = @BillNumber,
                StatusFlag = 'A',
                Cancel_Remark = NULL,
                Cancel_By = NULL,
                Cancel_Date = NULL
            WHERE UID = @PayinUID;
        END;

        IF @NewAmount > 0
        BEGIN
            DECLARE @Remaining decimal(18, 2) = @NewAmount;
            DECLARE @CardDetailUID bigint;
            DECLARE @LoanBalance decimal(18, 2);
            DECLARE @AppliedAmount decimal(18, 2);

            DECLARE CardDetailCursor CURSOR LOCAL FAST_FORWARD FOR
                SELECT UID, ROUND(ISNULL(Loan_Balance, 0), 2)
                FROM dbo.CardDetail WITH (UPDLOCK, HOLDLOCK)
                WHERE AccNo = @NewAccNo
                  AND StatusFlag = 'A'
                  AND ROUND(ISNULL(Loan_Balance, 0), 2) > 0
                ORDER BY UID;

            OPEN CardDetailCursor;
            FETCH NEXT FROM CardDetailCursor INTO @CardDetailUID, @LoanBalance;

            WHILE @@FETCH_STATUS = 0 AND @Remaining > 0
            BEGIN
                SET @AppliedAmount = CASE WHEN @LoanBalance > @Remaining THEN @Remaining ELSE @LoanBalance END;

                UPDATE dbo.CardDetail
                SET Loan_Balance = ROUND(ISNULL(Loan_Balance, 0) - @AppliedAmount, 2),
                    CloseDate = CASE WHEN ROUND(ISNULL(Loan_Balance, 0) - @AppliedAmount, 2) = 0
                                     THEN GETDATE() ELSE NULL END,
                    MUser = @CUser,
                    MWhen = GETDATE()
                WHERE UID = @CardDetailUID;

                INSERT INTO dbo.CardDetailPayin
                    (PayUID, CardDetailUID, Amount, CUser, CWhen, StatusFlag)
                VALUES
                    (CONVERT(int, @PayinUID), CONVERT(int, @CardDetailUID), @AppliedAmount,
                     @CUser, GETDATE(), 'A');

                SET @Remaining = ROUND(@Remaining - @AppliedAmount, 2);
                FETCH NEXT FROM CardDetailCursor INTO @CardDetailUID, @LoanBalance;
            END;

            CLOSE CardDetailCursor;
            DEALLOCATE CardDetailCursor;

            IF @Remaining <> 0
                THROW 50008, N'ไม่สามารถกระจายยอดชำระลงรายละเอียดสัญญาได้ครบถ้วน', 1;

            IF NOT (@OldAccNo = @NewAccNo AND @OldAppliedAmount > 0) OR @Delta = @NewAmount
            BEGIN
                INSERT INTO dbo.CardTransaction
                    (TypeID, CardDate, CardUID, CardDetailUID, Amount,
                     Descriptions, Remark, CUser, CWhen)
                VALUES
                    (1, TRY_CONVERT(int, @PayDate), @CardUID, CONVERT(int, @PayinUID),
                     @NewAmount, N'รับชำระโดยหักหนี้จากบิล', @BillNumber, @CUser, GETDATE());
            END;
        END;

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF CURSOR_STATUS('local', 'CardDetailCursor') >= 0
            CLOSE CardDetailCursor;
        IF CURSOR_STATUS('local', 'CardDetailCursor') >= -1
            DEALLOCATE CardDetailCursor;
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Bill_SaveComplete
    @BillYear int,
    @BillNumber varchar(10),
    @IsNewBill bit,
    @BillDate date,
    @CompanyUID int,
    @CustomerUID int,
    @TotalWeight decimal(18, 2),
    @TotalNetPrice decimal(18, 2),
    @TotalDeduct decimal(18, 2),
    @Balance decimal(18, 2),
    @Remark varchar(1000),
    @CUser int,
    @BillingDate int,
    @BillDetails xml
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

    DECLARE @CompanyCode varchar(10);
    DECLARE @CustomerID varchar(10);
    DECLARE @PayDate varchar(10) = CONVERT(varchar(10), @BillingDate);
    DECLARE @LoanAmount decimal(18, 2) = 0;
    DECLARE @CarAmount decimal(18, 2) = 0;
    DECLARE @ReservedBillNumber varchar(50);

    DECLARE @Details TABLE (
        BillReference varchar(10) NULL,
        CarRegisNumber varchar(50) NULL,
        CaneTypeUID int NOT NULL,
        Weight decimal(18, 2) NULL,
        UnitPrice decimal(18, 2) NULL,
        NetPrice decimal(18, 2) NULL,
        GasPrice decimal(18, 2) NULL,
        NetBalance decimal(18, 2) NULL,
        BillFlag varchar(1) NULL,
        Remark varchar(100) NULL,
        AccountId int NOT NULL,
        SendDate date NULL,
        SendDate2 int NULL
    );

    BEGIN TRY
        BEGIN TRANSACTION;

        IF @IsNewBill = 1
        BEGIN
            EXEC dbo.RunningNumber_Reserve
                 @Code = 'K',
                 @FullYear = @BillYear,
                 @WithSeparator = 0,
                 @Number = @ReservedBillNumber OUTPUT;

            WHILE EXISTS (SELECT 1 FROM dbo.Bill WITH (UPDLOCK, HOLDLOCK) WHERE BillNumber = @ReservedBillNumber)
            BEGIN
                EXEC dbo.RunningNumber_Reserve
                     @Code = 'K',
                     @FullYear = @BillYear,
                     @WithSeparator = 0,
                     @Number = @ReservedBillNumber OUTPUT;
            END;

            SET @BillNumber = @ReservedBillNumber;
        END
        ELSE IF NOT EXISTS (
            SELECT 1 FROM dbo.Bill WITH (UPDLOCK, HOLDLOCK) WHERE BillNumber = @BillNumber
        )
            THROW 50020, N'ไม่พบบิลที่ต้องการแก้ไข', 1;

        IF @BillNumber IS NULL OR @BillNumber = ''
            THROW 50021, N'ไม่สามารถสร้างเลขที่บิลได้', 1;

        SELECT @CompanyCode = Code
        FROM dbo.Company
        WHERE UID = @CompanyUID;

        SELECT @CustomerID = CustomerID
        FROM dbo.Customer
        WHERE UID = @CustomerUID;

        IF @CompanyCode IS NULL
            THROW 50022, N'ไม่พบข้อมูลบริษัทที่เลือก', 1;

        IF @CustomerID IS NULL
            THROW 50023, N'ไม่พบข้อมูลลูกค้าที่เลือก', 1;

        INSERT INTO @Details
            (BillReference, CarRegisNumber, CaneTypeUID, Weight, UnitPrice,
             NetPrice, GasPrice, NetBalance, BillFlag, Remark, AccountId,
             SendDate, SendDate2)
        SELECT NULLIF(N.value('string((BillReference/text())[1])', 'varchar(10)'), ''),
               NULLIF(N.value('string((CarRegisNumber/text())[1])', 'varchar(50)'), ''),
               ISNULL(TRY_CONVERT(int, NULLIF(N.value('string((CaneTypeUID/text())[1])', 'varchar(20)'), '')), 0),
               ISNULL(TRY_CONVERT(decimal(18, 2), NULLIF(N.value('string((Weight/text())[1])', 'varchar(50)'), '')), 0),
               ISNULL(TRY_CONVERT(decimal(18, 2), NULLIF(N.value('string((UnitPrice/text())[1])', 'varchar(50)'), '')), 0),
               ISNULL(TRY_CONVERT(decimal(18, 2), NULLIF(N.value('string((NetPrice/text())[1])', 'varchar(50)'), '')), 0),
               ISNULL(TRY_CONVERT(decimal(18, 2), NULLIF(N.value('string((GasPrice/text())[1])', 'varchar(50)'), '')), 0),
               ISNULL(TRY_CONVERT(decimal(18, 2), NULLIF(N.value('string((NetBalance/text())[1])', 'varchar(50)'), '')), 0),
               NULLIF(N.value('string((BillFlag/text())[1])', 'varchar(1)'), ''),
               NULLIF(N.value('string((Remark/text())[1])', 'varchar(100)'), ''),
               ISNULL(TRY_CONVERT(int, NULLIF(N.value('string((AccountId/text())[1])', 'varchar(20)'), '')), 0),
               TRY_CONVERT(date, NULLIF(N.value('string((SendDate/text())[1])', 'varchar(20)'), '')),
               ISNULL(TRY_CONVERT(int, NULLIF(N.value('string((SendDate2/text())[1])', 'varchar(20)'), '')), 0)
        FROM @BillDetails.nodes('/DocumentElement/Detail') AS T(N);

        IF EXISTS (SELECT 1 FROM dbo.Bill WHERE BillNumber = @BillNumber)
        BEGIN
            UPDATE dbo.Bill
            SET BillYear = @BillYear,
                BillDate = @BillDate,
                BillingDate = @BillingDate,
                CompanyCode = @CompanyCode,
                CustomerID = @CustomerID,
                CompanyUID = @CompanyUID,
                CustomerUID = @CustomerUID,
                TotalWeight = @TotalWeight,
                TotalNetPrice = @TotalNetPrice,
                TotalDeduct = @TotalDeduct,
                Balance = @Balance,
                Remark = @Remark,
                StatusFlag = 'A',
                MUser = @CUser,
                MWhen = GETDATE(),
                Cancel_Remark = NULL,
                Cancel_By = NULL,
                Cancel_Date = NULL
            WHERE BillNumber = @BillNumber;
        END
        ELSE
        BEGIN
            INSERT INTO dbo.Bill
                (BillYear, BillNumber, BillDate, BillingDate, CompanyCode, CustomerID,
                 CompanyUID, CustomerUID, TotalWeight, TotalNetPrice, TotalDeduct,
                 Balance, Remark, CUser, CWhen, MUser, MWhen, StatusFlag)
            VALUES
                (@BillYear, @BillNumber, @BillDate, @BillingDate, @CompanyCode, @CustomerID,
                 @CompanyUID, @CustomerUID, @TotalWeight, @TotalNetPrice, @TotalDeduct,
                 @Balance, @Remark, @CUser, GETDATE(), @CUser, GETDATE(), 'A');
        END;

        DELETE FROM dbo.BillDetail
        WHERE BillNumber = @BillNumber;

        INSERT INTO dbo.BillDetail
            (BillNumber, BillReference, CarRegisNumber, SendDate, CaneTypeUID,
             AccountId, Weight, UnitPrice, NetPrice, GasPrice, NetBalance,
             BillFlag, Remark, StatusFlag, CUser, CWhen, SendDate2)
        SELECT @BillNumber, BillReference, CarRegisNumber, SendDate, CaneTypeUID,
               CONVERT(varchar(50), AccountId), Weight, UnitPrice, NetPrice, GasPrice,
               NetBalance, BillFlag, Remark, 'A', @CUser, GETDATE(), SendDate2
        FROM @Details;

        SELECT @LoanAmount = ISNULL(SUM(NetPrice), 0)
        FROM @Details
        WHERE AccountId = 4;

        SELECT @CarAmount = ISNULL(SUM(NetPrice), 0)
        FROM @Details
        WHERE AccountId = 5;

        EXEC dbo.BillLoanPayment_Sync @BillNumber, @CustomerUID, 4, @LoanAmount, @PayDate, @CUser;
        EXEC dbo.BillLoanPayment_Sync @BillNumber, @CustomerUID, 5, @CarAmount, @PayDate, @CUser;

        COMMIT TRANSACTION;
        SELECT @BillNumber AS BillNumber;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.Bill_CancelComplete
    @BillNumber varchar(10),
    @CancelRemark varchar(255),
    @CUser int
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    SET TRANSACTION ISOLATION LEVEL SERIALIZABLE;

    DECLARE @CustomerUID int;
    DECLARE @PayDate varchar(10);

    BEGIN TRY
        BEGIN TRANSACTION;

        SELECT @CustomerUID = CustomerUID,
               @PayDate = COALESCE(CONVERT(varchar(10), BillingDate),
                                   CONVERT(varchar(4), YEAR(BillDate) + 543)
                                   + RIGHT('0' + CONVERT(varchar(2), MONTH(BillDate)), 2)
                                   + RIGHT('0' + CONVERT(varchar(2), DAY(BillDate)), 2))
        FROM dbo.Bill WITH (UPDLOCK, HOLDLOCK)
        WHERE BillNumber = @BillNumber;

        IF @CustomerUID IS NULL
            THROW 50024, N'ไม่พบบิลที่ต้องการยกเลิก', 1;

        EXEC dbo.BillLoanPayment_Sync @BillNumber, @CustomerUID, 4, 0, @PayDate, @CUser;
        EXEC dbo.BillLoanPayment_Sync @BillNumber, @CustomerUID, 5, 0, @PayDate, @CUser;

        IF EXISTS (
            SELECT 1
            FROM dbo.Payin
            WHERE SourceType = 'BILL'
              AND SourceNo = @BillNumber
        )
            THROW 50025, N'ไม่สามารถลบรายการ Payin ของบิลได้ครบถ้วน', 1;

        UPDATE dbo.Bill
        SET StatusFlag = 'D',
            Cancel_Remark = NULLIF(@CancelRemark, ''),
            Cancel_By = @CUser,
            Cancel_Date = GETDATE(),
            MUser = @CUser,
            MWhen = GETDATE()
        WHERE BillNumber = @BillNumber;

        UPDATE dbo.BillDetail
        SET StatusFlag = 'D',
            MUser = @CUser,
            MWhen = GETDATE()
        WHERE BillNumber = @BillNumber;

        COMMIT TRANSACTION;
        SELECT 1;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0
            ROLLBACK TRANSACTION;
        THROW;
    END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE dbo.BillDetail_GetByBillNumber
    @BillNumber varchar(10)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT ROW_NUMBER() OVER (PARTITION BY BD.BillFlag ORDER BY BD.UID ASC) AS SEQUID,
           BD.BillNumber,
           B.BillDate,
           B.CompanyCode,
           B.CustomerID,
           ISNULL(BD.SendDate2, 0) AS iSendDate,
           ISNULL(CONVERT(varchar(10), BD.SendDate, 103), '') AS SendDate,
           BD.CarRegisNumber,
           BD.CaneTypeUID,
           (SELECT CT.Descriptions FROM dbo.CaneType CT WHERE CT.UID = BD.CaneTypeUID) AS CaneName,
           BD.Weight,
           BD.UnitPrice,
           BD.NetPrice,
           BD.GasPrice,
           BD.NetBalance,
           BD.BillFlag,
           BD.BillReference,
           BD.Remark,
           BD.UID,
           BD.AccountId
    FROM dbo.BillDetail BD
    INNER JOIN dbo.Bill B ON B.BillNumber = BD.BillNumber
    WHERE BD.BillNumber = @BillNumber;
END;
GO
