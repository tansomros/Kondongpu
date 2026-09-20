Imports System.Data.SqlClient
Imports System.Runtime.InteropServices.ComTypes
Imports DevExpress.XtraRichEdit.Model
Imports Microsoft.ApplicationBlocks.Data

Public Class PeriodController
    Inherits BaseClass

#Region "PeriodTime"
    Public Function PeriodTime_Get() As DataTable
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("PeriodTime_Get"))
        Return ds.Tables(0)
    End Function

    Public Function PeriodTime_GetByYear(ByVal periodYear As Integer) As DataTable
        ds = SqlHelper.ExecuteDataset(ConnectionString, GetFullyQualifiedName("PeriodTime_GetByYear"), periodYear)
        Return ds.Tables(0)
    End Function

    Public Function PeriodTime_Save(ByVal periodYear As Integer, ByVal startDate As DateTime, ByVal endDate As DateTime) As Integer
        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("PeriodTime_Save"), periodYear, startDate, endDate)
    End Function

    Public Function PeriodTime_Delete(ByVal periodYear As Integer) As Integer
        Return SqlHelper.ExecuteNonQuery(ConnectionString, GetFullyQualifiedName("PeriodTime_Delete"), periodYear)
    End Function

    Public Function PeriodTime_CheckDuplicate(ByVal periodYear As Integer) As Boolean
        Return Convert.ToInt32(SqlHelper.ExecuteScalar(ConnectionString, GetFullyQualifiedName("PeriodTime_CheckDuplicate"), periodYear)) > 0
    End Function
#End Region
End Class
