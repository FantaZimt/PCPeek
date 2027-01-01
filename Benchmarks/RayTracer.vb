Imports System.Numerics
Imports PCPeek.Models

Namespace Benchmarks
    ''' <summary>
    ''' Calculates the picture of the CPU test by following light rays through the scene. Every thread has its own tracer.
    ''' </summary>
    Friend NotInheritable Class RayTracer
        Private Const MostBounces As Integer = 9
        Private Const Nearest As Single = 0.001F
        Private Const NoHit As Integer = -1
        Private Const FloorHit As Integer = -2
        ' A bounce costs about as much as this many boxes.
        Private Const WorkPerBounce As Integer = 10

        Private Shared ReadOnly CameraPlace As New Vector3(0, 2.5F, 9.6F)
        Private Shared ReadOnly CameraForward As Vector3 = Vector3.Normalize(New Vector3(0, 0.95F, 0) - CameraPlace)
        Private Shared ReadOnly CameraRight As Vector3 = Vector3.Normalize(Vector3.Cross(CameraForward, Vector3.UnitY))
        Private Shared ReadOnly CameraUp As Vector3 = Vector3.Cross(CameraRight, CameraForward)
        Private Const ViewSize As Single = 0.36F
        Private Shared ReadOnly WarmLight As Vector3 = Vector3.Normalize(New Vector3(-0.75F, 0.75F, 0.35F))
        Private Shared ReadOnly CoolLight As Vector3 = Vector3.Normalize(New Vector3(0.9F, 0.55F, -0.25F))

        Private ReadOnly _nodes As RayScene.Node()
        Private ReadOnly _spheres As RayScene.Sphere()
        Private ReadOnly _stack(63) As Integer
        ''' <summary>Space for one line of the picture.</summary>
        Public ReadOnly Line(BenchmarkPreview.Width - 1) As Vector3
        Private _random As UInteger = 1
        Private _work As Long

        Public Sub New(scene As RayScene)
            _nodes = scene.Nodes
            _spheres = scene.Spheres
        End Sub

        ''' <summary>
        ''' Steps done so far. Counting the steps instead of finished pixels is fairer: sky is quick, glass is slow.
        ''' </summary>
        Public ReadOnly Property Work As Long
            Get
                Return Threading.Volatile.Read(_work)
            End Get
        End Property

        ''' <summary>Follows one ray through a pixel. The same pixel and pass always give the same result.</summary>
        Public Function RenderSample(x As Integer, y As Integer, pass As Integer) As Vector3
            Dim seed = CULng(CLng(pass) * BenchmarkPreview.Width * BenchmarkPreview.Height + y * BenchmarkPreview.Width + x + 1)
            For index = 1 To 3
                ' Neighboring pixels need completely different numbers, otherwise patterns become visible.
                seed = ((seed Xor (seed >> 15)) * 2654435761UL) And &HFFFFFFFFUL
            Next
            _random = CUInt(seed Or 1UL)
            Dim u = ((x + NextRandom()) * 2 - BenchmarkPreview.Width) / BenchmarkPreview.Height * ViewSize
            Dim v = (BenchmarkPreview.Height - (y + NextRandom()) * 2) / BenchmarkPreview.Height * ViewSize
            Dim light = Trace(CameraPlace, Vector3.Normalize(CameraForward + CameraRight * u + CameraUp * v))
            ' Cuts off single extremely bright rays, which would stay visible as white dots.
            Return Vector3.Min(light, New Vector3(12))
        End Function

        Private Function Trace(origin As Vector3, direction As Vector3) As Vector3
            Dim light = Vector3.Zero
            Dim share = Vector3.One
            For bounce = 0 To MostBounces
                Dim distance = Single.MaxValue
                Dim hit = FindHit(origin, direction, distance)
                If hit = NoHit Then Return light + share * GetSky(direction)

                Dim place = origin + direction * distance
                Dim normal As Vector3
                Dim color As Vector3
                Dim roughness As Single
                Dim kind As SurfaceKind
                If hit = FloorHit Then
                    normal = Vector3.UnitY
                    ' Turned a little, so no edge runs exactly through the middle of the picture.
                    Dim isLight = ((CInt(Math.Floor(place.X * 0.52F + place.Z * 0.3F)) + CInt(Math.Floor(place.Z * 0.52F - place.X * 0.3F))) And 1) = 0
                    color = If(isLight, New Vector3(0.16F, 0.17F, 0.19F), New Vector3(0.045F, 0.05F, 0.06F))
                    roughness = 0.04F
                    kind = SurfaceKind.Polished
                Else
                    normal = (place - _spheres(hit).Center) / _spheres(hit).Radius
                    color = _spheres(hit).Color
                    roughness = _spheres(hit).Roughness
                    kind = _spheres(hit).Kind
                End If

                Dim cosine = -Vector3.Dot(direction, normal)
                Select Case kind
                    Case SurfaceKind.Light
                        Return light + share * color
                    Case SurfaceKind.Metal
                        direction = Vector3.Normalize(Vector3.Reflect(direction, normal) + RandomDirection() * roughness)
                        share *= color
                    Case SurfaceKind.Glass
                        Dim isInside = cosine < 0
                        If isInside Then
                            normal = -normal
                            cosine = -cosine
                        End If
                        Dim ratio = If(isInside, 1.5F, 1 / 1.5F)
                        Dim rest = 1 - ratio * ratio * (1 - cosine * cosine)
                        If rest < 0 OrElse NextRandom() < Fresnel(If(isInside, MathF.Sqrt(Math.Max(0, rest)), cosine)) Then
                            direction = Vector3.Reflect(direction, normal)
                        Else
                            direction = Vector3.Normalize(direction * ratio + normal * (ratio * cosine - MathF.Sqrt(rest)))
                        End If
                    Case Else
                        If kind = SurfaceKind.Polished AndAlso NextRandom() < Fresnel(cosine) Then
                            direction = Vector3.Normalize(Vector3.Reflect(direction, normal) + RandomDirection() * roughness)
                        Else
                            direction = Vector3.Normalize(normal + RandomDirection() * 0.999F)
                            share *= color
                        End If
                End Select
                origin = place

                ' Rays that hardly matter any more end early; the others make up for them.
                If bounce >= 3 Then
                    Dim chance = Math.Min(0.95F, Math.Max(share.X, Math.Max(share.Y, share.Z)))
                    If NextRandom() >= chance Then Return light
                    share /= chance
                End If
            Next
            Return light
        End Function

        ' The nearest object in the way of a ray.
        Private Function FindHit(origin As Vector3, direction As Vector3, ByRef distance As Single) As Integer
            Dim hit = NoHit
            If direction.Y < -0.00001F Then
                Dim toFloor = -origin.Y / direction.Y
                If toFloor > Nearest AndAlso toFloor < 60 Then
                    distance = toFloor
                    hit = FloorHit
                End If
            End If
            Dim nodes = _nodes
            Dim stack = _stack
            Dim inverse = Vector3.One / direction
            Dim steps = WorkPerBounce
            Dim depth = 1
            stack(0) = 0
            While depth > 0
                depth -= 1
                Dim position = stack(depth)
                steps += 1
                Dim first = (nodes(position).Lowest - origin) * inverse
                Dim second = (nodes(position).Highest - origin) * inverse
                Dim entries = Vector3.Min(first, second)
                Dim exits = Vector3.Max(first, second)
                Dim entry = Math.Max(Math.Max(entries.X, entries.Y), Math.Max(entries.Z, 0))
                Dim leave = Math.Min(Math.Min(exits.X, exits.Y), Math.Min(exits.Z, distance))
                If entry > leave Then Continue While
                Dim count = nodes(position).Count
                If count = 0 Then
                    stack(depth) = nodes(position).First
                    stack(depth + 1) = position + 1
                    depth += 2
                    Continue While
                End If
                For index = nodes(position).First To nodes(position).First + count - 1
                    Dim offset = origin - _spheres(index).Center
                    Dim radius = _spheres(index).Radius
                    Dim along = Vector3.Dot(offset, direction)
                    Dim inside = along * along - offset.LengthSquared() + radius * radius
                    If inside <= 0 Then Continue For
                    Dim root = MathF.Sqrt(inside)
                    Dim candidate = -along - root
                    If candidate < Nearest Then candidate = -along + root
                    If candidate > Nearest AndAlso candidate < distance Then
                        distance = candidate
                        hit = index
                    End If
                Next
            End While
            _work += steps
            Return hit
        End Function

        Private Shared Function GetSky(direction As Vector3) As Vector3
            Dim height = Math.Max(0, direction.Y)
            Dim sky = Vector3.Lerp(New Vector3(0.1F, 0.042F, 0.024F), New Vector3(0.006F, 0.011F, 0.028F), Math.Min(1, MathF.Sqrt(height) * 1.7F))
            Dim warm = Math.Clamp((Vector3.Dot(direction, WarmLight) - 0.74F) * 12, 0, 1)
            Dim cool = Math.Clamp((Vector3.Dot(direction, CoolLight) - 0.8F) * 12, 0, 1)
            Return sky + New Vector3(3.6F, 3.0F, 2.4F) * warm + New Vector3(0.8F, 1.3F, 2.1F) * cool
        End Function

        ' How much glass or polish reflects: little from the front, everything from the side.
        Private Shared Function Fresnel(cosine As Single) As Single
            Dim rest = 1 - Math.Clamp(cosine, 0, 1)
            Dim square = rest * rest
            Return 0.04F + 0.96F * square * square * rest
        End Function

        Private Function RandomDirection() As Vector3
            Dim z = NextRandom() * 2 - 1
            Dim angle = NextRandom() * MathF.Tau
            Dim radius = MathF.Sqrt(Math.Max(0, 1 - z * z))
            Dim turn = MathF.SinCos(angle)
            Return New Vector3(radius * turn.Cos, radius * turn.Sin, z)
        End Function

        ''' <summary>0 up to but not including 1.</summary>
        Private Function NextRandom() As Single
            Dim state = _random
            state = state Xor (state << 13)
            state = state Xor (state >> 17)
            state = state Xor (state << 5)
            _random = state
            Return CInt(state >> 8) * (1.0F / 16777216)
        End Function

        ''' <summary>Squeezes the brightness into what a screen can show, as blue, green, red and alpha.</summary>
        Public Shared Function ToPixel(light As Vector3) As Integer
            Dim squeezed = light * (light * 2.51F + New Vector3(0.03F)) / (light * (light * 2.43F + New Vector3(0.59F)) + New Vector3(0.14F))
            Dim color = Vector3.SquareRoot(Vector3.Clamp(squeezed, Vector3.Zero, Vector3.One)) * 255
            Return &HFF000000 Or (CInt(color.X) << 16) Or (CInt(color.Y) << 8) Or CInt(color.Z)
        End Function
    End Class
End Namespace
