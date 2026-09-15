Imports Microsoft.ApplicationBlocks.Data
Public Class BillController
    Inherits BaseClass
    Public ds As New DataSet


    Public Function Bill_GetByDate(Bdate As String, Edate As String) As DataTable
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("Bill_GetByDate"), Bdate, Edate)
        Return ds.Tables(0)
    End Function

    Public Function Bill_Add(ACCNO As String, Descriptions As String, CreateDate As String, BillNo As String, dr As Double, cr As Double, Chk As String, remark As String, bankno As String, CreateBy As String, UpdBy As String, LASTUPDATE As String, payType As String, CostNo As String) As Integer
        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("Bill_Add"), ACCNO, Descriptions, CreateDate, BillNo, dr, cr, Chk, remark, bankno, CreateBy, UpdBy, LASTUPDATE, payType, CostNo)
    End Function

    Public Function Bill_Update(ACCNO As String, Descriptions As String, CreateDate As String, BillNo As String, dr As Double, cr As Double, Chk As String, remark As String, bankno As String, CreateBy As String, UpdBy As String, LASTUPDATE As String, pID As Integer, payType As String, CostNo As String) As Integer
        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("Bill_Update"), ACCNO, Descriptions, CreateDate, BillNo, dr, cr, Chk, remark, bankno, CreateBy, UpdBy, LASTUPDATE, pID, payType, CostNo)
    End Function

    Public Function Bill_GetSearch(Bdate As String, Edate As String, CustomerUID As String, CompanyUID As String, Status As String) As DataTable
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("Bill_GetSearch"), Bdate, Edate, CustomerUID, CompanyUID, Status)
        Return ds.Tables(0)
    End Function
    Public Function Bill_GetByUID(PUID As Integer) As DataTable
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("Bill_GetByUID"), PUID)
        Return ds.Tables(0)
    End Function
    Public Function BillDetail_ChkDupBillReceipt(ByVal CaneYear As Integer, ByVal BillRef As String, CompUID As String) As Boolean
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("BillDetail_ChkDupBillReceipt"), CaneYear, BillRef, CompUID)
        If ds.Tables(0).Rows(0)(0) > 0 Then
            Return True
        Else
            Return False
        End If
    End Function
    'Public Function BillDetail_ChkDupBillReceipt(ByVal BillRef As String, CompUID As String, SendDate As String) As Boolean
    '    ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("BillDetail_ChkDupBillReceipt"), BillRef, CompUID, SendDate)
    '    If ds.Tables(0).Rows(0)(0) > 0 Then
    '        Return True
    '    Else
    '        Return False
    '    End If
    'End Function
    Public Function BillDetail_ChkDupBillDeduct(ByVal BillRef As String, CompCode As String) As Boolean
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("BillDetail_ChkDupBillDeduct"), BillRef, CompCode)
        If ds.Tables(0).Rows(0)(0) > 0 Then
            Return True
        Else
            Return False
        End If
    End Function


    Public Function Bill_Save(BillYear As Integer, BillNumber As String _
         , BillDate As String _
         , CompanyUID As Integer _
         , CustomerUID As Integer _
         , TotalWeight As Double _
         , TotalNetPrice As Double _
         , TotalDeduct As Double _
         , Balance As Double _
         , Remark As String _
         , Cuser As Integer, BillingDate As Integer) As Integer
        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("Bill_Save"), BillYear, BillNumber _
         , BillDate _
         , CompanyUID _
         , CustomerUID _
         , TotalWeight _
         , TotalNetPrice _
         , TotalDeduct _
         , Balance _
         , Remark _
         , Cuser, BillingDate)
    End Function
    Public Function BillDetail_GetByBillNumber(BillNumber As String) As DataTable
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("BillDetail_GetByBillNumber"), BillNumber)
        Return ds.Tables(0)
    End Function
    Public Function BillDetail_Add(ByVal BillNumber As String, ByVal BillReference As String, ByVal CarRegisNumber As String, ByVal CaneTypeUID As Integer, ByVal Weight As Double, ByVal UnitPrice As Double, ByVal NetPrice As Double, ByVal GasPrice As Double, ByVal NetBalance As Double, ByVal BillFlag As String, ByVal Remark As String, ByVal StatusFlag As String, ByVal CUser As Integer, ByVal ACCID As Integer, SendDate As String, SendDate2 As Integer) As Integer

        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("BillDetail_Add"), BillNumber, BillReference, CarRegisNumber, CaneTypeUID, Weight, UnitPrice, NetPrice, GasPrice, NetBalance, BillFlag, Remark, StatusFlag, CUser, ACCID, SendDate, SendDate2)
    End Function
    Public Function BillDetail_DeleteByBillNumber(ByVal BillNumber As String) As Integer
        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("BillDetail_DeleteByBillNumber"), BillNumber)
    End Function

    Public Function BillDeduction_GetByBillNumber(BillNumber As String) As DataTable
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("BillDeduction_GetByBillNumber"), BillNumber)
        Return ds.Tables(0)
    End Function

    Public Function BillDeduct_Add(ByVal BillNumber As String, ByVal BillReference As String, ByVal ACCID As Integer, ByVal NetPrice As Double, ByVal CUser As Integer) As Integer

        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("BillDetail_Add"), BillNumber, BillReference, ACCID, NetPrice, CUser)
    End Function
    Public Function Bill_Delete(pBillNumber As String) As Integer

        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("Bill_Delete"), pBillNumber)

    End Function





End Class

