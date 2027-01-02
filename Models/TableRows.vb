Namespace Models
    ''' <summary>A line of the sensor page: a device, a type of sensor, or a sensor.</summary>
    Public MustInherit Class TableRow
        Inherits ObservableObject

        Private _mark As Object

        ''' <summary>Name under which the color of this row is stored, the same on every page.</summary>
        Public MustOverride ReadOnly Property MarkKey As String

        ''' <summary>Color chosen by the user, or Nothing.</summary>
        Public Property Mark As Object
            Get
                Return _mark
            End Get
            Set(newValue As Object)
                SetField(_mark, newValue)
            End Set
        End Property
    End Class

    ''' <summary>How many sensors below a heading are favorites.</summary>
    Public Enum FavoriteShare
        None
        Some
        All
    End Enum

    ''' <summary>A group of sensors: an entry on the left, and a heading in the table if it shows several groups.</summary>
    Public MustInherit Class HeadingRow
        Inherits TableRow

        Private _isSelected As Boolean
        Private _part As String = ""
        Private _isDragged As Boolean
        Private _summary As String = ""
        Private _count As Integer
        Private _favorites As FavoriteShare

        Protected Sub New(key As String, title As String)
            Me.Key = key
            Me.Title = title
        End Sub

        Public ReadOnly Property Key As String
        Public ReadOnly Property Title As String

        ''' <summary>The key without the page in front.</summary>
        Public Overrides ReadOnly Property MarkKey As String
            Get
                Return Key.Substring(Key.IndexOf(":"c) + 1)
            End Get
        End Property

        Public Property Favorites As FavoriteShare
            Get
                Return _favorites
            End Get
            Set(newValue As FavoriteShare)
                SetField(_favorites, newValue)
            End Set
        End Property

        ''' <summary>The sensors the live summary is made of.</summary>
        Public Property Sensors As IReadOnlyList(Of SensorModel) = Array.Empty(Of SensorModel)()

        ''' <summary>Names the symbol in the template GroupTile.</summary>
        Public MustOverride ReadOnly Property Symbol As String

        ''' <summary>True if the table shows the sensors of this group.</summary>
        Public Property IsSelected As Boolean
            Get
                Return _isSelected
            End Get
            Set(newValue As Boolean)
                SetField(_isSelected, newValue)
            End Set
        End Property

        ''' <summary>True while the mouse moves this entry to another place.</summary>
        Public Property IsDragged As Boolean
            Get
                Return _isDragged
            End Get
            Set(newValue As Boolean)
                SetField(_isDragged, newValue)
            End Set
        End Property

        ''' <summary>The category whose color the entry on the left has, or empty. Set for the open device and its groups.</summary>
        Public Property Part As String
            Get
                Return _part
            End Get
            Set(newValue As String)
                SetField(_part, newValue)
            End Set
        End Property

        Public Property Summary As String
            Get
                Return _summary
            End Get
            Set(newValue As String)
                SetField(_summary, newValue)
            End Set
        End Property

        Public Property Count As Integer
            Get
                Return _count
            End Get
            Set(newValue As Integer)
                SetField(_count, newValue)
            End Set
        End Property
    End Class

    ''' <summary>The entry that shows all devices at once.</summary>
    Public Class AllRow
        Inherits HeadingRow

        Public Sub New(key As String, title As String)
            MyBase.New(key, title)
        End Sub

        Public Overrides ReadOnly Property Symbol As String = "All"
    End Class

    Public Class DeviceRow
        Inherits HeadingRow

        Public Sub New(key As String, title As String, category As HardwareCategory)
            MyBase.New(key, title)
            Me.Category = category
            Symbol = category.ToString()
        End Sub

        Public Overrides ReadOnly Property Symbol As String
        Public ReadOnly Property Category As HardwareCategory
    End Class

    Public Class KindRow
        Inherits HeadingRow

        Private _isNested As Boolean

        Public Sub New(key As String, title As String, kind As ReadingKind)
            MyBase.New(key, title)
            Me.Kind = kind
            Symbol = kind.ToString()
        End Sub

        Public Overrides ReadOnly Property Symbol As String
        Public ReadOnly Property Kind As ReadingKind

        ''' <summary>True if the entry stands below its device on the left.</summary>
        Public Property IsNested As Boolean
            Get
                Return _isNested
            End Get
            Set(newValue As Boolean)
                SetField(_isNested, newValue)
            End Set
        End Property
    End Class

    Public Class SensorRow
        Inherits TableRow

        Private _isSelected As Boolean

        Public Sub New(sensor As SensorModel, name As String, detail As String)
            Me.Sensor = sensor
            Me.Name = name
            Me.Detail = detail
        End Sub

        Public Overrides ReadOnly Property MarkKey As String
            Get
                Return Sensor.Reading.Id
            End Get
        End Property

        Public ReadOnly Property Sensor As SensorModel
        Public ReadOnly Property Name As String
        ''' <summary>Second column: the type, or nothing if the group already says it.</summary>
        Public ReadOnly Property Detail As String

        ''' <summary>True if the card above the table shows this sensor.</summary>
        Public Property IsSelected As Boolean
            Get
                Return _isSelected
            End Get
            Set(newValue As Boolean)
                SetField(_isSelected, newValue)
            End Set
        End Property
    End Class
End Namespace
