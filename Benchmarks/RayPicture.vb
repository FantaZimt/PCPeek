Imports System.Numerics
Imports System.Threading
Imports PCPeek.Models

Namespace Benchmarks
    ''' <summary>
    ''' The picture of the CPU test. It is complete from the start, first as a coarse mosaic, and gets sharper and clearer
    ''' everywhere at once. All threads work on it together, each on a small piece of its own.
    ''' </summary>
    Friend NotInheritable Class RayPicture
        Private Const Width As Integer = BenchmarkPreview.Width
        Private Const Height As Integer = BenchmarkPreview.Height
        ''' <summary>In the stress test the picture starts again after this many passes.</summary>
        Private Const PassesPerPicture As Integer = 96
        Private Const StripHeight As Integer = 16
        Private Const Strips As Integer = Height \ StripHeight
        ' Jumps through the lines without leaving one out. Otherwise the progress would be visible as a moving edge.
        Private Const RowJump As Integer = 263
        Private Const StripJump As Integer = 17
        Private Const PiecesPerPicture As Integer = 4 * Strips + PassesPerPicture * Height

        Private Shared ReadOnly BlockSizes As Integer() = {16, 8, 4, 2}

        Private ReadOnly _preview As BenchmarkPreview
        Private ReadOnly _isStressTest As Boolean
        Private ReadOnly _sums(Width * Height - 1) As Vector3
        Private ReadOnly _counts(Height - 1) As Integer
        ' Number of the picture a line or strip belongs to. Late threads must not draw into a newer one.
        Private ReadOnly _rowPictures(Height - 1) As Integer
        Private ReadOnly _stripPictures(Strips - 1) As Integer
        Private ReadOnly _stripBlocks(Strips - 1) As Integer
        Private ReadOnly _locks As Object() = Enumerable.Range(0, Strips).Select(Function(index) New Object()).ToArray()
        Private ReadOnly _checksums As ULong()
        Private _next As Long = -1
        Private _errors As Integer

        ''' <param name="isStressTest">Draws the picture again and again and checks whether the results stay the same.</param>
        Public Sub New(preview As BenchmarkPreview, isStressTest As Boolean)
            _preview = preview
            _isStressTest = isStressTest
            If isStressTest Then _checksums = New ULong(PassesPerPicture * Height - 1) {}
            Array.Fill(_rowPictures, -1)
            Array.Fill(_stripPictures, -1)
            preview.Clear()
        End Sub

        ''' <summary>How often the processor calculated something different than before. Anything but 0 means it is not stable.</summary>
        Public ReadOnly Property Errors As Integer
            Get
                Return Volatile.Read(_errors)
            End Get
        End Property

        ''' <summary>Calculates the next piece. Takes a few milliseconds.</summary>
        Public Sub RenderNext(tracer As RayTracer)
            Dim number = Interlocked.Increment(_next)
            Dim picture = If(_isStressTest, CInt(number \ PiecesPerPicture), 0)
            Dim piece = CInt(number - CLng(picture) * PiecesPerPicture)
            If piece < BlockSizes.Length * Strips Then
                RenderStrip(tracer, picture, (piece Mod Strips) * StripJump Mod Strips, BlockSizes(piece \ Strips))
            Else
                piece -= BlockSizes.Length * Strips
                RenderRow(tracer, picture, (piece Mod Height) * RowJump Mod Height, piece \ Height)
            End If
            _preview.MarkChanged()
        End Sub

        ' Mosaic: a few rays for a whole block of pixels, the larger the block, the more.
        Private Sub RenderStrip(tracer As RayTracer, picture As Integer, strip As Integer, block As Integer)
            Dim top = strip * StripHeight
            Dim colors((Width \ block) * (StripHeight \ block) - 1) As Integer
            For index = 0 To colors.Length - 1
                Dim column = index Mod (Width \ block)
                Dim row = index \ (Width \ block)
                Dim sum = Vector3.Zero
                For pass = 0 To block - 1
                    sum += tracer.RenderSample(column * block + block \ 2, top + row * block + block \ 2, pass)
                Next
                colors(index) = RayTracer.ToPixel(sum / block)
            Next
            SyncLock _locks(strip)
                If _stripPictures(strip) > picture OrElse (_stripPictures(strip) = picture AndAlso _stripBlocks(strip) < block) Then Return
                _stripPictures(strip) = picture
                _stripBlocks(strip) = block
                For y = top To top + StripHeight - 1
                    If _rowPictures(y) >= picture Then Continue For
                    For x = 0 To Width - 1
                        _preview.Pixels(y * Width + x) = colors(((y - top) \ block) * (Width \ block) + x \ block)
                    Next
                Next
            End SyncLock
        End Sub

        ' One more ray for every pixel of a line. The picture shows the average of all rays so far.
        Private Sub RenderRow(tracer As RayTracer, picture As Integer, y As Integer, pass As Integer)
            Dim line = tracer.Line
            RenderLine(tracer, line, y, pass)
            If _isStressTest Then CheckLine(tracer, line, y, pass)
            SyncLock _locks(y \ StripHeight)
                If _rowPictures(y) > picture Then Return
                If _rowPictures(y) < picture Then
                    _rowPictures(y) = picture
                    _counts(y) = 0
                    Array.Clear(_sums, y * Width, Width)
                End If
                _counts(y) += 1
                For x = 0 To Width - 1
                    _sums(y * Width + x) += line(x)
                    _preview.Pixels(y * Width + x) = RayTracer.ToPixel(_sums(y * Width + x) / _counts(y))
                Next
            End SyncLock
        End Sub

        Private Shared Sub RenderLine(tracer As RayTracer, line As Vector3(), y As Integer, pass As Integer)
            For x = 0 To Width - 1
                line(x) = tracer.RenderSample(x, y, pass)
            Next
        End Sub

        Private Sub CheckLine(tracer As RayTracer, line As Vector3(), y As Integer, pass As Integer)
            Dim place = pass * Height + y
            Dim checksum = GetChecksum(line)
            Dim expected = Interlocked.CompareExchange(_checksums(place), checksum, 0UL)
            If expected = 0UL OrElse expected = checksum Then Return
            ' Once more, to find out which of the two was wrong.
            RenderLine(tracer, line, y, pass)
            Dim repeated = GetChecksum(line)
            If repeated = checksum Then
                ' .NET improves its code during the first seconds, which may change the last digit. That is not a fault of the processor.
                Interlocked.Exchange(_checksums(place), checksum)
            Else
                Interlocked.Increment(_errors)
            End If
        End Sub

        ''' <summary>Never 0, because that stands for "not calculated yet".</summary>
        Private Shared Function GetChecksum(line As Vector3()) As ULong
            Dim sum = 1UL
            For Each color In line
                sum = BitOperations.RotateLeft(sum, 9) Xor BitConverter.SingleToUInt32Bits(color.X)
                sum = BitOperations.RotateLeft(sum, 9) Xor BitConverter.SingleToUInt32Bits(color.Y)
                sum = BitOperations.RotateLeft(sum, 9) Xor BitConverter.SingleToUInt32Bits(color.Z)
            Next
            Return If(sum = 0UL, 1UL, sum)
        End Function
    End Class
End Namespace
