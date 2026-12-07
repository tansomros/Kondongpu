/*
    Stored procedures for rxBillReport (ใบเสร็จรับเงิน).
    Run on the same database as the Web app (kondongpu).
*/

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

CREATE OR ALTER PROCEDURE dbo.RPT_Bill
    @BillNumber varchar(10)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT B.BillNumber,
           B.BillDate,
           CONVERT(varchar(10), B.BillDate, 103) AS BillDtt,
           B.CompanyCode,
           B.CustomerID,
           ISNULL(P.PrefixName, '') AS PrefixName,
           ISNULL(C.FirstName, '') AS FirstName,
           ISNULL(C.LastName, '') AS LastName,
           ISNULL(C.NickName, '') AS NickName,
           ISNULL(B.TotalWeight, 0) AS TotalWeight,
           ISNULL(B.TotalNetPrice, 0) AS TotalNetPrice,
           ISNULL(B.TotalDeduct, 0) AS TotalDeduct,
           ISNULL(B.Balance, 0) AS TotalBalance,
           ISNULL(C.Tel, '') AS Tel,
           ISNULL(C.CustomerAddress, '') AS CustomerAddress,
           ISNULL(U.DisplayName, '') AS UserName
    FROM dbo.Bill B
    INNER JOIN dbo.Customer C ON C.UID = B.CustomerUID
    LEFT JOIN dbo.Prefix P ON P.PrefixID = C.Prefix
    LEFT JOIN dbo.Users U ON U.UserID = B.CUser
    WHERE B.BillNumber = @BillNumber
      AND B.StatusFlag = 'A';
END;
GO

CREATE OR ALTER PROCEDURE dbo.RPT_BillDetail
    @BillNumber varchar(10)
AS
BEGIN
    SET NOCOUNT ON;

    SELECT BD.BillNumber,
           BD.SendDate,
           ISNULL(CONVERT(varchar(10), BD.SendDate, 103), '') AS SendDtt,
           ISNULL(BD.BillReference, '') AS BillReference,
           ISNULL(BD.CarRegisNumber, '') AS CarRegisNumber,
           ISNULL(BD.CaneTypeUID, 0) AS CaneTypeUID,
           CONVERT(varchar(50), ISNULL(BD.AccountId, '')) AS AccId,
           ISNULL(BD.Weight, 0) AS Weight,
           ISNULL(BD.UnitPrice, 0) AS UnitPrice,
           ISNULL(BD.NetPrice, 0) AS NetPrice,
           ISNULL(BD.BillFlag, '') AS BillFlag,
           ISNULL(BD.StatusFlag, '') AS StatusFlag,
           ISNULL(BD.GasPrice, 0) AS GasPrice,
           ISNULL(BD.NetBalance, 0) AS NetBalance,
           CASE
               WHEN BD.BillFlag = 'D' THEN ISNULL(A.AccountName, '')
               ELSE ISNULL(CT.Descriptions, '')
           END AS DeductName,
           CASE
               WHEN BD.BillFlag = 'D' THEN ISNULL(BD.NetPrice, 0)
               ELSE 0
           END AS TotalDeduct
    FROM dbo.BillDetail BD
    LEFT JOIN dbo.Account A ON A.AccountId = TRY_CONVERT(int, BD.AccountId)
    LEFT JOIN dbo.CaneType CT ON CT.UID = BD.CaneTypeUID
    WHERE BD.BillNumber = @BillNumber
      AND ISNULL(BD.StatusFlag, 'A') = 'A'
    ORDER BY BD.UID;
END;
GO