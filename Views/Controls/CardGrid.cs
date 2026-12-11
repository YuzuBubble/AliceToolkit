using System.Windows;
using System.Windows.Controls;

namespace AliceToolkit.Views.Controls;

public sealed class CardGrid : Panel
{
    public static readonly DependencyProperty MinimumColumnWidthProperty = DependencyProperty.Register(
        nameof(MinimumColumnWidth), typeof(double), typeof(CardGrid),
        new FrameworkPropertyMetadata(300d, FrameworkPropertyMetadataOptions.AffectsMeasure), IsNonNegativeFinite);

    public static readonly DependencyProperty SpacingProperty = DependencyProperty.Register(
        nameof(Spacing), typeof(double), typeof(CardGrid),
        new FrameworkPropertyMetadata(14d, FrameworkPropertyMetadataOptions.AffectsMeasure), IsNonNegativeFinite);

    public double MinimumColumnWidth
    {
        get => (double)GetValue(MinimumColumnWidthProperty);
        set => SetValue(MinimumColumnWidthProperty, value);
    }

    public double Spacing
    {
        get => (double)GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var columns = ColumnCount(availableSize.Width);
        var width = ColumnWidth(availableSize.Width, columns);
        foreach (UIElement child in InternalChildren)
        {
            child.Measure(new Size(width, double.PositiveInfinity));
        }

        var height = 0d;
        var desiredWidth = 0d;
        for (var index = 0; index < InternalChildren.Count; index += columns)
        {
            height += (index == 0 ? 0 : Spacing) + RowHeight(index, columns);
            var rowWidth = 0d;
            for (var column = 0; column < columns && index + column < InternalChildren.Count; column++)
            {
                rowWidth += (column == 0 ? 0 : Spacing) + InternalChildren[index + column].DesiredSize.Width;
            }
            desiredWidth = Math.Max(desiredWidth, rowWidth);
        }

        return new Size(double.IsInfinity(availableSize.Width) ? desiredWidth : availableSize.Width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var columns = ColumnCount(finalSize.Width);
        var width = ColumnWidth(finalSize.Width, columns);
        var y = 0d;
        for (var index = 0; index < InternalChildren.Count; index += columns)
        {
            var height = RowHeight(index, columns);
            for (var column = 0; column < columns && index + column < InternalChildren.Count; column++)
            {
                InternalChildren[index + column].Arrange(new Rect(column * (width + Spacing), y, width, height));
            }
            y += height + Spacing;
        }
        return finalSize;
    }

    private int ColumnCount(double width) =>
        InternalChildren.Count > 1 && double.IsFinite(width) && width >= 2 * MinimumColumnWidth + Spacing ? 2 : 1;

    private double ColumnWidth(double width, int columns) => (width - (columns - 1) * Spacing) / columns;

    private double RowHeight(int index, int columns)
    {
        var height = InternalChildren[index].DesiredSize.Height;
        return columns == 2 && index + 1 < InternalChildren.Count
            ? Math.Max(height, InternalChildren[index + 1].DesiredSize.Height)
            : height;
    }

    private static bool IsNonNegativeFinite(object value) => value is double number && double.IsFinite(number) && number >= 0;
}
