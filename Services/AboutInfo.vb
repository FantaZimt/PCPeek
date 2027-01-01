Imports System.IO
Imports System.Reflection
Imports Microsoft.Win32

Namespace Services
    ''' <summary>Software made by others that this app needs or can use.</summary>
    Public NotInheritable Class UsedSoftware
        Public Sub New(key As String, name As String, license As String, link As String, Optional file As String = "")
            Me.Key = key
            Me.Name = name
            Me.License = license
            Me.Link = link
            Me.File = file
        End Sub

        ''' <summary>The purpose is the text "Uses." plus this key.</summary>
        Public ReadOnly Property Key As String
        Public ReadOnly Property Name As String
        Public ReadOnly Property License As String
        Public ReadOnly Property Link As String
        ''' <summary>File the version is read from. Empty for programs that are installed separately.</summary>
        Public ReadOnly Property File As String
    End Class

    ''' <summary>Facts for the info page: version of the app, of Windows and of the software in use.</summary>
    Public Module AboutInfo
        ' Keep in step with the packages in PCPeek.vbproj.
        Public ReadOnly Software As IReadOnlyList(Of UsedSoftware) = {
            New UsedSoftware("Sensors", "LibreHardwareMonitor", "MPL-2.0", "https://github.com/LibreHardwareMonitor/LibreHardwareMonitor", "LibreHardwareMonitorLib.dll"),
            New UsedSoftware("PawnIO", "PawnIO", "GPL-2.0", "https://pawnio.eu"),
            New UsedSoftware("PresentMon", "PresentMon", "MIT", "https://github.com/GameTechDev/PresentMon"),
            New UsedSoftware("Drives", "DiskInfoToolkit", "MPL-2.0", "https://github.com/Blacktempel/DiskInfoToolkit", "DiskInfoToolkit.dll"),
            New UsedSoftware("Modules", "RAMSPDToolkit", "MPL-2.0", "https://github.com/Blacktempel/RAMSPDToolkit", "RAMSPDToolkit-NDD.dll"),
            New UsedSoftware("Helper", "BlackSharp.Core", "MPL-2.0", "https://github.com/Blacktempel/BlackSharp", "BlackSharp.Core.dll"),
            New UsedSoftware("Usb", "HidSharp", "Apache-2.0", "https://software.seekye.com/hidsharp", "HidSharp.dll"),
            New UsedSoftware("DotNet", ".NET / WPF", "MIT", "https://dotnet.microsoft.com")
        }

        ''' <summary>Set by Version in PCPeek.vbproj.</summary>
        Public ReadOnly Property AppVersion As String
            Get
                Return Assembly.GetExecutingAssembly().GetName().Version.ToString(3)
            End Get
        End Property

        ''' <summary>When this app was built, or Nothing if that cannot be found out.</summary>
        Public Function GetBuildTime() As Date?
            Dim file = Assembly.GetExecutingAssembly().Location
            If file = "" OrElse Not IO.File.Exists(file) Then Return Nothing
            Return IO.File.GetLastWriteTime(file)
        End Function

        ''' <summary>For example "Windows 11 25H2 (Build 26200.1234)".</summary>
        Public Function GetWindowsName() As String
            Dim build = Environment.OSVersion.Version.Build
            ' Windows 11 still calls itself version 10; only the build number tells them apart.
            Dim name = If(build >= 22000, "Windows 11", "Windows 10")
            Using key = Registry.LocalMachine.OpenSubKey("SOFTWARE\Microsoft\Windows NT\CurrentVersion")
                Dim release = TryCast(key?.GetValue("DisplayVersion"), String)
                Dim update = key?.GetValue("UBR")
                Return $"{name}{If(release = "", "", " " & release)} (Build {build}{If(update Is Nothing, "", "." & update.ToString())})"
            End Using
        End Function

        ''' <summary>Version of a library that comes with the app, or "" if it is not there.</summary>
        Public Function GetLibraryVersion(fileName As String) As String
            Dim name = Path.GetFileNameWithoutExtension(fileName)
            Dim loaded = AppDomain.CurrentDomain.GetAssemblies().FirstOrDefault(Function(library) library.GetName().Name = name)
            Dim file = If(loaded IsNot Nothing AndAlso loaded.Location <> "", loaded.Location, Path.Combine(AppContext.BaseDirectory, fileName))
            Return GetFileVersion(file)
        End Function

        Public Function GetFileVersion(file As String) As String
            If file = "" OrElse Not IO.File.Exists(file) Then Return ""
            ' Some append the exact state of their source code after a "+".
            Return If(FileVersionInfo.GetVersionInfo(file).ProductVersion, "").Split("+"c)(0).Trim()
        End Function
    End Module
End Namespace
