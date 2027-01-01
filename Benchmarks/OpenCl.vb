Imports System.Runtime.InteropServices
Imports System.Text

Namespace Benchmarks
    ''' <summary>A GPU that can be used for calculations.</summary>
    Public NotInheritable Class GpuDevice
        Public Property Id As IntPtr
        Public Property Name As String = ""
        Public Property MemoryBytes As ULong
        Public Property LargestBuffer As ULong
    End Class

    Public Class OpenClException
        Inherits Exception

        Public Sub New(message As String)
            MyBase.New(message)
        End Sub
    End Class

    ''' <summary>Minimal access to OpenCL, which comes with every graphics driver.</summary>
    Friend Module OpenCl
        Private Const Library As String = "OpenCL"
        Public Const DeviceTypeGpu As ULong = 4
        Private Const NotFound As Integer = -1
        Private Const NoPlatform As Integer = -1001
        Private Const PlatformName As UInteger = &H902
        Private Const DeviceName As UInteger = &H102B
        Private Const DeviceMemory As UInteger = &H101F
        Private Const DeviceLargestBuffer As UInteger = &H1010
        Private Const BuildLog As UInteger = &H1183

        <DllImport(Library)>
        Private Function clGetPlatformIDs(count As UInteger, platforms As IntPtr(), ByRef found As UInteger) As Integer
        End Function
        <DllImport(Library)>
        Private Function clGetPlatformInfo(platform As IntPtr, name As UInteger, size As UIntPtr, value As Byte(), ByRef actualSize As UIntPtr) As Integer
        End Function
        <DllImport(Library)>
        Private Function clGetDeviceIDs(platform As IntPtr, type As ULong, count As UInteger, devices As IntPtr(), ByRef found As UInteger) As Integer
        End Function
        <DllImport(Library)>
        Private Function clGetDeviceInfo(device As IntPtr, name As UInteger, size As UIntPtr, value As Byte(), ByRef actualSize As UIntPtr) As Integer
        End Function
        <DllImport(Library)>
        Private Function clCreateContext(properties As IntPtr, count As UInteger, devices As IntPtr(), callback As IntPtr, data As IntPtr, ByRef errorCode As Integer) As IntPtr
        End Function
        <DllImport(Library)>
        Private Function clCreateCommandQueue(context As IntPtr, device As IntPtr, properties As ULong, ByRef errorCode As Integer) As IntPtr
        End Function
        <DllImport(Library)>
        Private Function clCreateProgramWithSource(context As IntPtr, count As UInteger,
            <MarshalAs(UnmanagedType.LPArray, ArraySubType:=UnmanagedType.LPStr)> sources As String(), lengths As IntPtr, ByRef errorCode As Integer) As IntPtr
        End Function
        <DllImport(Library)>
        Private Function clBuildProgram(program As IntPtr, count As UInteger, devices As IntPtr(), <MarshalAs(UnmanagedType.LPStr)> options As String, callback As IntPtr, data As IntPtr) As Integer
        End Function
        <DllImport(Library)>
        Private Function clGetProgramBuildInfo(program As IntPtr, device As IntPtr, name As UInteger, size As UIntPtr, value As Byte(), ByRef actualSize As UIntPtr) As Integer
        End Function
        <DllImport(Library)>
        Private Function clCreateKernel(program As IntPtr, <MarshalAs(UnmanagedType.LPStr)> name As String, ByRef errorCode As Integer) As IntPtr
        End Function
        <DllImport(Library)>
        Private Function clCreateBuffer(context As IntPtr, flags As ULong, size As UIntPtr, hostMemory As IntPtr, ByRef errorCode As Integer) As IntPtr
        End Function
        <DllImport(Library, EntryPoint:="clSetKernelArg")>
        Private Function clSetKernelArgBuffer(kernel As IntPtr, index As UInteger, size As UIntPtr, ByRef value As IntPtr) As Integer
        End Function
        <DllImport(Library, EntryPoint:="clSetKernelArg")>
        Private Function clSetKernelArgInteger(kernel As IntPtr, index As UInteger, size As UIntPtr, ByRef value As Integer) As Integer
        End Function
        <DllImport(Library)>
        Private Function clEnqueueNDRangeKernel(queue As IntPtr, kernel As IntPtr, dimensions As UInteger, offset As UIntPtr(), globalSize As UIntPtr(), localSize As UIntPtr(),
                                                waitCount As UInteger, waitFor As IntPtr, finished As IntPtr) As Integer
        End Function
        <DllImport(Library)>
        Private Function clFinish(queue As IntPtr) As Integer
        End Function
        <DllImport(Library)>
        Private Function clReleaseMemObject(value As IntPtr) As Integer
        End Function
        <DllImport(Library)>
        Private Function clReleaseKernel(value As IntPtr) As Integer
        End Function
        <DllImport(Library)>
        Private Function clReleaseProgram(value As IntPtr) As Integer
        End Function
        <DllImport(Library)>
        Private Function clReleaseCommandQueue(value As IntPtr) As Integer
        End Function
        <DllImport(Library)>
        Private Function clReleaseContext(value As IntPtr) As Integer
        End Function

        Public Function GetDevices(type As ULong) As List(Of GpuDevice)
            Dim devices As New List(Of GpuDevice)()
            Dim count As UInteger
            Dim code = clGetPlatformIDs(0, Nothing, count)
            If code = NoPlatform OrElse count = 0 Then Return devices
            Check(code)
            Dim platforms(CInt(count) - 1) As IntPtr
            Check(clGetPlatformIDs(count, platforms, count))

            For Each platform In platforms
                Dim size As UIntPtr
                clGetPlatformInfo(platform, PlatformName, UIntPtr.Zero, Nothing, size)
                Dim platformText(CInt(size.ToUInt64()) - 1) As Byte
                clGetPlatformInfo(platform, PlatformName, size, platformText, size)
                ' Translation layer of Microsoft: shows the same GPU a second time, only slower.
                If ToText(platformText).Contains("OpenCLOn12", StringComparison.OrdinalIgnoreCase) Then Continue For

                Dim found As UInteger
                If clGetDeviceIDs(platform, type, 0, Nothing, found) = NotFound OrElse found = 0 Then Continue For
                Dim ids(CInt(found) - 1) As IntPtr
                Check(clGetDeviceIDs(platform, type, found, ids, found))
                For Each id In ids
                    devices.Add(New GpuDevice() With {
                        .Id = id, .Name = ToText(ReadDevice(id, DeviceName)),
                        .MemoryBytes = BitConverter.ToUInt64(ReadDevice(id, DeviceMemory), 0),
                        .LargestBuffer = BitConverter.ToUInt64(ReadDevice(id, DeviceLargestBuffer), 0)
                    })
                Next
            Next
            Return devices.OrderByDescending(Function(device) device.MemoryBytes).ToList()
        End Function

        Private Function ReadDevice(device As IntPtr, name As UInteger) As Byte()
            Dim size As UIntPtr
            Check(clGetDeviceInfo(device, name, UIntPtr.Zero, Nothing, size))
            Dim value(CInt(size.ToUInt64()) - 1) As Byte
            Check(clGetDeviceInfo(device, name, size, value, size))
            Return value
        End Function

        Private Function ToText(bytes As Byte()) As String
            Return Encoding.UTF8.GetString(bytes).TrimEnd(ChrW(0)).Trim()
        End Function

        Private Sub Check(code As Integer)
            If code <> 0 Then Throw New OpenClException($"OpenCL {code}")
        End Sub

        ''' <summary>Compiled program on one GPU with everything that belongs to it.</summary>
        Public NotInheritable Class Session
            Implements IDisposable

            Private ReadOnly _context As IntPtr
            Private ReadOnly _queue As IntPtr
            Private ReadOnly _program As IntPtr
            Private ReadOnly _kernels As New Dictionary(Of String, IntPtr)()
            Private ReadOnly _buffers As New List(Of IntPtr)()

            Public Sub New(device As IntPtr, source As String)
                Dim code As Integer
                Try
                    _context = clCreateContext(IntPtr.Zero, 1, {device}, IntPtr.Zero, IntPtr.Zero, code)
                    Check(code)
                    _queue = clCreateCommandQueue(_context, device, 0, code)
                    Check(code)
                    _program = clCreateProgramWithSource(_context, 1, {source}, IntPtr.Zero, code)
                    Check(code)
                    If clBuildProgram(_program, 1, {device}, "-cl-mad-enable", IntPtr.Zero, IntPtr.Zero) <> 0 Then
                        Dim size As UIntPtr
                        clGetProgramBuildInfo(_program, device, BuildLog, UIntPtr.Zero, Nothing, size)
                        Dim log(CInt(size.ToUInt64()) - 1) As Byte
                        clGetProgramBuildInfo(_program, device, BuildLog, size, log, size)
                        Throw New OpenClException(ToText(log))
                    End If
                Catch
                    Dispose()
                    Throw
                End Try
            End Sub

            Public Function CreateBuffer(bytes As ULong) As IntPtr
                Dim code As Integer
                Dim buffer = clCreateBuffer(_context, 1, New UIntPtr(bytes), IntPtr.Zero, code)
                Check(code)
                _buffers.Add(buffer)
                Return buffer
            End Function

            ''' <summary>Runs a kernel to its end and returns the seconds it took. Arguments are buffers or whole numbers.</summary>
            Public Function Run(name As String, workItems As ULong, ParamArray arguments As Object()) As Double
                Dim code As Integer
                Dim kernel As IntPtr
                If Not _kernels.TryGetValue(name, kernel) Then
                    kernel = clCreateKernel(_program, name, code)
                    Check(code)
                    _kernels.Add(name, kernel)
                End If
                For index = 0 To arguments.Length - 1
                    If TypeOf arguments(index) Is IntPtr Then
                        Dim buffer = CType(arguments(index), IntPtr)
                        Check(clSetKernelArgBuffer(kernel, CUInt(index), New UIntPtr(CUInt(IntPtr.Size)), buffer))
                    Else
                        Dim number = CInt(arguments(index))
                        Check(clSetKernelArgInteger(kernel, CUInt(index), New UIntPtr(4UI), number))
                    End If
                Next
                Dim watch = Stopwatch.StartNew()
                Check(clEnqueueNDRangeKernel(_queue, kernel, 1, Nothing, {New UIntPtr(workItems)}, Nothing, 0, IntPtr.Zero, IntPtr.Zero))
                Check(clFinish(_queue))
                Return watch.Elapsed.TotalSeconds
            End Function

            Public Sub Dispose() Implements IDisposable.Dispose
                For Each buffer In _buffers
                    clReleaseMemObject(buffer)
                Next
                _buffers.Clear()
                For Each kernel In _kernels.Values
                    clReleaseKernel(kernel)
                Next
                _kernels.Clear()
                If _program <> IntPtr.Zero Then clReleaseProgram(_program)
                If _queue <> IntPtr.Zero Then clReleaseCommandQueue(_queue)
                If _context <> IntPtr.Zero Then clReleaseContext(_context)
            End Sub
        End Class
    End Module
End Namespace
