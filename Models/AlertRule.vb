Imports System.Globalization
Imports System.Text.Json.Serialization

Namespace Models
    ''' <summary>"Warn me when this value is above or below the limit." The part without JsonIgnore is stored.</summary>
    Public Class AlertRule
        Inherits ObservableObject

        Private _isEnabled As Boolean = True
        Private _isBelow As Boolean
        Private _threshold As Double
        Private _thresholdText As String
        Private _isActive As Boolean
        Private _title As String = ""
        Private _detail As String = ""
        Private _current As String = SensorFormat.Missing
        Private _unit As String = ""

        Public Property Source As String = ""

        Public Property IsEnabled As Boolean
            Get
                Return _isEnabled
            End Get
            Set(newValue As Boolean)
                SetField(_isEnabled, newValue)
            End Set
        End Property

        ''' <summary>False warns above the limit, True below it (useful for fans).</summary>
        Public Property IsBelow As Boolean
            Get
                Return _isBelow
            End Get
            Set(newValue As Boolean)
                SetField(_isBelow, newValue)
            End Set
        End Property

        Public Property Threshold As Double
            Get
                Return _threshold
            End Get
            Set(newValue As Double)
                SetField(_threshold, newValue)
            End Set
        End Property

        ''' <summary>What is typed into the box. Only complete numbers change the limit.</summary>
        <JsonIgnore>
        Public Property ThresholdText As String
            Get
                Return If(_thresholdText, _threshold.ToString("0.##", CultureInfo.CurrentCulture))
            End Get
            Set(newValue As String)
                _thresholdText = newValue
                Dim number As Double
                Dim plain = If(newValue, "").Trim().Replace(",", ".")
                If Double.TryParse(plain, NumberStyles.AllowDecimalPoint Or NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, number) Then Threshold = number
            End Set
        End Property

        ''' <summary>True while the value is beyond the limit.</summary>
        <JsonIgnore>
        Public Property IsActive As Boolean
            Get
                Return _isActive
            End Get
            Set(newValue As Boolean)
                SetField(_isActive, newValue)
            End Set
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

        <JsonIgnore>
        Public Property Current As String
            Get
                Return _current
            End Get
            Set(newValue As String)
                SetField(_current, newValue)
            End Set
        End Property

        <JsonIgnore>
        Public Property Unit As String
            Get
                Return _unit
            End Get
            Set(newValue As String)
                SetField(_unit, newValue)
            End Set
        End Property
    End Class
End Namespace
