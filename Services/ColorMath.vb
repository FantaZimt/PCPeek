Imports System.Globalization

Namespace Services
    ''' <summary>Color as hue (0 to 360), saturation and brightness (0 to 1), the way a color wheel is laid out.</summary>
    Public Structure HsvColor
        Public Sub New(hue As Double, saturation As Double, brightness As Double)
            Me.Hue = ((hue Mod 360) + 360) Mod 360
            Me.Saturation = Math.Clamp(saturation, 0, 1)
            Me.Brightness = Math.Clamp(brightness, 0, 1)
        End Sub

        Public ReadOnly Property Hue As Double
        Public ReadOnly Property Saturation As Double
        Public ReadOnly Property Brightness As Double
    End Structure

    ''' <summary>Calculates with hex codes such as "#FF8A3D".</summary>
    Public Module ColorMath
        Public Function ToRgb(hexCode As String) As (R As Byte, G As Byte, B As Byte)
            Dim number = Integer.Parse(hexCode.TrimStart("#"c), NumberStyles.HexNumber, CultureInfo.InvariantCulture)
            Return (CByte((number >> 16) And 255), CByte((number >> 8) And 255), CByte(number And 255))
        End Function

        Public Function ToHsv(hexCode As String) As HsvColor
            Dim color = ToRgb(hexCode)
            Dim r = color.R / 255, g = color.G / 255, b = color.B / 255
            Dim highest = Math.Max(r, Math.Max(g, b))
            Dim range = highest - Math.Min(r, Math.Min(g, b))
            If range = 0 Then Return New HsvColor(0, 0, highest)
            Dim hue As Double
            If highest = r Then
                hue = (g - b) / range
            ElseIf highest = g Then
                hue = (b - r) / range + 2
            Else
                hue = (r - g) / range + 4
            End If
            Return New HsvColor(hue * 60, range / highest, highest)
        End Function

        Public Function FromHsv(color As HsvColor) As (R As Byte, G As Byte, B As Byte)
            Dim channel = Function(offset As Double) As Byte
                              Dim position = (offset + color.Hue / 60) Mod 6
                              Dim share = Math.Clamp(Math.Min(position, 4 - position), 0, 1)
                              Return CByte(Math.Round(255 * color.Brightness * (1 - color.Saturation * share)))
                          End Function
            Return (channel(5), channel(3), channel(1))
        End Function

        Public Function ToHex(color As HsvColor) As String
            Dim rgb = FromHsv(color)
            Return $"#{rgb.R:X2}{rgb.G:X2}{rgb.B:X2}"
        End Function

        ''' <summary>Moves a color towards another one. 0 keeps the first, 1 gives the second.</summary>
        Public Function Mix(first As String, second As String, secondShare As Double) As String
            Dim a = ToRgb(first)
            Dim b = ToRgb(second)
            Dim blend = Function(x As Byte, y As Byte) CByte(Math.Round(x * (1 - secondShare) + y * secondShare))
            Return $"#{blend(a.R, b.R):X2}{blend(a.G, b.G):X2}{blend(a.B, b.B):X2}"
        End Function

        ''' <summary>How bright a color looks, from 0 to 1.</summary>
        Public Function PerceivedBrightness(hexCode As String) As Double
            Dim color = ToRgb(hexCode)
            Return (0.299 * color.R + 0.587 * color.G + 0.114 * color.B) / 255
        End Function
    End Module
End Namespace
