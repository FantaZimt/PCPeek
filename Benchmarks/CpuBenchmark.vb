Imports System.Threading
Imports PCPeek.Models

Namespace Benchmarks
    ''' <summary>
    ''' Calculates a 3D picture with ray tracing, first on one thread, then on all.
    ''' The points are only comparable within this app.
    ''' </summary>
    Public Module CpuBenchmark
        ' Only scales the result to handy numbers.
        Private Const PointsPerWork As Double = 0.0000055
        Private Const WarmUpSeconds As Double = 3
        Private Const SingleSeconds As Double = 10
        Private Const MultiSeconds As Double = 15
        Private Const Passes As Integer = 3

        Private ReadOnly Scene As New Lazy(Of RayScene)(Function() New RayScene())

        ''' <param name="timeScale">Shortens everything for tests.</param>
        Public Function Run(preview As BenchmarkPreview, progress As IProgress(Of BenchmarkProgress), token As CancellationToken,
                            Optional timeScale As Double = 1) As List(Of BenchmarkValue)
            Const Total As Double = WarmUpSeconds + Passes * (SingleSeconds + MultiSeconds)
            Dim done = 0.0
            Dim runPass =
                Function(stepKey As String, threadCount As Integer, seconds As Double, priority As ThreadPriority, pass As Integer) As Double
                    Dim before = done
                    Dim score = Measure(threadCount, TimeSpan.FromSeconds(seconds * timeScale), priority, preview,
                        Sub(share) progress.Report(New BenchmarkProgress(stepKey, (before + seconds * share) / Total, pass, Passes)), token)
                    done += seconds
                    Return score
                End Function

            progress.Report(New BenchmarkProgress("Bench.Step.WarmUp", 0))
            Measure(1, TimeSpan.FromSeconds(WarmUpSeconds * timeScale), ThreadPriority.Normal, preview, Sub(share) Return, token)
            done = WarmUpSeconds

            Dim singleScores As New List(Of Double)()
            For pass = 1 To Passes
                singleScores.Add(runPass("Bench.Step.CpuSingle", 1, SingleSeconds, ThreadPriority.AboveNormal, pass))
            Next
            ' Slightly lower priority, so the window and the sensors stay responsive.
            ' No breaks in between: the processor should get as warm as it does in long work.
            Dim multiScores As New List(Of Double)()
            For pass = 1 To Passes
                multiScores.Add(runPass("Bench.Step.CpuMulti", Environment.ProcessorCount, MultiSeconds, ThreadPriority.BelowNormal, pass))
            Next

            Dim singleValue = PassSummary.Create("cpu.rendersingle", singleScores)
            Dim multiValue = PassSummary.Create("cpu.rendermulti", multiScores)
            Return New List(Of BenchmarkValue) From {
                multiValue, singleValue,
                New BenchmarkValue() With {.Key = "cpu.factor", .Value = multiValue.Value / singleValue.Value}
            }
        End Function

        ''' <summary>Keeps all threads busy until the time is up or the token is cancelled, and checks their results.</summary>
        Public Function RunStress(monitor As StressMonitor, preview As BenchmarkPreview, progress As IProgress(Of BenchmarkProgress), token As CancellationToken) As List(Of BenchmarkValue)
            Dim picture As New RayPicture(preview, isStressTest:=True)
            Dim lastTime = 0.0
            Dim lastPoints = 0.0
            Work(Environment.ProcessorCount, ThreadPriority.BelowNormal, picture, Function() monitor.IsOver OrElse token.IsCancellationRequested,
                Sub(points, seconds)
                    If seconds - lastTime < 1 Then Return
                    monitor.Add((points - lastPoints) / (seconds - lastTime), picture.Errors)
                    lastPoints = points
                    lastTime = seconds
                    preview.LiveValue = monitor.GetLiveValue()
                    progress.Report(New BenchmarkProgress("Bench.Step.Stress", Math.Min(1, monitor.Elapsed / monitor.Duration)))
                End Sub)
            Return monitor.Finish()
        End Function

        Private Function Measure(threadCount As Integer, duration As TimeSpan, priority As ThreadPriority, preview As BenchmarkPreview,
                                 report As Action(Of Double), token As CancellationToken) As Double
            preview.LiveValue = 0
            Dim watch = Stopwatch.StartNew()
            Dim score = Work(threadCount, priority, New RayPicture(preview, isStressTest:=False), Function() watch.Elapsed >= duration OrElse token.IsCancellationRequested,
                Sub(points, seconds)
                    preview.LiveValue = points / seconds
                    report(Math.Min(1, watch.Elapsed / duration))
                End Sub)
            token.ThrowIfCancellationRequested()
            Return score
        End Function

        ''' <param name="report">Called ten times per second with all points so far and the seconds they took.</param>
        ''' <returns>Points per second.</returns>
        Private Function Work(threadCount As Integer, priority As ThreadPriority, picture As RayPicture, isOver As Func(Of Boolean), report As Action(Of Double, Double)) As Double
            Dim tracers = Enumerable.Range(0, threadCount).Select(Function(index) New RayTracer(Scene.Value)).ToList()
            Dim threads = tracers.Select(
                Function(tracer) New Thread(
                    Sub()
                        Do Until isOver()
                            picture.RenderNext(tracer)
                        Loop
                    End Sub) With {.IsBackground = True, .Priority = priority}).ToList()
            Dim getPoints = Function() tracers.Sum(Function(tracer) tracer.Work) * PointsPerWork
            Dim watch = Stopwatch.StartNew()
            For Each worker In threads
                worker.Start()
            Next
            Do Until isOver()
                Thread.Sleep(100)
                report(getPoints(), watch.Elapsed.TotalSeconds)
            Loop
            For Each worker In threads
                worker.Join()
            Next
            Return getPoints() / watch.Elapsed.TotalSeconds
        End Function
    End Module
End Namespace
