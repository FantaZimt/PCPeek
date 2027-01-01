Imports System.IO
Imports PCPeek.Models

Namespace Services
    ''' <summary>A drive letter with everything needed to recognize it.</summary>
    Public NotInheritable Class DriveEntry
        ''' <summary>For example "C:\".</summary>
        Public Property Root As String = ""
        ''' <summary>Name given in Windows Explorer; may be empty.</summary>
        Public Property Label As String = ""
        ''' <summary>Model of the disk behind it; empty if unknown.</summary>
        Public Property Model As String = ""
        ''' <summary>Id of that disk among the sensors, for example "/nvme/0"; empty if unknown.</summary>
        Public Property DiskId As String = ""
        Public Property FreeBytes As Long
        Public Property TotalBytes As Long
        ''' <summary>False for cloud drives such as Google Drive, which only look like a disk.</summary>
        Public Property IsLocalDisk As Boolean

        Public ReadOnly Property Title As String
            Get
                Return $"{Root.TrimEnd("\"c)}  {Label}".Trim()
            End Get
        End Property

        ''' <summary>Name in the benchmark history.</summary>
        Public ReadOnly Property DeviceName As String
            Get
                Return If(Model = "", Title, $"{Title} ({Model})")
            End Get
        End Property
    End Class

    Public Module DriveList
        ''' <param name="reports">SMART reports, used to find the model of each disk.</param>
        Public Function Read(reports As IReadOnlyList(Of DriveReport)) As List(Of DriveEntry)
            Dim entries As New List(Of DriveEntry)()
            For Each drive In DriveInfo.GetDrives()
                Try
                    If Not drive.IsReady OrElse (drive.DriveType <> DriveType.Fixed AndAlso drive.DriveType <> DriveType.Removable) Then Continue For
                    Dim letter = drive.Name.TrimEnd("\"c)
                    Dim diskNumber = NativeMethods.GetDiskNumber(letter)
                    Dim report = FindReport(reports, diskNumber)
                    entries.Add(New DriveEntry() With {
                        .Root = drive.Name, .Label = drive.VolumeLabel,
                        .FreeBytes = drive.AvailableFreeSpace, .TotalBytes = drive.TotalSize,
                        .Model = If(report?.Name, ""), .DiskId = If(report?.Id, ""),
                        .IsLocalDisk = diskNumber.HasValue OrElse NativeMethods.IsOnDisk(letter)
                    })
                Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                    ' Card reader without a card, or a drive that was just removed.
                End Try
            Next
            Return entries
        End Function

        ''' <summary>The id of a report ends with the disk number of Windows, for example "/nvme/0".</summary>
        Public Function FindReport(reports As IReadOnlyList(Of DriveReport), diskNumber As Integer?) As DriveReport
            If Not diskNumber.HasValue Then Return Nothing
            Return reports.FirstOrDefault(Function(report) report.Id.EndsWith("/" & diskNumber.Value.ToString(), StringComparison.Ordinal))
        End Function
    End Module
End Namespace
