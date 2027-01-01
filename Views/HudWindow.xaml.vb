Imports System.Windows.Input
Imports System.Windows.Interop
Imports PCPeek.Models
Imports PCPeek.Services

Namespace Views
    ''' <summary>The overlay on top of games. It is an ordinary transparent window and does not touch the game itself.</summary>
    Class HudWindow
        Private ReadOnly _settings As HudSettings
        Private _isMoving As Boolean
        Private _shiftStep As Integer
        Private _shiftedAt As Date = Date.UtcNow
        Private Shared ReadOnly ShiftInterval As TimeSpan = TimeSpan.FromSeconds(60)

        ''' <summary>Raised after the HUD was dragged to a new place.</summary>
        Public Event Moved As EventHandler

        Public Sub New(settings As HudSettings)
            InitializeComponent()
            _settings = settings
        End Sub

        Public Property IsMoving As Boolean
            Get
                Return _isMoving
            End Get
            Set(value As Boolean)
                _isMoving = value
                MoveFrame.Visibility = If(value, Visibility.Visible, Visibility.Collapsed)
                MoveHint.Visibility = MoveFrame.Visibility
                Cursor = If(value, Cursors.SizeAll, Nothing)
                ApplyLook()
            End Set
        End Property

        ''' <summary>Creates the lines again, needed when values were added, removed or reordered.</summary>
        Public Sub RebuildEntries()
            Entries.Children.Clear()
            For index = 1 To _settings.Items.Count
                Entries.Children.Add(New HudEntry())
            Next
            ApplyLook()
        End Sub

        Public Sub ApplyLook()
            Backdrop.Background = Appearance.CreateBrush(_settings.BackgroundColor)
            For Each entry In Entries.Children.OfType(Of HudEntry)()
                entry.ApplyColors(_settings)
            Next
            Entries.Effect = If(_settings.HasOutline, Appearance.CreateOutline(_settings.ValueColor), Nothing)
            ' A fully transparent window cannot be grabbed, so it gets a background while it is being moved.
            Backdrop.Opacity = If(_isMoving, Math.Max(0.6, _settings.Opacity), _settings.Opacity)
            ' Dimmer pixels age more slowly.
            Root.Opacity = If(_isMoving OrElse _settings.OledProtection = "Off", 1, If(_settings.OledProtection = "Strong", 0.65, 0.85))
            Root.LayoutTransform = New ScaleTransform(_settings.Scale, _settings.Scale)
            Entries.Orientation = If(_settings.IsHorizontal, Orientation.Horizontal, Orientation.Vertical)
            Grid.SetIsSharedSizeScope(Entries, Not _settings.IsHorizontal)
            For Each entry In Entries.Children.OfType(Of HudEntry)().Take(Entries.Children.Count - 1)
                entry.Margin = New Thickness(0, 0, If(_settings.IsHorizontal, 20, 0), 0)
            Next
            Dim handle = New WindowInteropHelper(Me).Handle
            If handle <> IntPtr.Zero Then NativeMethods.MakeOverlay(handle, Not _isMoving)
            UpdatePosition()
        End Sub

        Public Sub ShowValues(snapshot As MetricSnapshot, warningSources As HashSet(Of String), isNewMeasurement As Boolean)
            For index = 0 To Math.Min(Entries.Children.Count, _settings.Items.Count) - 1
                Dim item = _settings.Items(index)
                DirectCast(Entries.Children(index), HudEntry).Show(item, snapshot, warningSources.Contains(item.Source), isNewMeasurement)
            Next
            If Date.UtcNow - _shiftedAt >= ShiftInterval Then
                _shiftedAt = Date.UtcNow
                _shiftStep = (_shiftStep + 1) Mod 100000
                If _settings.OledProtection <> "Off" Then UpdatePosition()
            End If
            Dim handle = New WindowInteropHelper(Me).Handle
            If handle <> IntPtr.Zero AndAlso IsVisible Then NativeMethods.BringToFront(handle)
        End Sub

        Public Sub UpdatePosition()
            Dim handle = New WindowInteropHelper(Me).Handle
            If handle = IntPtr.Zero OrElse Not IsVisible OrElse Mouse.LeftButton = MouseButtonState.Pressed AndAlso _isMoving Then Return
            Dim monitors = NativeMethods.GetMonitors()
            If monitors.Count = 0 Then Return

            Dim dpi = VisualTreeHelper.GetDpi(Me)
            Dim width = CInt(ActualWidth * dpi.DpiScaleX)
            Dim height = CInt(ActualHeight * dpi.DpiScaleY)
            Dim range = If(_isMoving OrElse _settings.OledProtection = "Off", 0, If(_settings.OledProtection = "Strong", 48, 16))

            Dim screenIndex = -1
            If _settings.Anchor = HudLayout.Custom Then
                screenIndex = monitors.FindIndex(Function(area) _settings.X >= area.Left AndAlso _settings.X < area.Right AndAlso
                                                                _settings.Y >= area.Top AndAlso _settings.Y < area.Bottom)
            End If
            Dim isCustom = screenIndex >= 0
            Dim screen = monitors(If(isCustom, screenIndex, Math.Min(_settings.Monitor, monitors.Count - 1)))
            Dim place = If(isCustom, (_settings.X, _settings.Y),
                           HudLayout.Place(_settings.Anchor, screen.Left, screen.Top, screen.Right, screen.Bottom, width, height, _settings.Margin))
            place = HudLayout.Shift(place, _settings.Anchor, _shiftStep, range, screen.Left, screen.Top, screen.Right, screen.Bottom, width, height)
            NativeMethods.MoveOverlay(handle, place.Item1, place.Item2)
        End Sub

        Protected Overrides Sub OnSourceInitialized(e As EventArgs)
            MyBase.OnSourceInitialized(e)
            ApplyLook()
        End Sub

        Protected Overrides Sub OnContentRendered(e As EventArgs)
            MyBase.OnContentRendered(e)
            UpdatePosition()
        End Sub

        Protected Overrides Sub OnRenderSizeChanged(sizeInfo As SizeChangedInfo)
            MyBase.OnRenderSizeChanged(sizeInfo)
            UpdatePosition()
        End Sub

        Protected Overrides Sub OnMouseLeftButtonDown(e As MouseButtonEventArgs)
            MyBase.OnMouseLeftButtonDown(e)
            If Not _isMoving Then Return
            DragMove()
            Dim area = NativeMethods.GetArea(New WindowInteropHelper(Me).Handle)
            _settings.Anchor = HudLayout.Custom
            _settings.X = area.Left
            _settings.Y = area.Top
            RaiseEvent Moved(Me, EventArgs.Empty)
        End Sub
    End Class
End Namespace
