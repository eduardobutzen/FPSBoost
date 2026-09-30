using System.Globalization;
using System.Windows;
using System.Windows.Data;
using System.Windows.Media;
using PhantonBoost.Hardware.Diagnostics;

namespace PhantonBoost.App.Converters;

/// <summary>Pinta o indicador do achado conforme a gravidade.</summary>
public sealed class SeverityToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var key = value is FindingSeverity severity
            ? severity switch
            {
                FindingSeverity.Critical => "CriticalBrush",
                FindingSeverity.Warning => "WarningBrush",
                _ => "InfoBrush"
            }
            : "InfoBrush";

        return Application.Current.TryFindResource(key) as Brush ?? Brushes.Gray;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

/// <summary>
/// Resolve uma chave de pincel do tema em tempo de execucao. Deixa o ViewModel decidir a cor
/// do selo de estado sem precisar conhecer WPF nem carregar um Brush.
/// </summary>
public sealed class ResourceKeyToBrushConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is string key && Application.Current.TryFindResource(key) is Brush brush
            ? brush
            : Brushes.Gray;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}

public sealed class BoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Visibility.Visible;
}

public sealed class InverseBoolToVisibilityConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is true ? Visibility.Collapsed : Visibility.Visible;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is Visibility.Collapsed;
}

/// <summary>
/// Inverte um booleano. Usado onde a propriedade natural do modelo e a negacao do que o
/// controle espera - "protegido" contra "pode mexer", por exemplo.
/// </summary>
public sealed class InverseBoolConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not true;

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is not true;
}
