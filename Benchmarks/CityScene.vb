Imports System.Numerics
Imports PCPeek.Models

Namespace Benchmarks
    ''' <summary>A flight through a city at dusk, drawn by the graphics card with the same techniques as in games.</summary>
    Friend NotInheritable Class CityScene
        Implements IDisposable

        ''' <summary>Always the same, no matter how large the window is. Otherwise results could not be compared.</summary>
        Public Const Width As Integer = 2560
        Public Const Height As Integer = 1440
        Private Const ShadowSize As Integer = 4096
        ''' <summary>The city never ends, but very far out the numbers get too large to be exact. Then the flight starts again.</summary>
        Public Const LongestFlight As Double = 600
        ' Seconds for going up and down once.
        Private Const WaveSeconds As Single = 20

        Private Shared ReadOnly Sun As Vector3 = Vector3.Normalize(New Vector3(0.3F, 0.27F, -1))

        Private ReadOnly _gl As New OpenGl()
        Private ReadOnly _houses, _vehicles, _ground, _houseShadow, _vehicleShadow, _effects, _final As UInteger
        Private ReadOnly _shadowMap, _depth, _color, _surface, _lit As UInteger
        Private ReadOnly _shadowTarget, _sceneTarget, _litTarget, _finalTarget, _previewTarget As UInteger

        Public ReadOnly Property Renderer As String
            Get
                Return _gl.Renderer
            End Get
        End Property

        Public Sub New()
            Try
                _houses = _gl.CreateProgram(CityShaders.HouseVertex, CityShaders.HouseFragment)
                _vehicles = _gl.CreateProgram(CityShaders.VehicleVertex, CityShaders.VehicleFragment)
                _ground = _gl.CreateProgram(CityShaders.GroundVertex, CityShaders.GroundFragment)
                _houseShadow = _gl.CreateProgram(CityShaders.HouseVertex, CityShaders.ShadowFragment)
                _vehicleShadow = _gl.CreateProgram(CityShaders.VehicleVertex, CityShaders.ShadowFragment)
                _effects = _gl.CreateProgram(CityShaders.ScreenVertex, CityShaders.EffectsFragment)
                _final = _gl.CreateProgram(CityShaders.ScreenVertex, CityShaders.FinalFragment)

                _shadowMap = _gl.CreateDepthTexture(ShadowSize, ShadowSize, True)
                _depth = _gl.CreateDepthTexture(Width, Height, False)
                _color = _gl.CreateColorTexture(Width, Height)
                _surface = _gl.CreateColorTexture(Width, Height)
                _lit = _gl.CreateColorTexture(Width, Height, hasSmallerCopies:=True)
                _shadowTarget = _gl.CreateTarget(_shadowMap)
                _sceneTarget = _gl.CreateTarget(_depth, _color, _surface)
                _litTarget = _gl.CreateTarget(0, _lit)
                _finalTarget = _gl.CreateTarget(0, _gl.CreateColorTexture(Width, Height, isHdr:=False))
                _previewTarget = _gl.CreateTarget(0, _gl.CreateColorTexture(BenchmarkPreview.Width, BenchmarkPreview.Height, isHdr:=False))
                DrawFrame(0)
                OpenGl.CheckErrors("city")
            Catch
                Dispose()
                Throw
            End Try
        End Sub

        ''' <summary>Draws one frame and waits until the graphics card is done.</summary>
        ''' <param name="seconds">Position in the flight.</param>
        Public Sub DrawFrame(seconds As Double)
            Dim time = CSng(seconds)
            Dim camera As New Vector3(MathF.Sin(time * 0.35F) * 2.4F, 8 + MathF.Sin(time * MathF.Tau / WaveSeconds) * 4.2F, -time * 15)
            Dim target = camera + New Vector3(MathF.Sin(time * 0.35F + 1) * 1.6F, -0.9F - MathF.Sin(time * MathF.Tau / WaveSeconds) * 1.1F, -14)
            Dim up = Vector3.Normalize(New Vector3(MathF.Sin(time * 0.35F + 1.2F) * 0.06F, 1, 0))
            Dim view = Matrix4x4.CreateLookAt(camera, target, up) * CreatePerspective(1.08F, CSng(Width / Height), 0.3F, 900)
            Dim inverse As Matrix4x4
            Matrix4x4.Invert(view, inverse)
            ' Shadows cover the part of the city ahead. Moving in whole steps keeps their edges from flickering.
            Dim middle As New Vector3(0, 0, MathF.Floor((camera.Z - 90) / 15) * 15)
            Dim sunView = Matrix4x4.CreateLookAt(middle + Sun * 300, middle, Vector3.UnitY) * CreateOrthographic(150, 110, 1, 620)

            OpenGl.Enable(OpenGl.DepthTest)
            _gl.UseTarget(_shadowTarget, ShadowSize, ShadowSize)
            OpenGl.Clear(OpenGl.DepthBuffer)
            OpenGl.Enable(OpenGl.PolygonOffsetFill)
            OpenGl.PolygonOffset(2, 4)
            DrawObjects(_houseShadow, _vehicleShadow, sunView, sunView, camera, time)
            OpenGl.Disable(OpenGl.PolygonOffsetFill)

            _gl.UseTarget(_sceneTarget, Width, Height)
            OpenGl.Clear(OpenGl.ColorBuffer Or OpenGl.DepthBuffer)
            _gl.BindTexture(3, _shadowMap)
            DrawObjects(_houses, _vehicles, view, sunView, camera, time)
            Prepare(_ground, view, sunView, camera, time)
            _gl.Draw(6)

            OpenGl.Disable(OpenGl.DepthTest)
            _gl.UseTarget(_litTarget, Width, Height)
            _gl.BindTexture(0, _color)
            _gl.BindTexture(1, _surface)
            _gl.BindTexture(2, _depth)
            Prepare(_effects, view, sunView, camera, time)
            _gl.SetValue(_effects, "uColor", 0)
            _gl.SetValue(_effects, "uSurface", 1)
            _gl.SetValue(_effects, "uDepth", 2)
            _gl.SetValue(_effects, "uInverse", inverse)
            _gl.Draw(3)

            _gl.CreateSmallerCopies(_lit)
            _gl.UseTarget(_finalTarget, Width, Height)
            _gl.Use(_final)
            _gl.SetValue(_final, "uColor", 0)
            _gl.Draw(3)
            OpenGl.Finish()
        End Sub

        Private Sub DrawObjects(houses As UInteger, vehicles As UInteger, view As Matrix4x4, sunView As Matrix4x4, camera As Vector3, time As Single)
            Prepare(houses, view, sunView, camera, time)
            _gl.Draw(CityShaders.CubePoints, CityShaders.GridSize * CityShaders.GridSize * CityShaders.BlocksPerHouse)
            Prepare(vehicles, view, sunView, camera, time)
            _gl.Draw(CityShaders.SpherePoints, CityShaders.VehicleCount)
        End Sub

        Private Sub Prepare(program As UInteger, view As Matrix4x4, sunView As Matrix4x4, camera As Vector3, time As Single)
            _gl.Use(program)
            _gl.SetValue(program, "uView", view)
            _gl.SetValue(program, "uSunView", sunView)
            _gl.SetValue(program, "uCamera", camera)
            _gl.SetValue(program, "uTime", time)
            _gl.SetValue(program, "uSun", Sun)
            _gl.SetValue(program, "uShadow", 3)
        End Sub

        ''' <summary>Fetches the last frame in a smaller size for the page.</summary>
        Public Sub CopyTo(preview As BenchmarkPreview)
            _gl.CopyFlipped(_finalTarget, Width, Height, _previewTarget, BenchmarkPreview.Width, BenchmarkPreview.Height)
            _gl.ReadPixels(_previewTarget, BenchmarkPreview.Width, BenchmarkPreview.Height, preview.Pixels)
            preview.MarkChanged()
        End Sub

        ' The ones in System.Numerics are made for Direct3D, where depth starts at 0 instead of -1.
        Private Shared Function CreatePerspective(angle As Single, aspect As Single, near As Single, far As Single) As Matrix4x4
            Dim scale = 1 / MathF.Tan(angle / 2)
            Return New Matrix4x4(scale / aspect, 0, 0, 0, 0, scale, 0, 0, 0, 0, (far + near) / (near - far), -1, 0, 0, 2 * far * near / (near - far), 0)
        End Function

        Private Shared Function CreateOrthographic(halfWidth As Single, halfHeight As Single, near As Single, far As Single) As Matrix4x4
            Return New Matrix4x4(1 / halfWidth, 0, 0, 0, 0, 1 / halfHeight, 0, 0, 0, 0, 2 / (near - far), 0, 0, 0, (far + near) / (near - far), 1)
        End Function

        Public Sub Dispose() Implements IDisposable.Dispose
            _gl?.Dispose()
        End Sub
    End Class
End Namespace
