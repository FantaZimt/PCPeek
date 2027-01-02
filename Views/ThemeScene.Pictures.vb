Imports System.Windows.Media.Animation
Imports System.Windows.Media.Imaging
Imports PCPeek.Services

Namespace Views
    ' One picture per special theme, and waves of light for all others. Everything is drawn from simple shapes, so it is sharp in every window size.
    Partial Class ThemeScene
        ' Every start gives the same picture.
        Private Const Seed As Integer = 7

        Private Sub Paint(width As Double, height As Double)
            Dim random As New Random(Seed)
            Select Case _theme
                Case "Lava"
                    PaintLava(width, height, random)
                Case "Candy"
                    PaintCandy(width, height, random)
                Case "Neon"
                    PaintNeon(width, height, random)
                Case "Terminal"
                    PaintTerminal(width, height, random)
                Case "Blueprint"
                    PaintBlueprint(width, height)
                Case Theme.Custom
                    PaintCustom(width, height)
                Case Else
                    PaintWaves(width, height)
            End Select
        End Sub

        ' ----- Lava: glow from below, cracks and sparks -----

        Private Sub PaintLava(width As Double, height As Double, random As Random)
            Dim hot = Appearance.Mix(_accent, Color.FromRgb(255, 190, 60), 0.45)
            Swing(AddGlow(width * 0.16, height + 30, width * 0.42, height * 0.46, _accent, 0.42), OpacityProperty, 0.6, 1, 7)
            Swing(AddGlow(width * 0.62, height + 40, width * 0.5, height * 0.4, _accent, 0.36), OpacityProperty, 1, 0.55, 9)
            Swing(AddGlow(width * 0.95, height + 10, width * 0.25, height * 0.5, hot, 0.26), OpacityProperty, 0.5, 1, 6, 0.3)

            For index = 0 To 8
                Dim crack = CreateCrack(width * (index + 0.2 + random.NextDouble() * 0.6) / 9, height, height * (0.12 + random.NextDouble() * 0.24), random)
                Dim halo = AddLine(crack, _accent, 0.16, 7)
                Dim core = AddLine(crack, hot, 0.6, 1.3)
                Dim phase = random.NextDouble()
                Dim pace = 4 + random.NextDouble() * 4
                Swing(halo, OpacityProperty, 0.35, 1, pace, phase)
                Swing(core, OpacityProperty, 0.4, 1, pace, phase)
            Next

            For index = 0 To 21
                Dim size = 1.8 + random.NextDouble() * 2.2
                Dim spark = AddDot(random.NextDouble() * width, height, size, If(index Mod 3 = 0, hot, _accent), 0.55)
                Dim way As New TranslateTransform(0, -random.NextDouble() * height * 0.55)
                spark.RenderTransform = way
                Dim pace = 9 + random.NextDouble() * 10
                Dim phase = random.NextDouble()
                Run(way, TranslateTransform.YProperty, 10, -height * (0.35 + random.NextDouble() * 0.45), pace, phase)
                Swing(way, TranslateTransform.XProperty, -9, 9, 3 + random.NextDouble() * 3, phase)
                Play(spark, OpacityProperty, pace, phase, False, (0, 0), (0.1, 0.85), (0.6, 0.6), (1, 0))
            Next

            ' A flame that flickers a little.
            If Ornament Is Nothing Then Return
            Dim flame = AddOrnament("M15,1 C17,8 26,12 25,21 C24.5,27 20,30 15,30 C10,30 5,27 5,20.5 C5,15 9,13 10,8 C12,10 13,11 13,13 C15,10 16,6 15,1 Z", CreateFade(hot, _accent), Nothing, 0)
            Dim inner = AddOrnament("M15,15 C16.5,18.5 20,20 19.5,24 C19,27 17,28.5 15,28.5 C12.5,28.5 10.5,26.8 10.5,24 C10.5,21 14,19 15,15 Z", CreateSolid(Color.FromRgb(255, 224, 130), 0.9), Nothing, 0)
            Dim stretch As New ScaleTransform(1, 1, 15, 30)
            flame.RenderTransform = stretch
            Play(stretch, ScaleTransform.ScaleYProperty, 2.6, 0, False, (0, 1), (0.2, 0.93), (0.35, 1.03), (0.6, 0.95), (0.8, 1.04), (1, 1))
            Swing(inner, OpacityProperty, 0.65, 1, 1.7)
        End Sub

        ''' <summary>Jagged line upwards with a few branches.</summary>
        Private Shared Function CreateCrack(x As Double, bottom As Double, length As Double, random As Random) As Geometry
            Dim shape As New StreamGeometry()
            Using pen = shape.Open()
                Dim spots As New List(Of Point) From {New Point(x, bottom + 4)}
                Dim y = bottom
                Do While y > bottom - length
                    y -= 10 + random.NextDouble() * 22
                    x += (random.NextDouble() - 0.5) * 34
                    spots.Add(New Point(x, y))
                Loop
                pen.BeginFigure(spots(0), False, False)
                pen.PolyLineTo(spots.Skip(1).ToList(), True, True)
                For index = 1 To spots.Count - 2 Step 2
                    Dim side = If(random.NextDouble() < 0.5, -1, 1)
                    Dim bend As New Point(spots(index).X + side * (8 + random.NextDouble() * 14), spots(index).Y - 6 - random.NextDouble() * 10)
                    pen.BeginFigure(spots(index), False, False)
                    pen.PolyLineTo({bend, New Point(bend.X + side * random.NextDouble() * 16, bend.Y - 5 - random.NextDouble() * 12)}, True, True)
                Next
            End Using
            shape.Freeze()
            Return shape
        End Function

        ' ----- Candy: clouds of cotton candy and sprinkles -----

        Private Sub PaintCandy(width As Double, height As Double, random As Random)
            Dim pink = Color.FromRgb(255, 176, 212)
            Dim blue = Color.FromRgb(168, 218, 250)
            Dim lilac = Color.FromRgb(214, 190, 250)
            Dim sweets = {pink, blue, lilac, Color.FromRgb(255, 214, 140), Color.FromRgb(160, 228, 200)}

            For index = 0 To 33
                Dim sprinkle = AddOrnamentTo(Me, "M-5,-1.7 H5 A1.7,1.7 0 0 1 5,1.7 H-5 A1.7,1.7 0 0 1 -5,-1.7 Z", CreateSolid(sweets(index Mod sweets.Length), 0.85), Nothing, 0)
                SetLeft(sprinkle, random.NextDouble() * width)
                SetTop(sprinkle, random.NextDouble() * height)
                Dim turn As New RotateTransform(random.NextDouble() * 180)
                Dim way As New TranslateTransform()
                sprinkle.RenderTransform = New TransformGroup() With {.Children = New TransformCollection({DirectCast(turn, Transform), way})}
                Swing(way, TranslateTransform.YProperty, -7, 7, 5 + random.NextDouble() * 5, random.NextDouble())
                Swing(turn, RotateTransform.AngleProperty, turn.Angle - 25, turn.Angle + 25, 7 + random.NextDouble() * 6, random.NextDouble())
            Next

            ' Clouds stand in two rows at the bottom, one drifts behind the heading.
            Dim count = Math.Max(4, CInt(width / 240))
            For index = 0 To count
                AddCloud(width * index / count, height - 52 - random.NextDouble() * 22, 1.35, If(index Mod 2 = 0, lilac, blue), 0.75, random)
            Next
            For index = 0 To count
                AddCloud(width * (index + 0.5) / count, height - 4, 1.25, If(index Mod 2 = 0, pink, Color.FromRgb(255, 205, 226)), 0.95, random)
            Next
            AddCloud(width * 0.56, 62, 0.75, pink, 0.55, random)
            AddCloud(width * 0.64, 46, 0.5, lilac, 0.6, random)

            ' Cotton candy on a stick.
            If Ornament Is Nothing Then Return
            Dim sway As New RotateTransform(7, 15, 30)
            Dim stick = AddOrnament("M12.5,18 H17.5 L15.4,31 H14.6 Z", CreateSolid(Color.FromRgb(232, 190, 140), 1), Nothing, 0)
            Dim puff = AddOrnament("M15,1 A6,6 0 0 1 21,5 A5.5,5.5 0 0 1 25,13 A5.5,5.5 0 0 1 19,20 A6,6 0 0 1 11,20 A5.5,5.5 0 0 1 5,13 A5.5,5.5 0 0 1 9,5 A6,6 0 0 1 15,1 Z", CreateFade(Color.FromRgb(255, 148, 198), Color.FromRgb(190, 168, 250)), Nothing, 0)
            Dim curl = AddOrnament("M9,9 C12,5 18,5 20,9 M8,14 C12,10 19,11 22,14 M12,18 C14,15.5 17,15.5 19,17.5", Nothing, CreateSolid(Colors.White, 0.75), 1.3)
            For Each part In {stick, puff, curl}
                part.RenderTransform = sway
            Next
            Swing(sway, RotateTransform.AngleProperty, 2, 13, 4)
        End Sub

        Private Sub AddCloud(x As Double, y As Double, scale As Double, color As Color, opacity As Double, random As Random)
            Dim shape As New GeometryGroup() With {.FillRule = FillRule.Nonzero}
            For Each puff In {(-72, 8, 30), (-44, -12, 36), (-8, -26, 44), (34, -14, 38), (70, 6, 32), (-30, 18, 38), (22, 20, 42)}
                Dim size = puff.Item3 * (0.9 + random.NextDouble() * 0.2)
                shape.Children.Add(New EllipseGeometry(New Point(puff.Item1, puff.Item2), size, size))
            Next
            shape.Freeze()
            Dim cloud = AddOrnamentTo(Me, Nothing, CreateFade(Appearance.Mix(color, Colors.White, 0.6), color), Nothing, 0)
            cloud.Data = shape
            cloud.Opacity = opacity
            SetLeft(cloud, x)
            SetTop(cloud, y)
            Dim way As New TranslateTransform()
            cloud.RenderTransform = New TransformGroup() With {.Children = New TransformCollection({DirectCast(New ScaleTransform(scale, scale), Transform), way})}
            Swing(way, TranslateTransform.XProperty, -16, 16, 14 + random.NextDouble() * 10, random.NextDouble())
            Swing(way, TranslateTransform.YProperty, -3, 3, 6 + random.NextDouble() * 4, random.NextDouble())
        End Sub

        ' ----- Neon: a street grid that leads to a setting sun -----

        Private Sub PaintNeon(width As Double, height As Double, random As Random)
            Dim cyan = Color.FromRgb(0, 229, 255)
            Dim horizon = Math.Round(height * 0.7)
            Dim middle = width * 0.6

            For index = 0 To 44
                Dim star = AddDot(random.NextDouble() * width, random.NextDouble() * horizon, 1.2 + random.NextDouble() * 1.4, If(index Mod 4 = 0, cyan, Colors.White), 0.5)
                If index Mod 2 = 0 Then Swing(star, OpacityProperty, 0.2, 1, 3 + random.NextDouble() * 4, random.NextDouble())
            Next

            AddGlow(middle, horizon, width * 0.5, height * 0.34, _accent, 0.34)
            ' The sun has gaps that become wider towards the horizon.
            Dim radius = height * 0.27
            Dim sun As New CombinedGeometry(GeometryCombineMode.Intersect, New EllipseGeometry(New Point(middle, horizon), radius, radius), New RectangleGeometry(New Rect(middle - radius, horizon - radius, radius * 2, radius)))
            Dim gaps As New GeometryGroup()
            For index = 0 To 5
                gaps.Children.Add(New RectangleGeometry(New Rect(middle - radius, horizon - radius * (0.1 + index * 0.13), radius * 2, 9 - index * 1.3)))
            Next
            Dim disc = AddOrnamentTo(Me, Nothing, CreateFade(Color.FromRgb(255, 214, 90), _accent), Nothing, 0)
            disc.Data = Geometry.Combine(sun, gaps, GeometryCombineMode.Exclude, Nothing)
            disc.Opacity = 0.42

            Dim rays As New StreamGeometry()
            Using pen = rays.Open()
                For index = -24 To 24
                    pen.BeginFigure(New Point(middle + index * 26, horizon), False, False)
                    pen.LineTo(New Point(middle + index * 190, height), True, False)
                Next
            End Using
            rays.Freeze()
            AddLine(rays, _accent, 0.3, 1)
            AddLine(New LineGeometry(New Point(0, horizon), New Point(width, horizon)), cyan, 0.55, 1.4)

            ' The lines come closer and get faster, like on a road.
            Const Rows As Integer = 9
            For index = 0 To Rows - 1
                Dim row = AddLine(New LineGeometry(New Point(0, 0), New Point(width, 0)), _accent, 0.42, 1)
                Dim share = index / Rows
                Dim way As New TranslateTransform(0, horizon + (height - horizon) * Math.Pow(share, 2.4))
                row.RenderTransform = way
                Run(way, TranslateTransform.YProperty, horizon, height, 16, share, New PowerEase() With {.Power = 2.4, .EasingMode = EasingMode.EaseIn})
            Next

            ' A lightning bolt that flickers from time to time.
            If Ornament Is Nothing Then Return
            Const Bolt As String = "M17,2 L6,17 H14 L11.5,30 L24,13 H15.5 Z"
            Dim halo = AddOrnament(Bolt, Nothing, CreateSolid(_accent, 0.35), 5)
            Dim tube = AddOrnament(Bolt, Nothing, CreateSolid(Appearance.Mix(_accent, Colors.White, 0.45), 1), 1.6)
            For Each part In {halo, tube}
                Play(part, OpacityProperty, 7, 0, True, (0, 1), (0.6, 0.35), (0.615, 1), (0.64, 0.25), (0.66, 1))
            Next
        End Sub

        ' ----- Terminal: falling digits -----

        Private Sub PaintTerminal(width As Double, height As Double, random As Random)
            Const Digits As String = "0123456789ABCDEF"
            Dim columns = Math.Max(12, CInt(width / 48))
            For index = 0 To columns - 1
                Dim length = 9 + random.Next(12)
                Dim column As New TextBlock() With {
                    .Text = String.Join(vbLf, Enumerable.Range(0, length).Select(Function(unused) Digits(random.Next(Digits.Length)))),
                    .FontFamily = New FontFamily("Consolas"), .FontSize = 13, .LineHeight = 16, .LineStackingStrategy = LineStackingStrategy.BlockLineHeight,
                    .Foreground = CreateFade(Color.FromArgb(0, _accent.R, _accent.G, _accent.B), Color.FromArgb(118, _accent.R, _accent.G, _accent.B))}
                SetLeft(column, (index + 0.15 + random.NextDouble() * 0.6) * width / columns)
                Dim way As New TranslateTransform(0, random.NextDouble() * height - length * 8)
                column.RenderTransform = way
                Children.Add(column)
                Run(way, TranslateTransform.YProperty, -length * 16, height, 13 + random.NextDouble() * 16, random.NextDouble())
            Next

            ' The cursor behind the name.
            If Ornament Is Nothing Then Return
            Dim cursor = AddOrnament("M2,7 H14 V27 H2 Z", CreateSolid(_accent, 1), Nothing, 0)
            Play(cursor, OpacityProperty, 1.2, 0, True, (0, 1), (0.5, 0))
        End Sub

        ' ----- Blueprint: squared paper with a drawing of gears -----

        Private Sub PaintBlueprint(width As Double, height As Double)
            Dim paper As New Shapes.Rectangle() With {.Width = width, .Height = height, .Fill = CreatePaper()}
            Children.Add(paper)

            Dim big = height * 0.2
            Dim small = big * 0.55
            Dim first As New Point(width - big * 0.75, height - big * 0.62)
            Dim second As New Point(first.X - (big + small) * 0.94, first.Y - small * 0.35)
            AddGear(first, big, 24, 0, True)
            AddGear(second, small, 13, 360 / 26, False)

            ' Center lines and a dimension, as on a real drawing.
            Dim marks As New GeometryGroup()
            For Each gear In {(Center:=first, Radius:=big), (Center:=second, Radius:=small)}
                Dim reach = gear.Radius * 1.25
                marks.Children.Add(New LineGeometry(New Point(gear.Center.X - reach, gear.Center.Y), New Point(gear.Center.X + reach, gear.Center.Y)))
                marks.Children.Add(New LineGeometry(New Point(gear.Center.X, gear.Center.Y - reach), New Point(gear.Center.X, gear.Center.Y + reach)))
            Next
            Dim center = AddLine(marks, Colors.White, 0.26, 1)
            center.StrokeDashArray = New DoubleCollection({12, 4, 2, 4})
            Dim top = second.Y - small * 1.5
            Dim left = second.X - small
            Dim right = second.X + small
            AddLine(Geometry.Parse(FormattableString.Invariant($"M{left},{top - 6} V{second.Y} M{right},{top - 6} V{second.Y} M{left},{top} H{right} M{left + 8},{top - 3} L{left},{top} L{left + 8},{top + 3} M{right - 8},{top - 3} L{right},{top} L{right - 8},{top + 3}")), Colors.White, 0.3, 1)
            Dim size As New TextBlock() With {.Text = $"Ø {Math.Round(small * 2)}", .FontFamily = New FontFamily("Bahnschrift"), .FontSize = 12, .Foreground = CreateSolid(Colors.White, 0.5), .Width = small * 2, .TextAlignment = TextAlignment.Center}
            SetLeft(size, left)
            SetTop(size, top - 19)
            Children.Add(size)

            ' A pair of compasses.
            If Ornament Is Nothing Then Return
            Dim ink = CreateSolid(_accent, 1)
            AddOrnament("M15,2 V6 M17.6,8.6 A2.6,2.6 0 1 1 12.4,8.6 A2.6,2.6 0 1 1 17.6,8.6", Nothing, ink, 1.5)
            AddOrnament("M14,11 L7,28 M16,11 L23,28 M10.4,20 H19.6", Nothing, ink, 1.5)
            AddOrnament("M3,26 A15,15 0 0 0 27,26", Nothing, CreateSolid(Colors.White, 0.6), 1)
        End Sub

        Private Shared Function CreatePaper() As Brush
            Dim fine As New GeometryGroup()
            For position = 0 To 80 Step 20
                fine.Children.Add(New LineGeometry(New Point(position + 0.5, 0), New Point(position + 0.5, 100)))
                fine.Children.Add(New LineGeometry(New Point(0, position + 0.5), New Point(100, position + 0.5)))
            Next
            Dim bold = Geometry.Parse("M0.5,0 V100 M0,0.5 H100")
            Dim picture As New DrawingGroup()
            picture.Children.Add(New GeometryDrawing(Nothing, New Pen(CreateSolid(Colors.White, 0.06), 1), fine))
            picture.Children.Add(New GeometryDrawing(Nothing, New Pen(CreateSolid(Colors.White, 0.1), 1), bold))
            picture.ClipGeometry = New RectangleGeometry(New Rect(0, 0, 100, 100))
            Dim paper As New DrawingBrush(picture) With {
                .TileMode = TileMode.Tile, .Viewport = New Rect(0, 0, 100, 100), .ViewportUnits = BrushMappingMode.Absolute, .Viewbox = New Rect(0, 0, 100, 100), .ViewboxUnits = BrushMappingMode.Absolute}
            paper.Freeze()
            Return paper
        End Function

        Private Sub AddGear(center As Point, radius As Double, teeth As Integer, angle As Double, isRight As Boolean)
            Dim rim As New StreamGeometry()
            Using pen = rim.Open()
                Dim spots As New List(Of Point)()
                For tooth = 0 To teeth - 1
                    For Each corner In {(0.0, 0.88), (0.18, 1.0), (0.45, 1.0), (0.63, 0.88)}
                        Dim direction = (tooth + corner.Item1) * 2 * Math.PI / teeth
                        spots.Add(New Point(Math.Cos(direction) * radius * corner.Item2, Math.Sin(direction) * radius * corner.Item2))
                    Next
                Next
                pen.BeginFigure(spots(0), False, True)
                pen.PolyLineTo(spots.Skip(1).ToList(), True, True)
            End Using
            Dim shape As New GeometryGroup()
            shape.Children.Add(rim)
            shape.Children.Add(New EllipseGeometry(New Point(), radius * 0.72, radius * 0.72))
            shape.Children.Add(New EllipseGeometry(New Point(), radius * 0.2, radius * 0.2))
            For hole = 0 To 4
                Dim direction = hole * 2 * Math.PI / 5
                shape.Children.Add(New EllipseGeometry(New Point(Math.Cos(direction) * radius * 0.46, Math.Sin(direction) * radius * 0.46), radius * 0.13, radius * 0.13))
            Next
            shape.Freeze()
            Dim gear = AddLine(shape, Colors.White, 0.32, 1.2)
            SetLeft(gear, center.X)
            SetTop(gear, center.Y)
            Dim turn As New RotateTransform(angle)
            gear.RenderTransform = turn
            ' Both move by the same number of teeth per second.
            Run(turn, RotateTransform.AngleProperty, angle, angle + If(isRight, 360, -360), teeth * 5)
        End Sub

        ' ----- Own theme: soft lights in the chosen accent color and its neighbors -----

        Private Sub PaintCustom(width As Double, height As Double)
            Dim lights = {_accent, TurnHue(45), TurnHue(-45), TurnHue(20)}
            Dim spots = {(0.1, 0.95, 0.38), (0.95, 0.1, 0.34), (0.6, 1.0, 0.4), (0.32, 0.02, 0.28)}
            For index = 0 To spots.Length - 1
                Dim light = AddGlow(width * spots(index).Item1, height * spots(index).Item2, width * spots(index).Item3, width * spots(index).Item3 * 0.8, lights(index), 0.26)
                Dim way As New TranslateTransform()
                light.RenderTransform = way
                Swing(way, TranslateTransform.XProperty, -70, 70, 22 + index * 5, index * 0.23)
                Swing(way, TranslateTransform.YProperty, -40, 40, 17 + index * 4, index * 0.31)
            Next

            ' Three drops of paint.
            If Ornament Is Nothing Then Return
            For index = 0 To 2
                Dim drop = AddOrnament("M0,-7 C3,-2.5 5,0 5,2.6 A5,5 0 0 1 -5,2.6 C-5,0 -3,-2.5 0,-7 Z", CreateSolid(lights(index), 1), Nothing, 0)
                SetLeft(drop, {8, 22, 15}(index))
                SetTop(drop, {13, 11, 24}(index))
                Dim bounce As New TranslateTransform()
                drop.RenderTransform = bounce
                Swing(bounce, TranslateTransform.YProperty, -1.2, 1.2, 3, index / 3)
            Next
        End Sub

        Private Function TurnHue(degrees As Double) As Color
            Dim own = ColorMath.ToHsv(_accent.ToString().Remove(1, 2))
            Return Appearance.Parse(ColorMath.ToHex(New HsvColor((own.Hue + degrees + 360) Mod 360, own.Saturation, own.Brightness)))
        End Function

        ' ----- All other themes: waves of light in the accent color -----

        ' The pictures are a little larger than the window, so their edge stays hidden while they move.
        Private Const WaveMargin As Double = 20

        Private Sub PaintWaves(width As Double, height As Double)
            Dim isLight = Theme.Find(_theme).IsLight
            ' On light themes the same strength is much harder to see.
            Dim power = If(isLight, 0.8, 0.55)
            ' Almost white light, as in the graphite theme, outshines gray text sooner than a strong color.
            If Not isLight AndAlso ColorMath.PerceivedBrightness(_accent.ToString().Remove(1, 2)) > 0.72 Then power = 0.4
            Dim bright = Appearance.Mix(_accent, If(isLight, Colors.White, Color.FromRgb(255, 225, 170)), 0.3)
            Swing(AddGlow(width * 0.02, height * 0.82, width * 0.36, height * 0.5, _accent, 0.34 * power), OpacityProperty, 0.7, 1, 11)
            Swing(AddGlow(width, height * 0.06, width * 0.42, height * 0.5, _accent, 0.34 * power), OpacityProperty, 1, 0.7, 13)
            Swing(AddGlow(width * 0.98, height * 0.92, width * 0.3, height * 0.42, _accent, 0.2 * power), OpacityProperty, 0.7, 1, 9, 0.4)

            Dim back = AddWaveLayer(width, height, 23)
            AddWave(back, {(1.03, 0.13), (0.84, 0.17), (0.72, 0.36), (0.5, 0.36), (0.3, 0.36), (0.12, 0.42), (-0.03, 0.66)}, width, height, _accent, power * 0.4)
            AddWave(back, {(-0.03, 0.86), (0.2, 0.74), (0.34, 1.04), (0.6, 0.98), (0.8, 0.93), (0.9, 0.7), (1.03, 0.76)}, width, height, _accent, power * 0.4)
            Dim front = AddWaveLayer(width, height, 17)
            Dim upper = {(X:=1.03, Y:=0.05), (X:=0.8, Y:=0.09), (X:=0.74, Y:=0.27), (X:=0.5, Y:=0.29), (X:=0.3, Y:=0.31), (X:=0.14, Y:=0.34), (X:=-0.03, Y:=0.56)}
            Dim lower = {(X:=-0.03, Y:=0.7), (X:=0.16, Y:=0.6), (X:=0.3, Y:=1.0), (X:=0.54, Y:=0.94), (X:=0.76, Y:=0.88), (X:=0.86, Y:=0.56), (X:=1.03, Y:=0.62)}
            AddSheets(front, {upper, lower}, _accent, power)
            AddWave(front, upper, width, height, bright, power)
            AddWave(front, lower, width, height, bright, power * 0.85)
        End Sub

        ''' <summary>The graphics card keeps the finished layer and only moves it. Drawing the wide curves again every time would be slow.</summary>
        Private Function AddWaveLayer(width As Double, height As Double, seconds As Double) As Canvas
            Dim layer As New Canvas() With {
                .Width = width + WaveMargin * 2, .Height = height + WaveMargin * 2, .ClipToBounds = True, .CacheMode = New BitmapCache(VisualTreeHelper.GetDpi(Me).DpiScaleX)}
            SetLeft(layer, -WaveMargin)
            SetTop(layer, -WaveMargin)
            Dim way As New TranslateTransform()
            layer.RenderTransform = way
            Children.Add(layer)
            Swing(way, TranslateTransform.XProperty, -14, 14, seconds, 0.25)
            Swing(way, TranslateTransform.YProperty, -7, 7, seconds * 0.7, 0.25)
            Return layer
        End Function

        ''' <param name="spots">Start and then three points for each bend, as shares of the window.</param>
        Private Shared Sub AddWave(layer As Canvas, spots As (X As Double, Y As Double)(), width As Double, height As Double, color As Color, power As Double)
            Dim points = spots.Select(Function(spot) New Point(spot.X * width + WaveMargin, spot.Y * height + WaveMargin)).ToList()
            Dim line = CreateCurve(points)
            For Each stroke In {(Size:=46.0, Opacity:=0.03), (Size:=30.0, Opacity:=0.03), (Size:=18.0, Opacity:=0.05), (Size:=9.0, Opacity:=0.09), (Size:=4.5, Opacity:=0.18), (Size:=1.4, Opacity:=0.85)}
                Dim tint As New LinearGradientBrush() With {.StartPoint = New Point(0, 0), .EndPoint = New Point(1, 0)}
                For Each part In {(Place:=0.0, Share:=0.9), (Place:=0.25, Share:=0.35), (Place:=0.5, Share:=0.25), (Place:=0.75, Share:=1.0), (Place:=1.0, Share:=0.7)}
                    tint.GradientStops.Add(New GradientStop(Color.FromArgb(CByte(255 * stroke.Opacity * part.Share * power), color.R, color.G, color.B), part.Place))
                Next
                tint.Freeze()
                AddOrnamentTo(layer, Nothing, Nothing, tint, stroke.Size).Data = line
            Next
        End Sub

        Private Shared Function CreateCurve(points As List(Of Point)) As Geometry
            Dim curve As New StreamGeometry()
            Using pen = curve.Open()
                pen.BeginFigure(points(0), False, False)
                pen.PolyBezierTo(points.Skip(1).ToList(), True, True)
            End Using
            curve.Freeze()
            Return curve
        End Function

        ''' <summary>
        ''' Soft light that hangs below the lines. It is so faint that normal drawing would round it to visible stripes and wrong colors,
        ''' so every pixel is rounded up or down by chance.
        ''' </summary>
        Private Shared Sub AddSheets(layer As Canvas, waves As (X As Double, Y As Double)()(), color As Color, power As Double)
            ' Light without edges does not need every pixel.
            Dim scale = Math.Min(0.5, 800 / layer.Width)
            Dim columns = CInt(layer.Width * scale)
            Dim rows = CInt(layer.Height * scale)
            Dim reach = rows * 0.27
            Dim light(columns * rows - 1) As Single
            For Each wave In waves
                Dim heights = GetHeights(wave, columns, (layer.Width - WaveMargin * 2) * scale, (layer.Height - WaveMargin * 2) * scale, WaveMargin * scale)
                For column = 0 To columns - 1
                    Dim share = 0.6 + 0.4 * Math.Abs(column / columns * 2 - 1)
                    For row = Math.Max(0, CInt(Math.Floor(heights(column))) - 1) To Math.Min(rows - 1, CInt(heights(column) + reach))
                        Dim rest = Math.Clamp(1 - (row - heights(column)) / reach, 0, 1)
                        ' The light starts softly, otherwise the edge would show steps.
                        Dim edge = Math.Clamp((row - heights(column) + 1.5) / 3, 0, 1)
                        light(row * columns + column) += CSng(0.3 * power * share * edge * rest * rest)
                    Next
                Next
            Next

            Dim random As New Random(Seed)
            Dim pixels(columns * rows * 4 - 1) As Byte
            For index = 0 To light.Length - 1
                Dim strength = light(index)
                If strength <= 0 Then Continue For
                Dim chance = random.NextDouble()
                Dim alpha = CInt(Math.Floor(strength * 255 + chance))
                pixels(index * 4) = CByte(Math.Min(alpha, CInt(Math.Floor(color.B * strength + chance))))
                pixels(index * 4 + 1) = CByte(Math.Min(alpha, CInt(Math.Floor(color.G * strength + chance))))
                pixels(index * 4 + 2) = CByte(Math.Min(alpha, CInt(Math.Floor(color.R * strength + chance))))
                pixels(index * 4 + 3) = CByte(alpha)
            Next
            Dim picture = BitmapSource.Create(columns, rows, 96, 96, PixelFormats.Pbgra32, Nothing, pixels, columns * 4)
            picture.Freeze()
            layer.Children.Add(New Image() With {.Source = picture, .Width = layer.Width, .Height = layer.Height, .Stretch = Stretch.Fill})
        End Sub

        ''' <summary>Height of the line above each column of pixels.</summary>
        Private Shared Function GetHeights(wave As (X As Double, Y As Double)(), columns As Integer, width As Double, height As Double, margin As Double) As Double()
            Dim heights(columns - 1) As Double
            Dim ordered = If(wave.First().X > wave.Last().X, wave.Reverse().ToArray(), wave)
            Dim column = 0
            For bend = 0 To ordered.Length - 4 Step 3
                For stepNumber = 0 To columns
                    Dim t = stepNumber / columns
                    Dim u = 1 - t
                    Dim blend = Function(a As Double, b As Double, c As Double, d As Double) u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d
                    Dim x = blend(ordered(bend).X, ordered(bend + 1).X, ordered(bend + 2).X, ordered(bend + 3).X) * width + margin
                    Dim y = blend(ordered(bend).Y, ordered(bend + 1).Y, ordered(bend + 2).Y, ordered(bend + 3).Y) * height + margin
                    Do While column < columns AndAlso column <= x
                        heights(column) = y
                        column += 1
                    Loop
                Next
            Next
            ' The lines end a little outside of the window.
            For rest = column To columns - 1
                heights(rest) = heights(Math.Max(0, column - 1))
            Next
            Return heights
        End Function
        ' ----- Shapes -----

        Private Function AddGlow(x As Double, y As Double, radiusX As Double, radiusY As Double, color As Color, strength As Double) As Shapes.Ellipse
            Dim fill As New RadialGradientBrush()
            ' More than two steps, otherwise the edge of the light would be visible.
            For Each stopPoint In {(0.0, 1.0), (0.35, 0.62), (0.7, 0.18), (1.0, 0.0)}
                fill.GradientStops.Add(New GradientStop(Color.FromArgb(CByte(255 * strength * stopPoint.Item2), color.R, color.G, color.B), stopPoint.Item1))
            Next
            fill.Freeze()
            Dim glow As New Shapes.Ellipse() With {.Width = radiusX * 2, .Height = radiusY * 2, .Fill = fill}
            SetLeft(glow, x - radiusX)
            SetTop(glow, y - radiusY)
            Children.Add(glow)
            Return glow
        End Function

        Private Function AddDot(x As Double, y As Double, size As Double, color As Color, opacity As Double) As Shapes.Ellipse
            Dim dot As New Shapes.Ellipse() With {.Width = size, .Height = size, .Fill = CreateSolid(color, 1), .Opacity = opacity}
            SetLeft(dot, x)
            SetTop(dot, y)
            Children.Add(dot)
            Return dot
        End Function

        Private Function AddLine(shape As Geometry, color As Color, opacity As Double, thickness As Double) As Shapes.Path
            Dim line = AddOrnamentTo(Me, Nothing, Nothing, CreateSolid(color, opacity), thickness)
            line.Data = shape
            Return line
        End Function

        Private Function AddOrnament(data As String, fill As Brush, stroke As Brush, thickness As Double) As Shapes.Path
            Return AddOrnamentTo(Ornament, data, fill, stroke, thickness)
        End Function

        Private Shared Function AddOrnamentTo(target As Canvas, data As String, fill As Brush, stroke As Brush, thickness As Double) As Shapes.Path
            Dim shape As New Shapes.Path() With {
                .Fill = fill, .Stroke = stroke, .StrokeThickness = thickness, .StrokeLineJoin = PenLineJoin.Round, .StrokeStartLineCap = PenLineCap.Round, .StrokeEndLineCap = PenLineCap.Round}
            If data IsNot Nothing Then shape.Data = Geometry.Parse(data)
            target.Children.Add(shape)
            Return shape
        End Function

        Private Shared Function CreateSolid(color As Color, opacity As Double) As Brush
            Dim brush As New SolidColorBrush(color) With {.Opacity = opacity}
            brush.Freeze()
            Return brush
        End Function

        Private Shared Function CreateFade(top As Color, bottom As Color) As Brush
            Dim brush As New LinearGradientBrush(top, bottom, 90)
            brush.Freeze()
            Return brush
        End Function
    End Class
End Namespace
