Imports System.Windows.Controls.Primitives
Imports System.Windows.Input
Imports System.Windows.Media.Imaging
Imports System.Windows.Threading
Imports PCPeek.Services

Namespace Views
    ''' <summary>
    ''' Color wheel that opens below a text box with a hex code. It only writes into that box,
    ''' so whoever listens to the box does not need to know about the wheel.
    ''' </summary>
    Public NotInheritable Class ColorPicker
        Private Const WheelSize As Integer = 190
        Private Const MarkerSize As Integer = 16
        Private Shared _shared As ColorPicker

        Private ReadOnly _popup As New Popup() With {
            .StaysOpen = False, .AllowsTransparency = True, .Placement = PlacementMode.Bottom, .VerticalOffset = 6}
        Private ReadOnly _wheel As New Grid() With {.Width = WheelSize, .Height = WheelSize, .Cursor = Cursors.Cross, .Background = Brushes.Transparent}
        Private ReadOnly _shade As New Shapes.Ellipse() With {.Fill = Brushes.Black, .IsHitTestVisible = False}
        Private ReadOnly _marker As New Shapes.Ellipse() With {
            .Width = MarkerSize, .Height = MarkerSize, .Stroke = Brushes.White, .StrokeThickness = 2.5, .IsHitTestVisible = False,
            .HorizontalAlignment = HorizontalAlignment.Left, .VerticalAlignment = VerticalAlignment.Top,
            .Effect = New Effects.DropShadowEffect() With {.ShadowDepth = 0, .BlurRadius = 4, .Opacity = 0.9}}
        Private ReadOnly _brightness As New Slider() With {.Minimum = 0, .Maximum = 100, .SmallChange = 1, .LargeChange = 10}
        Private ReadOnly _before As New Border() With {.CornerRadius = New CornerRadius(6, 0, 0, 6), .Cursor = Cursors.Hand}
        Private ReadOnly _after As New Border() With {.CornerRadius = New CornerRadius(0, 6, 6, 0)}
        ' While dragging, the rest of the app follows about 25 times a second instead of with every mouse message.
        Private ReadOnly _writeTimer As New DispatcherTimer() With {.Interval = TimeSpan.FromMilliseconds(40)}

        Private _box As TextBox
        ' The window the wheel belongs to, as long as it is open.
        Private _window As Window
        Private _color As HsvColor
        Private _colorBefore As String
        Private _isUpdating As Boolean
        Private _closedAt As Date

        ''' <summary>Adds the wheel to a box and puts a round preview of the color in front of it.</summary>
        Public Shared Sub Attach(box As TextBox)
            Dim preview As New Shapes.Ellipse() With {.Width = 24, .Height = 24, .StrokeThickness = 1.5}
            preview.SetResourceReference(Shapes.Shape.StrokeProperty, "StrongLineBrush")
            Dim button As New Button() With {
                .Style = DirectCast(System.Windows.Application.Current.FindResource("PlainButton"), Style), .Content = preview,
                .Margin = New Thickness(box.Margin.Left, 0, 7, 0), .VerticalAlignment = VerticalAlignment.Center}
            button.SetResourceReference(FrameworkElement.ToolTipProperty, "Color.Pick")
            button.SetResourceReference(Automation.AutomationProperties.NameProperty, "Color.Pick")
            box.Margin = New Thickness(0, box.Margin.Top, box.Margin.Right, box.Margin.Bottom)
            box.SetResourceReference(FrameworkElement.ToolTipProperty, "Color.Pick")
            Dim panel = DirectCast(box.Parent, Panel)
            panel.Children.Insert(panel.Children.IndexOf(box), button)

            Dim showPreview = Sub()
                                  Dim color = AppSettings.NormalizeColor(box.Text)
                                  If color IsNot Nothing Then
                                      preview.Fill = Appearance.CreateBrush(color)
                                  ElseIf box.Text.Trim() = "" Then
                                      ' Empty means "same as the accent color".
                                      preview.SetResourceReference(Shapes.Shape.FillProperty, "AccentBrush")
                                  End If
                              End Sub
            showPreview()
            AddHandler box.TextChanged, Sub()
                                            showPreview()
                                            If _shared IsNot Nothing AndAlso _shared._box Is box Then _shared.FollowBox()
                                        End Sub
            AddHandler button.Click, Sub() OpenAfterClick(box)
            ' On release, not on press: otherwise the same click would close the wheel again.
            AddHandler box.PreviewMouseLeftButtonUp, Sub() OpenAfterClick(box)
        End Sub

        ' A text box lets go of the mouse only after the click is completely handled. If the wheel opened earlier,
        ' it would lose the mouse as well and no longer notice clicks beside it.
        Private Shared Sub OpenAfterClick(box As TextBox)
            box.Dispatcher.BeginInvoke(DispatcherPriority.Input, Sub() Open(box))
        End Sub

        ''' <param name="owner">For a box that is not on screen: the wheel then opens at the mouse, above this element.</param>
        Public Shared Sub Open(box As TextBox, Optional owner As FrameworkElement = Nothing)
            If _shared Is Nothing Then _shared = New ColorPicker()
            _shared.Show(box, owner)
        End Sub

        Private Sub Close()
            _popup.IsOpen = False
        End Sub

        ' ----- Closing without choosing a color: click beside it, Esc or Enter, or another program -----

        Private Sub WatchWindow(window As Window)
            If _window IsNot Nothing Then
                RemoveHandler _window.PreviewMouseDown, AddressOf Window_PreviewMouseDown
                RemoveHandler _window.PreviewKeyDown, AddressOf Window_PreviewKeyDown
                RemoveHandler _window.Deactivated, AddressOf Window_Deactivated
            End If
            _window = window
            If _window IsNot Nothing Then
                AddHandler _window.PreviewMouseDown, AddressOf Window_PreviewMouseDown
                AddHandler _window.PreviewKeyDown, AddressOf Window_PreviewKeyDown
                AddHandler _window.Deactivated, AddressOf Window_Deactivated
            End If
        End Sub

        Private Sub Window_PreviewMouseDown(sender As Object, e As MouseButtonEventArgs)
            Close()
        End Sub

        Private Sub Window_PreviewKeyDown(sender As Object, e As KeyEventArgs)
            If e.Key <> Key.Escape AndAlso e.Key <> Key.Enter Then Return
            Close()
            e.Handled = True
        End Sub

        Private Sub Window_Deactivated(sender As Object, e As EventArgs)
            Close()
        End Sub

        Private Sub New()
            _brightness.Style = DirectCast(System.Windows.Application.Current.FindResource("FlatSlider"), Style)
            _brightness.SetResourceReference(Automation.AutomationProperties.NameProperty, "Color.Brightness")
            _wheel.Children.Add(New Image() With {.Source = DrawWheel(WheelSize * 2), .IsHitTestVisible = False})
            _wheel.Children.Add(_shade)
            _wheel.Children.Add(_marker)

            Dim compare As New UniformGrid() With {.Rows = 1, .Height = 26, .Margin = New Thickness(0, 12, 0, 0)}
            compare.Children.Add(_before)
            compare.Children.Add(_after)
            _before.SetResourceReference(FrameworkElement.ToolTipProperty, "Color.Before")

            Dim caption As New TextBlock() With {.FontSize = 11, .Margin = New Thickness(0, 10, 0, 2)}
            caption.SetResourceReference(TextBlock.TextProperty, "Color.Brightness")
            caption.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush")

            Dim content As New StackPanel() With {.Width = WheelSize}
            content.Children.Add(_wheel)
            content.Children.Add(caption)
            content.Children.Add(_brightness)
            content.Children.Add(compare)
            Dim done As New Button() With {
                .Style = DirectCast(System.Windows.Application.Current.FindResource("ActionButton"), Style), .Margin = New Thickness(0, 12, 0, 0)}
            done.SetResourceReference(ContentControl.ContentProperty, "Color.Done")
            AddHandler done.Click, Sub() Close()
            content.Children.Add(done)
            Dim frame As New Border() With {
                .Child = content, .Padding = New Thickness(16), .CornerRadius = New CornerRadius(12), .BorderThickness = New Thickness(1), .Margin = New Thickness(8),
                .Effect = New Effects.DropShadowEffect() With {.ShadowDepth = 0, .BlurRadius = 8, .Opacity = 0.35}}
            frame.SetResourceReference(Border.BackgroundProperty, "CardBrush")
            frame.SetResourceReference(Border.BorderBrushProperty, "StrongLineBrush")
            Documents.TextElement.SetFontFamily(frame, New FontFamily("Segoe UI"))
            _popup.Child = frame

            AddHandler _wheel.MouseLeftButtonDown, Sub(sender, e)
                                                       _wheel.CaptureMouse()
                                                       PickAt(e.GetPosition(_wheel))
                                                   End Sub
            AddHandler _wheel.MouseMove, Sub(sender, e)
                                             If _wheel.IsMouseCaptured Then PickAt(e.GetPosition(_wheel))
                                         End Sub
            AddHandler _wheel.MouseLeftButtonUp, Sub() _wheel.ReleaseMouseCapture()
            AddHandler _brightness.ValueChanged, Sub()
                                                     If Not _isUpdating Then Choose(New HsvColor(_color.Hue, _color.Saturation, _brightness.Value / 100))
                                                 End Sub
            AddHandler _before.MouseLeftButtonUp, Sub() Choose(ColorMath.ToHsv(_colorBefore))
            AddHandler _writeTimer.Tick, Sub() WriteToBox()
            AddHandler _popup.Closed, Sub()
                                          WriteToBox()
                                          _closedAt = Date.UtcNow
                                          WatchWindow(Nothing)
                                      End Sub
        End Sub

        Private Sub Show(box As TextBox, owner As FrameworkElement)
            ' This click has just closed the wheel, so it should stay closed.
            If box Is _box AndAlso Date.UtcNow - _closedAt < TimeSpan.FromMilliseconds(250) Then Return
            WriteToBox()
            _box = box
            _colorBefore = If(AppSettings.NormalizeColor(box.Text), DirectCast(System.Windows.Application.Current.Resources("AccentBrush"), SolidColorBrush).Color.ToString().Remove(1, 2))
            _color = ColorMath.ToHsv(_colorBefore)
            _before.Background = Appearance.CreateBrush(_colorBefore)
            ShowColor()
            _popup.PlacementTarget = If(owner, box)
            _popup.Placement = If(owner Is Nothing, PlacementMode.Bottom, PlacementMode.MousePoint)
            _popup.IsOpen = True
            WatchWindow(Window.GetWindow(_popup.PlacementTarget))
        End Sub

        ''' <summary>Someone typed a code or clicked a ready-made color while the wheel is open.</summary>
        Private Sub FollowBox()
            If _isUpdating OrElse Not _popup.IsOpen Then Return
            Dim typed = AppSettings.NormalizeColor(_box.Text)
            If typed Is Nothing Then Return
            _color = ColorMath.ToHsv(typed)
            ShowColor()
        End Sub

        ' Direction from the center is the hue, distance is the saturation.
        Private Sub PickAt(point As Point)
            Dim x = point.X - WheelSize / 2
            Dim y = point.Y - WheelSize / 2
            Dim saturation = Math.Sqrt(x * x + y * y) / (WheelSize / 2)
            ' On a black wheel every choice would stay black, which looks as if the wheel were broken.
            Dim brightness = If(_color.Brightness < 0.05, 1, _color.Brightness)
            Choose(New HsvColor(Math.Atan2(y, x) * 180 / Math.PI, saturation, brightness))
        End Sub

        Private Sub Choose(color As HsvColor)
            _color = color
            ShowColor()
            If Not _writeTimer.IsEnabled Then _writeTimer.Start()
        End Sub

        Private Sub WriteToBox()
            If Not _writeTimer.IsEnabled Then Return
            _writeTimer.Stop()
            _isUpdating = True
            _box.Text = ColorMath.ToHex(_color)
            _isUpdating = False
        End Sub

        Private Sub ShowColor()
            _isUpdating = True
            _brightness.Value = _color.Brightness * 100
            _isUpdating = False
            ' Never completely black, so the hues can still be told apart.
            _shade.Opacity = (1 - _color.Brightness) * 0.85
            Dim angle = _color.Hue * Math.PI / 180
            Dim radius = _color.Saturation * WheelSize / 2
            _marker.Margin = New Thickness(WheelSize / 2 + Math.Cos(angle) * radius - MarkerSize / 2, WheelSize / 2 + Math.Sin(angle) * radius - MarkerSize / 2,
                                           -MarkerSize, -MarkerSize)
            Dim brush = Appearance.CreateBrush(ColorMath.ToHex(_color))
            _marker.Fill = brush
            _after.Background = brush
        End Sub

        Private Shared Function DrawWheel(size As Integer) As BitmapSource
            Dim pixels(size * size * 4 - 1) As Byte
            Dim center = (size - 1) / 2
            For row = 0 To size - 1
                For column = 0 To size - 1
                    Dim x = column - center
                    Dim y = row - center
                    Dim distance = Math.Sqrt(x * x + y * y)
                    ' The last pixel fades out, which gives a smooth edge.
                    Dim opacity = Math.Clamp(size / 2 - distance, 0, 1)
                    If opacity = 0 Then Continue For
                    Dim rgb = ColorMath.FromHsv(New HsvColor(Math.Atan2(y, x) * 180 / Math.PI, distance / (size / 2), 1))
                    Dim index = (row * size + column) * 4
                    pixels(index) = rgb.B
                    pixels(index + 1) = rgb.G
                    pixels(index + 2) = rgb.R
                    pixels(index + 3) = CByte(opacity * 255)
                Next
            Next
            Dim image = BitmapSource.Create(size, size, 192, 192, PixelFormats.Bgra32, Nothing, pixels, size * 4)
            image.Freeze()
            Return image
        End Function
    End Class
End Namespace
