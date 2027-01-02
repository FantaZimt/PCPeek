Imports System.Windows.Media.Animation
Imports System.Windows.Threading
Imports PCPeek.Services

Namespace Views
    ''' <summary>
    ''' Picture behind the whole window: waves of light, or for example glowing lava in the special themes. What it shows is in ThemeScene.Pictures.vb.
    ''' It only moves while the window is in use, so it costs nothing next to a game.
    ''' </summary>
    Partial Public NotInheritable Class ThemeScene
        Inherits Canvas

        ' Slow movements look smooth enough with this and need far less power than the full rate of the screen.
        Private Const FramesPerSecond As Integer = 15

        Private ReadOnly _moves As New List(Of (Target As IAnimatable, [Property] As DependencyProperty, Animation As AnimationTimeline))()
        ' The color wheel and resizing change something many times per second.
        Private ReadOnly _buildTimer As New DispatcherTimer() With {.Interval = TimeSpan.FromMilliseconds(70)}
        Private _clock As ClockGroup
        Private _isPaused As Boolean
        Private _theme As String = ""
        Private _accent As Color
        Private _effects As String = ThemeEffects.Off
        Private _window As Window
        Private _isHeld As Boolean
        Private _ignoresFocus As Boolean

        Public Sub New()
            IsHitTestVisible = False
            ClipToBounds = True
            AddHandler _buildTimer.Tick,
                Sub()
                    _buildTimer.Stop()
                    Build()
                End Sub
            AddHandler SizeChanged, Sub() BuildSoon()
            AddHandler IsVisibleChanged, Sub() UpdateMotion()
            AddHandler Loaded, AddressOf WatchWindow
        End Sub

        ''' <summary>Small drawing next to the name of the app.</summary>
        Public Property Ornament As Canvas

        ''' <summary>Stands still during a benchmark, so it does not take part in the result.</summary>
        Public Property IsHeld As Boolean
            Get
                Return _isHeld
            End Get
            Set(value As Boolean)
                _isHeld = value
                UpdateMotion()
            End Set
        End Property

        ''' <summary>Moves although another window is in use.</summary>
        Friend Property IgnoresFocus As Boolean
            Get
                Return _ignoresFocus
            End Get
            Set(value As Boolean)
                _ignoresFocus = value
                UpdateMotion()
            End Set
        End Property

        Friend ReadOnly Property IsMoving As Boolean
            Get
                Return _clock IsNot Nothing AndAlso Not _isPaused
            End Get
        End Property

        Public Sub Show(theme As String, accent As Color, effects As String)
            If theme = _theme AndAlso accent = _accent AndAlso effects = _effects Then Return
            ' The old picture must not stand in the new colors for a moment.
            If theme <> _theme OrElse effects = ThemeEffects.Off Then Clear()
            _theme = theme
            _accent = accent
            _effects = effects
            BuildSoon()
        End Sub

        Private Sub BuildSoon()
            _buildTimer.Stop()
            _buildTimer.Start()
        End Sub

        Private Sub WatchWindow(sender As Object, e As RoutedEventArgs)
            If _window IsNot Nothing Then Return
            _window = Window.GetWindow(Me)
            If _window Is Nothing Then Return
            AddHandler _window.Activated, Sub() UpdateMotion()
            AddHandler _window.Deactivated, Sub() UpdateMotion()
            AddHandler _window.StateChanged, Sub() UpdateMotion()
            UpdateMotion()
        End Sub

        Private Sub Clear()
            StopClock()
            _moves.Clear()
            Children.Clear()
            Ornament?.Children.Clear()
            If Ornament IsNot Nothing Then Ornament.Visibility = Visibility.Collapsed
        End Sub

        Private Sub Build()
            Clear()
            If _effects = ThemeEffects.Off OrElse ActualWidth < 100 OrElse ActualHeight < 100 Then Return
            Paint(ActualWidth, ActualHeight)
            If Ornament IsNot Nothing Then Ornament.Visibility = If(Ornament.Children.Count > 0, Visibility.Visible, Visibility.Collapsed)
            UpdateMotion()
        End Sub

        ' ----- Movement -----

        Private ReadOnly Property MayMove As Boolean
            Get
                If _effects <> ThemeEffects.Motion OrElse _moves.Count = 0 OrElse _isHeld OrElse Not IsVisible OrElse _window Is Nothing Then Return False
                ' Without a graphics card, for example over remote desktop, the processor would have to draw everything.
                If Not SystemParameters.ClientAreaAnimation OrElse RenderCapability.Tier >> 16 = 0 Then Return False
                Return _window.WindowState <> WindowState.Minimized AndAlso (_window.IsActive OrElse _ignoresFocus)
            End Get
        End Property

        Private Sub UpdateMotion()
            If MayMove Then
                If _clock Is Nothing Then
                    StartClock()
                ElseIf _isPaused Then
                    _clock.Controller.Resume()
                End If
                _isPaused = False
            ElseIf _clock IsNot Nothing AndAlso Not _isPaused Then
                ' A paused clock stays where it is and needs no time at all.
                _clock.Controller.Pause()
                _isPaused = True
            End If
        End Sub

        Private Sub StartClock()
            Dim group As New ParallelTimeline()
            Timeline.SetDesiredFrameRate(group, FramesPerSecond)
            For Each move In _moves
                group.Children.Add(move.Animation)
            Next
            _clock = DirectCast(group.CreateClock(), ClockGroup)
            For index = 0 To _moves.Count - 1
                _moves(index).Target.ApplyAnimationClock(_moves(index).Property, DirectCast(_clock.Children(index), AnimationClock))
            Next
        End Sub

        Private Sub StopClock()
            If _clock Is Nothing Then Return
            For Each move In _moves
                move.Target.ApplyAnimationClock(move.Property, Nothing)
            Next
            _clock.Controller.Remove()
            _clock = Nothing
            _isPaused = False
        End Sub

        ''' <summary>Back and forth between two values.</summary>
        Private Sub Swing(target As IAnimatable, [property] As DependencyProperty, first As Double, second As Double, seconds As Double, Optional phase As Double = 0)
            Dim half = TimeSpan.FromSeconds(seconds / 2)
            _moves.Add((target, [property], New DoubleAnimation(first, second, half) With {
                .AutoReverse = True, .RepeatBehavior = RepeatBehavior.Forever, .BeginTime = TimeSpan.FromSeconds(-seconds * phase), .EasingFunction = New SineEase() With {.EasingMode = EasingMode.EaseInOut}}))
        End Sub

        ''' <summary>From one value to the other, then again from the beginning.</summary>
        Private Sub Run(target As IAnimatable, [property] As DependencyProperty, first As Double, second As Double, seconds As Double, Optional phase As Double = 0, Optional easing As IEasingFunction = Nothing)
            _moves.Add((target, [property], New DoubleAnimation(first, second, TimeSpan.FromSeconds(seconds)) With {
                .RepeatBehavior = RepeatBehavior.Forever, .BeginTime = TimeSpan.FromSeconds(-seconds * phase), .EasingFunction = easing}))
        End Sub

        ''' <summary>Values at certain shares of the duration, again and again.</summary>
        Private Sub Play(target As IAnimatable, [property] As DependencyProperty, seconds As Double, phase As Double, jumps As Boolean, ParamArray steps As (Share As Double, Value As Double)())
            Dim animation As New DoubleAnimationUsingKeyFrames() With {
                .Duration = TimeSpan.FromSeconds(seconds), .RepeatBehavior = RepeatBehavior.Forever, .BeginTime = TimeSpan.FromSeconds(-seconds * phase)}
            For Each part In steps
                Dim time = KeyTime.FromPercent(part.Share)
                animation.KeyFrames.Add(If(jumps, DirectCast(New DiscreteDoubleKeyFrame(part.Value, time), DoubleKeyFrame), New LinearDoubleKeyFrame(part.Value, time)))
            Next
            _moves.Add((target, [property], animation))
        End Sub
    End Class
End Namespace
