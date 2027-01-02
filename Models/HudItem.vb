Imports System.Text.Json.Serialization

Namespace Models
    ''' <summary>One value in the HUD. The part without JsonIgnore is stored in the settings.</summary>
    Public Class HudItem
        Inherits ObservableObject

        Private _showGraph As Boolean
        Private _title As String = ""
        Private _detail As String = ""

        Public Property Source As String = ""
        ''' <summary>Own label; empty means automatic.</summary>
        Public Property Label As String = ""

        Public Property ShowGraph As Boolean
            Get
                Return _showGraph
            End Get
            Set(newValue As Boolean)
                SetField(_showGraph, newValue)
            End Set
        End Property

        ''' <summary>A state such as "Ready" has no graph.</summary>
        <JsonIgnore>
        Public ReadOnly Property HasGraph As Boolean
            Get
                Return Source <> Services.MetricSnapshot.SyncSource
            End Get
        End Property

        <JsonIgnore>
        Public Property Title As String
            Get
                Return _title
            End Get
            Set(newValue As String)
                SetField(_title, newValue)
            End Set
        End Property

        <JsonIgnore>
        Public Property Detail As String
            Get
                Return _detail
            End Get
            Set(newValue As String)
                SetField(_detail, newValue)
            End Set
        End Property
    End Class
End Namespace
