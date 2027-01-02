Imports System.Windows.Input
Imports System.Windows.Media.Imaging
Imports PCPeek.Services

Namespace Views
    ''' <summary>
    ''' Takes a color from anywhere on the screen. It shows a still picture of all monitors with a magnifying glass.
    ''' The picture only stays in memory and is gone when the window closes.
    ''' </summary>
    Class ScreenPipette
        ''' <summary>Pixels across the magnifying glass. Odd, so that there is one in the middle.</summary>
        Private Const LoupePixels As Integer = 11
        Private Const Gap As Double = 20

        Private ReadOnly _pixels As Byte()
        Private ReadOnly _width As Integer
        Private ReadOnly _height As Integer
        Private ReadOnly _zoomed As New WriteableBitmap(LoupePixels, LoupePixels, 96, 96, PixelFormats.Bgr32, Nothing)
        Private _isClosing As Boolean

        ''' <summary>Hex code of the chosen color, or Nothing.</summary>
        Public Property Result As String

        ''' <param name="place">Where the picture belongs, in the units of the window.</param>
        Public Sub New(screen As BitmapSource, place As Rect)
            InitializeComponent()
            Dim plain As New FormatConvertedBitmap(screen, PixelFormats.Bgr32, Nothing, 0)
            _width = plain.PixelWidth
            _height = plain.PixelHeight
            ReDim _pixels(_width * _height * 4 - 1)
            plain.CopyPixels(_pixels, _width * 4, 0)
            Picture.Source = screen
            LoupePicture.ImageSource = _zoomed
            Left = place.Left
            Top = place.Top
            Width = place.Width
            Height = place.Height
        End Sub

        ''' <summary>Returns a hex code, or Nothing if it was cancelled.</summary>
        Public Shared Function Pick(owner As Visual) As String
            Dim area = NativeMethods.GetDesktop()
            Dim dpi = VisualTreeHelper.GetDpi(owner)
            Dim window As New ScreenPipette(NativeMethods.CopyScreen(area),
                New Rect(area.Left / dpi.DpiScaleX, area.Top / dpi.DpiScaleY, (area.Right - area.Left) / dpi.DpiScaleX, (area.Bottom - area.Top) / dpi.DpiScaleY))
            window.ShowDialog()
            Return window.Result
        End Function

        ''' <summary>Color of the picture at a place in the window.</summary>
        Public Function GetColor(point As Point) As String
            Dim pixel = ToPixel(point)
            Dim index = (pixel.Y * _width + pixel.X) * 4
            Return $"#{_pixels(index + 2):X2}{_pixels(index + 1):X2}{_pixels(index):X2}"
        End Function

        Private Function ToPixel(point As Point) As (X As Integer, Y As Integer)
            Return (Math.Clamp(CInt(Math.Floor(point.X / Width * _width)), 0, _width - 1), Math.Clamp(CInt(Math.Floor(point.Y / Height * _height)), 0, _height - 1))
        End Function

        Public Sub MoveLoupe(point As Point)
            Dim center = ToPixel(point)
            Dim part(LoupePixels * LoupePixels * 4 - 1) As Byte
            For row = 0 To LoupePixels - 1
                For column = 0 To LoupePixels - 1
                    Dim x = center.X + column - LoupePixels \ 2
                    Dim y = center.Y + row - LoupePixels \ 2
                    ' Beyond the edge of the screen it stays black.
                    If x >= 0 AndAlso y >= 0 AndAlso x < _width AndAlso y < _height Then Array.Copy(_pixels, (y * _width + x) * 4, part, (row * LoupePixels + column) * 4, 4)
                Next
            Next
            _zoomed.WritePixels(New Int32Rect(0, 0, LoupePixels, LoupePixels), part, LoupePixels * 4, 0)
            Code.Text = GetColor(point)
            LoupeRing.Stroke = Appearance.CreateBrush(Code.Text)
            ' At the right and lower edge it moves to the other side of the mouse.
            Canvas.SetLeft(Loupe, If(point.X + Gap + Loupe.ActualWidth > Width, point.X - Gap - Loupe.ActualWidth, point.X + Gap))
            Canvas.SetTop(Loupe, If(point.Y + Gap + Loupe.ActualHeight > Height, point.Y - Gap - Loupe.ActualHeight, point.Y + Gap))
        End Sub

        Protected Overrides Sub OnContentRendered(e As EventArgs)
            MyBase.OnContentRendered(e)
            MoveLoupe(Mouse.GetPosition(Me))
        End Sub

        Protected Overrides Sub OnMouseMove(e As MouseEventArgs)
            MyBase.OnMouseMove(e)
            MoveLoupe(e.GetPosition(Me))
        End Sub

        Protected Overrides Sub OnMouseDown(e As MouseButtonEventArgs)
            MyBase.OnMouseDown(e)
            Finish(If(e.ChangedButton = MouseButton.Left, GetColor(e.GetPosition(Me)), Nothing))
        End Sub

        Protected Overrides Sub OnKeyDown(e As KeyEventArgs)
            MyBase.OnKeyDown(e)
            If e.Key = Key.Escape Then Finish(Nothing)
        End Sub

        ' Nobody should get stuck behind the picture when another program comes to the front.
        Protected Overrides Sub OnDeactivated(e As EventArgs)
            MyBase.OnDeactivated(e)
            Finish(Nothing)
        End Sub

        Public Sub Finish(color As String)
            If _isClosing Then Return
            _isClosing = True
            Result = color
            Close()
        End Sub
    End Class
End Namespace
