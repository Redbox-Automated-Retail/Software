using System;
using System.Windows;
using System.Windows.Media;
using Redbox.Rental.Model.KioskProduct;

namespace Redbox.Rental.UI.Models;

public class FormatButtonData
{
	public string Text { get; set; }

	public string Line2Text { get; set; }

	public TitleType Format { get; set; }

	public bool IsEnabled { get; set; }

	public Style Style { get; set; }

	// mods: a logo shown instead of Text (game platforms), and a check mark on the current choice
	public ImageSource Icon { get; set; }

	public bool IsChecked { get; set; }

	// mods: when set, tapping the button runs this instead of picking Format (the platform popup's brand buttons)
	public Action OnClick { get; set; }

	public FormatButtonData(string text, TitleType format, Style style, string line2Text = null, bool isEnabled = true)
	{
		Text = text;
		Line2Text = line2Text;
		Format = format;
		IsEnabled = isEnabled;
		Style = style;
	}
}
