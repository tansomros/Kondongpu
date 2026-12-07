Imports DevExpress.XtraReports.UI

Public Class DocumentViewer
    Inherits System.Web.UI.Page

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load
        If IsNothing(Request.Cookies("KDP")) Then
            Response.Redirect("Default.aspx")
        End If

        If Not IsPostBack Then
            LoadReport(Request("r"))
        End If
    End Sub

    Private Sub LoadReport(reportKey As String)
        Dim report As XtraReport = Nothing

        Try
            Select Case reportKey
                Case "bill"
                    Dim billNumber As String = Convert.ToString(Request("id")).Trim()
                    If billNumber = "" Then
                        ShowReportError("ไม่พบเลขที่ใบเสร็จสำหรับพิมพ์รายงาน")
                        Return
                    End If
                    report = BillReportService.CreateBillReceiptReport(billNumber)

                Case "c1"
                    Dim dates = RequireDateRange()
                    report = BillReportService.CreateBillByCompanyReport(
                        dates.Item1, dates.Item2, StrNull2Zero(Request("c")))

                Case "c2"
                    Dim dates = RequireDateRange()
                    report = BillReportService.CreateBillByCustomerReport(
                        dates.Item1, dates.Item2, StrNull2Zero(Request("c")))

                Case "c3"
                    Dim dates = RequireDateRange()
                    report = BillReportService.CreateBillByCaneReport(
                        dates.Item1, dates.Item2, StrNull2Zero(Request("c")))

                Case "c4"
                    Dim dates = RequireDateRange()
                    report = BillReportService.CreateBillByCarReport(
                        dates.Item1, dates.Item2, Convert.ToString(Request("c")))

                Case "c5"
                    Dim dates = RequireDateRange()
                    report = BillReportService.CreateBillSummaryReport(dates.Item1, dates.Item2)

                Case "c6"
                    Dim dates = RequireDateRange()
                    report = BillReportService.CreateBillDeductReport(dates.Item1, dates.Item2)

                Case Else
                    ShowReportError("ไม่รองรับประเภทรายงานที่ระบุ")
                    Return
            End Select

            report.RequestParameters = False
            ASPxWebDocumentViewer1.OpenReport(report)
        Catch ex As Exception
            ShowReportError(FormatReportException(ex))
        End Try
    End Sub

    Private Function RequireDateRange() As Tuple(Of String, String)
        Dim startDate As String = Convert.ToString(Request("b")).Trim()
        Dim endDate As String = Convert.ToString(Request("e")).Trim()
        If startDate = "" OrElse endDate = "" Then
            Throw New ApplicationException("กรุณาระบุช่วงวันที่เริ่มต้นและสิ้นสุด (b, e)")
        End If
        Return Tuple.Create(startDate, endDate)
    End Function

    Private Shared Function FormatReportException(ex As Exception) As String
        Dim message As String = ex.Message
        Dim inner = ex.InnerException
        While inner IsNot Nothing
            If Not String.IsNullOrWhiteSpace(inner.Message) Then
                message = inner.Message
            End If
            inner = inner.InnerException
        End While

        If message.IndexOf("Could not find stored procedure", StringComparison.OrdinalIgnoreCase) >= 0 Then
            message &= " — ตรวจสอบว่ามี stored procedure รายงานบนฐานข้อมูล kondongpu"
        End If
        Return message
    End Function

    Private Sub ShowReportError(message As String)
        Dim safeMessage As String = HttpUtility.JavaScriptStringEncode(message)
        ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "ReportError",
                                            "openModalWarningInfo(this,'รายงาน','" & safeMessage & "');", True)
    End Sub

End Class