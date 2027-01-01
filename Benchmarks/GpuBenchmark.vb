Imports System.Threading
Imports PCPeek.Models

Namespace Benchmarks
    ''' <summary>Measures raw computing power and memory throughput, then flies through a 3D city and counts frames.</summary>
    Public Module GpuBenchmark
        Private Const ComputeItems As ULong = 1UL << 20
        ' 16 numbers at once, 16 lines, each with one multiplication and one addition.
        Private Const OperationsPerRound As Double = 16 * 16 * 2
        ' Windows resets the graphics driver if one step takes longer than about two seconds. This stays far below.
        Private Const TargetSeconds As Double = 0.08
        Private Const MostRounds As Integer = 200000

        Private Const Source As String = "
__kernel void compute(__global float *output, int rounds)
{
    float16 x = (float16)(get_global_id(0) * 1.0e-6f) + (float16)(0.0f,0.1f,0.2f,0.3f,0.4f,0.5f,0.6f,0.7f,0.8f,0.9f,1.0f,1.1f,1.2f,1.3f,1.4f,1.5f);
    float16 y = (float16)(0.4999f);
    float16 z = (float16)(0.2501f);
    for (int i = 0; i < rounds; i++) {
        x = mad(x, y, z); x = mad(x, y, z); x = mad(x, y, z); x = mad(x, y, z);
        x = mad(x, y, z); x = mad(x, y, z); x = mad(x, y, z); x = mad(x, y, z);
        x = mad(x, y, z); x = mad(x, y, z); x = mad(x, y, z); x = mad(x, y, z);
        x = mad(x, y, z); x = mad(x, y, z); x = mad(x, y, z); x = mad(x, y, z);
    }
    float8 a = x.lo + x.hi; float4 b = a.lo + a.hi; float2 c = b.lo + b.hi;
    output[get_global_id(0)] = c.x + c.y;
}
__kernel void fill(__global float16 *target)
{
    target[get_global_id(0)] = (float16)(get_global_id(0));
}
__kernel void move(__global const float16 *source, __global float16 *target)
{
    size_t i = get_global_id(0);
    target[i] = source[i] + 1.0f;
}"

        Public Function GetDevices() As List(Of GpuDevice)
            Return OpenCl.GetDevices(OpenCl.DeviceTypeGpu)
        End Function

        ' Time for the graphics card to reach its full clock.
        Private Const SceneWarmUp As Double = 2
        Private Const PreviewSeconds As Double = 1 / 60

        ' One long flight without repetition. It comes last, so there is something to see until the end.
        Private Const SceneSeconds As Double = 90
        Private Const PowerSeconds As Double = 1.5
        Private Const PowerPasses As Integer = 3


        ''' <param name="isOnlyGpu">With several, Windows decides which one draws. If it is another one, the 3D scene is left out.</param>
        ''' <param name="timeScale">Shortens everything for tests.</param>
        Public Function Run(device As GpuDevice, isOnlyGpu As Boolean, preview As BenchmarkPreview,
                            progress As IProgress(Of BenchmarkProgress), token As CancellationToken, Optional timeScale As Double = 1) As List(Of BenchmarkValue)
            progress.Report(New BenchmarkProgress("Bench.Step.WarmUp", 0))
            Using scene As New CityScene()
                Dim isDrawn = IsDrawnBy(scene, device, isOnlyGpu)
                If isDrawn Then scene.CopyTo(preview)
                Dim powerTime = 2 * PowerSeconds * PowerPasses
                Dim powerShare = If(isDrawn, powerTime / (powerTime + SceneWarmUp + SceneSeconds), 1)
                Dim power = MeasurePower(device, PowerSeconds * timeScale, PowerPasses,
                    Sub(stepKey, share, pass) progress.Report(New BenchmarkProgress(stepKey, share * powerShare, pass, PowerPasses)), token)
                If Not isDrawn Then Return power
                Dim values = MeasureScene(scene, SceneSeconds * timeScale, preview,
                    Sub(share) progress.Report(New BenchmarkProgress("Bench.Step.GpuScene", powerShare + share * (1 - powerShare))), token)
                values.AddRange(power)
                Return values
            End Using
        End Function

        ''' <summary>Flies through the city without a break until the time is up or the token is cancelled.</summary>
        Public Function RunStress(device As GpuDevice, isOnlyGpu As Boolean, monitor As StressMonitor, preview As BenchmarkPreview,
                                  progress As IProgress(Of BenchmarkProgress), token As CancellationToken) As List(Of BenchmarkValue)
            Using scene As New CityScene()
                If Not IsDrawnBy(scene, device, isOnlyGpu) Then Throw New GraphicsException(scene.Renderer)
                Dim watch = Stopwatch.StartNew()
                Dim lastReport = 0.0
                Dim lastPreview = 0.0
                Dim frames = 0
                Do Until monitor.IsOver OrElse token.IsCancellationRequested
                    scene.DrawFrame(watch.Elapsed.TotalSeconds Mod CityScene.LongestFlight)
                    frames += 1
                    Dim now = watch.Elapsed.TotalSeconds
                    If now - lastPreview >= PreviewSeconds Then
                        lastPreview = now
                        scene.CopyTo(preview)
                    End If
                    If now - lastReport >= 1 Then
                        ' An overloaded or unstable graphics card loses its driver. This is where it shows.
                        OpenGl.CheckErrors("stress")
                        monitor.Add(frames / (now - lastReport))
                        frames = 0
                        lastReport = now
                        preview.LiveValue = monitor.GetLiveValue()
                        progress.Report(New BenchmarkProgress("Bench.Step.Stress", Math.Min(1, monitor.Elapsed / monitor.Duration)))
                    End If
                Loop
            End Using
            Return monitor.Finish()
        End Function

        Private Function IsDrawnBy(scene As CityScene, device As GpuDevice, isOnlyGpu As Boolean) As Boolean
            Return isOnlyGpu OrElse scene.Renderer.Contains(device.Name, StringComparison.OrdinalIgnoreCase)
        End Function

        ' The position only depends on the time, so every run shows the same places, no matter how fast the graphics card is.
        Private Function MeasureScene(scene As CityScene, seconds As Double, preview As BenchmarkPreview,
                                      report As Action(Of Double), token As CancellationToken) As List(Of BenchmarkValue)
            Dim times As New List(Of Double)()
            Dim recent As New Queue(Of Double)()
            Dim recentSum = 0.0
            Dim lastPreview = 0.0
            Dim watch = Stopwatch.StartNew()
            While watch.Elapsed.TotalSeconds < SceneWarmUp + seconds
                token.ThrowIfCancellationRequested()
                Dim start = watch.Elapsed.TotalSeconds
                scene.DrawFrame(start)
                Dim now = watch.Elapsed.TotalSeconds
                Dim time = now - start
                If start >= SceneWarmUp Then times.Add(time)
                recent.Enqueue(time)
                recentSum += time
                While recentSum > 0.5 AndAlso recent.Count > 1
                    recentSum -= recent.Dequeue()
                End While
                ' Showing the picture is not part of the measured time.
                If now - lastPreview < PreviewSeconds Then Continue While
                lastPreview = now
                preview.LiveValue = recent.Count / recentSum
                scene.CopyTo(preview)
                report(Math.Min(1, now / (SceneWarmUp + seconds)))
            End While
            ' The slowest hundredth of all frames: these are the ones that are felt as stutter.
            Dim worst = times.OrderByDescending(Function(time) time).Take(Math.Max(1, times.Count \ 100)).ToList()
            Return New List(Of BenchmarkValue) From {
                New BenchmarkValue() With {.Key = "gpu.fps", .Value = times.Count / times.Sum()},
                New BenchmarkValue() With {.Key = "gpu.low", .Value = worst.Count / worst.Sum()}
            }
        End Function
        Private Function MeasurePower(device As GpuDevice, seconds As Double, passes As Integer,
                                      report As Action(Of String, Double, Integer), token As CancellationToken) As List(Of BenchmarkValue)
            Using session As New OpenCl.Session(device.Id, Source)
                Dim output = session.CreateBuffer(ComputeItems * 4UL)
                ' Large enough that the cache of the GPU does not help.
                Dim bytes = Math.Min(512UL << 20, Math.Min(device.LargestBuffer, device.MemoryBytes \ 8UL))
                Dim items = Math.Max(1UL, bytes \ 64UL)
                Dim first = session.CreateBuffer(items * 64UL)
                Dim second = session.CreateBuffer(items * 64UL)
                session.Run("fill", items, first)

                Dim rounds = 1
                Dim measureCompute =
                    Function() As Double
                        Dim time = session.Run("compute", ComputeItems, output, rounds)
                        Dim speed = ComputeItems * CDbl(rounds) * OperationsPerRound / time
                        ' Adjusts the length of one step to the speed of the GPU.
                        rounds = CInt(Math.Clamp(rounds * Math.Clamp(TargetSeconds / time, 0.25, 4), 1, MostRounds))
                        Return speed
                    End Function
                Dim measureMemory = Function() As Double
                                        Return items * 128.0 / session.Run("move", items, first, second)
                                    End Function

                Dim compute As New List(Of Double)()
                Dim bandwidth As New List(Of Double)()
                Dim part = 0.5 / passes
                For pass = 1 To passes
                    Dim number = pass
                    Dim start = (pass - 1) * 2 * part
                    compute.Add(MeasureSettled(measureCompute, seconds, Sub(share) report("Bench.Step.GpuCompute", start + part * share, number), token) / 1.0E+12)
                    bandwidth.Add(MeasureSettled(measureMemory, seconds, Sub(share) report("Bench.Step.GpuMemory", start + part + part * share, number), token) / 1.0E+9)
                Next
                Return New List(Of BenchmarkValue) From {PassSummary.Create("gpu.compute", compute), PassSummary.Create("gpu.bandwidth", bandwidth)}
            End Using
        End Function

        ' Only the second half counts: the GPU needs a moment to reach its full clock. Of that, the value that 9 of 10 steps do not
        ' reach: a game or video in the background slows down many steps, but never makes one faster.
        Private Function MeasureSettled(measure As Func(Of Double), seconds As Double, report As Action(Of Double), token As CancellationToken) As Double
            Dim speeds As New List(Of Double)()
            Dim watch = Stopwatch.StartNew()
            Do
                token.ThrowIfCancellationRequested()
                speeds.Add(measure())
                report(Math.Min(1, watch.Elapsed.TotalSeconds / seconds))
            Loop While watch.Elapsed.TotalSeconds < seconds OrElse speeds.Count < 6
            Dim settled = speeds.Skip(speeds.Count \ 2).OrderBy(Function(speed) speed).ToList()
            Return settled(CInt(Math.Floor((settled.Count - 1) * 0.9)))
        End Function
    End Module
End Namespace
