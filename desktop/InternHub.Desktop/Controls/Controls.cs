using System.Collections;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using InternHub.Desktop.Services;

namespace InternHub.Desktop.Controls;

internal static class Ease
{
    public static readonly IEasingFunction Out = new CubicEase { EasingMode = EasingMode.EaseOut };
    public static readonly IEasingFunction Back = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 };
    public static Duration D(double s) => new(TimeSpan.FromSeconds(s));
}

/// <summary>
/// Hosts a view model and builds its view by convention (InternHub.Desktop.ViewModels.FooViewModel →
/// InternHub.Desktop.Views.FooView), animating each change with a fade + slide.
/// </summary>
public sealed class ViewHost : ContentControl
{
    public static readonly DependencyProperty ModelProperty = DependencyProperty.Register(
        nameof(Model), typeof(object), typeof(ViewHost), new PropertyMetadata(null, (d, e) => ((ViewHost)d).Show(e.NewValue)));

    public static readonly DependencyProperty AnimateProperty = DependencyProperty.Register(
        nameof(Animate), typeof(bool), typeof(ViewHost), new PropertyMetadata(true));

    public object? Model { get => GetValue(ModelProperty); set => SetValue(ModelProperty, value); }
    public bool Animate { get => (bool)GetValue(AnimateProperty); set => SetValue(AnimateProperty, value); }

    private static readonly Dictionary<Type, Type?> ViewTypes = [];

    public static FrameworkElement? CreateView(object? model)
    {
        if (model is null) return null;
        var t = model.GetType();
        if (!ViewTypes.TryGetValue(t, out var viewType))
        {
            var name = t.FullName!.Replace(".ViewModels.", ".Views.");
            name = name.EndsWith("ViewModel") ? name[..^"Model".Length] : name + "View";
            viewType = t.Assembly.GetType(name);
            ViewTypes[t] = viewType;
        }
        if (viewType is null)
            return new TextBlock { Text = $"Không tìm thấy giao diện cho {t.Name}", Foreground = Brushes.OrangeRed, Margin = new Thickness(20) };
        var view = (FrameworkElement)Activator.CreateInstance(viewType)!;
        view.DataContext = model;
        return view;
    }

    private void Show(object? model)
    {
        var view = CreateView(model);
        Content = view;
        if (view is null || !Animate || SystemParameters.ClientAreaAnimation == false) return;
        view.Opacity = 0;
        var tt = new TranslateTransform(0, 16);
        view.RenderTransform = tt;
        view.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Ease.D(0.3)) { EasingFunction = Ease.Out });
        tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(16, 0, Ease.D(0.35)) { EasingFunction = Ease.Out });
    }
}

/// <summary>Animated background: drifting blurred colour blobs over a subtle grid.</summary>
public sealed class Aurora : Canvas
{
    public Aurora()
    {
        IsHitTestVisible = false;
        ClipToBounds = true;
        Background = new RadialGradientBrush(Color.FromRgb(0xE4, 0xE4, 0xE7), Color.FromRgb(0xFA, 0xFA, 0xFA))
        {
            Center = new Point(0.85, -0.1),
            GradientOrigin = new Point(0.85, -0.1),
            RadiusX = 1.0,
            RadiusY = 1.1,
        };
        Loaded += (_, _) => Build();
    }

    private void Build()
    {
        Children.Clear();
        AddBlob("#71717A", 620, -0.08, -0.25, 26, 120, 80, 0.7);
        AddBlob("#D4D4D8", 520, 0.70, 0.10, 32, -90, 110, 0.55);
        AddBlob("#E4E4E7", 460, 0.35, 0.70, 38, 140, -70, 0.6);
        AddBlob("#A1A1AA", 260, 0.85, 0.75, 22, -120, -60, 0.25);
    }

    private void AddBlob(string hex, double size, double fx, double fy, double seconds, double dx, double dy, double opacity)
    {
        var e = new Ellipse
        {
            Width = size,
            Height = size,
            Opacity = opacity,
            Fill = new RadialGradientBrush((Color)ColorConverter.ConvertFromString(hex), Colors.Transparent),
            Effect = new BlurEffect { Radius = 60, RenderingBias = RenderingBias.Performance },
            CacheMode = new BitmapCache(0.5),
        };
        SetLeft(e, ActualWidth * fx);
        SetTop(e, ActualHeight * fy);
        var tt = new TranslateTransform();
        e.RenderTransform = tt;
        Children.Add(e);
        if (!SystemParameters.ClientAreaAnimation) return;
        tt.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(0, dx, Ease.D(seconds)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() });
        tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, dy, Ease.D(seconds * 0.8)) { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = new SineEase() });
    }

    protected override void OnRenderSizeChanged(SizeChangedInfo info)
    {
        base.OnRenderSizeChanged(info);
        if (IsLoaded) Build();
    }
}

/// <summary>Circular progress (0..1) with a gradient stroke that animates to its value. Put text inside as Content.</summary>
public sealed class ProgressRing : ContentControl
{
    public static readonly DependencyProperty ValueProperty = DependencyProperty.Register(
        nameof(Value), typeof(double), typeof(ProgressRing), new PropertyMetadata(0.0, (d, _) => ((ProgressRing)d).AnimateTo()));

    public static readonly DependencyProperty ThicknessProperty = DependencyProperty.Register(
        nameof(Thickness), typeof(double), typeof(ProgressRing), new PropertyMetadata(10.0, (d, _) => ((ProgressRing)d).InvalidateVisual()));

    public static readonly DependencyProperty StrokeProperty = DependencyProperty.Register(
        nameof(Stroke), typeof(Brush), typeof(ProgressRing), new PropertyMetadata(null, (d, _) => ((ProgressRing)d).InvalidateVisual()));

    private static readonly DependencyProperty ShownProperty = DependencyProperty.Register(
        "Shown", typeof(double), typeof(ProgressRing), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public double Value { get => (double)GetValue(ValueProperty); set => SetValue(ValueProperty, value); }
    public double Thickness { get => (double)GetValue(ThicknessProperty); set => SetValue(ThicknessProperty, value); }
    public Brush? Stroke { get => (Brush?)GetValue(StrokeProperty); set => SetValue(StrokeProperty, value); }

    public ProgressRing()
    {
        HorizontalContentAlignment = HorizontalAlignment.Center;
        VerticalContentAlignment = VerticalAlignment.Center;
        Loaded += (_, _) => AnimateTo();
    }

    private void AnimateTo()
    {
        if (!IsLoaded) return;
        BeginAnimation(ShownProperty, new DoubleAnimation(Math.Clamp(Value, 0, 1), Ease.D(1.1)) { EasingFunction = Ease.Out });
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;
        var t = Thickness;
        var r = (size - t) / 2;
        var c = new Point(ActualWidth / 2, ActualHeight / 2);
        dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(0x22, 0x18, 0x18, 0x1B)), t), c, r, r);
        var v = (double)GetValue(ShownProperty);
        if (v <= 0.001) return;
        var pen = new Pen(Stroke ?? (Brush)Application.Current.FindResource("GradBrush"), t) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        if (v >= 0.999)
        {
            dc.DrawEllipse(null, pen, c, r, r);
            return;
        }
        var angle = v * 360;
        var start = new Point(c.X, c.Y - r);
        var rad = (angle - 90) * Math.PI / 180;
        var end = new Point(c.X + r * Math.Cos(rad), c.Y + r * Math.Sin(rad));
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(start, false, false);
            ctx.ArcTo(end, new Size(r, r), 0, angle > 180, SweepDirection.Clockwise, true, false);
        }
        dc.DrawGeometry(null, pen, g);
    }
}

public sealed record ChartPoint(string Label, double Value);
public sealed record ChartSlice(string Label, double Value, Brush Color);

/// <summary>Smooth area chart for a short series (e.g. hours per day). Hover shows the value.</summary>
public sealed class AreaChart : FrameworkElement
{
    public static readonly DependencyProperty PointsProperty = DependencyProperty.Register(
        nameof(Points), typeof(IList), typeof(AreaChart), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, (d, _) => ((AreaChart)d).Replay()));

    public static readonly DependencyProperty UnitProperty = DependencyProperty.Register(
        nameof(Unit), typeof(string), typeof(AreaChart), new PropertyMetadata(""));

    private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress", typeof(double), typeof(AreaChart), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public IList? Points { get => (IList?)GetValue(PointsProperty); set => SetValue(PointsProperty, value); }
    public string Unit { get => (string)GetValue(UnitProperty); set => SetValue(UnitProperty, value); }

    private int _hover = -1;

    public AreaChart()
    {
        Loaded += (_, _) => Replay();
        MouseMove += (_, e) =>
        {
            var pts = Points?.OfType<ChartPoint>().ToList();
            if (pts is null || pts.Count == 0) return;
            var x = e.GetPosition(this).X;
            var step = pts.Count > 1 ? (ActualWidth - 16) / (pts.Count - 1) : 0;
            var i = step > 0 ? (int)Math.Round((x - 8) / step) : 0;
            i = Math.Clamp(i, 0, pts.Count - 1);
            if (i != _hover)
            {
                _hover = i;
                InvalidateVisual();
            }
        };
        MouseLeave += (_, _) =>
        {
            _hover = -1;
            InvalidateVisual();
        };
    }

    private void Replay()
    {
        if (!IsLoaded) return;
        BeginAnimation(ProgressProperty, new DoubleAnimation(0, 1, Ease.D(1.1)) { EasingFunction = Ease.Out });
    }

    protected override void OnRender(DrawingContext dc)
    {
        var pts = Points?.OfType<ChartPoint>().ToList();
        if (pts is null || pts.Count == 0 || ActualWidth <= 0) return;
        double W = ActualWidth, H = ActualHeight, top = 18, bottom = 26, left = 8, right = 8;
        var max = Math.Max(1, pts.Max(p => p.Value)) * 1.15;
        var p = (double)GetValue(ProgressProperty);
        Point P(int i) => new(
            left + (pts.Count == 1 ? (W - left - right) / 2 : i * (W - left - right) / (pts.Count - 1)),
            top + (1 - pts[i].Value * p / max) * (H - top - bottom));

        var grid = new Pen(new SolidColorBrush(Color.FromArgb(0x1F, 0x09, 0x09, 0x0B)), 1) { DashStyle = new DashStyle([4, 6], 0) };
        for (var g = 1; g <= 3; g++)
        {
            var y = top + g / 4.0 * (H - top - bottom);
            dc.DrawLine(grid, new Point(left, y), new Point(W - right, y));
        }

        var line = new StreamGeometry();
        var area = new StreamGeometry();
        using (var l = line.Open())
        using (var a = area.Open())
        {
            l.BeginFigure(P(0), false, false);
            a.BeginFigure(new Point(P(0).X, H - bottom), true, true);
            a.LineTo(P(0), false, false);
            for (var i = 1; i < pts.Count; i++)
            {
                var q = P(i - 1);
                var c = P(i);
                var mx = (q.X + c.X) / 2;
                l.BezierTo(new Point(mx, q.Y), new Point(mx, c.Y), c, true, true);
                a.BezierTo(new Point(mx, q.Y), new Point(mx, c.Y), c, false, true);
            }
            a.LineTo(new Point(P(pts.Count - 1).X, H - bottom), false, false);
        }
        var fill = new LinearGradientBrush(Color.FromArgb(0x70, 0x3F, 0x3F, 0x46), Color.FromArgb(0, 0x3F, 0x3F, 0x46), 90);
        dc.DrawGeometry(fill, null, area);
        dc.DrawGeometry(null, new Pen((Brush)Application.Current.FindResource("GradBrush"), 3) { LineJoin = PenLineJoin.Round }, line);

        var tf = new Typeface((FontFamily)Application.Current.FindResource("UiFont"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        var dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        for (var i = 0; i < pts.Count; i++)
        {
            var c = P(i);
            var hot = i == _hover;
            if (hot) dc.DrawLine(new Pen(new SolidColorBrush(Color.FromArgb(0x55, 0x18, 0x18, 0x1B)), 1), new Point(c.X, top), new Point(c.X, H - bottom));
            dc.DrawEllipse(Brushes.White, new Pen(hot ? Ui.Brush("#09090B") : Ui.Brush("#18181B"), 2), c, hot ? 6 : 3.5, hot ? 6 : 3.5);
            if (pts.Count <= 16 || i % 2 == 0)
            {
                var ft = new FormattedText(pts[i].Label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, tf, 11, hot ? Ui.Brush("#0A0A0A") : Ui.Brush(Ui.Muted), dpi);
                dc.DrawText(ft, new Point(c.X - ft.Width / 2, H - bottom + 8));
            }
            if (hot)
            {
                var label = $"{pts[i].Value:0.#}{Unit}";
                var ft = new FormattedText(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, tf, 12.5, Ui.Brush("#0A0A0A"), dpi);
                var box = new Rect(Math.Clamp(c.X - ft.Width / 2 - 8, 0, W - ft.Width - 16), Math.Max(0, c.Y - 34), ft.Width + 16, 24);
                dc.DrawRoundedRectangle(Brushes.White, new Pen(Ui.Brush("#8018181B"), 1), box, 8, 8);
                dc.DrawText(ft, new Point(box.X + 8, box.Y + 4));
            }
        }
    }
}

/// <summary>Donut chart; centre text goes in Content. Slices animate in.</summary>
public sealed class Donut : ContentControl
{
    public static readonly DependencyProperty SlicesProperty = DependencyProperty.Register(
        nameof(Slices), typeof(IList), typeof(Donut), new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender, (d, _) => ((Donut)d).Replay()));

    private static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress", typeof(double), typeof(Donut), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public IList? Slices { get => (IList?)GetValue(SlicesProperty); set => SetValue(SlicesProperty, value); }

    public Donut()
    {
        HorizontalContentAlignment = HorizontalAlignment.Center;
        VerticalContentAlignment = VerticalAlignment.Center;
        Loaded += (_, _) => Replay();
    }

    private void Replay()
    {
        if (!IsLoaded) return;
        BeginAnimation(ProgressProperty, new DoubleAnimation(0, 1, Ease.D(1.0)) { EasingFunction = Ease.Out });
    }

    protected override void OnRender(DrawingContext dc)
    {
        base.OnRender(dc);
        var slices = Slices?.OfType<ChartSlice>().ToList();
        var size = Math.Min(ActualWidth, ActualHeight);
        if (size <= 0) return;
        const double t = 22;
        var r = (size - t) / 2;
        var c = new Point(ActualWidth / 2, ActualHeight / 2);
        dc.DrawEllipse(null, new Pen(new SolidColorBrush(Color.FromArgb(0x1A, 0x18, 0x18, 0x1B)), t), c, r, r);
        if (slices is null) return;
        var total = slices.Sum(s => s.Value);
        if (total <= 0) return;
        var p = (double)GetValue(ProgressProperty);
        var acc = 0.0;
        foreach (var s in slices)
        {
            if (s.Value <= 0) continue;
            var sweep = s.Value / total * 360 * p;
            var a0 = acc * p - 90;
            acc += s.Value / total * 360;
            var gap = Math.Min(2.5, sweep / 3);
            DrawArc(dc, c, r, a0 + gap / 2, sweep - gap, new Pen(s.Color, t));
        }
    }

    private static void DrawArc(DrawingContext dc, Point c, double r, double startDeg, double sweepDeg, Pen pen)
    {
        if (sweepDeg <= 0.1) return;
        if (sweepDeg >= 359.9)
        {
            dc.DrawEllipse(null, pen, c, r, r);
            return;
        }
        double R(double d) => d * Math.PI / 180;
        var s = new Point(c.X + r * Math.Cos(R(startDeg)), c.Y + r * Math.Sin(R(startDeg)));
        var e = new Point(c.X + r * Math.Cos(R(startDeg + sweepDeg)), c.Y + r * Math.Sin(R(startDeg + sweepDeg)));
        var g = new StreamGeometry();
        using (var ctx = g.Open())
        {
            ctx.BeginFigure(s, false, false);
            ctx.ArcTo(e, new Size(r, r), 0, sweepDeg > 180, SweepDirection.Clockwise, true, false);
        }
        dc.DrawGeometry(null, pen, g);
    }
}

public sealed record StepItem(string Label, string Glyph);

/// <summary>Horizontal stepper. Steps before <see cref="Current"/> are done; <see cref="Failed"/> marks the current one red.</summary>
public sealed class Stepper : ItemsControl
{
    public static readonly DependencyProperty CurrentProperty = DependencyProperty.Register(
        nameof(Current), typeof(int), typeof(Stepper), new PropertyMetadata(0, (d, _) => ((Stepper)d).Rebuild()));

    public static readonly DependencyProperty FailedProperty = DependencyProperty.Register(
        nameof(Failed), typeof(bool), typeof(Stepper), new PropertyMetadata(false, (d, _) => ((Stepper)d).Rebuild()));

    public static readonly DependencyProperty StepsProperty = DependencyProperty.Register(
        nameof(Steps), typeof(IList), typeof(Stepper), new PropertyMetadata(null, (d, _) => ((Stepper)d).Rebuild()));

    public int Current { get => (int)GetValue(CurrentProperty); set => SetValue(CurrentProperty, value); }
    public bool Failed { get => (bool)GetValue(FailedProperty); set => SetValue(FailedProperty, value); }
    public IList? Steps { get => (IList?)GetValue(StepsProperty); set => SetValue(StepsProperty, value); }

    private readonly UniformGrid _grid = new() { Rows = 1 };

    public Stepper()
    {
        Template = null;
        Loaded += (_, _) => Rebuild();
    }

    protected override void OnInitialized(EventArgs e)
    {
        base.OnInitialized(e);
        AddVisualChild(_grid);
    }

    protected override int VisualChildrenCount => 1;
    protected override Visual GetVisualChild(int index) => _grid;

    protected override Size MeasureOverride(Size constraint)
    {
        _grid.Measure(constraint);
        return _grid.DesiredSize;
    }

    protected override Size ArrangeOverride(Size arrangeBounds)
    {
        _grid.Arrange(new Rect(arrangeBounds));
        return arrangeBounds;
    }

    private void Rebuild()
    {
        _grid.Children.Clear();
        var steps = Steps?.OfType<StepItem>().ToList();
        if (steps is null) return;
        _grid.Columns = steps.Count;
        for (var i = 0; i < steps.Count; i++)
        {
            var done = i < Current;
            var active = i == Current;
            var red = Failed && active;
            var cell = new Grid();
            cell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            cell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            if (i > 0)
            {
                var track = new Border { Height = 3, CornerRadius = new CornerRadius(2), Background = Ui.Brush("#14000000"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 0, 0), HorizontalAlignment = HorizontalAlignment.Stretch };
                var fill = new Border { Height = 3, CornerRadius = new CornerRadius(2), Background = (Brush)Application.Current.FindResource("GradBrush"), HorizontalAlignment = HorizontalAlignment.Left, Width = 0 };
                // Connector from the previous step's centre to this one.
                var connector = new Grid { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left, RenderTransform = new TranslateTransform() };
                connector.Children.Add(track);
                connector.Children.Add(fill);
                cell.Children.Add(connector);
                Grid.SetRow(connector, 0);
                connector.Loaded += (_, _) =>
                {
                    var w = cell.ActualWidth;
                    connector.Width = w;
                    ((TranslateTransform)connector.RenderTransform).X = -w / 2;
                    if (i <= Current)
                        fill.BeginAnimation(WidthProperty, new DoubleAnimation(0, w, Ease.D(0.6)) { BeginTime = TimeSpan.FromSeconds(i * 0.15), EasingFunction = Ease.Out });
                };
            }

            var dot = new Border
            {
                Width = 40,
                Height = 40,
                CornerRadius = new CornerRadius(14),
                BorderThickness = new Thickness(1),
                BorderBrush = red ? Ui.Brush(Ui.Red) : done || active ? Ui.Brush("#71717A") : Ui.Brush("#40000000"),
                Background = done ? (Brush)Application.Current.FindResource("GradBrush") : active ? Ui.Brush(red ? "#33F43F5E" : "#4018181B") : Ui.Brush("#FFFAFAFA"),
                HorizontalAlignment = HorizontalAlignment.Center,
                RenderTransformOrigin = new Point(0.5, 0.5),
                RenderTransform = new ScaleTransform(0.5, 0.5),
                Opacity = 0,
                Child = new TextBlock
                {
                    Text = done ? "" : steps[i].Glyph,
                    FontFamily = (FontFamily)Application.Current.FindResource("IconFont"),
                    FontSize = 16,
                    Foreground = done || active ? Brushes.White : Ui.Brush(Ui.Muted),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center,
                },
            };
            if (active && !red) dot.Effect = new DropShadowEffect { Color = Color.FromRgb(0x00, 0x00, 0x00), BlurRadius = 20, ShadowDepth = 0, Opacity = 0.35 };
            cell.Children.Add(dot);
            var label = new TextBlock
            {
                Text = steps[i].Label,
                FontSize = 12.5,
                FontWeight = active ? FontWeights.Bold : FontWeights.Normal,
                Foreground = active ? Ui.Brush("#0A0A0A") : done ? Ui.Brush(Ui.Dim) : Ui.Brush(Ui.Muted),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(4, 8, 4, 0),
            };
            Grid.SetRow(label, 1);
            cell.Children.Add(label);
            _grid.Children.Add(cell);

            var delay = TimeSpan.FromSeconds(i * 0.12);
            dot.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, Ease.D(0.3)) { BeginTime = delay });
            var st = (ScaleTransform)dot.RenderTransform;
            st.BeginAnimation(ScaleTransform.ScaleXProperty, new DoubleAnimation(0.5, 1, Ease.D(0.45)) { BeginTime = delay, EasingFunction = Ease.Back });
            st.BeginAnimation(ScaleTransform.ScaleYProperty, new DoubleAnimation(0.5, 1, Ease.D(0.45)) { BeginTime = delay, EasingFunction = Ease.Back });
        }
    }
}

/// <summary>Attached behaviours: count-up numbers and staggered fade-in.</summary>
public static class Anim
{
    // ---------------------------------------------------------- CountUp: <TextBlock c:Anim.CountTo="{Binding X}" c:Anim.Decimals="1"/>
    public static readonly DependencyProperty CountToProperty = DependencyProperty.RegisterAttached(
        "CountTo", typeof(double), typeof(Anim), new PropertyMetadata(0.0, OnCountTo));

    public static readonly DependencyProperty DecimalsProperty = DependencyProperty.RegisterAttached(
        "Decimals", typeof(int), typeof(Anim), new PropertyMetadata(0));

    public static readonly DependencyProperty SuffixProperty = DependencyProperty.RegisterAttached(
        "Suffix", typeof(string), typeof(Anim), new PropertyMetadata(""));

    private static readonly DependencyProperty CurrentProperty = DependencyProperty.RegisterAttached(
        "Current", typeof(double), typeof(Anim), new PropertyMetadata(0.0, (d, e) =>
        {
            if (d is TextBlock tb)
                tb.Text = ((double)e.NewValue).ToString("N" + GetDecimals(tb), Ui.Vi) + GetSuffix(tb);
        }));

    public static double GetCountTo(DependencyObject d) => (double)d.GetValue(CountToProperty);
    public static void SetCountTo(DependencyObject d, double v) => d.SetValue(CountToProperty, v);
    public static int GetDecimals(DependencyObject d) => (int)d.GetValue(DecimalsProperty);
    public static void SetDecimals(DependencyObject d, int v) => d.SetValue(DecimalsProperty, v);
    public static string GetSuffix(DependencyObject d) => (string)d.GetValue(SuffixProperty);
    public static void SetSuffix(DependencyObject d, string v) => d.SetValue(SuffixProperty, v);

    private static void OnCountTo(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not TextBlock tb) return;
        var to = (double)e.NewValue;
        if (!SystemParameters.ClientAreaAnimation)
        {
            tb.SetValue(CurrentProperty, to);
            return;
        }
        var from = (double)tb.GetValue(CurrentProperty);
        tb.BeginAnimation(CurrentProperty, new DoubleAnimation(from, to, Ease.D(1.1)) { EasingFunction = Ease.Out });
    }

    // ---------------------------------------------------------- FadeIn: <Border c:Anim.FadeIn="0.1"/> (delay seconds)
    public static readonly DependencyProperty FadeInProperty = DependencyProperty.RegisterAttached(
        "FadeIn", typeof(double), typeof(Anim), new PropertyMetadata(-1.0, OnFadeIn));

    public static double GetFadeIn(DependencyObject d) => (double)d.GetValue(FadeInProperty);
    public static void SetFadeIn(DependencyObject d, double v) => d.SetValue(FadeInProperty, v);

    private static void OnFadeIn(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not FrameworkElement fe || (double)e.NewValue < 0) return;
        if (!SystemParameters.ClientAreaAnimation) return;
        fe.Opacity = 0;
        fe.Loaded += (_, _) =>
        {
            var delay = TimeSpan.FromSeconds((double)e.NewValue);
            var tt = new TranslateTransform(0, 14);
            fe.RenderTransform = tt;
            fe.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 1, Ease.D(0.4)) { BeginTime = delay, EasingFunction = Ease.Out });
            tt.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(14, 0, Ease.D(0.45)) { BeginTime = delay, EasingFunction = Ease.Out });
        };
    }

    // ---------------------------------------------------------- Stagger children of an ItemsControl as they load
    public static readonly DependencyProperty StaggerProperty = DependencyProperty.RegisterAttached(
        "Stagger", typeof(bool), typeof(Anim), new PropertyMetadata(false, OnStagger));

    public static bool GetStagger(DependencyObject d) => (bool)d.GetValue(StaggerProperty);
    public static void SetStagger(DependencyObject d, bool v) => d.SetValue(StaggerProperty, v);

    private static void OnStagger(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not ItemsControl ic || !(bool)e.NewValue) return;
        ic.ItemContainerGenerator.StatusChanged += (_, _) =>
        {
            if (ic.ItemContainerGenerator.Status != System.Windows.Controls.Primitives.GeneratorStatus.ContainersGenerated) return;
            for (var i = 0; i < ic.Items.Count; i++)
            {
                if (ic.ItemContainerGenerator.ContainerFromIndex(i) is not FrameworkElement c || c.Tag as string == "anim") continue;
                c.Tag = "anim";
                SetFadeIn(c, Math.Min(i, 12) * 0.04);
            }
        };
    }

    // ---------------------------------------------------------- Shake on error: c:Anim.ShakeOn="{Binding EmailError}"
    public static readonly DependencyProperty ShakeOnProperty = DependencyProperty.RegisterAttached(
        "ShakeOn", typeof(object), typeof(Anim), new PropertyMetadata(null, (d, e) =>
        {
            if (d is not FrameworkElement fe || e.NewValue is null || e.NewValue as string == "") return;
            var tt = new TranslateTransform();
            fe.RenderTransform = tt;
            var a = new DoubleAnimationUsingKeyFrames { Duration = Ease.D(0.4) };
            foreach (var (t, x) in new[] { (0.0, 0.0), (0.08, -6.0), (0.16, 6.0), (0.24, -5.0), (0.32, 4.0), (0.4, 0.0) })
                a.KeyFrames.Add(new LinearDoubleKeyFrame(x, KeyTime.FromTimeSpan(TimeSpan.FromSeconds(t))));
            tt.BeginAnimation(TranslateTransform.XProperty, a);
        }));

    public static object? GetShakeOn(DependencyObject d) => d.GetValue(ShakeOnProperty);
    public static void SetShakeOn(DependencyObject d, object? v) => d.SetValue(ShakeOnProperty, v);
}

/// <summary>Round avatar with initials on a gradient derived from the name.</summary>
public sealed class Avatar : Border
{
    public static readonly DependencyProperty NameTextProperty = DependencyProperty.Register(
        nameof(NameText), typeof(string), typeof(Avatar), new PropertyMetadata("", (d, _) => ((Avatar)d).Update()));

    public static readonly DependencyProperty GradientProperty = DependencyProperty.Register(
        nameof(Gradient), typeof(Brush), typeof(Avatar), new PropertyMetadata(null, (d, _) => ((Avatar)d).Update()));

    public string NameText { get => (string)GetValue(NameTextProperty); set => SetValue(NameTextProperty, value); }
    public Brush? Gradient { get => (Brush?)GetValue(GradientProperty); set => SetValue(GradientProperty, value); }

    private readonly TextBlock _text = new()
    {
        Foreground = Brushes.White,
        FontWeight = FontWeights.Bold,
        HorizontalAlignment = HorizontalAlignment.Center,
        VerticalAlignment = VerticalAlignment.Center,
    };

    public Avatar()
    {
        Child = _text;
        Width = Height = 36;
        BorderThickness = new Thickness(2);
        BorderBrush = Ui.Brush("#26000000");
        SizeChanged += (_, _) => Update();
    }

    private void Update()
    {
        CornerRadius = new CornerRadius(Width / 2);
        _text.FontSize = Math.Max(10, Width * 0.36);
        _text.Text = Ui.Initials(NameText ?? "");
        Background = Gradient ?? Ui.HashGradient(NameText ?? "");
    }
}

/// <summary>Full-window confetti burst drawn on a canvas.</summary>
public sealed class ConfettiLayer : Canvas
{
    private static readonly string[] Colors = ["#18181B", "#71717A", "#52525B", "#F59E0B", "#10B981", "#FFFFFF"];
    private readonly Random _rnd = new();

    public ConfettiLayer()
    {
        IsHitTestVisible = false;
    }

    public void Burst()
    {
        if (!SystemParameters.ClientAreaAnimation || ActualWidth <= 0) return;
        Children.Clear();
        var w = ActualWidth;
        var h = ActualHeight;
        for (var i = 0; i < 140; i++)
        {
            var fromLeft = i % 2 == 0;
            var rect = new Rectangle
            {
                Width = 6 + _rnd.NextDouble() * 6,
                Height = 8 + _rnd.NextDouble() * 10,
                Fill = Ui.Brush(Colors[i % Colors.Length]),
                RadiusX = 1.5,
                RadiusY = 1.5,
                RenderTransformOrigin = new Point(0.5, 0.5),
            };
            var tg = new TransformGroup();
            var rot = new RotateTransform(_rnd.Next(360));
            var tr = new TranslateTransform(fromLeft ? 0 : w, h * 0.75);
            tg.Children.Add(rot);
            tg.Children.Add(tr);
            rect.RenderTransform = tg;
            Children.Add(rect);

            var angle = (fromLeft ? -60 : -120) + (_rnd.NextDouble() * 40 - 20);
            var speed = 700 + _rnd.NextDouble() * 600;
            var vx = Math.Cos(angle * Math.PI / 180) * speed;
            var vy = Math.Sin(angle * Math.PI / 180) * speed;
            var dur = 2.2 + _rnd.NextDouble() * 0.8;
            var endX = tr.X + vx * dur * 0.55;
            // Simple ballistic path: up then down with gravity, using two key frames.
            var x = new DoubleAnimation(tr.X, endX, Ease.D(dur)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } };
            var y = new DoubleAnimationUsingKeyFrames { Duration = Ease.D(dur) };
            y.KeyFrames.Add(new SplineDoubleKeyFrame(tr.Y + vy * 0.45, KeyTime.FromPercent(0.35), new KeySpline(0.2, 0.8, 0.4, 1)));
            y.KeyFrames.Add(new SplineDoubleKeyFrame(h + 60, KeyTime.FromPercent(1), new KeySpline(0.5, 0, 0.9, 0.6)));
            tr.BeginAnimation(TranslateTransform.XProperty, x);
            tr.BeginAnimation(TranslateTransform.YProperty, y);
            rot.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(rot.Angle, rot.Angle + (_rnd.NextDouble() - 0.5) * 1440, Ease.D(dur)));
            rect.BeginAnimation(OpacityProperty, new DoubleAnimation(1, 0, Ease.D(0.6)) { BeginTime = TimeSpan.FromSeconds(dur - 0.6) });
        }
        var cleanup = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromSeconds(3.2) };
        cleanup.Tick += (_, _) =>
        {
            cleanup.Stop();
            Children.Clear();
        };
        cleanup.Start();
    }
}

/// <summary>Loads the next page when scrolled to the end is not needed; this helper wires Enter to a command on TextBoxes.</summary>
public static class Keys
{
    public static readonly DependencyProperty EnterCommandProperty = DependencyProperty.RegisterAttached(
        "EnterCommand", typeof(ICommand), typeof(Keys), new PropertyMetadata(null, (d, e) =>
        {
            if (d is not UIElement el) return;
            el.KeyDown += (_, k) =>
            {
                if (k.Key != Key.Enter) return;
                var cmd = (ICommand?)el.GetValue(EnterCommandProperty);
                if (cmd?.CanExecute(null) == true)
                {
                    cmd.Execute(null);
                    k.Handled = true;
                }
            };
        }));

    public static ICommand? GetEnterCommand(DependencyObject d) => (ICommand?)d.GetValue(EnterCommandProperty);
    public static void SetEnterCommand(DependencyObject d, ICommand? v) => d.SetValue(EnterCommandProperty, v);
}
