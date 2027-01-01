Imports System.Numerics

Namespace Benchmarks
    Friend Enum SurfaceKind As Byte
        Matte
        Polished
        Metal
        Glass
        Light
    End Enum

    ''' <summary>The objects in the picture of the CPU test. Always the same, so every run does the same work.</summary>
    Friend NotInheritable Class RayScene
        ''' <summary>A box around several spheres. Skipping whole boxes saves testing every sphere.</summary>
        Friend Structure Node
            Public Lowest As Vector3
            ''' <summary>First sphere of a leaf, otherwise the second child. The first child always follows directly.</summary>
            Public First As Integer
            Public Highest As Vector3
            ''' <summary>0 for boxes that contain further boxes.</summary>
            Public Count As Integer
        End Structure

        Friend Structure Sphere
            Public Center As Vector3
            Public Radius As Single
            Public Color As Vector3
            Public Roughness As Single
            Public Kind As SurfaceKind
        End Structure

        Private Const SpheresPerLeaf As Integer = 2

        Public ReadOnly Spheres As Sphere()
        Public ReadOnly Nodes As Node()

        Public Sub New()
            Dim items As New List(Of Sphere) From {
                Create(0, 1.35F, 0, 1.35F, SurfaceKind.Glass, 1, 1, 1),
                Create(-3.1F, 1.15F, -0.7F, 1.15F, SurfaceKind.Metal, 1, 0.56F, 0.27F, 0.04F),
                Create(3.0F, 1.1F, -0.5F, 1.1F, SurfaceKind.Polished, 0.05F, 0.16F, 0.32F),
                Create(0.9F, 1.7F, -4.6F, 1.7F, SurfaceKind.Metal, 0.85F, 0.88F, 0.92F, 0.12F),
                Create(-5.2F, 1.5F, -4.4F, 1.5F, SurfaceKind.Polished, 0.45F, 0.06F, 0.03F)
            }
            Dim large = items.ToList()
            ' A fixed seed: looks random, but is the same everywhere.
            Dim random As New Random(11)
            For row = -11 To 5
                For column = -11 To 11
                    Dim radius = 0.16F + 0.15F * random.NextSingle()
                    Dim x = column * 0.85F + 0.5F * random.NextSingle()
                    Dim z = row * 0.85F + 0.5F * random.NextSingle()
                    Dim choice = random.NextSingle()
                    Dim tone = random.NextSingle()
                    Dim place As New Vector3(x, radius, z)
                    If large.Any(Function(item) Vector3.Distance(item.Center, place) < item.Radius + radius + 0.05F) Then Continue For
                    If choice < 0.07F Then
                        items.Add(Create(x, radius, z, radius, SurfaceKind.Light, 9, 3.4F, 0.9F))
                    ElseIf choice < 0.12F Then
                        items.Add(Create(x, radius, z, radius, SurfaceKind.Light, 0.8F, 3.4F, 6.5F))
                    ElseIf choice < 0.3F Then
                        items.Add(Create(x, radius, z, radius, SurfaceKind.Glass, 1, 1, 1))
                    ElseIf choice < 0.55F Then
                        items.Add(Create(x, radius, z, radius, SurfaceKind.Metal, 0.6F + 0.4F * tone, 0.65F, 1 - 0.5F * tone, 0.2F * tone))
                    Else
                        items.Add(Create(x, radius, z, radius, SurfaceKind.Polished, If(tone < 0.5F, 0.7F, 0.03F), If(tone < 0.5F, 0.1F + 0.35F * tone, 0.1F + 0.2F * tone), If(tone < 0.5F, 0.02F, 0.4F)))
                    End If
                Next
            Next
            Spheres = items.ToArray()
            Dim built As New List(Of Node)()
            Build(built, 0, Spheres.Length)
            Nodes = built.ToArray()
        End Sub

        Private Shared Function Create(x As Single, y As Single, z As Single, radius As Single, kind As SurfaceKind,
                                       red As Single, green As Single, blue As Single, Optional roughness As Single = 0) As Sphere
            Return New Sphere() With {.Center = New Vector3(x, y, z), .Radius = radius, .Kind = kind, .Color = New Vector3(red, green, blue), .Roughness = roughness}
        End Function

        ' Splits the spheres in halves along the longest side, again and again.
        Private Sub Build(built As List(Of Node), first As Integer, count As Integer)
            Dim lowest = New Vector3(Single.MaxValue)
            Dim highest = New Vector3(Single.MinValue)
            For index = first To first + count - 1
                lowest = Vector3.Min(lowest, Spheres(index).Center - New Vector3(Spheres(index).Radius))
                highest = Vector3.Max(highest, Spheres(index).Center + New Vector3(Spheres(index).Radius))
            Next
            Dim position = built.Count
            Dim node As New Node() With {.Lowest = lowest, .Highest = highest, .First = first, .Count = count}
            built.Add(node)
            If count <= SpheresPerLeaf Then Return

            Dim size = highest - lowest
            Dim sorted = Spheres.Skip(first).Take(count)
            If size.X >= size.Y AndAlso size.X >= size.Z Then
                sorted = sorted.OrderBy(Function(item) item.Center.X)
            ElseIf size.Z >= size.Y Then
                sorted = sorted.OrderBy(Function(item) item.Center.Z)
            Else
                sorted = sorted.OrderBy(Function(item) item.Center.Y)
            End If
            sorted.ToArray().CopyTo(Spheres, first)
            Dim half = count \ 2
            Build(built, first, half)
            node.First = built.Count
            node.Count = 0
            built(position) = node
            Build(built, first + half, count - half)
        End Sub
    End Class
End Namespace
