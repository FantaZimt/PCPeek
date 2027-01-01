Imports System.Globalization
Imports System.Windows.Input
Imports PCPeek.Models
Imports PCPeek.Services

Namespace Views
    Public NotInheritable Class ReportLine
        Public Property Title As String = ""
        ''' <summary>Name of the color, for example "GraphicsBrush".</summary>
        Public Property BrushKey As String = ""
        Public Property Values As IReadOnlyList(Of Single?) = Array.Empty(Of Single?)()
    End Class

    ''' <summary>Graph over a whole game with scale and time. The mouse shows the values of one moment.</summary>
    Public Class ReportGraph
        Inherits FrameworkElement

        Private Const LeftSpace As Double = 40
        Private Const BottomSpace As Double = 20
        Private Const TopSpace As Double = 18

        ' Changes with the theme, which also draws everything else again.
        Public Shared ReadOnly LabelBrushProperty As DependencyProperty = DependencyProperty.Register(
            "LabelBrush", GetType(Brush), GetType(ReportGraph), New FrameworkPropertyMetadata(Brushes.Gray, FrameworkPropertyMetadataOptions.AffectsRender))

        Private ReadOnly _lines As List(Of ReportLine)
        Private ReadOnly _stepSeconds As Double
        Private ReadOnly _kind As ReadingKind
        Private ReadOnly _count As Integer
        Private ReadOnly _top As Double
        Private _mouseIndex As Integer = -1

        ''' <summary>The mouse also shows the sum of all lines.</summary>
        Public Property ShowsTotal As Boolean

        Public Sub New(lines As IEnumerable(Of ReportLine), stepSeconds As Double, kind As ReadingKind)
            _lines = lines.ToList()
            _stepSeconds = stepSeconds
            _kind = kind
            _count = _lines.Max(Function(line) line.Values.Count)
            Dim highest = _lines.SelectMany(Function(line) line.Values).Max()
            _top = GetTop(kind, If(highest, 0))
            Height = 150
            SetResourceReference(LabelBrushProperty, "MutedBrush")
        End Sub

        ''' <summary>A round number a little above the highest value.</summary>
        Public Shared Function GetTop(kind As ReadingKind, highest As Double) As Double
            If kind = ReadingKind.Load OrElse (kind = ReadingKind.Temperature AndAlso highest <= 100) Then Return 100
            For Each candidate In {20, 40, 60, 80, 100, 120, 160, 200, 240, 300, 400, 500, 600, 800, 1000, 1200, 1600, 2000}
                If highest <= candidate Then Return candidate
            Next
            Return Math.Ceiling(highest / 1000) * 1000
        End Function

        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            Dim share = (e.GetPosition(Me).X - LeftSpace) / Math.Max(1, ActualWidth - LeftSpace)
            ShowMoment(If(share < 0 OrElse share > 1, -1, CInt(Math.Round(share * (_count - 1)))))
        End Sub

        Protected Overrides Sub OnMouseLeave(e As MouseEventArgs)
            MyBase.OnMouseLeave(e)
            ShowMoment(-1)
        End Sub

        ''' <param name="index">-1 hides the line.</param>
        Public Sub ShowMoment(index As Integer)
            If index = _mouseIndex Then Return
            _mouseIndex = index
            InvalidateVisual()
        End Sub

        Protected Overrides Sub OnRender(context As DrawingContext)
            MyBase.OnRender(context)
            Dim area As New Rect(LeftSpace, TopSpace, Math.Max(0, ActualWidth - LeftSpace), Math.Max(0, ActualHeight - TopSpace - BottomSpace))
            If area.Width <= 0 OrElse area.Height <= 0 Then Return
            ' Without a background the mouse would only be noticed exactly on the lines.
            context.DrawRectangle(Brushes.Transparent, Nothing, New Rect(0, 0, ActualWidth, ActualHeight))

            Dim gridPen As New Pen(FindBrush("LineBrush"), 1)
            For Each share In {0.0, 0.5, 1.0}
                Dim y = Math.Round(area.Bottom - share * area.Height) + 0.5
                context.DrawLine(gridPen, New Point(area.Left, y), New Point(area.Right, y))
                Dim label = CreateText((_top * share).ToString("N0"), "MutedBrush")
                context.DrawText(label, New Point(area.Left - label.Width - 8, y - label.Height / 2))
            Next
            Dim total = _count * _stepSeconds
            For Each share In {0.0, 0.5, 1.0}
                Dim label = CreateText(BenchmarkHistory.FormatTime(TimeSpan.FromSeconds(total * share)), "MutedBrush")
                context.DrawText(label, New Point(area.Left + (area.Width - label.Width) * share, area.Bottom + 5))
            Next
            For Each line In _lines
                DrawLine(context, line, area)
            Next
            If _mouseIndex >= 0 Then DrawMoment(context, area)
        End Sub

        Private Sub DrawLine(context As DrawingContext, line As ReportLine, area As Rect)
            Dim pen As New Pen(FindBrush(line.BrushKey), 1.6) With {.LineJoin = PenLineJoin.Round}
            Dim geometry As New StreamGeometry()
            Using drawing = geometry.Open()
                Dim isOpen = False
                For index = 0 To line.Values.Count - 1
                    If Not line.Values(index).HasValue Then
                        isOpen = False
                        Continue For
                    End If
                    Dim point = GetPoint(index, line.Values(index).Value, area)
                    If isOpen Then drawing.LineTo(point, True, True) Else drawing.BeginFigure(point, False, False)
                    isOpen = True
                Next
            End Using
            context.DrawGeometry(Nothing, pen, geometry)
        End Sub

        Private Sub DrawMoment(context As DrawingContext, area As Rect)
            Dim x = GetPoint(_mouseIndex, 0, area).X
            context.DrawLine(New Pen(FindBrush("StrongLineBrush"), 1), New Point(x, area.Top), New Point(x, area.Bottom))
            Dim parts As New List(Of String) From {BenchmarkHistory.FormatTime(TimeSpan.FromSeconds(_mouseIndex * _stepSeconds))}
            For Each line In _lines.Where(Function(entry) _mouseIndex < entry.Values.Count AndAlso entry.Values(_mouseIndex).HasValue)
                Dim value = line.Values(_mouseIndex).Value
                context.DrawEllipse(FindBrush(line.BrushKey), Nothing, GetPoint(_mouseIndex, value, area), 3.5, 3.5)
                parts.Add(If(_lines.Count = 1, "", line.Title & " ") & $"{value:N0} {SensorFormat.Unit(_kind)}")
            Next
            Dim label = CreateText(If(ShowsTotal AndAlso parts.Count > 2, DescribeTotal(parts), String.Join("   ", parts)), "TextBrush")
            context.DrawText(label, New Point(Math.Clamp(x - label.Width / 2, area.Left, Math.Max(area.Left, area.Right - label.Width)), 0))
        End Sub

        ' For example "0:40:00   CPU 107 W + GPU 293 W = 400 W".
        Private Function DescribeTotal(parts As List(Of String)) As String
            Dim total = _lines.Where(Function(entry) _mouseIndex < entry.Values.Count AndAlso entry.Values(_mouseIndex).HasValue).
                Sum(Function(entry) Math.Round(entry.Values(_mouseIndex).Value))
            Return $"{parts(0)}   {String.Join(" + ", parts.Skip(1))} = {total:N0} {SensorFormat.Unit(_kind)}"
        End Function

        Private Function GetPoint(index As Integer, value As Single, area As Rect) As Point
            Return New Point(area.Left + area.Width * index / Math.Max(1, _count - 1), area.Bottom - area.Height * Math.Clamp(value / _top, 0, 1))
        End Function

        Private Function FindBrush(key As String) As Brush
            Return TryCast(TryFindResource(key), Brush)
        End Function

        Private Function CreateText(text As String, brushKey As String) As FormattedText
            Return New FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, New Typeface("Segoe UI"), 11, FindBrush(brushKey), VisualTreeHelper.GetDpi(Me).PixelsPerDip)
        End Function
    End Class
End Namespace
