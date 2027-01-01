Namespace Models
    ''' <summary>One sensor with its latest reading.</summary>
    Public Class SensorModel
        Inherits ObservableObject

        Private _value As String = SensorFormat.Missing
        Private _minimum As String = SensorFormat.Missing
        Private _average As String = SensorFormat.Missing
        Private _maximum As String = SensorFormat.Missing
        Private _isFavorite As Boolean
        Private _isInHud As Boolean
        Private _hasAlert As Boolean
        Private _heat As Object
        Private _isHeated As Boolean

        Public Sub New(reading As SensorReading, index As Integer)
            Me.Index = index
            Update(reading)
        End Sub

        Public Property Reading As SensorReading

        ''' <summary>Order in which the hardware reported this sensor.</summary>
        Public ReadOnly Property Index As Integer

        ''' <summary>True once this sensor has shown a value that belongs on the dashboard.</summary>
        Public Property IsKeySensor As Boolean

        ''' <summary>True once this sensor has reported anything but 0.</summary>
        Public Property IsActive As Boolean

        Public Property IsFavorite As Boolean
            Get
                Return _isFavorite
            End Get
            Set(newValue As Boolean)
                SetField(_isFavorite, newValue)
            End Set
        End Property

        Public Property IsInHud As Boolean
            Get
                Return _isInHud
            End Get
            Set(newValue As Boolean)
                SetField(_isInHud, newValue)
            End Set
        End Property

        Public Property HasAlert As Boolean
            Get
                Return _hasAlert
            End Get
            Set(newValue As Boolean)
                SetField(_hasAlert, newValue)
            End Set
        End Property

        ''' <summary>Brush for the current value, or Nothing for the normal text color.</summary>
        Public Property Heat As Object
            Get
                Return _heat
            End Get
            Set(newValue As Object)
                SetField(_heat, newValue)
                IsHeated = newValue IsNot Nothing
            End Set
        End Property

        Public Property IsHeated As Boolean
            Get
                Return _isHeated
            End Get
            Private Set(newValue As Boolean)
                SetField(_isHeated, newValue)
            End Set
        End Property

        Public Property Value As String
            Get
                Return _value
            End Get
            Private Set(newValue As String)
                SetField(_value, newValue)
            End Set
        End Property

        Public Property Minimum As String
            Get
                Return _minimum
            End Get
            Private Set(newValue As String)
                SetField(_minimum, newValue)
            End Set
        End Property

        Public Property Average As String
            Get
                Return _average
            End Get
            Private Set(newValue As String)
                SetField(_average, newValue)
            End Set
        End Property

        Public Property Maximum As String
            Get
                Return _maximum
            End Get
            Private Set(newValue As String)
                SetField(_maximum, newValue)
            End Set
        End Property

        ''' <summary>Takes over a new reading. Returns True if the sensor may now appear in more places than before.</summary>
        Public Function Update(newReading As SensorReading) As Boolean
            Reading = newReading
            Value = SensorFormat.Format(newReading.Kind, newReading.Value)
            Minimum = SensorFormat.Format(newReading.Kind, newReading.Minimum)
            Average = SensorFormat.Format(newReading.Kind, newReading.Average)
            Maximum = SensorFormat.Format(newReading.Kind, newReading.Maximum)

            Dim wasKeySensor = IsKeySensor
            Dim wasActive = IsActive
            IsKeySensor = wasKeySensor OrElse SensorRules.IsKeySensor(newReading)
            IsActive = wasActive OrElse IsNotZero(newReading.Value) OrElse IsNotZero(newReading.Maximum) OrElse IsNotZero(newReading.Minimum)
            Return IsKeySensor <> wasKeySensor OrElse IsActive <> wasActive
        End Function

        Private Shared Function IsNotZero(number As Single?) As Boolean
            Return number.HasValue AndAlso number.Value <> 0
        End Function
    End Class
End Namespace
