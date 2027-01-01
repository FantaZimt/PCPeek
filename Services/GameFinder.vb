Imports System.IO
Imports Microsoft.Win32

Namespace Services
    ''' <summary>Decides whether a program is a game and what the game is called. Only looks at the path; the game itself is not touched.</summary>
    Public Module GameFinder
        ''' <summary>A program that fills the monitor and keeps the graphics card this busy is taken for a game.</summary>
        Private Const BusyGraphics As Single = 30

        ' Where the shops put their games. The next folder usually has the name of the game.
        Private ReadOnly Libraries As String() = {
            "\steamapps\common\", "\Epic Games\", "\GOG Galaxy\Games\", "\GOG Games\", "\Ubisoft Game Launcher\games\",
            "\EA Games\", "\Origin Games\", "\Riot Games\", "\XboxGames\", "\Rockstar Games\"}

        Private ReadOnly NoGameFolders As String() = {
            "\Epic Games\Launcher\", "\Riot Games\Riot Client\", "\Rockstar Games\Launcher\", "\Steamworks Shared\", "\wallpaper_engine\", "\SteamVR\"}

        Private ReadOnly NoGameParts As String() = {"launcher", "setup", "install", "crash", "redist", "updater"}

        Private ReadOnly NoGames As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase) From {
            "explorer", "dwm", "SearchHost", "StartMenuExperienceHost", "ShellExperienceHost", "ApplicationFrameHost", "LockApp", "Taskmgr", "mstsc",
            "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "vlc", "mpv", "mpc-hc64", "mpc-be64", "PotPlayerMini64", "Video.UI", "Spotify", "Netflix",
            "steam", "steamwebhelper", "EpicGamesLauncher", "Battle.net", "GalaxyClient", "EADesktop", "upc", "RiotClientUx",
            "Discord", "obs64", "devenv", "Code", "blender", "Photoshop", "Resolve", "POWERPNT", "ms-teams", "Zoom", "claude"}

        ''' <param name="knownGames">Paths from ReadKnownGames.</param>
        Public Function IsGame(path As String, isFullscreen As Boolean, graphicsLoad As Single?, knownGames As ISet(Of String)) As Boolean
            If Not IsProgram(path) Then Return False
            Dim name = IO.Path.GetFileNameWithoutExtension(path)
            If NoGames.Contains(name) OrElse Contains(path, NoGameFolders) OrElse Contains(name, NoGameParts) Then Return False
            If knownGames.Contains(path) OrElse Contains(path, Libraries) Then Return True
            Return isFullscreen AndAlso graphicsLoad.HasValue AndAlso graphicsLoad.Value >= BusyGraphics
        End Function

        ''' <summary>False for Windows itself, which is in front for a moment when somebody switches programs.</summary>
        Public Function IsProgram(path As String) As Boolean
            Return path <> "" AndAlso Not path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows) & "\", StringComparison.OrdinalIgnoreCase)
        End Function

        ''' <summary>For example "Path of Exile 2".</summary>
        Public Function GetName(path As String) As String
            For Each library In Libraries
                Dim start = path.IndexOf(library, StringComparison.OrdinalIgnoreCase)
                If start < 0 Then Continue For
                Dim rest = path.Substring(start + library.Length)
                Dim last = rest.IndexOf("\"c)
                If last > 0 Then Return rest.Substring(0, last)
            Next
            Try
                Dim product = FileVersionInfo.GetVersionInfo(path).ProductName?.Trim()
                If Not String.IsNullOrEmpty(product) Then Return product
            Catch ex As IOException
                Debug.WriteLine($"No product name: {ex.Message}")
            End Try
            Return IO.Path.GetFileNameWithoutExtension(path)
        End Function

        ''' <summary>The games Windows itself has recognized for its game bar.</summary>
        Public Function ReadKnownGames() As HashSet(Of String)
            Dim games As New HashSet(Of String)(StringComparer.OrdinalIgnoreCase)
            Try
                Using root = Registry.CurrentUser.OpenSubKey("System\GameConfigStore\Children")
                    If root Is Nothing Then Return games
                    For Each name In root.GetSubKeyNames()
                        Using entry = root.OpenSubKey(name)
                            Dim path = TryCast(entry?.GetValue("MatchedExeFullPath"), String)
                            If Not String.IsNullOrEmpty(path) Then games.Add(path)
                        End Using
                    Next
                End Using
            Catch ex As Exception When TypeOf ex Is Security.SecurityException OrElse TypeOf ex Is UnauthorizedAccessException OrElse TypeOf ex Is IOException
                Debug.WriteLine($"Games of Windows not read: {ex.Message}")
            End Try
            Return games
        End Function

        Private Function Contains(text As String, parts As String()) As Boolean
            Return parts.Any(Function(part) text.Contains(part, StringComparison.OrdinalIgnoreCase))
        End Function
    End Module
End Namespace
