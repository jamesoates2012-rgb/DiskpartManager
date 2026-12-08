using System.Windows;
using System.Windows.Controls;

namespace DiskpartManager.Controls;

/// <summary>Lays children out left to right with widths proportional to their <see cref="WeightProperty"/>.</summary>
public sealed class ProportionalPanel : Panel
{
    public static readonly DependencyProperty WeightProperty = DependencyProperty.RegisterAttached(
        "Weight", typeof(double), typeof(ProportionalPanel),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsParentArrange | FrameworkPropertyMetadataOptions.AffectsParentMeasure));

    public static double GetWeight(DependencyObject d) => (double)d.GetValue(WeightProperty);

    public static void SetWeight(DependencyObject d, double value) => d.SetValue(WeightProperty, value);

    public double MinItemWidth { get; set; } = 72;

    protected override Size MeasureOverride(Size availableSize)
    {
        double width = double.IsInfinity(availableSize.Width) ? 600 : availableSize.Width;
        var widths = ComputeWidths(width);
        double height = 0;
        for (int i = 0; i < InternalChildren.Count; i++)
        {
            InternalChildren[i].Measure(new Size(widths[i], availableSize.Height));
            height = Math.Max(height, InternalChildren[i].DesiredSize.Height);
        }

        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var widths = ComputeWidths(finalSize.Width);
        double x = 0;
        for (int i = 0; i < InternalChildren.Count; i++)
        {
            InternalChildren[i].Arrange(new Rect(x, 0, widths[i], finalSize.Height));
            x += widths[i];
        }

        return finalSize;
    }

    private double[] ComputeWidths(double total)
    {
        int n = InternalChildren.Count;
        var widths = new double[n];
        if (n == 0)
        {
            return widths;
        }

        double min = Math.Min(MinItemWidth, total / n);
        double totalWeight = 0;
        for (int i = 0; i < n; i++)
        {
            totalWeight += Math.Max(0.0001, GetWeight(InternalChildren[i]));
        }

        double spare = Math.Max(0, total - (min * n));
        for (int i = 0; i < n; i++)
        {
            widths[i] = min + (spare * Math.Max(0.0001, GetWeight(InternalChildren[i])) / totalWeight);
        }

        return widths;
    }
}
