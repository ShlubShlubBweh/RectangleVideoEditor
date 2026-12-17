
using System;
using System.Collections.Generic;
using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace RectangleVideoEditor.Converters;

public class TrackSelectionBackgroundConverter : IMultiValueConverter
{
    public object? Convert(
    IList<object?> values,
    Type targetType,
    object? parameter,
    CultureInfo culture)
    {
        if (values.Count < 5)
            return null;

        bool isSelected = values[0] is true;
        bool isPrimarySelected = values[1] is true;

        // The primary selection takes precedence.
        if (isPrimarySelected && values[3] is IBrush primaryBrush)
            return primaryBrush;

        if (isSelected && values[2] is IBrush selectedBrush)
            return selectedBrush;

        // Use the standard track-header background.
        return values[4] as IBrush;
    }
}
