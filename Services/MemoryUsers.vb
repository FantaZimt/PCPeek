Imports System.ComponentModel
Imports PCPeek.Models

Namespace Services
    Public NotInheritable Class MemoryUser
        Public Property Name As String = ""
        Public Property Processes As Integer
        Public Property Bytes As Long
    End Class

    ''' <summary>Which programs use the most memory.</summary>
    Public Module MemoryUsers
        ''' <summary>Programs with several processes, such as browsers, count as one.</summary>
        Public Function Read(count As Integer) As List(Of MemoryUser)
            Dim totals As New Dictionary(Of String, (Bytes As Long, Processes As Integer))()
            For Each entry In Process.GetProcesses()
                Using entry
                    Try
                        Dim before As (Bytes As Long, Processes As Integer) = Nothing
                        totals.TryGetValue(entry.ProcessName, before)
                        totals(entry.ProcessName) = (before.Bytes + entry.WorkingSet64, before.Processes + 1)
                    Catch ex As Exception When TypeOf ex Is InvalidOperationException OrElse TypeOf ex Is Win32Exception
                        ' Ended in the meantime.
                    End Try
                End Using
            Next
            Return totals.OrderByDescending(Function(entry) entry.Value.Bytes).Take(count).
                Select(Function(entry) New MemoryUser() With {.Name = entry.Key, .Processes = entry.Value.Processes, .Bytes = entry.Value.Bytes}).ToList()
        End Function

        Public Function CreateRows(programs As IEnumerable(Of MemoryUser)) As List(Of DetailRow)
            Return programs.Select(Function(program) New DetailRow() With {
                .Key = program.Name,
                .Title = If(program.Processes > 1, $"{program.Name} ({program.Processes})", program.Name),
                .Text = DriveReader.FormatBytes(program.Bytes)}).ToList()
        End Function
    End Module
End Namespace
