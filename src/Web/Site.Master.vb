Imports System.IO
Imports Newtonsoft.Json

Public Class Site
    Inherits System.Web.UI.MasterPage
    Dim dt As New DataTable
    Protected CurrentRoleId As Integer
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As System.EventArgs) Handles Me.Load

        If IsNothing(Request.Cookies("KDP")) Then
            RedirectToLogin()
            Return
        End If

        Dim userId As String = GetLoginUserId()
        If String.IsNullOrWhiteSpace(userId) Then
            RedirectToLogin()
            Return
        End If

        CurrentRoleId = EnsureRoleId(userId)
        If CurrentRoleId <= 0 Then
            RedirectToLogin()
            Return
        End If

        Dim caneYear As String = EnsureConfigurationCookie("CANEYEAR", CFG_CANEYEAR)
        EnsureConfigurationCookie("LOANYEAR", CFG_LOANYEAR)

        If Not IsPostBack Then
            lblYear.Text = caneYear
            LoadUserDetail(userId)
            'LoadUserRole()
        End If
        LoadCalendarData()
    End Sub

    Private Sub LoadUserDetail(userId As String)
        Dim ctlU As New UserController
        dt = ctlU.User_GetByUserID(userId)
        If dt Is Nothing Then
            dt = New DataTable()
        End If

        If dt.Rows.Count > 0 Then
            lblUserName1.Text = String.Concat(dt.Rows(0)("DisplayName"))
            lblUsername2.Text = String.Concat(dt.Rows(0)("DisplayName"))


            'lblUserDesc.Text = Request.Cookies("PeriodName")
            'lblPeriod.Text = Request.Cookies("PeriodName")
            'lblUserDept.Text = String.Concat(dt.Rows(0)("DepartmentName"))
            If dt.Rows(0)("RoleID") = 1 Then
                lblProfileDesc.Text = ""
                'lblLocationName.Text = String.Concat(dt.Rows(0)("LocationName"))
            Else
                lblProfileDesc.Text = "ฅนดงพุ"
            End If

            If DBNull2Str(dt.Rows(0).Item("ImagePath")) <> "" Then
                Dim objfile As FileInfo = New FileInfo(Server.MapPath("~/" & PictureUser & "/" & dt.Rows(0).Item("ImagePath")))

                If objfile.Exists Then
                    imgUser1.ImageUrl = "~/" & PictureUser & "/" & dt.Rows(0).Item("ImagePath")
                    imgUser2.ImageUrl = "~/" & PictureUser & "/" & dt.Rows(0).Item("ImagePath")
                Else
                    imgUser1.ImageUrl = "~/" & PictureUser & "/user_blank.jpg"
                    imgUser2.ImageUrl = "~/" & PictureUser & "/user_blank.jpg"
                End If
            Else
                imgUser1.ImageUrl = "~/" & PictureUser & "/user_blank.jpg"
                imgUser2.ImageUrl = "~/" & PictureUser & "/user_blank.jpg"
            End If

        End If
        dt = Nothing
    End Sub

    Private Function GetLoginUserId() As String
        Dim userCookie As HttpCookie = Request.Cookies("UserID")
        If userCookie IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(userCookie.Value) Then
            Return userCookie.Value
        End If

        Dim loginCookie As HttpCookie = Request.Cookies("KDP")
        If loginCookie IsNot Nothing Then
            Return String.Concat(loginCookie("UserID"))
        End If

        Return String.Empty
    End Function

    Private Function EnsureRoleId(userId As String) As Integer
        Dim roleCookie As HttpCookie = Request.Cookies("ROLE_ID")
        If roleCookie IsNot Nothing AndAlso IsNumeric(roleCookie.Value) Then
            Return StrNull2Zero(roleCookie.Value)
        End If

        Dim loginCookie As HttpCookie = Request.Cookies("KDP")
        If loginCookie IsNot Nothing AndAlso IsNumeric(loginCookie("RoleID")) Then
            Return StrNull2Zero(loginCookie("RoleID"))
        End If

        Dim ctlU As New UserController()
        Dim userData As DataTable = ctlU.User_GetByUserID(StrNull2Zero(userId))
        If userData Is Nothing OrElse userData.Rows.Count = 0 Then
            Return -1
        End If

        Dim roleId As Integer = DBNull2Zero(userData.Rows(0)("RoleID"))
        If roleId <= 0 Then
            Return -1
        End If

        SetLoginCookie("ROLE_ID", roleId.ToString())
        Return roleId
    End Function

    Private Function EnsureConfigurationCookie(cookieName As String, configCode As String) As String
        Dim currentCookie As HttpCookie = Request.Cookies(cookieName)
        If currentCookie IsNot Nothing AndAlso Not String.IsNullOrWhiteSpace(currentCookie.Value) Then
            Return currentCookie.Value
        End If

        Dim ctlCfg As New SystemConfigController()
        Dim configValue As String = ctlCfg.SystemConfig_GetByCode(configCode)
        If String.IsNullOrWhiteSpace(configValue) Then
            Throw New ApplicationException("ไม่พบการตั้งค่า " & configCode & " ใน SystemConfig")
        End If

        SetLoginCookie(cookieName, configValue)

        Return configValue
    End Function

    Private Sub SetLoginCookie(cookieName As String, value As String)
        Dim newCookie As New HttpCookie(cookieName, value)
        newCookie.HttpOnly = True
        newCookie.Secure = Request.IsSecureConnection
        newCookie.SameSite = SameSiteMode.Lax
        newCookie.Path = If(String.IsNullOrEmpty(Request.ApplicationPath), "/", Request.ApplicationPath)
        newCookie.Expires = DateTime.Now.AddMinutes(60)
        Response.Cookies.Set(newCookie)
    End Sub

    Private Sub RedirectToLogin()
        Response.Redirect("Default.aspx", False)
        Context.ApplicationInstance.CompleteRequest()
    End Sub


    'Private Sub LoadUserRole()
    '    'Dim ctlU As New UserController
    '    'dt = ctlU.User_GetUserRole(Request.Cookies("userid").value)
    '    If Request.Cookies("ROLE_ID").Value > 0 Then
    '        lblUserRole.Text = ""
    '        'For i = 0 To dt.Rows.Count - 1
    '        Select Case Request.Cookies("ROLE_ID").Value
    '            Case "1"
    '                lblUserRole.Text = lblUserRole.Text & "<div class='badge badge-primary'>/ผู้ประกอบการ</div>"
    '            Case "2"
    '                lblUserRole.Text = lblUserRole.Text & "<div class='badge badge-info'>ผู้ตรวจประเมิน</div>"
    '            Case "3"
    '                lblUserRole.Text = lblUserRole.Text & "<div class='badge badge-danger'>Administrator</div>"
    '            Case "9"
    '                lblUserRole.Text = lblUserRole.Text & "<div class='badge badge-success'>Super Admin</div>"
    '        End Select

    '        'Next
    '    End If
    '    dt = Nothing
    'End Sub

    'Dim ctlE As New RequestController
    Dim dtCalendar As New DataTable
    Public Shared json As String
    Private Sub LoadCalendarData()
        'If StrNull2Zero(Request.Cookies("ROLE_ID").Value) = 1 Then
        '    dtCalendar = ctlE.Event_GetByUser(StrNull2Zero(Request.Cookies("LoginLocationUID").Value))
        'ElseIf StrNull2Zero(Request.Cookies("ROLE_ID").Value) = 2 Then
        '    dtCalendar = ctlE.Event_GetBySupervisor(StrNull2Zero(Request.Cookies("UserID").Value))
        'Else
        '    dtCalendar = ctlE.Event_GetByAdmin(1)
        'End If
        'dtCalendar = ctlE.Event_Get
        json = JsonConvert.SerializeObject(dtCalendar, Formatting.Indented)
    End Sub
End Class
