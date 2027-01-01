Namespace Models
    ''' <summary>A line in the sensor tree: a device, a type of sensor, or a sensor.</summary>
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

    ''' <summary>A line that opens and closes the lines below it.</summary>
    Public MustInherit Class HeadingRow
        Inherits TableRow

        Private _isExpanded As Boolean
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

        Public Property IsExpanded As Boolean
            Get
                Return _isExpanded
            End Get
            Set(newValue As Boolean)
                SetField(_isExpanded, newValue)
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

    Public Class DeviceRow
        Inherits HeadingRow

        Public Sub New(key As String, title As String, categoryName As String, category As HardwareCategory)
            MyBase.New(key, title)
            Me.CategoryName = categoryName
            Me.Category = category
        End Sub

        Public ReadOnly Property CategoryName As String
        Public ReadOnly Property Category As HardwareCategory
    End Class

    Public Class KindRow
        Inherits HeadingRow

        Public Sub New(key As String, title As String, kind As ReadingKind)
            MyBase.New(key, title)
            Me.Kind = kind
        End Sub

        Public ReadOnly Property Kind As ReadingKind
    End Class

    Public Class SensorRow
        Inherits TableRow

        Public Sub New(sensor As SensorModel, name As String, detail As String, isNested As Boolean)
            Me.Sensor = sensor
            Me.Name = name
            Me.Detail = detail
            Me.IsNested = isNested
        End Sub

        Public Overrides ReadOnly Property MarkKey As String
            Get
                Return Sensor.Reading.Id
            End Get
        End Property

        Public ReadOnly Property Sensor As SensorModel
        Public ReadOnly Property Name As String
        ''' <summary>Second column: the type, the device, or nothing if the heading already says it.</summary>
        Public ReadOnly Property Detail As String
        Public ReadOnly Property IsNested As Boolean
    End Class
End Namespace
