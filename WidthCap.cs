using System.Windows;
using System.Windows.Controls;

namespace WorktreeHelper;

/// <summary>
/// Holds wrapping text that should take whatever width the window already has, but not make
/// the window wider than <see cref="MaxGrow"/> to fit it.
/// </summary>
/// <remarks>
/// The window sizes itself to what its content asks for, and wrapping text asks for the width
/// of its whole message on one line: a long git error took the window to the width of the
/// screen. A plain MaxWidth would stop that, but would also wrap the text early in a window
/// its rows had already made wide. This asks for at most <see cref="MaxGrow"/>, and still lays
/// the text out across all the width it is given, wrapping to as many lines as that takes.
/// </remarks>
public sealed class WidthCap : Decorator
{
    /// <summary>The most width the content may ask the window for.</summary>
    public double MaxGrow { get; set; } = 480;

    protected override Size MeasureOverride(Size constraint)
    {
        if (Child is null) return default;
        // Measured at the width it is offered, so the height is that of the text wrapped there.
        Child.Measure(constraint);
        var wanted = Child.DesiredSize;
        return new Size(Math.Min(wanted.Width, MaxGrow), wanted.Height);
    }

    protected override Size ArrangeOverride(Size arrangeSize)
    {
        Child?.Arrange(new Rect(arrangeSize));
        return arrangeSize;
    }
}
