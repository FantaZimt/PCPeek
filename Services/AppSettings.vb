Imports System.Globalization
Imports System.IO
Imports System.Text.Json
Imports PCPeek.Models

Namespace Services
    ''' <summary>Where the window was. It counts as its normal size, even if the window was maximized.</summary>
    Public Class WindowPlace
        Public Property Left As Double
        Public Property Top As Double
        Public Property Width As Double
        Public Property Height As Double
        Public Property IsMaximized As Boolean
    End Class

    ''' <summary>User settings, stored in %LocalAppData%\PCPeek\settings.json.</summary>
    Public Class AppSettings
        Public Const DefaultAccent As String = "#FF8A3D"
        Public Const DefaultCustomTheme As String = "#10262B"

        ''' <summary>Value of StartPage: the page that was open when the app was closed.</summary>
        Public Const LastOpenPage As String = "Last"

        Private Shared ReadOnly AllowedIntervals As Integer() = {500, 1000, 2000, 5000}
        Private Shared ReadOnly AllowedGraphMinutes As Integer() = {1, 2, 5}
        Private Shared ReadOnly AllowedStartPages As String() = {"Dashboard", "Favorites", "AllSensors", LastOpenPage}
        ''' <summary>One day.</summary>
        Public Const MostStressMinutes As Integer = 1440
        ''' <summary>Settings and benchmark results are stored here.</summary>
        Public Shared ReadOnly Folder As String = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PCPeek")
        Private Shared ReadOnly FilePath As String = Path.Combine(Folder, "settings.json")

        Public Property IntervalMilliseconds As Integer = 1000
        ''' <summary>How far back the graphs go.</summary>
        Public Property GraphMinutes As Integer = 2
        ''' <summary>One graph per thread on the page of the processor, instead of one per core.</summary>
        Public Property ShowsThreads As Boolean = True
        ''' <summary>Asks GitHub for a new version after the start.</summary>
        Public Property ChecksForUpdates As Boolean = True
        ''' <summary>Loads and installs an update after a click. Otherwise the click only opens the download page.</summary>
        Public Property InstallsUpdates As Boolean = True
        ''' <summary>The version the tray has already announced, so its message does not come back after every start.</summary>
        Public Property AnnouncedVersion As String = ""
        ''' <summary>Shows the page for recordings and its entry in the tray. Few people need it, so it is off at first.</summary>
        Public Property ShowsRecording As Boolean
        Public Property StartPage As String = "Dashboard"
        Public Property LastPage As String = "Dashboard"
        ''' <summary>On the first start the language of Windows, or English if it is neither German nor English.</summary>
        Public Property Language As String = If(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName = "de", "de", "en")
        Public Property ThemeName As String = "Standard"
        ''' <summary>Changes between LightTheme and DarkTheme together with Windows.</summary>
        Public Property FollowsWindows As Boolean
        Public Property LightTheme As String = "Light"
        Public Property DarkTheme As String = "Standard"
        Public Property AccentColor As String = DefaultAccent
        ''' <summary>The one color the own theme is made from.</summary>
        Public Property CustomThemeColor As String = DefaultCustomTheme
        ''' <summary>Pictures and movement of the special themes, see ThemeEffects.</summary>
        Public Property Effects As String = ThemeEffects.Motion
        Public Property CardColors As New CardColorSettings()
        Public Property TableColors As New TableColorSettings()
        Public Property Heat As New HeatSettings()
        ''' <summary>Order of the cards on the left of the sensor pages.</summary>
        Public Property SensorOrder As New GroupOrder()
        ''' <summary>Chosen with the color wheel, newest first.</summary>
        Public Property RecentColors As New List(Of String)()
        Public Property ShowInactive As Boolean
        ''' <summary>True if the single parts are unfolded in the menu.</summary>
        Public Property ShowsHardwareMenu As Boolean
        Public Property MinimizeToTray As Boolean
        Public Property CloseToTray As Boolean
        Public Property AutostartInTray As Boolean = True
        Public Property AlwaysOnTop As Boolean
        ''' <summary>Opens the window where it was last time.</summary>
        Public Property RemembersWindow As Boolean = True
        ''' <summary>Nothing until the window was closed for the first time.</summary>
        Public Property Window As WindowPlace
        Public Property Favorites As New List(Of String)()
        Public Property Hud As New HudSettings()
        Public Property StressMinutes As Integer = 10
        ''' <summary>Runs until it is stopped.</summary>
        Public Property StressIsUnlimited As Boolean

        ' Standard limits are prepared but switched off, so nothing beeps without being asked for.
        Public Property Alerts As New List(Of AlertRule) From {
            New AlertRule() With {.Source = "auto:cpu.temperature", .Threshold = 90, .IsEnabled = False},
            New AlertRule() With {.Source = "auto:gpu.temperature", .Threshold = 85, .IsEnabled = False},
            New AlertRule() With {.Source = "auto:drive.temperature", .Threshold = 70, .IsEnabled = False}
        }
        Public Property AlertPopup As Boolean = True
        Public Property AlertSound As Boolean = True
        Public Property AlertHoldSeconds As Integer = 5
        ''' <summary>Recognizes games and writes a report about each of them.</summary>
        Public Property ReportsAutomatically As Boolean
        ''' <summary>Small message on the screen when a report starts and when it is finished.</summary>
        Public Property ReportPopup As Boolean = True

        ''' <summary>One row below the color wheel.</summary>
        Public Const MostRecentColors As Integer = 7

        Public Shared Function Load() As AppSettings
            Try
                If File.Exists(FilePath) Then
                    Dim settings = JsonSerializer.Deserialize(Of AppSettings)(File.ReadAllText(FilePath))
                    If settings IsNot Nothing Then
                        settings.Repair()
                        Return settings
                    End If
                End If
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is JsonException OrElse TypeOf ex Is UnauthorizedAccessException
                Debug.WriteLine($"Settings not loaded: {ex.Message}")
            End Try
            Return New AppSettings()
        End Function

        ''' <summary>Reads a backup. Nothing if the file holds something else.</summary>
        Public Shared Function ReadBackup(file As String) As AppSettings
            Dim text = IO.File.ReadAllText(file)
            Try
                ' Any other JSON file would be accepted as well and end in standard settings.
                Using document = JsonDocument.Parse(text)
                    Dim value As JsonElement = Nothing
                    If document.RootElement.ValueKind <> JsonValueKind.Object OrElse Not document.RootElement.TryGetProperty(NameOf(ThemeName), value) Then Return Nothing
                End Using
                Dim settings = JsonSerializer.Deserialize(Of AppSettings)(text)
                settings.Repair()
                Return settings
            Catch ex As JsonException
                Return Nothing
            End Try
        End Function

        Public Sub WriteBackup(file As String)
            IO.File.WriteAllText(file, JsonSerializer.Serialize(Me, New JsonSerializerOptions() With {.WriteIndented = True}))
        End Sub

        ''' <summary>Everything on the settings page except the language. Favorites, HUD, warnings and marked rows stay.</summary>
        Public Sub ResetOptions()
            Dim fresh As New AppSettings()
            ThemeName = fresh.ThemeName
            FollowsWindows = fresh.FollowsWindows
            LightTheme = fresh.LightTheme
            DarkTheme = fresh.DarkTheme
            CustomThemeColor = fresh.CustomThemeColor
            AccentColor = fresh.AccentColor
            Effects = fresh.Effects
            CardColors = fresh.CardColors
            Heat = fresh.Heat
            IntervalMilliseconds = fresh.IntervalMilliseconds
            GraphMinutes = fresh.GraphMinutes
            ShowsThreads = fresh.ShowsThreads
            ChecksForUpdates = fresh.ChecksForUpdates
            InstallsUpdates = fresh.InstallsUpdates
            ShowsRecording = fresh.ShowsRecording
            StartPage = fresh.StartPage
            MinimizeToTray = fresh.MinimizeToTray
            CloseToTray = fresh.CloseToTray
            AutostartInTray = fresh.AutostartInTray
            AlwaysOnTop = fresh.AlwaysOnTop
            RemembersWindow = fresh.RemembersWindow
        End Sub

        Public Function GetTheme() As Theme
            Return GetTheme(ThemeName)
        End Function

        Public Function GetTheme(name As String) As Theme
            Return If(name = Theme.Custom, Theme.CreateCustom(CustomThemeColor), Theme.Find(name))
        End Function

        ''' <summary>Selects the theme that belongs to light or dark Windows. Returns whether anything changed.</summary>
        Public Function FollowWindows(isLight As Boolean) As Boolean
            Dim name = If(isLight, LightTheme, DarkTheme)
            If Not FollowsWindows OrElse name = ThemeName Then Return False
            ' An accent color the user has chosen stays.
            Dim hasOwnAccent = AccentColor <> GetTheme().Accent
            ThemeName = name
            If Not hasOwnAccent Then AccentColor = GetTheme().Accent
            Return True
        End Function

        Public Sub Save()
            Try
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath))
                File.WriteAllText(FilePath, JsonSerializer.Serialize(Me))
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Debug.WriteLine($"Settings not saved: {ex.Message}")
            End Try
        End Sub

        ''' <summary>Accepts RRGGBB with or without "#". Returns Nothing for anything else.</summary>
        Public Shared Function NormalizeColor(text As String) As String
            Dim digits = If(text, "").Trim().TrimStart("#"c)
            If digits.Length <> 6 OrElse Not digits.All(AddressOf Uri.IsHexDigit) Then Return Nothing
            Return "#" & digits.ToUpperInvariant()
        End Function

        ' The file can be edited by hand, so nothing in it is taken for granted.
        Private Sub Repair()
            If Not AllowedIntervals.Contains(IntervalMilliseconds) Then IntervalMilliseconds = 1000
            If Language <> "de" AndAlso Language <> "en" Then Language = "en"
            If Not AllowedGraphMinutes.Contains(GraphMinutes) Then GraphMinutes = 2
            If Not AllowedStartPages.Contains(StartPage) Then StartPage = "Dashboard"
            LastPage = If(LastPage, "")
            If ThemeName <> Theme.Custom Then ThemeName = Theme.Find(ThemeName).Name
            If LightTheme <> Theme.Custom Then LightTheme = Theme.Find(LightTheme).Name
            If DarkTheme <> Theme.Custom Then DarkTheme = Theme.Find(DarkTheme).Name
            CustomThemeColor = If(NormalizeColor(CustomThemeColor), DefaultCustomTheme)
            If Not ThemeEffects.All.Contains(Effects) Then Effects = ThemeEffects.Motion
            If CardColors Is Nothing Then CardColors = New CardColorSettings()
            CardColors.Repair()
            If TableColors Is Nothing Then TableColors = New TableColorSettings()
            TableColors.Repair()
            If SensorOrder Is Nothing Then SensorOrder = New GroupOrder()
            SensorOrder.Repair()
            If Heat Is Nothing Then Heat = New HeatSettings()
            Heat.Repair()
            AccentColor = If(NormalizeColor(AccentColor), DefaultAccent)
            RecentColors = If(RecentColors, New List(Of String)()).Select(AddressOf NormalizeColor).Where(Function(color) color IsNot Nothing).Distinct().Take(MostRecentColors).ToList()
            If Favorites Is Nothing Then Favorites = New List(Of String)()
            StressMinutes = Math.Clamp(StressMinutes, 1, MostStressMinutes)
            If Hud Is Nothing Then Hud = New HudSettings()
            Hud.Repair()
            If Alerts Is Nothing Then Alerts = New List(Of AlertRule)()
            Alerts.RemoveAll(Function(rule) rule Is Nothing OrElse String.IsNullOrEmpty(rule.Source))
            AlertHoldSeconds = Math.Clamp(AlertHoldSeconds, 0, 300)
        End Sub
    End Class
End Namespace
