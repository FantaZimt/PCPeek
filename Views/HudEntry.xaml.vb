Imports System.Windows.Media.Animation
Imports PCPeek.Models
Imports PCPeek.Services

Namespace Views
    ''' <summary>One line of the HUD: label, optional graph, value.</summary>
    Class HudEntry
        Private Shared ReadOnly WarningFill As Brush = CreateFill()
        Private Shared ReadOnly WarningEdge As Brush = Appearance.CreateBrush("#FF9A93")

        Private _settings As New HudSettings()
        Private _valueBrush As Brush = Brushes.White
        Private _labelBrush As Brush = Brushes.White
        Private _isWarning As Boolean

        Public Sub New()
            InitializeComponent()
        End Sub

        Public Sub ApplyColors(settings As HudSettings)
            _settings = settings
            _valueBrush = Appearance.CreateBrush(settings.ValueColor)
            _labelBrush = Appearance.CreateBrush(settings.LabelColor)
            ValueText.Foreground = If(_isWarning, Brushes.White, _valueBrush)
            LabelText.Foreground = If(_isWarning, Brushes.White, _labelBrush)
            If settings.GraphColor = "" Then
                Graph.SetResourceReference(Sparkline.StrokeProperty, "AccentBrush")
            Else
                Graph.Stroke = Appearance.CreateBrush(settings.GraphColor)
            End If
        End Sub

        Public Sub Show(item As HudItem, snapshot As MetricSnapshot, isWarning As Boolean, isNewMeasurement As Boolean)
            Dim reading = snapshot.Find(item.Source)
            LabelText.Text = If(String.IsNullOrWhiteSpace(item.Label), snapshot.GetTitle(item.Source), item.Label)
            ValueText.Text = SensorPicker.Text(reading)
            ' White on red is readable with every color of the HUD.
            ValueText.Foreground = If(isWarning, Brushes.White, If(HeatColors.ForHud(reading, _settings), _valueBrush))
            LabelText.Foreground = If(isWarning, Brushes.White, _labelBrush)
            ShowHighlight(isWarning)

            ' Percent and degrees fit a scale of 0 to 100; clocks, fans and watts do not.
            Dim kind = snapshot.GetKind(item.Source)
            Graph.UsesOwnScale = SensorFormat.Unit(kind) <> "%" AndAlso kind <> ReadingKind.Temperature
            Graph.Visibility = If(item.ShowGraph AndAlso item.HasGraph, Visibility.Visible, Visibility.Collapsed)
            If isNewMeasurement Then Graph.Add(reading?.Value)
        End Sub

        Private Sub ShowHighlight(isWarning As Boolean)
            If isWarning = _isWarning Then Return
            _isWarning = isWarning
            If isWarning Then
                Highlight.Background = WarningFill
                HighlightEdge.Background = WarningEdge
                ' Blinks gently to catch the eye and then stays, so it does not distract for the whole game.
                Dim pulse As New DoubleAnimationUsingKeyFrames()
                Dim milliseconds = 0
                For Each strength In {1.0, 0.45, 1.0, 0.45, 1.0}
                    milliseconds += 350
                    pulse.KeyFrames.Add(New EasingDoubleKeyFrame(strength, KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(milliseconds)), New SineEase()))
                Next
                Timeline.SetDesiredFrameRate(pulse, 30)
                Highlight.BeginAnimation(OpacityProperty, pulse)
            Else
                Highlight.BeginAnimation(OpacityProperty, New DoubleAnimation(0, TimeSpan.FromMilliseconds(300)))
            End If
        End Sub

        Private Shared Function CreateFill() As Brush
            Dim fill As New LinearGradientBrush(Color.FromArgb(235, &HC4, &H2B, &H24), Color.FromArgb(150, &HC4, &H2B, &H24), 0)
            fill.Freeze()
            Return fill
        End Function
    End Class
End Namespace
