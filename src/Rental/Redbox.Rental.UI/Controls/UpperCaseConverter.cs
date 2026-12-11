using System;
using System.Globalization;
using System.Windows.Data;

namespace Redbox.Rental.UI.Controls;

// mods: shows bound text in capitals, so restored labels match the other start screen buttons
public class UpperCaseConverter : IValueConverter
{
	public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
	{
		return (value as string)?.ToUpper(culture) ?? value;
	}

	public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
	{
		return Binding.DoNothing;
	}
}
