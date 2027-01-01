Imports PCPeek.Models

Namespace Services
    Public Class HudSettings
        Public Property IsEnabled As Boolean
        Public Property Items As List(Of HudItem) = CreateDefaultItems()
        ''' <summary>One of HudLayout.Anchors, or HudLayout.Custom for X and Y.</summary>
        Public Property Anchor As String = "TopLeft"
        Public Property Monitor As Integer
        Public Property X As Integer
        Public Property Y As Integer
        Public Property Margin As Integer = 20
        Public Property Scale As Double = 1
        Public Property Opacity As Double = 0.7
        Public Property IsHorizontal As Boolean
        Public Property Hotkey As String = "CtrlShiftH"
        Public Property BackgroundColor As String = "#0C0E13"
        Public Property ValueColor As String = "#FFFFFF"
        Public Property LabelColor As String = "#C9CFDA"
        ''' <summary>Empty means the accent color of the app.</summary>
        Public Property GraphColor As String = ""
        ''' <summary>Numbers change their color with the scale from HeatSettings.</summary>
        Public Property HeatTemperatures As Boolean
        Public Property HeatLoads As Boolean
        ''' <summary>Dark or light edge around the text, for changing backgrounds.</summary>
        Public Property HasOutline As Boolean = True
        ''' <summary>"Off", "Normal" or "Strong".</summary>
        Public Property OledProtection As String = "Off"
        ''' <summary>True hides the HUD on the desktop and in ordinary windows.</summary>
        Public Property OnlyFullscreen As Boolean

        ''' <summary>Ready-made color sets: background, values, labels, graph.</summary>
        Public Shared ReadOnly Palettes As New Dictionary(Of String, (Background As String, Value As String, Label As String, Graph As String)) From {
            {"Dark", ("#0C0E13", "#FFFFFF", "#C9CFDA", "")},
            {"Light", ("#F4F5F8", "#15181E", "#474E5B", "#C2500A")},
            {"Contrast", ("#000000", "#FFE600", "#FFFFFF", "#FFE600")},
            {"Green", ("#06120A", "#5CFF8F", "#B9F5CB", "#5CFF8F")},
            {"Cyan", ("#04121A", "#5CE6FF", "#C2F0FA", "#5CE6FF")},
            {"Magenta", ("#16061A", "#FF8AF3", "#F5CDF1", "#FF8AF3")}
        }

        ''' <summary>The settings file can be edited by hand, so nothing in it is taken for granted.</summary>
        Public Sub Repair()
            If Items Is Nothing Then Items = CreateDefaultItems()
            Items.RemoveAll(Function(item) item Is Nothing OrElse String.IsNullOrEmpty(item.Source))
            If Anchor <> HudLayout.Custom AndAlso Not HudLayout.Anchors.Contains(Anchor) Then Anchor = "TopLeft"
            Monitor = Math.Max(0, Monitor)
            If OledProtection <> "Normal" AndAlso OledProtection <> "Strong" Then OledProtection = "Off"
            BackgroundColor = If(AppSettings.NormalizeColor(BackgroundColor), "#0C0E13")
            ValueColor = If(AppSettings.NormalizeColor(ValueColor), "#FFFFFF")
            LabelColor = If(AppSettings.NormalizeColor(LabelColor), "#C9CFDA")
            GraphColor = If(AppSettings.NormalizeColor(GraphColor), "")
            Margin = Math.Clamp(Margin, 0, 200)
            Scale = If(Double.IsFinite(Scale), Math.Clamp(Scale, 0.7, 2.5), 1)
            Opacity = If(Double.IsFinite(Opacity), Math.Clamp(Opacity, 0, 1), 0.7)
        End Sub

        Private Shared Function CreateDefaultItems() As List(Of HudItem)
            Return New List(Of HudItem) From {
                New HudItem() With {.Source = "auto:cpu.temperature", .ShowGraph = True},
                New HudItem() With {.Source = "auto:cpu.load"},
                New HudItem() With {.Source = "auto:cpu.clock"},
                New HudItem() With {.Source = "auto:gpu.temperature", .ShowGraph = True},
                New HudItem() With {.Source = "auto:gpu.load"},
                New HudItem() With {.Source = "auto:ram.load"}
            }
        End Function
    End Class
End Namespace
