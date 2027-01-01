Imports System.Numerics
Imports System.Runtime.InteropServices
Imports System.Text

Namespace Benchmarks
    Public Class GraphicsException
        Inherits Exception

        Public Sub New(message As String)
            MyBase.New(message)
        End Sub
    End Class

    ''' <summary>
    ''' Minimal access to OpenGL, which comes with every graphics driver. Draws into the graphics memory only, without a visible window.
    ''' All calls have to come from the thread that created it.
    ''' </summary>
    Friend NotInheritable Class OpenGl
        Implements IDisposable

        Public Const Texture2D As Integer = &HDE1
        Public Const DepthTest As Integer = &HB71
        Public Const PolygonOffsetFill As Integer = &H8037
        Public Const ColorBuffer As Integer = &H4000
        Public Const DepthBuffer As Integer = &H100
        Private Const Framebuffer As Integer = &H8D40
        Private Const ReadFramebuffer As Integer = &H8CA8
        Private Const DrawFramebuffer As Integer = &H8CA9
        Private Const Triangles As Integer = 4
        Private Const Linear As Integer = &H2601
        Private Const Rgba8 As Integer = &H8058
        Private Const Rgba16F As Integer = &H881A
        Private Const Depth32F As Integer = &H8CAC

        <StructLayout(LayoutKind.Sequential)>
        Private Structure PixelFormat
            Public Size As Short, Version As Short
            Public Flags As Integer
            Public PixelType As Byte, ColorBits As Byte
            Public R As Byte, RShift As Byte, G As Byte, GShift As Byte, B As Byte, BShift As Byte, A As Byte, AShift As Byte
            Public Accum As Byte, AccumR As Byte, AccumG As Byte, AccumB As Byte, AccumA As Byte
            Public DepthBits As Byte, StencilBits As Byte, AuxBuffers As Byte, LayerType As Byte, Reserved As Byte
            Public LayerMask As Integer, VisibleMask As Integer, DamageMask As Integer
        End Structure

        <DllImport("user32", CharSet:=CharSet.Unicode, SetLastError:=True)>
        Private Shared Function CreateWindowExW(exStyle As Integer, className As String, title As String, style As Integer, x As Integer, y As Integer, width As Integer, height As Integer,
                                                parent As IntPtr, menu As IntPtr, instance As IntPtr, data As IntPtr) As IntPtr
        End Function
        <DllImport("user32")> Private Shared Function DestroyWindow(window As IntPtr) As Boolean
        End Function
        <DllImport("user32")> Private Shared Function GetDC(window As IntPtr) As IntPtr
        End Function
        <DllImport("user32")> Private Shared Function ReleaseDC(window As IntPtr, device As IntPtr) As Integer
        End Function
        <DllImport("gdi32")> Private Shared Function ChoosePixelFormat(device As IntPtr, ByRef format As PixelFormat) As Integer
        End Function
        <DllImport("gdi32")> Private Shared Function SetPixelFormat(device As IntPtr, index As Integer, ByRef format As PixelFormat) As Boolean
        End Function
        <DllImport("opengl32")> Private Shared Function wglCreateContext(device As IntPtr) As IntPtr
        End Function
        <DllImport("opengl32")> Private Shared Function wglMakeCurrent(device As IntPtr, context As IntPtr) As Boolean
        End Function
        <DllImport("opengl32")> Private Shared Function wglDeleteContext(context As IntPtr) As Boolean
        End Function
        <DllImport("opengl32")> Private Shared Function wglGetProcAddress(<MarshalAs(UnmanagedType.LPStr)> name As String) As IntPtr
        End Function

        <DllImport("opengl32")> Private Shared Function glGetString(name As Integer) As IntPtr
        End Function
        <DllImport("opengl32")> Private Shared Function glGetError() As Integer
        End Function
        <DllImport("opengl32", EntryPoint:="glClear")> Public Shared Sub Clear(buffers As Integer)
        End Sub
        <DllImport("opengl32", EntryPoint:="glEnable")> Public Shared Sub Enable(ability As Integer)
        End Sub
        <DllImport("opengl32", EntryPoint:="glDisable")> Public Shared Sub Disable(ability As Integer)
        End Sub
        <DllImport("opengl32", EntryPoint:="glPolygonOffset")> Public Shared Sub PolygonOffset(factor As Single, units As Single)
        End Sub
        <DllImport("opengl32", EntryPoint:="glFinish")> Public Shared Sub Finish()
        End Sub
        <DllImport("opengl32")> Private Shared Sub glViewport(x As Integer, y As Integer, width As Integer, height As Integer)
        End Sub
        <DllImport("opengl32")> Private Shared Sub glGenTextures(count As Integer, ByRef id As UInteger)
        End Sub
        <DllImport("opengl32")> Private Shared Sub glBindTexture(target As Integer, id As UInteger)
        End Sub
        <DllImport("opengl32")> Private Shared Sub glTexImage2D(target As Integer, level As Integer, innerFormat As Integer, width As Integer, height As Integer, border As Integer, format As Integer, type As Integer, data As IntPtr)
        End Sub
        <DllImport("opengl32")> Private Shared Sub glTexParameteri(target As Integer, name As Integer, value As Integer)
        End Sub
        <DllImport("opengl32")> Private Shared Sub glDrawBuffer(mode As Integer)
        End Sub
        <DllImport("opengl32")> Private Shared Sub glReadBuffer(mode As Integer)
        End Sub
        <DllImport("opengl32")> Private Shared Sub glReadPixels(x As Integer, y As Integer, width As Integer, height As Integer, format As Integer, type As Integer, data As Integer())
        End Sub

        Private Delegate Sub CallId(id As UInteger)
        Private Delegate Sub CallInteger(value As Integer)
        Private Delegate Sub CreateIds(count As Integer, ByRef id As UInteger)
        Private Delegate Sub BindId(target As Integer, id As UInteger)
        Private Delegate Sub AttachTexture(target As Integer, attachment As Integer, textureTarget As Integer, id As UInteger, level As Integer)
        Private Delegate Function CheckTarget(target As Integer) As Integer
        Private Delegate Sub SetBuffers(count As Integer, buffers As Integer())
        Private Delegate Sub CopyArea(x0 As Integer, y0 As Integer, x1 As Integer, y1 As Integer, toX0 As Integer, toY0 As Integer, toX1 As Integer, toY1 As Integer, mask As Integer, filter As Integer)
        Private Delegate Function CreateShaderCall(type As Integer) As UInteger
        Private Delegate Function CreateProgramCall() As UInteger
        Private Delegate Sub SetSource(shader As UInteger, count As Integer, ByRef text As IntPtr, lengths As IntPtr)
        Private Delegate Sub ReadState(id As UInteger, name As Integer, ByRef value As Integer)
        Private Delegate Sub ReadLog(id As UInteger, size As Integer, ByRef length As Integer, text As Byte())
        Private Delegate Sub AttachShaderCall(program As UInteger, shader As UInteger)
        Private Delegate Function FindUniform(program As UInteger, name As Byte()) As Integer
        Private Delegate Sub SetInteger(place As Integer, value As Integer)
        Private Delegate Sub SetSingle(place As Integer, value As Single)
        Private Delegate Sub SetVector(place As Integer, x As Single, y As Single, z As Single)
        Private Delegate Sub SetMatrix(place As Integer, count As Integer, transpose As Byte, ByRef value As Matrix4x4)
        Private Delegate Sub DrawInstancedCall(mode As Integer, first As Integer, count As Integer, instances As Integer)

        Private ReadOnly _window As IntPtr
        Private ReadOnly _device As IntPtr
        Private ReadOnly _context As IntPtr
        Private ReadOnly _bindFramebuffer As BindId
        Private ReadOnly _createFramebuffers As CreateIds
        Private ReadOnly _attachTexture As AttachTexture
        Private ReadOnly _checkFramebuffer As CheckTarget
        Private ReadOnly _drawBuffers As SetBuffers
        Private ReadOnly _blit As CopyArea
        Private ReadOnly _activeTexture As CallInteger
        Private ReadOnly _generateMipmap As CallInteger
        Private ReadOnly _createShader As CreateShaderCall
        Private ReadOnly _shaderSource As SetSource
        Private ReadOnly _compileShader As CallId
        Private ReadOnly _readShader As ReadState
        Private ReadOnly _readShaderLog As ReadLog
        Private ReadOnly _createProgram As CreateProgramCall
        Private ReadOnly _attachShader As AttachShaderCall
        Private ReadOnly _linkProgram As CallId
        Private ReadOnly _readProgram As ReadState
        Private ReadOnly _readProgramLog As ReadLog
        Private ReadOnly _useProgram As CallId
        Private ReadOnly _findUniform As FindUniform
        Private ReadOnly _setInteger As SetInteger
        Private ReadOnly _setSingle As SetSingle
        Private ReadOnly _setVector As SetVector
        Private ReadOnly _setMatrix As SetMatrix
        Private ReadOnly _drawInstanced As DrawInstancedCall

        ''' <summary>The graphics card that does the drawing, chosen by Windows.</summary>
        Public ReadOnly Property Renderer As String

        Public Sub New()
            Const Supported As Integer = &H4 Or &H20 Or &H1 ' window, OpenGL, two buffers
            Try
                _window = CreateWindowExW(0, "STATIC", "", 0, 0, 0, 16, 16, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero)
                _device = GetDC(_window)
                Dim format As New PixelFormat() With {.Size = CShort(Marshal.SizeOf(Of PixelFormat)()), .Version = 1, .Flags = Supported, .ColorBits = 32}
                If Not SetPixelFormat(_device, ChoosePixelFormat(_device, format), format) Then Throw New GraphicsException("OpenGL: SetPixelFormat")
                _context = wglCreateContext(_device)
                If _context = IntPtr.Zero OrElse Not wglMakeCurrent(_device, _context) Then Throw New GraphicsException("OpenGL: wglCreateContext")
                Renderer = ReadText(&H1F01)

                _bindFramebuffer = Load(Of BindId)("glBindFramebuffer")
                _createFramebuffers = Load(Of CreateIds)("glGenFramebuffers")
                _attachTexture = Load(Of AttachTexture)("glFramebufferTexture2D")
                _checkFramebuffer = Load(Of CheckTarget)("glCheckFramebufferStatus")
                _drawBuffers = Load(Of SetBuffers)("glDrawBuffers")
                _blit = Load(Of CopyArea)("glBlitFramebuffer")
                _activeTexture = Load(Of CallInteger)("glActiveTexture")
                _generateMipmap = Load(Of CallInteger)("glGenerateMipmap")
                _createShader = Load(Of CreateShaderCall)("glCreateShader")
                _shaderSource = Load(Of SetSource)("glShaderSource")
                _compileShader = Load(Of CallId)("glCompileShader")
                _readShader = Load(Of ReadState)("glGetShaderiv")
                _readShaderLog = Load(Of ReadLog)("glGetShaderInfoLog")
                _createProgram = Load(Of CreateProgramCall)("glCreateProgram")
                _attachShader = Load(Of AttachShaderCall)("glAttachShader")
                _linkProgram = Load(Of CallId)("glLinkProgram")
                _readProgram = Load(Of ReadState)("glGetProgramiv")
                _readProgramLog = Load(Of ReadLog)("glGetProgramInfoLog")
                _useProgram = Load(Of CallId)("glUseProgram")
                _findUniform = Load(Of FindUniform)("glGetUniformLocation")
                _setInteger = Load(Of SetInteger)("glUniform1i")
                _setSingle = Load(Of SetSingle)("glUniform1f")
                _setVector = Load(Of SetVector)("glUniform3f")
                _setMatrix = Load(Of SetMatrix)("glUniformMatrix4fv")
                _drawInstanced = Load(Of DrawInstancedCall)("glDrawArraysInstanced")

                ' The shapes are made in the shaders, but OpenGL still asks for an (empty) list of points.
                Dim points As UInteger
                Load(Of CreateIds)("glGenVertexArrays")(1, points)
                Load(Of CallId)("glBindVertexArray")(points)
            Catch
                Dispose()
                Throw
            End Try
        End Sub

        Private Shared Function Load(Of T As Class)(name As String) As T
            Dim address = wglGetProcAddress(name)
            If address = IntPtr.Zero Then Throw New GraphicsException($"OpenGL 3.3: {name}")
            Return DirectCast(DirectCast(Marshal.GetDelegateForFunctionPointer(address, GetType(T)), Object), T)
        End Function

        Private Shared Function ReadText(name As Integer) As String
            Return If(Marshal.PtrToStringAnsi(glGetString(name)), "")
        End Function

        Public Shared Sub CheckErrors(place As String)
            Dim code = glGetError()
            If code <> 0 Then Throw New GraphicsException($"OpenGL {code:X} ({place})")
        End Sub

        ' ----- Programs for the graphics card -----

        Public Function CreateProgram(vertexSource As String, fragmentSource As String) As UInteger
            Dim program = _createProgram()
            For Each part In {(&H8B31, vertexSource), (&H8B30, fragmentSource)}
                Dim shader = _createShader(part.Item1)
                Dim text = Marshal.StringToHGlobalAnsi("#version 330 core" & vbLf & part.Item2)
                _shaderSource(shader, 1, text, IntPtr.Zero)
                Marshal.FreeHGlobal(text)
                _compileShader(shader)
                ThrowIfFailed(shader, &H8B81, _readShader, _readShaderLog)
                _attachShader(program, shader)
            Next
            _linkProgram(program)
            ThrowIfFailed(program, &H8B82, _readProgram, _readProgramLog)
            Return program
        End Function

        Private Shared Sub ThrowIfFailed(id As UInteger, state As Integer, read As ReadState, readLog As ReadLog)
            Dim value As Integer
            read(id, state, value)
            If value <> 0 Then Return
            Dim text(4095) As Byte
            Dim length As Integer
            readLog(id, text.Length, length, text)
            Throw New GraphicsException(Encoding.ASCII.GetString(text, 0, Math.Clamp(length, 0, text.Length)))
        End Sub

        Public Sub Use(program As UInteger)
            _useProgram(program)
        End Sub

        Public Sub SetValue(program As UInteger, name As String, value As Integer)
            _setInteger(GetPlace(program, name), value)
        End Sub
        Public Sub SetValue(program As UInteger, name As String, value As Single)
            _setSingle(GetPlace(program, name), value)
        End Sub
        Public Sub SetValue(program As UInteger, name As String, value As Vector3)
            _setVector(GetPlace(program, name), value.X, value.Y, value.Z)
        End Sub
        Public Sub SetValue(program As UInteger, name As String, value As Matrix4x4)
            _setMatrix(GetPlace(program, name), 1, 0, value)
        End Sub

        Private Function GetPlace(program As UInteger, name As String) As Integer
            Return _findUniform(program, Encoding.ASCII.GetBytes(name & vbNullChar))
        End Function

        Public Sub Draw(points As Integer, Optional copies As Integer = 1)
            _drawInstanced(Triangles, 0, points, copies)
        End Sub

        ' ----- Pictures in the graphics memory -----

        Public Function CreateColorTexture(width As Integer, height As Integer, Optional isHdr As Boolean = True, Optional hasSmallerCopies As Boolean = False) As UInteger
            Dim id = CreateTexture(If(isHdr, Rgba16F, Rgba8), width, height, &H1908, &H1401)
            glTexParameteri(Texture2D, &H2801, If(hasSmallerCopies, &H2703, Linear))
            Return id
        End Function

        ''' <param name="isShadow">Lets the graphics card compare depths by itself when reading.</param>
        Public Function CreateDepthTexture(width As Integer, height As Integer, isShadow As Boolean) As UInteger
            Dim id = CreateTexture(Depth32F, width, height, &H1902, &H1406)
            If isShadow Then glTexParameteri(Texture2D, &H884C, &H884E)
            If Not isShadow Then
                glTexParameteri(Texture2D, &H2800, &H2600)
                glTexParameteri(Texture2D, &H2801, &H2600)
            End If
            Return id
        End Function

        Private Shared Function CreateTexture(innerFormat As Integer, width As Integer, height As Integer, format As Integer, type As Integer) As UInteger
            Dim id As UInteger
            glGenTextures(1, id)
            glBindTexture(Texture2D, id)
            glTexImage2D(Texture2D, 0, innerFormat, width, height, 0, format, type, IntPtr.Zero)
            glTexParameteri(Texture2D, &H2800, Linear)
            glTexParameteri(Texture2D, &H2801, Linear)
            glTexParameteri(Texture2D, &H2802, &H812F)
            glTexParameteri(Texture2D, &H2803, &H812F)
            Return id
        End Function

        Public Sub BindTexture(slot As Integer, id As UInteger)
            _activeTexture(&H84C0 + slot)
            glBindTexture(Texture2D, id)
        End Sub

        Public Sub CreateSmallerCopies(id As UInteger)
            BindTexture(0, id)
            _generateMipmap(Texture2D)
        End Sub

        ''' <summary>Something that can be drawn into. 0 as depth means none.</summary>
        Public Function CreateTarget(depth As UInteger, ParamArray colors As UInteger()) As UInteger
            Dim id As UInteger
            _createFramebuffers(1, id)
            _bindFramebuffer(Framebuffer, id)
            For index = 0 To colors.Length - 1
                _attachTexture(Framebuffer, &H8CE0 + index, Texture2D, colors(index), 0)
            Next
            If depth <> 0 Then _attachTexture(Framebuffer, &H8D00, Texture2D, depth, 0)
            If colors.Length = 0 Then
                glDrawBuffer(0)
                glReadBuffer(0)
            Else
                _drawBuffers(colors.Length, Enumerable.Range(&H8CE0, colors.Length).ToArray())
            End If
            Dim state = _checkFramebuffer(Framebuffer)
            If state <> &H8CD5 Then Throw New GraphicsException($"OpenGL: target {state:X}")
            Return id
        End Function

        Public Sub UseTarget(id As UInteger, width As Integer, height As Integer)
            _bindFramebuffer(Framebuffer, id)
            glViewport(0, 0, width, height)
        End Sub

        ''' <summary>Copies a target into a smaller one and turns it over, because OpenGL counts lines from the bottom.</summary>
        Public Sub CopyFlipped(source As UInteger, width As Integer, height As Integer, target As UInteger, targetWidth As Integer, targetHeight As Integer)
            _bindFramebuffer(ReadFramebuffer, source)
            _bindFramebuffer(DrawFramebuffer, target)
            _blit(0, 0, width, height, 0, targetHeight, targetWidth, 0, ColorBuffer, Linear)
        End Sub

        Public Sub ReadPixels(target As UInteger, width As Integer, height As Integer, pixels As Integer())
            _bindFramebuffer(Framebuffer, target)
            glReadPixels(0, 0, width, height, &H80E1, &H1401, pixels)
        End Sub

        ''' <summary>Also frees everything that was created in the graphics memory.</summary>
        Public Sub Dispose() Implements IDisposable.Dispose
            If _context <> IntPtr.Zero Then
                wglMakeCurrent(IntPtr.Zero, IntPtr.Zero)
                wglDeleteContext(_context)
            End If
            If _device <> IntPtr.Zero Then ReleaseDC(_window, _device)
            If _window <> IntPtr.Zero Then DestroyWindow(_window)
        End Sub
    End Class
End Namespace
