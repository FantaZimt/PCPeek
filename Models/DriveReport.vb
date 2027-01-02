Namespace Models
    Public Enum DriveHealth
        Unknown
        Good
        Caution
        Bad
    End Enum

    ''' <summary>State of one drive with all its SMART values.</summary>
    Public NotInheritable Class DriveReport
        Public Property Id As String = ""
        Public Property Name As String = ""
        Public Property Type As String = ""
        Public Property Firmware As String = ""
        Public Property SizeBytes As ULong
        Public Property Health As DriveHealth
        ''' <summary>Remaining life in percent; Nothing if the drive does not report it.</summary>
        Public Property LifePercent As Integer?
        Public Property Temperature As Integer?
        Public Property PowerOnHours As ULong
        Public Property PowerOnCount As ULong
        Public Property ReadGigabytes As ULong?
        Public Property WrittenGigabytes As ULong?
        ''' <summary>NVMe drives have no current, worst and threshold values.</summary>
        Public Property IsNvme As Boolean
        Public Property Attributes As New List(Of DriveAttribute)()
        ''' <summary>Why the drive needs attention, with an explanation that may be empty.</summary>
        Public Property Problems As New List(Of (Text As String, Hint As String))()
        Public ReadOnly Property HasProblem As Boolean
            Get
                Return Health = DriveHealth.Caution OrElse Health = DriveHealth.Bad
            End Get
        End Property
    End Class

    Public NotInheritable Class DriveAttribute
        Inherits ObservableObject

        Private _mark As Object

        ''' <summary>Name under which the color of this row is stored.</summary>
        Public Property MarkKey As String = ""

        ''' <summary>Color chosen by the user, or Nothing.</summary>
        Public Property Mark As Object
            Get
                Return _mark
            End Get
            Set(newValue As Object)
                SetField(_mark, newValue)
            End Set
        End Property

        Public Property Code As String = ""
        Public Property Name As String = ""
        Public Property Hint As String = ""
        Public Property RawText As String = ""
        Public Property Current As String = ""
        Public Property Worst As String = ""
        Public Property Threshold As String = ""
        Public Property State As DriveHealth = DriveHealth.Unknown
        Public ReadOnly Property HasProblem As Boolean
            Get
                Return State = DriveHealth.Caution OrElse State = DriveHealth.Bad
            End Get
        End Property
    End Class
End Namespace
