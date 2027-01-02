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
        Private Const WheelPixels As Integer = 420
        ' The wheel is already closed at the next picture, but Windows needs a moment to take it off the screen.
        Private Const MillisecondsToDisappear As Integer = 180
        Private Shared _shared As ColorPicker

        Private ReadOnly _popup As New Popup() With {.StaysOpen = False, .AllowsTransparency = True, .Placement = PlacementMode.Bottom, .HorizontalOffset = -18}
        Private ReadOnly _card As New ColorCard()
        ' While dragging, the rest of the app follows about 25 times a second instead of with every mouse message.
        Private ReadOnly _writeTimer As New DispatcherTimer() With {.Interval = TimeSpan.FromMilliseconds(40)}

        ''' <summary>The last chosen colors, newest first. Belongs to the settings.</summary>
        Public Shared Property Recent As New List(Of String)()
        ''' <summary>Called when Recent has changed.</summary>
        Public Shared Property RecentChanged As Action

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
            _card.WheelImage.Source = DrawWheel(WheelPixels)
            _popup.Child = _card
            Dim wheel = _card.Wheel
            AddHandler wheel.MouseLeftButtonDown, Sub(sender, e)
                                                      wheel.CaptureMouse()
                                                      PickAt(e.GetPosition(wheel))
                                                  End Sub
            AddHandler wheel.MouseMove, Sub(sender, e)
                                            If wheel.IsMouseCaptured Then PickAt(e.GetPosition(wheel))
                                        End Sub
            AddHandler wheel.MouseLeftButtonUp, Sub() wheel.ReleaseMouseCapture()
            AddHandler _card.MouseWheel, Sub(sender, e)
                                             ChooseBrightness(_color.Brightness + Math.Sign(e.Delta) * 0.04)
                                             e.Handled = True
                                         End Sub
            AddHandler _card.Brightness.ValueChanged, Sub()
                                                          If Not _isUpdating Then ChooseBrightness(_card.Brightness.Value / 100)
                                                      End Sub
            AddHandler _card.Before.Click, Sub() Choose(ColorMath.ToHsv(_colorBefore))
            AddHandler _card.Surprise.Click, Sub() Choose(ColorMath.CreateRandom())
            AddHandler _card.Copy.Click, Sub() CopyCode()
            AddHandler _card.Pipette.Click, Sub() PickFromScreen(AddressOf ScreenPipette.Pick)
            AddHandler _writeTimer.Tick, Sub() WriteToBox()
            AddHandler _popup.Closed, Sub()
                                          WriteToBox()
                                          _closedAt = Date.UtcNow
                                          WatchWindow(Nothing)
                                          Remember()
                                      End Sub
        End Sub

        Private Sub Show(box As TextBox, owner As FrameworkElement)
            ' This click has just closed the wheel, so it should stay closed.
            If box Is _box AndAlso Date.UtcNow - _closedAt < TimeSpan.FromMilliseconds(250) Then Return
            WriteToBox()
            _box = box
            _colorBefore = If(AppSettings.NormalizeColor(box.Text), DirectCast(System.Windows.Application.Current.Resources("AccentBrush"), SolidColorBrush).Color.ToString().Remove(1, 2))
            _popup.PlacementTarget = If(owner, box)
            _popup.Placement = If(owner Is Nothing, PlacementMode.Bottom, PlacementMode.MousePoint)
            OpenWith(ColorMath.ToHsv(_colorBefore))
        End Sub

        Private Sub OpenWith(color As HsvColor)
            _color = color
            _card.ShowBefore(_colorBefore)
            _card.ShowRecent(Recent, AddressOf Choose)
            ShowColor()
            _popup.IsOpen = True
            _card.FadeIn()
            WatchWindow(Window.GetWindow(_popup.PlacementTarget))
        End Sub

        ''' <summary>The chosen color comes first. Merely looking at the wheel does not change the list.</summary>
        Private Sub Remember()
            Dim code = ColorMath.ToHex(_color)
            If code = _colorBefore OrElse Recent.FirstOrDefault() = code Then Return
            Recent.Remove(code)
            Recent.Insert(0, code)
            If Recent.Count > AppSettings.MostRecentColors Then Recent.RemoveRange(AppSettings.MostRecentColors, Recent.Count - AppSettings.MostRecentColors)
            RecentChanged?.Invoke()
        End Sub

        Private Sub CopyCode()
            Try
                Clipboard.SetText(ColorMath.ToHex(_color))
                ' A check mark, until another color is chosen.
                _card.Copy.Content = ChrW(&HE73E)
            Catch ex As Runtime.InteropServices.ExternalException
                Debug.WriteLine($"Clipboard: {ex.Message}")
            End Try
        End Sub

        ''' <summary>The wheel steps aside, so that it does not cover anything, and comes back with the new color.</summary>
        Private Async Sub PickFromScreen(pick As Func(Of Visual, String))
            Dim host = _window
            Dim color = _color
            Close()
            Await Task.Delay(MillisecondsToDisappear)
            If host Is Nothing OrElse Not host.IsVisible Then Return
            Dim code = pick(host)
            host.Activate()
            ' At the mouse it could open on another monitor.
            If _popup.Placement = PlacementMode.MousePoint Then _popup.Placement = PlacementMode.Center
            OpenWith(color)
            If code IsNot Nothing Then Choose(ColorMath.ToHsv(code))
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
            Dim radius = _card.Wheel.Width / 2
            Dim x = point.X - radius
            Dim y = point.Y - radius
            ' On a black wheel every choice would stay black, which looks as if the wheel were broken.
            Dim brightness = If(_color.Brightness < 0.05, 1, _color.Brightness)
            Choose(New HsvColor(Math.Atan2(y, x) * 180 / Math.PI, Math.Sqrt(x * x + y * y) / radius, brightness))
        End Sub

        Private Sub ChooseBrightness(brightness As Double)
            Choose(New HsvColor(_color.Hue, _color.Saturation, brightness))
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
            _card.Brightness.Value = _color.Brightness * 100
            _isUpdating = False
            _card.ShowColor(_color)
            _card.ShowMatches(ColorMath.GetMatches(_color), AddressOf Choose)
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
