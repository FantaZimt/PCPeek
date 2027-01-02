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

        ''' <summary>Seven colors that go well with this one: neighbors, opposites, and a lighter and a darker tone.</summary>
        Public Function GetMatches(color As HsvColor) As List(Of HsvColor)
            ' Gray has no hue to start from, so it gets other tones of itself.
            If color.Saturation < 0.06 Then Return Enumerable.Range(0, 7).Select(Function(index) New HsvColor(color.Hue, color.Saturation, 0.2 + index * 0.13)).ToList()
            Dim strength = Math.Max(color.Brightness, 0.35)
            Dim matches = {-30, 30, 120, 180, 240}.Select(Function(angle) New HsvColor(color.Hue + angle, color.Saturation, strength)).ToList()
            matches.Add(New HsvColor(color.Hue, color.Saturation * 0.5, Math.Min(1, strength + 0.15)))
            matches.Add(New HsvColor(color.Hue, color.Saturation, strength * 0.6))
            Return matches
        End Function

        ''' <summary>A strong color by chance. Pale and dark ones would be a boring surprise.</summary>
        Public Function CreateRandom() As HsvColor
            Return New HsvColor(Random.Shared.NextDouble() * 360, 0.55 + Random.Shared.NextDouble() * 0.45, 0.75 + Random.Shared.NextDouble() * 0.25)
        End Function

        ''' <summary>What one would call the color. The texts are in Strings.</summary>
        Public Function GetName(color As HsvColor) As String
            If color.Brightness < 0.13 Then Return "Black"
            If color.Saturation < 0.1 Then Return If(color.Brightness > 0.93, "White", "Gray")
            Select Case color.Hue
                Case < 14, >= 346 : Return If(color.Saturation < 0.45 AndAlso color.Brightness > 0.8, "Pink", "Red")
                Case < 45 : Return If(color.Brightness < 0.62, "Brown", "Orange")
                Case < 68 : Return "Yellow"
                Case < 160 : Return "Green"
                Case < 198 : Return "Turquoise"
                Case < 255 : Return "Blue"
                Case < 292 : Return "Violet"
                Case Else : Return "Pink"
            End Select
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
