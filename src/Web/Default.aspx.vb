

Imports System.Runtime.Remoting.Metadata.W3cXsd2001

Public Class _Default
    Inherits Page
    Dim dt As New DataTable
    Dim acc As New UserController
    Dim enc As New CryptographyEngine
    Protected Sub Page_Load(ByVal sender As Object, ByVal e As EventArgs) Handles Me.Load

        If Request("logout") = "y" Then
            Session.Contents.RemoveAll()
            Session.Abandon()
            Session.RemoveAll()
            Response.Cookies.Clear()

            Dim delCookie1 As HttpCookie
            delCookie1 = New HttpCookie("KDP")
            delCookie1.Expires = DateTime.Now.AddDays(-1D)
            Response.Cookies.Add(delCookie1)
        Else
            'RenewSessionFromCookie()
        End If

        If Not IsPostBack Then
            If Request("logout") = "y" Then
                Session.Abandon()
                Dim userCookie As HttpCookie = Request.Cookies("UserID")
                If userCookie IsNot Nothing Then
                    userCookie.Value = Nothing
                End If
            End If
            txtUsername.Focus()
        End If

        'Session.Timeout = 36000
        'Response.Redirect("Home")

    End Sub
    Private Sub CheckUser()
        dt = acc.User_CheckLogin(txtUsername.Text, enc.EncryptString(txtPassword.Text, True))

        If dt.Rows.Count > 0 Then

            If dt.Rows(0).Item("StatusFlag") <> "A" Then
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "MessageAlert", "openModalWarningAlert(this,'ผลการตรวจสอบ','ID ของท่านไม่สามารถใช้งานได้ชั่วคราว');", True)
                Exit Sub
            End If

            '--------------------------------------------------------------------------------------------

            Dim ckUserID As New HttpCookie("UserID")
            Dim ckUsername As New HttpCookie("Username")
            Dim ckPassword As New HttpCookie("Password")
            Dim ckLastLogin As New HttpCookie("LastLogin")
            Dim ckNameOfUser As New HttpCookie("NameOfUser")
            Dim ckPositionName As New HttpCookie("PositionName")
            'Dim ckLoginPersonUID As New HttpCookie("LoginPersonUID")
            'Dim ckLoginLocationUID As New HttpCookie("LoginLocationUID")
            Dim ckROLE_ID As New HttpCookie("ROLE_ID")

            Dim ckCaneYear As New HttpCookie("CANEYEAR")
            Dim ckLoanYear As New HttpCookie("LOANYEAR")

            ckUserID.Value = dt.Rows(0).Item("UserID")
            ckUsername.Value = String.Concat(dt.Rows(0).Item("Username")).ToString()
            'ckLoginUser.Value = String.Concat(dt.Rows(0).Item("Username")).ToString()
            ckPassword.Value = String.Concat(dt.Rows(0).Item("Passwords")).ToString()
            ckLastLogin.Value = String.Concat(dt.Rows(0).Item("LastLogin")).ToString()
            ckNameOfUser.Value = String.Concat(dt.Rows(0).Item("DisplayName"))
            ckPositionName.Value = String.Concat(dt.Rows(0)("PositionName"))
            'ckLoginLocationUID.Value = String.Concat(dt.Rows(0)("LocationUID"))
            ckROLE_ID.Value = DBNull2Zero(dt.Rows(0)("RoleID"))

            Dim ctlCfg As New SystemConfigController()
            Dim caneYear As String = ctlCfg.SystemConfig_GetByCode(CFG_CANEYEAR)
            Dim loanYear As String = ctlCfg.SystemConfig_GetByCode(CFG_LOANYEAR)

            If String.IsNullOrWhiteSpace(caneYear) OrElse String.IsNullOrWhiteSpace(loanYear) Then
                ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "MessageAlert",
                                                    "openModalWarningAlert(this,'ผลการตรวจสอบ','ไม่พบการตั้งค่า CANEYEAR หรือ LOANYEAR กรุณาตรวจสอบเมนูตั้งค่าระบบ');", True)
                Exit Sub
            End If

            ckCaneYear.Value = caneYear
            ckLoanYear.Value = loanYear

            ConfigureLoginCookie(ckCaneYear)
            ConfigureLoginCookie(ckLoanYear)

            Dim KDPCookie As HttpCookie = New HttpCookie("KDP")
            KDPCookie("UserID") = dt.Rows(0).Item("UserID")
            KDPCookie("RoleID") = ckROLE_ID.Value
            KDPCookie("CANEYEAR") = caneYear
            KDPCookie("LOANYEAR") = loanYear

            ConfigureLoginCookie(ckUserID)
            ConfigureLoginCookie(ckROLE_ID)
            ConfigureLoginCookie(KDPCookie)

            Response.Cookies.Add(ckUserID)
            Response.Cookies.Add(ckUsername)
            Response.Cookies.Add(ckPassword)
            Response.Cookies.Add(ckNameOfUser)
            Response.Cookies.Add(ckLastLogin)
            Response.Cookies.Add(ckPositionName)
            Response.Cookies.Add(ckROLE_ID)
            Response.Cookies.Add(ckCaneYear)
            Response.Cookies.Add(ckLoanYear)


            Response.Cookies.Add(KDPCookie)
            genLastLog()
            Response.Redirect("Home.aspx?p=h")
        Else
            ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "MessageAlert", "openModalWarningAlert(this,'ผลการตรวจสอบ','Username  หรือ Password ไม่ถูกต้อง');", True)
            Exit Sub
        End If
    End Sub

    Protected Sub btnLogin_Click(sender As Object, e As EventArgs) Handles btnLogin.Click
        'txtUsername.Value = "admin"
        'txtPassword.Value = "112233"
        'Request.Cookies("userid") = 1
        'Request.Cookies("ROLE_ID").value = 3
        'Response.Redirect("Home")
        If txtUsername.Text = "" Or txtPassword.Text = "" Then
            ScriptManager.RegisterStartupScript(Me.Page, Me.GetType(), "MessageAlert", "openModalWarningAlert(this,'Warning!','กรุณาป้อน Username  หรือ Password ให้ครบถ้วนก่อน');", True)
            txtUsername.Focus()
            Exit Sub
        End If

        Session.Contents.RemoveAll()
        CheckUser()
    End Sub

    Private Sub genLastLog() ' เก็บวันเวลาที่ User เข้าใช้ระบบครั้งล่าสุด
        acc.User_LastLog_Update(txtUsername.Text)
    End Sub

    Private Sub ConfigureLoginCookie(cookie As HttpCookie)
        cookie.HttpOnly = True
        cookie.Secure = Request.IsSecureConnection
        cookie.SameSite = SameSiteMode.Lax
        cookie.Path = If(String.IsNullOrEmpty(Request.ApplicationPath), "/", Request.ApplicationPath)
        cookie.Expires = acc.GET_DATE_SERVER().AddMinutes(60)
    End Sub

End Class
