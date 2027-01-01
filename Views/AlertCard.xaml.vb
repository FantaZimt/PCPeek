Imports System.Windows.Media.Animation
Imports System.Windows.Threading
Imports PCPeek.Models

Namespace Views
    ''' <summary>One warning: slides in, stays for a few seconds and fades out.</summary>
    Class AlertCard
        Private Shared ReadOnly VisibleTime As TimeSpan = TimeSpan.FromSeconds(8)
        Private Shared ReadOnly MoveTime As TimeSpan = TimeSpan.FromMilliseconds(260)
        ' The game below needs the computing power more than the line that runs down.
        Private Const LineFrameRate As Integer = 20

        Private ReadOnly _timer As New DispatcherTimer() With {.Interval = VisibleTime}
        Private _isClosing As Boolean

        ''' <summary>Raised when the card has faded out.</summary>
        Public Event Closed As EventHandler

        Public Sub New(message As AlertMessage)
            InitializeComponent()
            TitleText.Text = message.Title
            DetailText.Text = message.Detail
            ValueText.Text = message.Value
            If message.IsInformation Then ShowAsInformation(message.Symbol)
            AddHandler _timer.Tick, Sub() BeginClose()
        End Sub

        Private Sub ShowAsInformation(sign As String)
            Dim accent = TryCast(TryFindResource("AccentBrush"), SolidColorBrush)
            If accent Is Nothing Then Return
            Dim tint = accent.Color
            TintStart.Color = Color.FromArgb(&H40, tint.R, tint.G, tint.B)
            TintEnd.Color = Color.FromArgb(0, tint.R, tint.G, tint.B)
            SymbolCircle.Fill = New SolidColorBrush(Color.FromArgb(&H38, tint.R, tint.G, tint.B))
            Symbol.Text = sign
            Symbol.Foreground = Brushes.White
            ValueText.Foreground = Brushes.White
            RemainingLine.Background = accent
        End Sub

        Public Sub Start()
            Slide.BeginAnimation(TranslateTransform.XProperty, New DoubleAnimation(36, 0, MoveTime) With {.EasingFunction = New CubicEase()})
            BeginAnimation(OpacityProperty, New DoubleAnimation(0, 1, MoveTime))
            Dim countdown As New DoubleAnimation(1, 0, VisibleTime)
            Timeline.SetDesiredFrameRate(countdown, LineFrameRate)
            Remaining.BeginAnimation(ScaleTransform.ScaleXProperty, countdown)
            _timer.Start()
        End Sub

        Public Sub BeginClose()
            _timer.Stop()
            If _isClosing Then Return
            _isClosing = True
            Dim fade As New DoubleAnimation(0, MoveTime)
            AddHandler fade.Completed, Sub() RaiseEvent Closed(Me, EventArgs.Empty)
            BeginAnimation(OpacityProperty, fade)
        End Sub

        ''' <summary>For a card that is removed at once.</summary>
        Public Sub Cancel()
            _timer.Stop()
            _isClosing = True
        End Sub
    End Class
End Namespace
