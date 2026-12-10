Imports DevExpress.DataAccess.Sql
Imports DevExpress.XtraReports.UI

''' <summary>สร้างรายงาน DevExpress โดยโหลดข้อมูลผ่าน SqlHelper (ไม่ใช้ SqlDataSource.Fill)</summary>
Public Module BillReportService

    Public Function CreateBillReceiptReport(billNumber As String) As rxBillReport
        Dim reportController As New ReportController()
        Dim reportData As New DataSet("BillReportData")

        Dim headerTable As DataTable = reportController.RPT_Bill_Get(billNumber)
        If headerTable Is Nothing OrElse headerTable.Rows.Count = 0 Then
            Throw New ApplicationException("ไม่พบใบเสร็จเลขที่ " & billNumber)
        End If
        headerTable.TableName = "Bill"
        reportData.Tables.Add(headerTable.Copy())

        Dim detailTable As DataTable = reportController.RPT_BillDetail_Get(billNumber)
        If detailTable Is Nothing Then
            detailTable = New DataTable("BillDetail")
        Else
            detailTable.TableName = "BillDetail"
        End If
        reportData.Tables.Add(detailTable.Copy())

        Dim report As New rxBillReport()
        report.Parameters("BillNumber").Value = billNumber
        report.RequestParameters = False
        DetachSqlDataSources(report)

        report.DataSource = reportData
        report.DataMember = "Bill"

        For Each band As Band In report.Bands
            Dim detailReport = TryCast(band, DetailReportBand)
            If detailReport IsNot Nothing AndAlso detailReport.Name = "DetailReport" Then
                detailReport.DataSource = reportData
                detailReport.DataMember = "BillDetail"
                Exit For
            End If
        Next

        Return report
    End Function

    Public Function CreateBillByCompanyReport(startDate As String, endDate As String, companyUid As Integer) As rxBillCompany
        Dim controller As New ReportController()
        Return BuildSingleQueryReport(Of rxBillCompany)(
            controller.RPT_BillByCompany(startDate, endDate, companyUid),
            "RPT_BillByCompany",
            Sub(report)
                report.Parameters("StartDate").Value = startDate
                report.Parameters("EndDate").Value = endDate
                report.Parameters("CompanyUID").Value = companyUid
            End Sub)
    End Function

    Public Function CreateBillByCustomerReport(startDate As String, endDate As String, customerUid As Integer) As rxBillCustomer
        Dim controller As New ReportController()
        Return BuildSingleQueryReport(Of rxBillCustomer)(
            controller.RPT_BillByCustomer(startDate, endDate, customerUid),
            "RPT_BillByCustomer",
            Sub(report)
                report.Parameters("StartDate").Value = startDate
                report.Parameters("EndDate").Value = endDate
                report.Parameters("CustomerUID").Value = customerUid
            End Sub)
    End Function

    Public Function CreateBillByCaneReport(startDate As String, endDate As String, caneUid As Integer) As rxBillCane
        Dim controller As New ReportController()
        Return BuildSingleQueryReport(Of rxBillCane)(
            controller.RPT_BillByCane(startDate, endDate, caneUid),
            "RPT_BillByCane",
            Sub(report)
                report.Parameters("StartDate").Value = startDate
                report.Parameters("EndDate").Value = endDate
                report.Parameters("CaneUID").Value = caneUid
            End Sub)
    End Function

    Public Function CreateBillByCarReport(startDate As String, endDate As String, carRegisNumber As String) As rxBillCar
        Dim controller As New ReportController()
        Return BuildSingleQueryReport(Of rxBillCar)(
            controller.RPT_BillByCar(startDate, endDate, carRegisNumber),
            "RPT_BillByCar",
            Sub(report)
                report.Parameters("StartDate").Value = startDate
                report.Parameters("EndDate").Value = endDate
                report.Parameters("CarRegisNumber").Value = carRegisNumber
            End Sub)
    End Function

    Public Function CreateBillSummaryReport(startDate As String, endDate As String) As rxBillSummary
        Dim controller As New ReportController()
        Return BuildSingleQueryReport(Of rxBillSummary)(
            controller.RPT_BillSummary(startDate, endDate),
            "RPT_BillSummary",
            Sub(report)
                report.Parameters("StartDate").Value = startDate
                report.Parameters("EndDate").Value = endDate
            End Sub)
    End Function

    Public Function CreateBillDeductReport(startDate As String, endDate As String) As rxBillDeduct
        Dim controller As New ReportController()
        Dim table = PrepareBillDeductTable(controller.RPT_BillDeduct(startDate, endDate))
        Return BuildSingleQueryReport(Of rxBillDeduct)(
            table,
            "RPT_BillDeduct",
            Sub(report)
                report.Parameters("StartDate").Value = startDate
                report.Parameters("EndDate").Value = endDate
            End Sub)
    End Function

    ''' <summary>เรียงตาม AccountId ก่อน bind และแปลงคอลัมน์ AccId เก่า (ถ้ามี) เป็น AccountId</summary>
    Private Function PrepareBillDeductTable(source As DataTable) As DataTable
        If source Is Nothing Then
            Return New DataTable("RPT_BillDeduct")
        End If
        If source.Rows.Count = 0 Then
            Return source
        End If

        EnsureBillDeductAccountIdColumn(source)

        If Not source.Columns.Contains("AccountId") Then
            Return source
        End If

        Dim sortColumns As New List(Of String) From {"AccountId"}
        If source.Columns.Contains("BillDate") Then sortColumns.Add("BillDate")
        If source.Columns.Contains("BillNumber") Then sortColumns.Add("BillNumber")
        source.DefaultView.Sort = String.Join(", ", sortColumns) & " ASC"
        Return source.DefaultView.ToTable()
    End Function

    Private Sub EnsureBillDeductAccountIdColumn(table As DataTable)
        If table.Columns.Contains("AccountId") Then
            Return
        End If
        If Not table.Columns.Contains("AccId") Then
            Return
        End If

        table.Columns.Add("AccountId", GetType(Integer))
        For Each row As DataRow In table.Rows
            row("AccountId") = StrNull2Zero(row("AccId"))
        Next
        table.Columns.Remove("AccId")
    End Sub

    Private Function BuildSingleQueryReport(Of T As {XtraReport, New})(
            sourceTable As DataTable,
            dataMember As String,
            configure As Action(Of T)) As T

        Dim table As DataTable = If(sourceTable, New DataTable(dataMember))
        table.TableName = dataMember

        Dim reportData As New DataSet("ReportData")
        reportData.Tables.Add(table.Copy())

        Dim report As New T()
        configure(report)
        report.RequestParameters = False
        DetachSqlDataSources(report)
        report.DataSource = reportData
        report.DataMember = dataMember
        Return report
    End Function

    Private Sub DetachSqlDataSources(report As XtraReport)
        For Each component As Object In report.ComponentStorage
            Dim sqlDataSource = TryCast(component, SqlDataSource)
            If sqlDataSource IsNot Nothing Then
                sqlDataSource.Queries.Clear()
                sqlDataSource.ConnectionName = Nothing
            End If
        Next

        Dim rootSql = TryCast(report.DataSource, SqlDataSource)
        If rootSql IsNot Nothing Then
            rootSql.Queries.Clear()
            rootSql.ConnectionName = Nothing
        End If
    End Sub

End Module