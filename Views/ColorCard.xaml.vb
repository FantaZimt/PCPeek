Imports System.Windows.Controls.Primitives
Imports System.Windows.Media.Animation
Imports PCPeek.Services

Namespace Views
    ''' <summary>What the color wheel looks like. ColorPicker decides what happens.</summary>
    Class ColorCard
        Private Const DotSize As Double = 8

        Public Sub New()
            InitializeComponent()
        End Sub

        ''' <summary>Direction from the center is the hue, distance is the saturation.</summary>
        Public Sub ShowColor(color As HsvColor)
            Dim code = ColorMath.ToHex(color)
            Dim brush = DirectCast(Appearance.CreateBrush(code), SolidColorBrush)
            ColorName.Text = Strings.T("Color.Name." & ColorMath.GetName(color))
            ' Never completely black, so the hues can still be told apart.
            Shade.Opacity = (1 - color.Brightness) * 0.85
            Place(Marker, color, Marker.Width)
            Marker.Fill = brush
            Brightness.Foreground = brush
            Brightness.Background = New LinearGradientBrush(Colors.Black, Appearance.Parse(ColorMath.ToHex(New HsvColor(color.Hue, color.Saturation, 1))), 0)
            After.Background = brush
            CodeText.Text = code
            CodeText.Foreground = GetReadable(code)
            GlowInside.Color = System.Windows.Media.Color.FromArgb(190, brush.Color.R, brush.Color.G, brush.Color.B)
            GlowOutside.Color = System.Windows.Media.Color.FromArgb(0, brush.Color.R, brush.Color.G, brush.Color.B)
            Copy.Content = ChrW(&HE8C8)
        End Sub

        Public Sub ShowBefore(code As String)
            Before.Background = Appearance.CreateBrush(code)
            Before.Foreground = GetReadable(code)
        End Sub

        Public Sub ShowMatches(colors As IEnumerable(Of HsvColor), choose As Action(Of HsvColor))
            FillSwatches(Matches, colors.Select(AddressOf ColorMath.ToHex), choose)
            MatchDots.Children.Clear()
            For Each color In colors
                Dim dot As New Shapes.Ellipse() With {.Width = DotSize, .Height = DotSize, .Fill = Brushes.White, .Stroke = Brushes.Black, .StrokeThickness = 1, .Opacity = 0.75}
                Place(dot, color, DotSize)
                MatchDots.Children.Add(dot)
            Next
        End Sub

        Public Sub ShowRecent(codes As IEnumerable(Of String), choose As Action(Of HsvColor))
            FillSwatches(RecentColors, codes, choose)
            RecentPart.Visibility = If(codes.Any(), Visibility.Visible, Visibility.Collapsed)
        End Sub

        Public Sub FadeIn()
            Dim duration = TimeSpan.FromMilliseconds(170)
            Card.BeginAnimation(OpacityProperty, New DoubleAnimation(0, 1, duration))
            CardMove.BeginAnimation(TranslateTransform.YProperty, New DoubleAnimation(-10, 0, duration) With {.EasingFunction = New CubicEase()})
        End Sub

        Private Sub Place(element As FrameworkElement, color As HsvColor, size As Double)
            Dim angle = color.Hue * Math.PI / 180
            Dim radius = color.Saturation * Wheel.Width / 2
            Canvas.SetLeft(element, Wheel.Width / 2 + Math.Cos(angle) * radius - size / 2)
            Canvas.SetTop(element, Wheel.Height / 2 + Math.Sin(angle) * radius - size / 2)
        End Sub

        Private Sub FillSwatches(target As UniformGrid, codes As IEnumerable(Of String), choose As Action(Of HsvColor))
            target.Children.Clear()
            For Each code In codes
                Dim swatch As New Button() With {.Style = DirectCast(FindResource("Swatch"), Style), .Background = Appearance.CreateBrush(code), .ToolTip = code}
                Automation.AutomationProperties.SetName(swatch, code)
                AddHandler swatch.Click, Sub() choose(ColorMath.ToHsv(code))
                target.Children.Add(swatch)
            Next
        End Sub

        Private Shared Function GetReadable(code As String) As Brush
            Return If(ColorMath.PerceivedBrightness(code) > 0.55, Brushes.Black, Brushes.White)
        End Function
    End Class
End Namespace
