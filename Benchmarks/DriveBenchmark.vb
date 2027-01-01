Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Threading
Imports Microsoft.Win32.SafeHandles
Imports PCPeek.Models

Namespace Benchmarks
    ''' <summary>
    ''' Reads and writes a temporary file, past the cache of Windows. Large blocks show copying of big files,
    ''' small blocks at random places show starting programs and Windows itself.
    ''' </summary>
    Public Module DriveBenchmark
        Private Const Gigabyte As Long = 1L << 30
        ' FILE_FLAG_NO_BUFFERING: without it, the result would mostly show the speed of the memory.
        Private Const NoBuffering As FileOptions = CType(&H20000000, FileOptions)
        Private Const FileName As String = "PCPeek-Benchmark.tmp"
        Private Const LargeBlock As Integer = 1 << 20
        Private Const SmallBlock As Integer = 4096
        Private Const Alignment As Integer = 4096
        Private Const SmallestFile As Long = 64L << 20

        Private ReadOnly PrepareTime As TimeSpan = TimeSpan.FromSeconds(15)
        ' Lets the drive finish its own work, so one test does not slow down the next.
        Private ReadOnly Pause As TimeSpan = TimeSpan.FromSeconds(1)

        Private Const FileSize As Long = Gigabyte
        Private Const TestSeconds As Double = 5
        Private Const Passes As Integer = 3
        ' Per pass. These limits protect SSDs: about 9 GB in total, together with creating the file.
        Private Const LargeWrites As Long = 2 * Gigabyte
        Private Const SmallWrites As Long = Gigabyte \ 2
        ''' <summary>Twice the test file, so the drive never gets completely full.</summary>
        Public Const NeededSpace As Long = 2 * FileSize

        ''' <param name="folder">Folder on the drive to test, usually its root.</param>
        ''' <param name="timeScale">Shortens everything for tests.</param>
        Public Async Function RunAsync(folder As String, progress As IProgress(Of BenchmarkProgress), token As CancellationToken,
                                       Optional timeScale As Double = 1) As Task(Of List(Of BenchmarkValue))
            Dim filePath = Path.Combine(folder, FileName)
            ' DeleteOnClose: Windows removes the file even if the app crashes.
            Dim options = FileOptions.Asynchronous Or FileOptions.WriteThrough Or FileOptions.DeleteOnClose Or NoBuffering
            Try
                Using file = System.IO.File.OpenHandle(filePath, FileMode.Create, FileAccess.ReadWrite, FileShare.None, options)
                    ' The file has to exist completely first. Slow drives get a smaller file.
                    progress.Report(New BenchmarkProgress("Bench.Step.DrivePrepare", 0))
                    Dim prepared = Await TransferAsync(file, True, LargeBlock, 4, FileSize, FileSize, False, 0, PrepareTime, token)
                    Dim actualSize = (prepared.Bytes \ LargeBlock) * LargeBlock
                    If actualSize < SmallestFile Then Throw New IOException("The drive is too slow for this test.")

                    Dim tests = {
                        (Key:="drive.seqread", IsWrite:=False, Block:=LargeBlock, Queue:=8, Limit:=Long.MaxValue, IsRandom:=False),
                        (Key:="drive.seqwrite", IsWrite:=True, Block:=LargeBlock, Queue:=8, Limit:=LargeWrites, IsRandom:=False),
                        (Key:="drive.rndread", IsWrite:=False, Block:=SmallBlock, Queue:=1, Limit:=Long.MaxValue, IsRandom:=True),
                        (Key:="drive.rndwrite", IsWrite:=True, Block:=SmallBlock, Queue:=1, Limit:=SmallWrites, IsRandom:=True),
                        (Key:="drive.rndread32", IsWrite:=False, Block:=SmallBlock, Queue:=32, Limit:=Long.MaxValue, IsRandom:=True)
                    }
                    Dim speeds = tests.ToDictionary(Function(test) test.Key, Function(test) New List(Of Double)())
                    Dim delays As New List(Of Double)()
                    Dim steps = Passes * tests.Length + 1
                    ' All tests in turn instead of one test several times: a short disturbance then only hits one pass of each.
                    For pass = 0 To Passes - 1
                        For index = 0 To tests.Length - 1
                            Dim test = tests(index)
                            progress.Report(New BenchmarkProgress("Bench.Step." & test.Key, (pass * tests.Length + index + 1) / steps, pass + 1, Passes))
                            Await Task.Delay(Pause, token).ConfigureAwait(False)
                            Dim transfer = Await TransferAsync(file, test.IsWrite, test.Block, test.Queue, actualSize, test.Limit, test.IsRandom, pass,
                                                               TimeSpan.FromSeconds(TestSeconds * timeScale), token)
                            speeds(test.Key).Add(transfer.Bytes / transfer.Seconds / 1000000)
                            If test.Key = "drive.rndread" Then delays.Add(transfer.SlowDelay)
                        Next
                    Next
                    Dim result = tests.Select(Function(test) PassSummary.Create(test.Key, speeds(test.Key))).ToList()
                    result.Add(PassSummary.Create("drive.delay", delays))
                    Return result
                End Using
            Finally
                Delete(filePath)
            End Try
        End Function

        ''' <summary>
        ''' Several transfers at the same time, each with its own block of memory.
        ''' SlowDelay: 99 of 100 transfers were faster than this, in microseconds. Only measured with a queue of one.
        ''' </summary>
        Private Async Function TransferAsync(file As SafeFileHandle, isWrite As Boolean, blockSize As Integer, queue As Integer, size As Long, limit As Long,
                                             isRandom As Boolean, pass As Integer, duration As TimeSpan,
                                             token As CancellationToken) As Task(Of (Bytes As Long, Seconds As Double, SlowDelay As Double))
            Dim blocks = size \ blockSize
            Dim mostBlocks = If(limit = Long.MaxValue, Long.MaxValue, limit \ blockSize)
            Dim started As Long = 0
            Dim finished As Long = 0
            Dim delays As New List(Of Long)()
            Dim watch = Stopwatch.StartNew()

            Dim workers = Enumerable.Range(0, queue).Select(
                Function(worker) Task.Run(
                    Async Function()
                        Dim memory = CreateBlock(blockSize, worker)
                        ' Other places in every pass, otherwise the drive could answer from its own cache.
                        Dim random As New Random(worker * 7919 + pass * 104729 + 17)
                        While watch.Elapsed < duration AndAlso Not token.IsCancellationRequested
                            Dim number = Interlocked.Increment(started) - 1
                            If number >= mostBlocks Then Exit While
                            Dim offset = If(isRandom, random.NextInt64(blocks), number Mod blocks) * blockSize
                            Dim before = Stopwatch.GetTimestamp()
                            If isWrite Then
                                Await RandomAccess.WriteAsync(file, memory, offset).ConfigureAwait(False)
                            Else
                                If Await RandomAccess.ReadAsync(file, memory, offset).ConfigureAwait(False) = 0 Then Throw New EndOfStreamException()
                            End If
                            If queue = 1 Then delays.Add(Stopwatch.GetTimestamp() - before)
                            Interlocked.Increment(finished)
                        End While
                    End Function)).ToArray()
            Await Task.WhenAll(workers).ConfigureAwait(False)
            Dim seconds = watch.Elapsed.TotalSeconds
            token.ThrowIfCancellationRequested()

            Dim slowDelay = 0.0
            If delays.Count > 0 Then
                delays.Sort()
                slowDelay = delays(CInt(Math.Floor((delays.Count - 1) * 0.99))) * 1000000.0 / Stopwatch.Frequency
            End If
            Return (finished * blockSize, seconds, slowDelay)
        End Function

        ' Direct access requires memory that starts at a multiple of the sector size. Random content, because some SSDs compress.
        Private Function CreateBlock(size As Integer, seed As Integer) As Memory(Of Byte)
            Dim data = GC.AllocateUninitializedArray(Of Byte)(size + Alignment, pinned:=True)
            Call New Random(seed + 1).NextBytes(data)
            Dim address = Marshal.UnsafeAddrOfPinnedArrayElement(data, 0).ToInt64()
            Dim start = CInt((Alignment - address Mod Alignment) Mod Alignment)
            Return data.AsMemory(start, size)
        End Function

        Private Sub Delete(filePath As String)
            Try
                File.Delete(filePath)
            Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
                Debug.WriteLine($"Test file not deleted: {ex.Message}")
            End Try
        End Sub
    End Module
End Namespace
