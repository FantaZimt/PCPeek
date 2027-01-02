Namespace Views
    ''' <summary>One measured value. Nothing leaves a gap in the line.</summary>
    Public Structure SeriesPoint
        Public Sub New(time As Date, value As Single?)
            Me.Time = time
            Me.Value = value
        End Sub

        Public ReadOnly Property Time As Date
        Public ReadOnly Property Value As Single?
    End Structure

    ''' <summary>Small line graph of the last minutes. The scale is 0 to 100 (°C or %) unless UsesOwnScale is set.</summary>
    Public Class Sparkline
        Inherits FrameworkElement

        ''' <summary>How far back all graphs go.</summary>
        Public Shared Property Window As TimeSpan = TimeSpan.FromMinutes(2)

        Private _points As New List(Of SeriesPoint)()

        ''' <summary>True scales to the highest value shown, for clocks, watts or fan speeds.</summary>
        Public Property UsesOwnScale As Boolean

        ''' <summary>Value at the bottom edge.</summary>
        Public Property Lowest As Double

        ''' <summary>Value at the top edge, or Nothing for the usual scale.</summary>
        Public Property Highest As Double?

        Public Shared ReadOnly StrokeProperty As DependencyProperty = DependencyProperty.Register(
            NameOf(Stroke), GetType(Brush), GetType(Sparkline),
            New FrameworkPropertyMetadata(Brushes.Orange, FrameworkPropertyMetadataOptions.AffectsRender))

        Public Property Stroke As Brush
            Get
                Return DirectCast(GetValue(StrokeProperty), Brush)
            End Get
            Set(value As Brush)
                SetValue(StrokeProperty, value)
            End Set
        End Property

        ''' <summary>Adds the newest value. Nothing leaves a gap in the line.</summary>
        Public Sub Add(value As Single?)
            Dim now = Date.UtcNow
            _points.Add(New SeriesPoint(now, value))
            _points.RemoveAll(Function(point) now - point.Time > Window)
            InvalidateVisual()
        End Sub

        ''' <summary>Shows a list that is kept elsewhere, so the graph is already filled when it appears.</summary>
        Public Sub Show(points As List(Of SeriesPoint))
            _points = points
            InvalidateVisual()
        End Sub

        Public Sub Clear()
            _points.Clear()
            InvalidateVisual()
        End Sub

        Protected Overrides Sub OnRender(context As DrawingContext)
            MyBase.OnRender(context)
            Dim width = ActualWidth
            Dim height = ActualHeight
            If width <= 0 OrElse height <= 0 Then Return

            Dim gridPen As New Pen(TryCast(TryFindResource("LineBrush"), Brush), 1)
            context.DrawLine(gridPen, New Point(0, height - 0.5), New Point(width, height - 0.5))
            If _points.Count = 0 Then Return

            Dim linePen As New Pen(Stroke, 1.6) With {.LineJoin = PenLineJoin.Round}
            Dim newest = _points(_points.Count - 1).Time
            Dim usual = 100.0
            If UsesOwnScale Then usual = Math.Max(0.001, _points.Max(Function(entry) CDbl(If(entry.Value, 0.0F))) * 1.15)
            Dim top = If(Highest, usual)
            Dim segment As New List(Of Point)()
            For Each entry In _points
                If entry.Value.HasValue Then
                    Dim age = (newest - entry.Time).TotalSeconds / Window.TotalSeconds
                    Dim level = Math.Clamp((entry.Value.Value - Lowest) / (top - Lowest), 0, 1)
                    segment.Add(New Point(width * (1 - age), 1 + (height - 2) * (1 - level)))
                Else
                    DrawSegment(context, segment, linePen, height)
                    segment.Clear()
                End If
            Next
            DrawSegment(context, segment, linePen, height)
        End Sub

        Private Sub DrawSegment(context As DrawingContext, points As List(Of Point), linePen As Pen, height As Double)
            If points.Count < 2 Then Return
            Dim rest = points.Skip(1).ToList()

            Dim area As New StreamGeometry()
            Using drawing = area.Open()
                drawing.BeginFigure(New Point(points(0).X, height), True, True)
                drawing.PolyLineTo(points, False, False)
                drawing.LineTo(New Point(points(points.Count - 1).X, height), False, False)
            End Using
            context.PushOpacity(0.16)
            context.DrawGeometry(Stroke, Nothing, area)
            context.Pop()

            Dim line As New StreamGeometry()
            Using drawing = line.Open()
                drawing.BeginFigure(points(0), False, False)
                drawing.PolyLineTo(rest, True, True)
            End Using
            context.DrawGeometry(Nothing, linePen, line)
        End Sub
    End Class
End Namespace
