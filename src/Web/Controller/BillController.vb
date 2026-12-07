Imports Microsoft.ApplicationBlocks.Data
Public Class BillController
    Inherits BaseClass
    Public ds As New DataSet


    Public Function Bill_GetByDate(Bdate As String, Edate As String) As DataTable
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("Bill_GetByDate"), Bdate, Edate)
        Return ds.Tables(0)
    End Function
    Public Function Subbook_GetByDate(Bdate As String, Edate As String) As DataTable
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("Subbook_GetByDate"), Bdate, Edate)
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
    Public Function BillDetail_Add(ByVal BillNumber As String, ByVal BillReference As String, ByVal CarRegisNumber As String, ByVal CaneTypeUID As Integer, ByVal Weight As Double, ByVal UnitPrice As Double, ByVal NetPrice As Double, ByVal GasPrice As Double, ByVal NetBalance As Double, ByVal BillFlag As String, ByVal Remark As String, ByVal StatusFlag As String, ByVal CUser As Integer, ByVal AccountId As Integer, SendDate As String, SendDate2 As Integer) As Integer

        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("BillDetail_Add"), BillNumber, BillReference, CarRegisNumber, CaneTypeUID, Weight, UnitPrice, NetPrice, GasPrice, NetBalance, BillFlag, Remark, StatusFlag, CUser, AccountId, SendDate, SendDate2)
    End Function
    Public Function BillDetail_DeleteByBillNumber(ByVal BillNumber As String) As Integer
        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("BillDetail_DeleteByBillNumber"), BillNumber)
    End Function

    Public Function BillDeduction_GetByBillNumber(BillNumber As String) As DataTable
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("BillDeduction_GetByBillNumber"), BillNumber)
        Return ds.Tables(0)
    End Function

    Public Function BillDeduct_Add(ByVal BillNumber As String, ByVal BillReference As String, ByVal AccountId As Integer, ByVal NetPrice As Double, ByVal CUser As Integer) As Integer

        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("BillDetail_Add"), BillNumber, BillReference, AccountId, NetPrice, CUser)
    End Function
    Public Function Bill_Delete(pBillNumber As String) As Integer

        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("Bill_Delete"), pBillNumber)

    End Function

    Public Function Bill_SaveComplete(ByVal BillYear As Integer,
                                      ByVal BillNumber As String,
                                      ByVal IsNewBill As Boolean,
                                      ByVal BillDate As DateTime,
                                      ByVal CompanyUID As Integer,
                                      ByVal CustomerUID As Integer,
                                      ByVal TotalWeight As Decimal,
                                      ByVal TotalNetPrice As Decimal,
                                      ByVal TotalDeduct As Decimal,
                                      ByVal Balance As Decimal,
                                      ByVal Remark As String,
                                      ByVal CUser As Integer,
                                      ByVal BillingDate As Integer,
                                      ByVal Details As DataTable) As String
        Dim detailXml As String = BuildBillDetailXml(Details)
        Dim result As DataSet = SqlHelper.ExecuteDataset(ConnectionString,
                                                         GetFullyQualifiedName("Bill_SaveComplete"),
                                                         BillYear,
                                                         BillNumber,
                                                         IsNewBill,
                                                         BillDate,
                                                         CompanyUID,
                                                         CustomerUID,
                                                         TotalWeight,
                                                         TotalNetPrice,
                                                         TotalDeduct,
                                                         Balance,
                                                         Remark,
                                                         CUser,
                                                         BillingDate,
                                                         detailXml)

        If result.Tables.Count = 0 OrElse result.Tables(0).Rows.Count = 0 Then
            Throw New ApplicationException("ไม่พบเลขที่บิลหลังจากบันทึกข้อมูล")
        End If

        Return Convert.ToString(result.Tables(0).Rows(0)("BillNumber"))
    End Function

    Public Function Bill_CancelComplete(ByVal BillNumber As String,
                                        ByVal CancelRemark As String,
                                        ByVal CUser As Integer) As Integer
        Return Convert.ToInt32(SqlHelper.ExecuteScalar(ConnectionString,
                                                       GetFullyQualifiedName("Bill_CancelComplete"),
                                                       BillNumber,
                                                       CancelRemark,
                                                       CUser))
    End Function

    Private Function BuildBillDetailXml(ByVal source As DataTable) As String
        Dim exportTable As New DataTable("Detail")
        exportTable.Columns.Add("BillReference", GetType(String))
        exportTable.Columns.Add("CarRegisNumber", GetType(String))
        exportTable.Columns.Add("CaneTypeUID", GetType(Integer))
        exportTable.Columns.Add("Weight", GetType(Decimal))
        exportTable.Columns.Add("UnitPrice", GetType(Decimal))
        exportTable.Columns.Add("NetPrice", GetType(Decimal))
        exportTable.Columns.Add("GasPrice", GetType(Decimal))
        exportTable.Columns.Add("NetBalance", GetType(Decimal))
        exportTable.Columns.Add("BillFlag", GetType(String))
        exportTable.Columns.Add("Remark", GetType(String))
        exportTable.Columns.Add("AccountId", GetType(Integer))
        exportTable.Columns.Add("SendDate", GetType(String))
        exportTable.Columns.Add("SendDate2", GetType(Integer))

        For Each item As DataRow In source.Rows
            If item.RowState <> DataRowState.Deleted Then
                exportTable.Rows.Add(DBNull2Str(item("BillReference")),
                                     DBNull2Str(item("CarRegisNumber")),
                                     DBNull2Zero(item("CaneTypeUID")),
                                     CDec(DBNull2Dbl(item("Weight"))),
                                     CDec(DBNull2Dbl(item("UnitPrice"))),
                                     CDec(DBNull2Dbl(item("NetPrice"))),
                                     CDec(DBNull2Dbl(item("GasPrice"))),
                                     CDec(DBNull2Dbl(item("NetBalance"))),
                                     DBNull2Str(item("BillFlag")),
                                     DBNull2Str(item("Remark")),
                                     DBNull2Zero(item("AccountId")),
                                     NormalizeDetailSendDate(DBNull2Str(item("SendDate"))),
                                     DBNull2Zero(item("iSendDate")))
            End If
        Next

        Using writer As New System.IO.StringWriter()
            exportTable.WriteXml(writer, XmlWriteMode.IgnoreSchema)
            Return writer.ToString()
        End Using
    End Function

    ''' <summary>SendDate in session may already be yyyy-MM-dd from AddPayment2Grid; only convert display dates (dd/mm/yyyy).</summary>
    Private Shared Function NormalizeDetailSendDate(ByVal dateValue As String) As String
        Dim raw As String = dateValue.Trim()
        If raw = "" Then
            Return ""
        End If

        Dim isoDate As DateTime
        If DateTime.TryParseExact(raw, "yyyy-MM-dd", Globalization.CultureInfo.InvariantCulture,
                                  Globalization.DateTimeStyles.None, isoDate) Then
            Return raw.Substring(0, Math.Min(10, raw.Length))
        End If

        Return ConvertStrDate2DBDate(raw)
    End Function





End Class

