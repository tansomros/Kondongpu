Imports System.Globalization

Public Class PeriodTime
    Inherits System.Web.UI.Page

    Private ReadOnly ctlPeriod As New PeriodController
    Private ReadOnly ctlUser As New UserController
    Private dt As New DataTable

    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load
        If IsNothing(Request.Cookies("KDP")) Then
            Response.Redirect("Default.aspx")
        End If

        If Not IsPostBack Then
            ClearData()
            grdData.PageIndex = 0
            LoadPeriodTimeToGrid()
        End If

        cmdDelete.Attributes.Add("onClick", "javascript:return confirm(""ต้องการลบรอบระยะเวลานี้ใช่หรือไม่?"");")
    End Sub

    Private Sub LoadPeriodTimeToGrid()
        dt = ctlPeriod.PeriodTime_Get()
        With grdData
            .Visible = True
            .DataSource = dt
            .DataBind()
        End With
    End Sub

    Private Sub grdData_RowCommand(sender As Object, e As GridViewCommandEventArgs) Handles grdData.RowCommand
        If Not TypeOf e.CommandSource Is LinkButton Then
            Exit Sub
        End If

        Dim buttonPressed As LinkButton = DirectCast(e.CommandSource, LinkButton)
        Select Case buttonPressed.ID
            Case "imgEdit"
                EditData(StrNull2Zero(e.CommandArgument))
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "PeriodTimeEdit", "openModalMasterData(this,'');", True)
            Case "imgDel"
                DeleteData(StrNull2Zero(e.CommandArgument))
        End Select
    End Sub

    Private Sub grdData_RowDataBound(sender As Object, e As GridViewRowEventArgs) Handles grdData.RowDataBound
        If e.Row.RowType = DataControlRowType.DataRow Then
            e.Row.Cells(1).Text = FormatThaiDate(DataBinder.Eval(e.Row.DataItem, "StartDate"))
            e.Row.Cells(2).Text = FormatThaiDate(DataBinder.Eval(e.Row.DataItem, "EndDate"))
            e.Row.Attributes.Add("onmouseover", "this.originalcolor=this.style.backgroundColor;this.style.backgroundColor='#d9edf7';")
            e.Row.Attributes.Add("onmouseout", "this.style.backgroundColor=this.originalcolor;")

            Dim deleteButton As LinkButton = TryCast(e.Row.FindControl("imgDel"), LinkButton)
            If deleteButton IsNot Nothing Then
                deleteButton.Attributes.Add("onClick", "javascript:return confirm(""ต้องการลบรอบระยะเวลานี้ใช่หรือไม่?"");")
            End If
        End If
    End Sub

    Private Sub EditData(ByVal periodYear As Integer)
        dt = ctlPeriod.PeriodTime_GetByYear(periodYear)
        If dt.Rows.Count > 0 Then
            With dt.Rows(0)
                txtPeriodYear.Text = String.Concat(.Item("PeriodYear"))
                txtStartDate.Text = FormatThaiDate(.Item("StartDate"))
                txtEndDate.Text = FormatThaiDate(.Item("EndDate"))
            End With
            txtPeriodYear.ReadOnly = True
            cmdDelete.Visible = True
        End If
        dt = Nothing
    End Sub

    Private Sub ClearData()
        txtPeriodYear.Text = ""
        If Request.Cookies("CANEYEAR") IsNot Nothing Then
            txtPeriodYear.Text = Request.Cookies("CANEYEAR").Value
        End If
        txtPeriodYear.ReadOnly = False
        txtStartDate.Text = ""
        txtEndDate.Text = ""
        cmdDelete.Visible = False
    End Sub

    Protected Sub cmdSave_Click(sender As Object, e As EventArgs) Handles cmdSave.Click
        Dim periodYear As Integer
        If Not Integer.TryParse(txtPeriodYear.Text.Trim(), periodYear) OrElse periodYear <= 0 Then
            ShowWarning("กรุณาระบุปีให้ถูกต้อง")
            Exit Sub
        End If

        Dim parsedStartDate As DateTime
        Dim parsedEndDate As DateTime

        If Not TryGetDate(txtStartDate.Text, parsedStartDate) OrElse
            Not TryGetDate(txtEndDate.Text, parsedEndDate) Then
            ShowWarning("กรุณาระบุวันที่ให้ถูกต้องในรูปแบบ วัน/เดือน/ปี")
            Exit Sub
        End If

        If parsedStartDate > parsedEndDate Then
            ShowWarning("วันที่เริ่มรับอ้อยต้องไม่เกินวันที่สิ้นสุดรับอ้อย")
            Exit Sub
        End If

        Dim isNew As Boolean = Not txtPeriodYear.ReadOnly
        If isNew AndAlso ctlPeriod.PeriodTime_CheckDuplicate(periodYear) Then
            ShowWarning("ปีนี้มีรอบระยะเวลาการรับอ้อยอยู่ในระบบแล้ว")
            Exit Sub
        End If

        ctlPeriod.PeriodTime_Save(periodYear, parsedStartDate, parsedEndDate)

        Dim actionType As String = If(isNew, ACTTYPE_ADD, ACTTYPE_UPD)
        ctlUser.User_GenLogfile(Request.Cookies("username").Value, actionType, "PeriodTime",
                                If(isNew, "เพิ่ม", "แก้ไข") & "รอบระยะเวลาการรับอ้อย ปี " & periodYear, "")

        grdData.PageIndex = 0
        LoadPeriodTimeToGrid()
        ClearData()
        ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "PeriodTimeSaved",
                                            "openModalSuccess(this,'Success','บันทึกข้อมูลเรียบร้อย');", True)
    End Sub

    Protected Sub cmdClear_Click(sender As Object, e As EventArgs) Handles cmdClear.Click
        ClearData()
    End Sub

    Protected Sub cmdNew_Click(sender As Object, e As EventArgs) Handles cmdNew.Click
        ClearData()
        ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "PeriodTimeNew", "openModalMasterData(this,'');", True)
    End Sub

    Private Sub cmdDelete_Click(sender As Object, e As EventArgs) Handles cmdDelete.Click
        DeleteData(StrNull2Zero(txtPeriodYear.Text))
    End Sub

    Private Sub DeleteData(ByVal periodYear As Integer)
        If periodYear <= 0 Then
            ShowWarning("ไม่พบปีที่ต้องการลบ")
            Exit Sub
        End If

        If ctlPeriod.PeriodTime_Delete(periodYear) > 0 Then
            ctlUser.User_GenLogfile(Request.Cookies("username").Value, ACTTYPE_DEL, "PeriodTime",
                                    "ลบรอบระยะเวลาการรับอ้อย ปี " & periodYear, "")
            grdData.PageIndex = 0
            LoadPeriodTimeToGrid()
            ClearData()
            ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "PeriodTimeDeleted",
                                                "openModalSuccess(this,'Success','ลบข้อมูลเรียบร้อย');", True)
        Else
            ShowWarning("ไม่สามารถลบข้อมูลได้ กรุณาตรวจสอบและลองใหม่อีกครั้ง")
        End If
    End Sub

    Private Sub grdData_PageIndexChanging(sender As Object, e As GridViewPageEventArgs) Handles grdData.PageIndexChanging
        grdData.PageIndex = e.NewPageIndex
        LoadPeriodTimeToGrid()
    End Sub

    Private Sub ShowWarning(ByVal message As String)
        Dim script As String = "openModalMasterData(this,'');openModalWarningInfo(this,'ผลการตรวจสอบ','" &
            HttpUtility.JavaScriptStringEncode(message) & "');"
        ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "PeriodTimeWarning", script, True)
    End Sub

    Private Shared Function TryGetDate(ByVal value As String, ByRef parsedDate As DateTime) As Boolean
        Dim parts() As String = value.Trim().Split("/"c)
        If parts.Length <> 3 Then
            Return False
        End If

        Dim dayValue As Integer
        Dim monthValue As Integer
        Dim yearValue As Integer
        If Not Integer.TryParse(parts(0), dayValue) OrElse
            Not Integer.TryParse(parts(1), monthValue) OrElse
            Not Integer.TryParse(parts(2), yearValue) Then
            Return False
        End If

        If yearValue > 2500 Then
            yearValue -= 543
        End If

        Try
            parsedDate = New DateTime(yearValue, monthValue, dayValue)
        Catch ex As ArgumentOutOfRangeException
            Return False
        End Try

        Return True
    End Function

    Private Shared Function FormatThaiDate(ByVal value As Object) As String
        If value Is Nothing OrElse Convert.IsDBNull(value) Then
            Return ""
        End If

        Dim parsedDate As DateTime
        If TypeOf value Is DateTime Then
            parsedDate = DirectCast(value, DateTime)
        ElseIf Not DateTime.TryParse(Convert.ToString(value, CultureInfo.CurrentCulture), parsedDate) Then
            Return Convert.ToString(value, CultureInfo.CurrentCulture)
        End If

        Return parsedDate.ToString("dd/MM/", CultureInfo.InvariantCulture) & (parsedDate.Year + 543).ToString()
    End Function
End Class
