Imports PCPeek.Models

Namespace Services
    ''' <summary>Numbers that change their color with temperature or load.</summary>
    Public Class HeatSettings
        Public Shared ReadOnly Scales As String() = {"WhiteRed", "Traffic", "ColdHot"}

        ' The same limits do not fit all parts: drives have to stay cooler than processors.
        Private Const DriveOffset As Integer = 15
        Private Const LoadStart As Integer = 50
        Private Const LoadFull As Integer = 100

        Public Property Temperatures As Boolean
        Public Property Loads As Boolean
        Public Property Scale As String = "WhiteRed"
        ''' <summary>Up to this temperature the number has its normal color.</summary>
        Public Property StartsAt As Integer = 50
        ''' <summary>From this temperature on it is completely red.</summary>
        Public Property RedAt As Integer = 90

        Public Sub Repair()
            If Not Scales.Contains(Scale) Then Scale = "WhiteRed"
            StartsAt = Math.Clamp(StartsAt, 20, 100)
            RedAt = Math.Clamp(RedAt, StartsAt + 5, 110)
        End Sub

        ''' <summary>0 = cool, 1 = red. Nothing if this kind of value has no color.</summary>
        Public Function GetLevel(kind As ReadingKind, category As HardwareCategory, value As Single?) As Double?
            If Not value.HasValue Then Return Nothing
            Dim first As Integer
            Dim last As Integer
            If kind = ReadingKind.Temperature Then
                Dim offset = If(category = HardwareCategory.Storage, DriveOffset, 0)
                first = StartsAt - offset
                last = RedAt - offset
            ElseIf kind = ReadingKind.Load Then
                first = LoadStart
                last = LoadFull
            Else
                Return Nothing
            End If
            Return Math.Clamp((value.Value - first) / (last - first), 0, 1)
        End Function
    End Class

    ''' <summary>Colors of the overview tiles.</summary>
    Public Class CardColorSettings
        Public Const FromTheme As String = "Theme"
        Public Const FromVendor As String = "Vendor"
        Public Const Own As String = "Custom"

        Public Property Mode As String = FromTheme
        ''' <summary>By manufacturer: the graphics card counts as ASUS, Palit and so on instead of NVIDIA or AMD.</summary>
        Public Property UsesCardMaker As Boolean
        ''' <summary>Card and hex code, only used with own colors.</summary>
        Public Property Colors As New Dictionary(Of String, String)()

        Public Sub Repair()
            If Mode <> FromVendor AndAlso Mode <> Own Then Mode = FromTheme
            Colors = KeepValid(Colors)
        End Sub

        ''' <summary>Leaves out everything that is not a color.</summary>
        Friend Shared Function KeepValid(colors As Dictionary(Of String, String)) As Dictionary(Of String, String)
            Dim valid As New Dictionary(Of String, String)()
            For Each entry In If(colors, New Dictionary(Of String, String)())
                Dim color = AppSettings.NormalizeColor(entry.Value)
                If color IsNot Nothing Then valid(entry.Key) = color
            Next
            Return valid
        End Function
    End Class

    ''' <summary>Rows and columns the user has marked with a color, each with its hex code.</summary>
    Public Class TableColorSettings
        Public Property Rows As New Dictionary(Of String, String)()
        Public Property Columns As New Dictionary(Of String, String)()

        Public Sub Repair()
            Rows = CardColorSettings.KeepValid(Rows)
            Columns = CardColorSettings.KeepValid(Columns)
        End Sub
    End Class
End Namespace
