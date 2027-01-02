Imports System.IO
Imports System.Runtime.InteropServices
Imports System.Threading
Imports System.Windows.Media.Imaging
Imports PCPeek.Benchmarks
Imports PCPeek.Models
Imports PCPeek.Services

' Benchmarks for CPU, GPU and drives with their history.
Partial Class MainWindow
    Private Const HistoryLength As Integer = 12

    Private ReadOnly _benchmarkHistory As New BenchmarkHistory()
    Private ReadOnly _benchmarkSamples As New List(Of (Temperature As Single?, Clock As Single?, Power As Single?))()
    Private _benchmarkCancel As CancellationTokenSource
    Private _benchmarkTask As Task = Task.CompletedTask
    Private _benchmarkKind As BenchmarkKind
    ' Belongs to the running test, for its temperature and the time that is left.
    Private _benchmarkDiskId As String = ""
    Private ReadOnly _benchmarkWatch As New Stopwatch()
    ' Collects the values for the report, apart from a game that may be running at the same time.
    Private _benchmarkSession As GameSession
    Private _benchmarkLimits As GameLimits
    Private _benchmarkSampledAt As Double
    Private _loadBefore As Double?
    ' Load of the last few measurements while no test is running: is the computer free for a test?
    Private Const IdleSamples As Integer = 5
    Private ReadOnly _idleLoads As New Queue(Of (Processor As Double, Graphics As Double))()
    Private _skipIdleSamples As Integer
    Private _gpus As List(Of GpuDevice)
    Private _gpuError As String = ""
    Private _gpuIndex As Integer
    Private _benchmarkDrives As New List(Of DriveEntry)()
    Private _benchmarkRoot As String = ""
    ' The test shown on the page. While one is running, it is always that one.
    Private _benchmarkView As BenchmarkKind = BenchmarkKind.Cpu
    Private _benchmarkStep As String = ""
    Private _isStressChosen As Boolean
    ''' <summary>Only while a stress test is running.</summary>
    Private _stress As StressMonitor

    Private Const KeepsState As UInteger = &H80000000UI
    Private Const NeedsSystem As UInteger = &H1UI
    <DllImport("kernel32")>
    Private Shared Function SetThreadExecutionState(state As UInteger) As UInteger
    End Function

    ''' <summary>Drives have no stress test, it would only wear them out.</summary>
    Private ReadOnly Property IsStressView As Boolean
        Get
            Return _isStressChosen AndAlso _benchmarkView <> BenchmarkKind.Drive
        End Get
    End Property
    Private _preview As BenchmarkPreview
    Private _previewKind As BenchmarkKind
    Private _previewVersion As Integer
    Private _previewImage As WriteableBitmap

    Private ReadOnly Property IsBenchmarkRunning As Boolean
        Get
            Return _benchmarkCancel IsNot Nothing
        End Get
    End Property

    Private Async Sub OpenBenchmarks()
        ShowBenchmarkResults()
        ShowBenchmarkState()
        Await ShowBenchmarkDrivesAsync()
        If _gpus IsNot Nothing Then Return
        Try
            _gpus = Await Task.Run(Function() GpuBenchmark.GetDevices())
            If _gpus.Count = 0 Then _gpuError = Strings.T("Bench.NoGpu")
        Catch ex As Exception When TypeOf ex Is DllNotFoundException OrElse TypeOf ex Is EntryPointNotFoundException
            _gpus = New List(Of GpuDevice)()
            _gpuError = Strings.T("Bench.NoGpu")
        Catch ex As OpenClException
            _gpus = New List(Of GpuDevice)()
            _gpuError = ex.Message
        End Try
        ShowGpuChoices()
        ShowBenchmarkResults()
        ShowBenchmarkState()
    End Sub

    Private Sub ShowGpuChoices()
        GpuChoices.Children.Clear()
        GpuChoices.Visibility = VisibleIf(_gpus.Count > 1)
        For index = 0 To _gpus.Count - 1
            GpuChoices.Children.Add(CreateDeviceChoice("BenchGpu", _gpus(index).Name, index.ToString(), index = _gpuIndex,
                                                       Sub(tag)
                                                           _gpuIndex = CInt(tag)
                                                           ShowChosenDevice()
                                                       End Sub))
        Next
    End Sub

    ' Drives can come and go, so the list is made whenever the page opens. In the background, because a cloud drive may answer slowly.
    Private Async Function ShowBenchmarkDrivesAsync() As Task
        If IsBenchmarkRunning Then Return
        Try
            _benchmarkDrives = Await Task.Run(Function() DriveList.Read(_hardwareService.ReadDrives()))
        Catch ex As Exception When TypeOf ex Is IOException OrElse TypeOf ex Is UnauthorizedAccessException
            BenchMessage.Text = Strings.T("Bench.Failed", ex.Message)
        End Try
        If IsBenchmarkRunning OrElse _closing.IsCancellationRequested Then Return
        If GetBenchmarkDrive() Is Nothing Then _benchmarkRoot = If(_benchmarkDrives.FirstOrDefault(Function(drive) drive.IsLocalDisk)?.Root, "")

        BenchDriveChoices.Children.Clear()
        For Each drive In _benchmarkDrives
            Dim choice = CreateDeviceChoice("BenchDrive", drive.Title, drive.Root, drive.Root = _benchmarkRoot,
                                            Sub(tag)
                                                _benchmarkRoot = tag
                                                ShowChosenDevice()
                                            End Sub)
            choice.Content = CreateDriveText(drive)
            choice.HorizontalContentAlignment = HorizontalAlignment.Left
            choice.Margin = New Thickness(0, 0, 0, 6)
            choice.IsEnabled = drive.IsLocalDisk
            BenchDriveChoices.Children.Add(choice)
        Next
        ShowBenchmarkResults()
        ShowBenchmarkState()
    End Function

    Private Function CreateDriveText(drive As DriveEntry) As StackPanel
        Dim details = Strings.T("Bench.Space", DriveReader.FormatBytes(drive.FreeBytes), DriveReader.FormatBytes(drive.TotalBytes))
        If drive.Model <> "" Then details = $"{drive.Model}  ·  {details}"
        If Not drive.IsLocalDisk Then details = Strings.T("Bench.NotLocal")

        Dim text As New StackPanel()
        text.Children.Add(New TextBlock() With {.Text = drive.Title, .FontWeight = FontWeights.SemiBold, .TextTrimming = TextTrimming.CharacterEllipsis})
        Dim detailText As New TextBlock() With {.Text = details, .FontSize = 10, .Margin = New Thickness(0, 2, 0, 0), .TextWrapping = TextWrapping.Wrap}
        detailText.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush")
        text.Children.Add(detailText)
        Return text
    End Function

    Private Function GetBenchmarkDrive() As DriveEntry
        Return _benchmarkDrives.FirstOrDefault(Function(drive) drive.Root = _benchmarkRoot AndAlso drive.IsLocalDisk)
    End Function

    Private Function CreateDeviceChoice(group As String, title As String, tag As String, isChecked As Boolean, choose As Action(Of String)) As RadioButton
        Dim choice As New RadioButton() With {
            .Style = DirectCast(FindResource("ChoiceButton"), Style), .GroupName = group, .Content = title, .Tag = tag,
            .IsChecked = isChecked, .Margin = New Thickness(0, 0, 6, 6), .Padding = New Thickness(12, 5, 12, 5), .FontSize = 12
        }
        AddHandler choice.Checked, Sub(sender, e) choose(tag)
        Return choice
    End Function

    ''' <summary>After choosing another drive or GPU: its own results, and no message about the one before.</summary>
    Private Sub ShowChosenDevice()
        BenchMessage.Text = ""
        ShowBenchmarkResults()
        ShowBenchmarkState()
    End Sub

    Private Sub BenchMode_Checked(sender As Object, e As RoutedEventArgs)
        Dim isStress = sender Is BenchModeStress
        If isStress = _isStressChosen Then Return
        _isStressChosen = isStress
        ShowChosenDevice()
    End Sub

    Private Sub StressMinutes_TextChanged(sender As Object, e As TextChangedEventArgs)
        Dim minutes As Integer
        If Not IsLoaded OrElse Not Integer.TryParse(StressMinutesBox.Text, minutes) Then Return
        If minutes < 1 OrElse minutes > AppSettings.MostStressMinutes OrElse minutes = _settings.StressMinutes Then Return
        _settings.StressMinutes = minutes
        SaveSoon()
    End Sub

    ''' <summary>Shows the number that counts, in case something else was typed.</summary>
    Private Sub StressMinutes_LostFocus(sender As Object, e As RoutedEventArgs)
        StressMinutesBox.Text = _settings.StressMinutes.ToString()
    End Sub

    Private Sub StressUnlimited_Click(sender As Object, e As RoutedEventArgs)
        _settings.StressIsUnlimited = StressUnlimitedToggle.IsChecked.GetValueOrDefault()
        SaveSoon()
        ShowBenchmarkState()
    End Sub

    Private Sub BenchTab_Checked(sender As Object, e As RoutedEventArgs)
        Dim view = [Enum].Parse(Of BenchmarkKind)(CStr(DirectCast(sender, RadioButton).Tag))
        If view = _benchmarkView Then Return
        _benchmarkView = view
        ShowChosenDevice()
    End Sub

    ' ----- Running -----

    Private Sub BenchStart_Click(sender As Object, e As RoutedEventArgs)
        Select Case _benchmarkView
            Case BenchmarkKind.Cpu : StartCpuBenchmark()
            Case BenchmarkKind.Gpu : StartGpuBenchmark()
            Case Else : StartDriveBenchmark()
        End Select
    End Sub

    Private Function CreateStressMonitor(valueKey As String) As StressMonitor
        StressMinutesBox.Text = _settings.StressMinutes.ToString()
        Return New StressMonitor(valueKey, If(_settings.StressIsUnlimited, TimeSpan.MaxValue, TimeSpan.FromMinutes(_settings.StressMinutes)))
    End Function

    Private Sub StartCpuBenchmark()
        Dim device = If(_snapshot.Find("auto:cpu.load")?.Hardware, "CPU")
        If IsStressView Then
            Dim monitor = CreateStressMonitor("stress.points")
            StartBenchmark(BenchmarkKind.Cpu, device,
                           Function(preview, progress, token) Task.Run(Function() CpuBenchmark.RunStress(monitor, preview, progress, token)), monitor)
        Else
            StartBenchmark(BenchmarkKind.Cpu, device,
                           Function(preview, progress, token) Task.Run(Function() CpuBenchmark.Run(preview, progress, token)))
        End If
    End Sub

    Private Sub StartGpuBenchmark()
        If _gpus Is Nothing OrElse _gpuIndex >= _gpus.Count Then Return
        Dim gpu = _gpus(_gpuIndex)
        Dim isOnlyGpu = _gpus.Count = 1
        If IsStressView Then
            Dim monitor = CreateStressMonitor("stress.fps")
            StartBenchmark(BenchmarkKind.Gpu, gpu.Name,
                           Function(preview, progress, token) Task.Run(Function() GpuBenchmark.RunStress(gpu, isOnlyGpu, monitor, preview, progress, token)), monitor)
        Else
            StartBenchmark(BenchmarkKind.Gpu, gpu.Name,
                           Function(preview, progress, token) Task.Run(Function() GpuBenchmark.Run(gpu, isOnlyGpu, preview, progress, token)))
        End If
    End Sub

    Private Sub StartDriveBenchmark()
        Dim drive = GetBenchmarkDrive()
        If drive Is Nothing Then Return
        Dim folder = drive.Root
        Try
            If New DriveInfo(folder).AvailableFreeSpace < DriveBenchmark.NeededSpace Then
                BenchMessage.Text = Strings.T("Bench.NoSpace", $"{DriveBenchmark.NeededSpace >> 30} GB")
                ShowBenchmarkState()
                Return
            End If
        Catch ex As IOException
            BenchMessage.Text = Strings.T("Bench.Failed", ex.Message)
            ShowBenchmarkState()
            Return
        End Try
        _benchmarkDiskId = drive.DiskId
        StartBenchmark(BenchmarkKind.Drive, drive.DeviceName,
                       Function(preview, progress, token) Task.Run(Function() DriveBenchmark.RunAsync(folder, progress, token)))
    End Sub

    Private Sub BenchCancel_Click(sender As Object, e As RoutedEventArgs)
        _benchmarkCancel?.Cancel()
    End Sub

    ''' <param name="stress">Only for a stress test.</param>
    Private Async Sub StartBenchmark(kind As BenchmarkKind, device As String,
                                     run As Func(Of BenchmarkPreview, IProgress(Of BenchmarkProgress), CancellationToken, Task(Of List(Of BenchmarkValue))),
                                     Optional stress As StressMonitor = Nothing)
        If IsBenchmarkRunning Then Return
        _benchmarkCancel = New CancellationTokenSource()
        _stress = stress
        ' Nobody moves the mouse during a long test, but Windows must not go to sleep.
        SetThreadExecutionState(KeepsState Or NeedsSystem)
        _benchmarkKind = kind
        _benchmarkStep = ""
        _preview = Nothing
        If kind <> BenchmarkKind.Drive Then
            _preview = New BenchmarkPreview()
            _previewKind = kind
            _previewVersion = -1
            _previewImage = New WriteableBitmap(BenchmarkPreview.Width, BenchmarkPreview.Height, 96, 96, PixelFormats.Bgr32, Nothing)
            AddHandler CompositionTarget.Rendering, AddressOf Preview_Rendering
        End If
        _benchmarkSamples.Clear()
        _benchmarkWatch.Restart()
        _benchmarkSession = New GameSession(Environment.ProcessId, $"{If(stress Is Nothing, "Benchmark", "Stress")} {kind} {device}", Date.Now, False) With {.IsBenchmark = True}
        _benchmarkLimits = CreateLimits()
        _benchmarkSampledAt = 0
        _loadBefore = Nothing
        If _idleLoads.Count > 0 Then _loadBefore = _idleLoads.Average(Function(sample) If(kind = BenchmarkKind.Gpu, sample.Graphics, sample.Processor))
        _idleLoads.Clear()
        _skipIdleSamples = 2
        BenchProgress.Value = 0
        BenchMessage.Text = Strings.T("Bench.Step.WarmUp")
        BenchLive.Text = ""
        ShowBenchmarkResults()
        ShowBenchmarkState()
        ShowGameState()

        Dim message = ""
        Dim reportMessage = ""
        Dim isFinished = False
        Try
            Dim progress As New Progress(Of BenchmarkProgress)(AddressOf ShowBenchmarkProgress)
            Dim task = run(_preview, progress, _benchmarkCancel.Token)
            _benchmarkTask = task
            Dim values = Await task
            _benchmarkHistory.Add(CreateResult(kind, device, values))
            reportMessage = AddBenchmarkReport(kind, device, values)
            isFinished = True
            Dim errors = values.FirstOrDefault(Function(value) value.Key = "stress.errors")
            If errors IsNot Nothing AndAlso errors.Value > 0 Then
                message = Strings.T("Bench.StressErrors", errors.Value.ToString("N0"))
            Else
                Dim hasNoScene = kind = BenchmarkKind.Gpu AndAlso stress Is Nothing AndAlso values(0).Key <> "gpu.fps"
                If hasNoScene Then isFinished = False
                message = Strings.T(If(hasNoScene, "Bench.NoScene", "Bench.Done"))
            End If
        Catch ex As OperationCanceledException
            message = Strings.T("Bench.Cancelled")
        Catch ex As Exception
            ' Driver, disk or permission problems end up here; none of them may close the app.
            message = Strings.T("Bench.Failed", ex.Message)
        End Try
        RemoveHandler CompositionTarget.Rendering, AddressOf Preview_Rendering
        ShowPreview()
        SetThreadExecutionState(KeepsState)
        _benchmarkSession = Nothing
        _benchmarkLimits.Dispose()
        _benchmarkCancel.Dispose()
        _benchmarkCancel = Nothing
        _stress = Nothing
        _benchmarkStep = ""
        ' Half a picture is of no use.
        If Not isFinished Then _preview = Nothing
        If _closing.IsCancellationRequested Then Return
        BenchMessage.Text = $"{message} {reportMessage}".TrimEnd()
        ShowBenchmarkResults()
        ShowBenchmarkState()
        ShowGameState()
        If GamesPanel.Visibility = Visibility.Visible Then ShowReports()
    End Sub

    ''' <summary>Keeps the finished test as a report next to those of the games. Returns what to say about it.</summary>
    Private Function AddBenchmarkReport(kind As BenchmarkKind, device As String, values As List(Of BenchmarkValue)) As String
        _benchmarkSession.PlayedSeconds = _benchmarkWatch.Elapsed.TotalSeconds
        Dim report = _benchmarkSession.CreateReport()
        report.Benchmark = kind
        report.IsStressTest = _stress IsNot Nothing
        report.Device = device
        ' Own copies, because the history writes other texts into its values.
        report.Results = values.Select(Function(value) New BenchmarkValue() With {.Key = value.Key, .Value = value.Value, .Spread = value.Spread}).ToList()
        report.AverageFps = FindFrames(values, If(report.IsStressTest, "stress.fps", "gpu.fps"))
        report.LowFps = FindFrames(values, "gpu.low")
        Dim problem = GetReports().Add(report)
        _shownReport = report
        Return If(problem = "", Strings.T("Report.BenchSaved"), Strings.T("Report.NotSaved", problem))
    End Function

    Private Shared Function FindFrames(values As List(Of BenchmarkValue), key As String) As Single?
        Dim value = values.FirstOrDefault(Function(candidate) candidate.Key = key)
        If value Is Nothing Then Return Nothing
        Return CSng(Math.Round(value.Value, 1))
    End Function

    Private Sub ShowBenchmarkProgress(progress As BenchmarkProgress)
        ' Late reports can arrive after the end.
        If Not IsBenchmarkRunning Then Return
        BenchProgress.Value = progress.Share
        If progress.StepKey <> _benchmarkStep Then
            _benchmarkStep = progress.StepKey
            ShowBenchmarkResults()
        End If
        If _stress IsNot Nothing Then
            ShowStressProgress()
            Return
        End If
        Dim text = Strings.T(progress.StepKey)
        If progress.Passes > 1 Then text &= "  ·  " & Strings.T("Bench.Pass", progress.Pass, progress.Passes)
        ' At the very beginning an estimate would be a guess.
        If progress.Share >= 0.05 Then
            Dim seconds = _benchmarkWatch.Elapsed.TotalSeconds * (1 - progress.Share) / progress.Share
            text &= "  ·  " & Strings.T("Bench.Left", TimeSpan.FromSeconds(Math.Ceiling(seconds)).ToString("m\:ss") & " min")
        End If
        BenchMessage.Text = text
    End Sub

    Private Sub ShowStressProgress()
        Dim text = Strings.T("Bench.Step.Stress") & "  ·  " & Strings.T("Bench.Running", BenchmarkHistory.FormatTime(_stress.Elapsed))
        If Not _stress.IsUnlimited Then
            Dim left = TimeSpan.FromSeconds(Math.Max(0, Math.Ceiling((_stress.Duration - _stress.Elapsed).TotalSeconds)))
            text &= "  ·  " & Strings.T("Bench.Left", BenchmarkHistory.FormatTime(left))
        End If
        BenchMessage.Text = text
        ShowStressValues()
    End Sub

    Private Sub ShowStressValues()
        Dim values = _stress.GetValues()
        BenchmarkHistory.Describe(values, Nothing)
        BenchValues.ItemsSource = values
        Dim hottest = _benchmarkSamples.Max(Function(sample) sample.Temperature)
        BenchInfo.Text = If(hottest.HasValue, Strings.T("Bench.MaxTemperature", hottest.Value.ToString("N0")), "")
    End Sub

    ' Called by WPF for every picture of the window.
    Private Sub Preview_Rendering(sender As Object, e As EventArgs)
        If BenchmarkPanel.IsVisible Then ShowPreview()
    End Sub

    Private Sub ShowPreview()
        If _preview Is Nothing OrElse _preview.Version = _previewVersion Then Return
        _previewVersion = _preview.Version
        _previewImage.WritePixels(New Int32Rect(0, 0, BenchmarkPreview.Width, BenchmarkPreview.Height), _preview.Pixels, BenchmarkPreview.Width * 4, 0)
        If Not IsBenchmarkRunning OrElse _preview.LiveValue <= 0 Then Return
        BenchBig.Text = If(_benchmarkKind = BenchmarkKind.Gpu, BenchmarkHistory.FormatFrames(_preview.LiveValue), _preview.LiveValue.ToString("N0"))
    End Sub

    ''' <summary>Called with every measurement: records under which conditions the benchmark runs.</summary>
    Private Sub SampleBenchmark()
        If Not IsBenchmarkRunning Then
            SampleIdleLoad()
            Return
        End If
        Select Case _benchmarkKind
            Case BenchmarkKind.Cpu
                _benchmarkSamples.Add((_snapshot.Find("auto:cpu.temperature")?.Value, _snapshot.Find("auto:cpu.clock")?.Value, _snapshot.Find("auto:cpu.power")?.Value))
            Case BenchmarkKind.Gpu
                _benchmarkSamples.Add((_snapshot.Find("auto:gpu.temperature")?.Value, _snapshot.Find("auto:gpu.clock")?.Value, _snapshot.Find("auto:gpu.power")?.Value))
            Case Else
                ' Only the tested disk; another one may be warmer.
                Dim disk = _readings.Where(Function(reading) reading.HardwareId = _benchmarkDiskId).ToList()
                _benchmarkSamples.Add((SensorPicker.Hottest(disk)?.Value, Nothing, Nothing))
        End Select
        Dim latest = _benchmarkSamples.Last()
        SampleBenchmarkReport(latest.Temperature)
        Dim parts As New List(Of String)()
        If latest.Temperature.HasValue Then parts.Add($"{latest.Temperature.Value:N0} °C")
        If latest.Clock.HasValue Then parts.Add($"{latest.Clock.Value:N0} MHz")
        If latest.Power.HasValue AndAlso latest.Power.Value > 0 Then parts.Add($"{latest.Power.Value:N0} W")
        BenchLive.Text = String.Join("   ·   ", parts)
    End Sub

    Private Sub SampleBenchmarkReport(temperature As Single?)
        Dim elapsed = _benchmarkWatch.Elapsed.TotalSeconds
        Dim seconds = Math.Clamp(elapsed - _benchmarkSampledAt, 0, LongestGap)
        _benchmarkSampledAt = elapsed
        ' Two measurements at the same moment would divide by zero.
        If seconds <= 0 Then Return
        _benchmarkSession.DriveTemperature = If(_benchmarkKind = BenchmarkKind.Drive, temperature, Nothing)
        _benchmarkSession.BenchmarkFps = Nothing
        If _benchmarkKind = BenchmarkKind.Gpu AndAlso _preview.LiveValue > 0 Then _benchmarkSession.BenchmarkFps = CSng(_preview.LiveValue)
        _benchmarkSession.Add(_snapshot, _benchmarkLimits.Read(_readings), seconds)
    End Sub

    Private Sub SampleIdleLoad()
        If _skipIdleSamples > 0 Then
            ' Still contains the load of the test that just ended.
            _skipIdleSamples -= 1
            Return
        End If
        _idleLoads.Enqueue((If(_snapshot.Find("auto:cpu.load")?.Value, 0F), If(_snapshot.Find("auto:gpu.load")?.Value, 0F)))
        If _idleLoads.Count > IdleSamples Then _idleLoads.Dequeue()
        ShowBusyWarning()
    End Sub

    Private Sub ShowBusyWarning()
        Dim isBusy = False
        If Not IsBenchmarkRunning AndAlso _idleLoads.Count > 0 Then
            Dim processor = _idleLoads.Average(Function(sample) sample.Processor)
            Dim graphics = _idleLoads.Average(Function(sample) sample.Graphics)
            isBusy = Math.Max(processor, graphics) >= BenchmarkHistory.BusyPercent
            BenchBusy.Text = Strings.T("Bench.Busy", processor.ToString("N0"), graphics.ToString("N0"))
        End If
        BenchBusy.Visibility = VisibleIf(isBusy)
    End Sub

    Private Function CreateResult(kind As BenchmarkKind, device As String, values As List(Of BenchmarkValue)) As BenchmarkResult
        Return New BenchmarkResult() With {
            .Kind = kind, .Level = BenchmarkLevel.Normal, .LoadBefore = _loadBefore, .Device = device, .Values = values, .MeasuredAt = Date.Now,
            .HighestTemperature = _benchmarkSamples.Max(Function(sample) sample.Temperature),
            .AverageClock = _benchmarkSamples.Average(Function(sample) sample.Clock),
            .AveragePower = _benchmarkSamples.Average(Function(sample) sample.Power)
        }
    End Function

    Private Sub StopBenchmark()
        If Not IsBenchmarkRunning Then Return
        _benchmarkCancel.Cancel()
        Try
            ' Gives the drive benchmark time to delete its test file.
            _benchmarkTask.Wait(TimeSpan.FromSeconds(3))
        Catch ex As AggregateException
            ' Cancelled, as intended.
        End Try
    End Sub

    ' ----- Display -----

    Private Sub ShowBenchmarkState()
        Dim isIdle = Not IsBenchmarkRunning
        Scene.IsHeld = Not isIdle
        Dim isGpu = _benchmarkView = BenchmarkKind.Gpu
        Dim isDrive = _benchmarkView = BenchmarkKind.Drive
        Dim canStart = If(isGpu, _gpus IsNot Nothing AndAlso _gpus.Count > 0, Not isDrive OrElse GetBenchmarkDrive() IsNot Nothing)
        BenchStartButton.IsEnabled = canStart
        BenchStartButton.Visibility = VisibleIf(isIdle)
        BenchCancelButton.Visibility = VisibleIf(Not isIdle)
        BenchCancelButton.SetResourceReference(ContentControl.ContentProperty, If(IsStressView, "Bench.Stop", "Bench.Cancel"))
        BenchProgress.Visibility = VisibleIf(Not isIdle AndAlso Not (_stress IsNot Nothing AndAlso _stress.IsUnlimited))
        BenchLive.Visibility = VisibleIf(Not isIdle)
        BenchTabs.IsEnabled = isIdle
        BenchModes.IsEnabled = isIdle
        BenchModes.Visibility = VisibleIf(Not isDrive)
        StressOptions.IsEnabled = isIdle
        StressOptions.Visibility = VisibleIf(IsStressView)
        StressMinutesBox.IsEnabled = Not _settings.StressIsUnlimited
        StressMinutesBox.Opacity = If(_settings.StressIsUnlimited, 0.5, 1)
        GpuChoices.IsEnabled = isIdle
        BenchDriveChoices.IsEnabled = isIdle

        BenchStageTitle.SetResourceReference(TextBlock.TextProperty, "Bench.Stage." & _benchmarkView.ToString())
        BenchHint.SetResourceReference(TextBlock.TextProperty, $"Bench.Hint.{_benchmarkView}{If(IsStressView, "Stress", "")}")
        BenchValuesTitle.SetResourceReference(TextBlock.TextProperty, If(_stress Is Nothing, "Bench.Result", "Bench.Live"))
        BenchGpuDevices.Visibility = VisibleIf(isGpu AndAlso (_gpuError <> "" OrElse GpuChoices.Children.Count > 1))
        BenchDriveDevices.Visibility = VisibleIf(isDrive)
        BenchDriveTiles.Visibility = VisibleIf(isDrive)
        BenchBigPanel.Visibility = VisibleIf(Not isDrive)
        BenchValuesPanel.Visibility = VisibleIf(Not isDrive)
        BenchPicture.Source = GetStagePicture()
        BenchGpuError.Text = _gpuError
        BenchGpuError.Visibility = VisibleIf(_gpuError <> "")
        BenchDebugger.Visibility = VisibleIf(Debugger.IsAttached AndAlso _benchmarkView = BenchmarkKind.Cpu)
        ShowBusyWarning()
    End Sub

    ''' <summary>What the test is drawing or has just drawn, otherwise an example.</summary>
    Private Function GetStagePicture() As ImageSource
        If _benchmarkView = BenchmarkKind.Drive Then Return Nothing
        If _preview IsNot Nothing AndAlso _previewKind = _benchmarkView Then Return _previewImage
        Return New BitmapImage(New Uri($"pack://application:,,,/Assets/bench-{_benchmarkView.ToString().ToLowerInvariant()}.jpg"))
    End Function

    ' The stage has the shape of the picture in it.
    Private Sub BenchStage_SizeChanged(sender As Object, e As SizeChangedEventArgs)
        If e.WidthChanged Then BenchStage.Height = Math.Round(e.NewSize.Width * BenchmarkPreview.Height / BenchmarkPreview.Width)
    End Sub

    Private Sub ShowBenchmarkResults()
        For Each result In _benchmarkHistory.Results
            _benchmarkHistory.Describe(result)
        Next
        Dim cpu = _benchmarkHistory.Results.FirstOrDefault(Function(result) result.Kind = BenchmarkKind.Cpu AndAlso Not result.IsStressTest)
        Dim gpuName = If(_gpus Is Nothing OrElse _gpuIndex >= _gpus.Count, "", _gpus(_gpuIndex).Name)
        Dim gpu = _benchmarkHistory.FindLatest(BenchmarkKind.Gpu, False, gpuName)
        ' Always the drive that is chosen, not the one that was tested last.
        Dim drive = GetBenchmarkDrive()
        Dim driveResult = If(drive Is Nothing, Nothing, _benchmarkHistory.FindLatest(BenchmarkKind.Drive, False, drive.DeviceName))
        ShowTab(cpu, BenchCpuTabValue, BenchCpuTabDevice, If(_snapshot.Find("auto:cpu.load")?.Hardware, ""))
        ShowTab(gpu, BenchGpuTabValue, BenchGpuTabDevice, gpuName)
        ShowTab(driveResult, BenchDriveTabValue, BenchDriveTabDevice, If(drive?.DeviceName, ""))

        Dim latest = {cpu, gpu, driveResult}(CInt(_benchmarkView))
        If IsStressView Then
            latest = If(_benchmarkView = BenchmarkKind.Gpu, _benchmarkHistory.FindLatest(BenchmarkKind.Gpu, True, gpuName),
                        _benchmarkHistory.Results.FirstOrDefault(Function(result) result.Kind = BenchmarkKind.Cpu AndAlso result.IsStressTest))
        End If
        BenchValues.ItemsSource = latest?.Values.ToList()
        BenchInfo.Text = If(latest Is Nothing, Strings.T("Bench.None"), $"{latest.DateText}{vbLf}{latest.Conditions}".TrimEnd())
        If drive IsNot Nothing Then BenchDriveInfo.Text = If(driveResult Is Nothing, Strings.T("Bench.NoneDrive", drive.Title), $"{driveResult.DateText}{vbLf}{driveResult.Conditions}".TrimEnd())
        BenchDriveTiles.ItemsSource = CreateDriveTiles(driveResult)
        ShowBigNumber(latest)
        If _stress IsNot Nothing Then ShowStressValues()

        Dim newest = _benchmarkHistory.GetNewest(_benchmarkView, IsStressView, HistoryLength)
        BenchHistoryList.ItemsSource = newest
        BenchHistoryEmpty.Visibility = VisibleIf(newest.Count = 0)
        BenchClearButton.Visibility = VisibleIf(newest.Count > 0)
    End Sub

    Private Shared Sub ShowTab(latest As BenchmarkResult, value As TextBlock, device As TextBlock, deviceName As String)
        value.Text = If(latest?.Headline?.Text, SensorFormat.Missing)
        device.Text = SensorNames.Display(If(latest?.Device, deviceName))
    End Sub

    ''' <summary>While a test is running, Preview_Rendering fills in the number.</summary>
    Private Sub ShowBigNumber(latest As BenchmarkResult)
        If _benchmarkView = BenchmarkKind.Drive Then Return
        Dim isSingle = IsBenchmarkRunning AndAlso _benchmarkStep = "Bench.Step.CpuSingle"
        BenchBigLabel.Text = Strings.T("Bench.Big." & If(isSingle, "CpuSingle", _benchmarkView.ToString()))
        Dim headline = latest?.Headline
        If IsStressView AndAlso Not IsBenchmarkRunning Then
            BenchBigLabel.Text = Strings.T("Bench.Big.Stress")
            BenchBig.Text = If(headline?.Text, SensorFormat.Missing)
            Return
        End If
        ' Numbers of the older tests would not fit to the label.
        Dim fits = headline IsNot Nothing AndAlso (headline.Key = "cpu.rendermulti" OrElse headline.Key = "gpu.fps")
        If IsBenchmarkRunning OrElse Not fits Then
            BenchBig.Text = SensorFormat.Missing
        Else
            BenchBig.Text = If(headline.Key = "gpu.fps", BenchmarkHistory.FormatFrames(headline.Value), headline.Value.ToString("N0"))
        End If
    End Sub

    ''' <summary>One tile per value. During a test the old values make room, and the tile being measured is marked.</summary>
    Private Function CreateDriveTiles(latest As BenchmarkResult) As List(Of BenchmarkValue)
        Return {"seqread", "rndread", "rndread32", "seqwrite", "rndwrite", "delay"}.Select(
            Function(name)
                Dim key = "drive." & name
                Dim value = If(IsBenchmarkRunning, Nothing, latest?.Values.FirstOrDefault(Function(candidate) candidate.Key = key))
                Return New BenchmarkValue() With {
                    .Key = key, .Label = Strings.T("Bench." & key), .Text = If(value?.Text, SensorFormat.Missing), .Change = If(value?.Change, ""),
                    .IsActive = IsBenchmarkRunning AndAlso _benchmarkStep = "Bench.Step." & key}
            End Function).ToList()
    End Function

    Private Sub BenchClear_Click(sender As Object, e As RoutedEventArgs)
        _benchmarkHistory.Clear(_benchmarkView, IsStressView)
        ShowBenchmarkResults()
    End Sub
End Class
