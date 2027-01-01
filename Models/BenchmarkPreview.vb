Imports System.Threading

Namespace Models
    ''' <summary>The picture a running benchmark is working on, and its value at this moment. Written by the test, shown by the page.</summary>
    Public NotInheritable Class BenchmarkPreview
        Public Const Width As Integer = 1280
        Public Const Height As Integer = 720
        ''' <summary>Dark blue-gray, for parts that are not finished yet.</summary>
        Private Const EmptyPixel As Integer = &HFF14171D

        ''' <summary>Blue, green, red and alpha in one number per pixel, line by line from the top.</summary>
        Public ReadOnly Property Pixels As Integer() = New Integer(Width * Height - 1) {}

        Private _version As Integer
        Private _liveValue As Double

        ''' <summary>Changes whenever there is something new to see.</summary>
        Public ReadOnly Property Version As Integer
            Get
                Return Volatile.Read(_version)
            End Get
        End Property

        ''' <summary>Points or frames per second so far; 0 while there is nothing to show.</summary>
        Public Property LiveValue As Double
            Get
                Return Volatile.Read(_liveValue)
            End Get
            Set(value As Double)
                Volatile.Write(_liveValue, value)
            End Set
        End Property

        Public Sub New()
            Clear()
        End Sub

        Public Sub Clear()
            Array.Fill(Pixels, EmptyPixel)
            MarkChanged()
        End Sub

        Public Sub MarkChanged()
            Interlocked.Increment(_version)
        End Sub
    End Class
End Namespace
