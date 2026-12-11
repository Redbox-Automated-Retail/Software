using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Redbox.Core;
using Redbox.KioskEngine.ComponentModel;
using Redbox.Rental.Model.DataService;
using Redbox.Rental.Model.KioskProduct;
using Redbox.Rental.Model.Session;
using Redbox.Rental.Services.Session;
using Redbox.Rental.UI.Models;
using Redbox.Rental.UI.Properties;

namespace Redbox.Rental.Services.Controllers;

public class FormatFilterPopupViewController : BaseViewController
{
	private static bool IsDigitalCodeButtonEnabled
	{
		get
		{
			IDataService service = ServiceLocator.Instance.GetService<IDataService>();
			List<IKioskProduct> products = null;
			service?.GetProducts(BrowseViewFilter.ForSale, TitleFamily.Movies, TitleType.DigitalCode, BrowseSort.MerchandiseDate, null, null, null, null, isADAView: false, null, null, out products);
			if (products != null)
			{
				return products.Count > 0;
			}
			return false;
		}
	}

	private static IBrowseState BrowseState => Redbox.Rental.Services.Session.Session.Instance.BrowseState;

	public static void ConfigureFormatFilterPopupView()
	{
		BaseViewController.StopIdleTimer();
		CreateAndStartTimer();
		FrameworkElement viewUserControl = BaseViewController.GetViewUserControl();
		if (viewUserControl != null)
		{
			FormatSelectionPopupViewModel formatSelectionPopupViewModel = GetViewModel();
			if (formatSelectionPopupViewModel == null)
			{
				formatSelectionPopupViewModel = new FormatSelectionPopupViewModel();
			}
			formatSelectionPopupViewModel.HeaderText = Resources.format_filter_popup_text;
			formatSelectionPopupViewModel.CancelButtonText = Resources.cancel_button.ToUpper();
			formatSelectionPopupViewModel.OnCancelButtonClicked = delegate
			{
				ProcessButtonClick(TitleType.All, "cancel");
			};
			if (BrowseState.TitleFamily == TitleFamily.Games)
			{
				ShowPlatformBrands();
				return;
			}
			Style style = WPFFunctions.GetStyle(viewUserControl, "button_light_large_primary_style");
			int num = 0;
			if (IsTitleTypeAvailable(TitleType.DVD))
			{
				formatSelectionPopupViewModel.ButtonData.Add(new FormatButtonData(Resources.dvd, TitleType.DVD, style));
				num++;
			}
			if (IsTitleTypeAvailable(TitleType.Bluray))
			{
				formatSelectionPopupViewModel.ButtonData.Add(new FormatButtonData(Resources.blu_ray.ToUpper(), TitleType.Bluray, style));
				num++;
			}
			if (IsTitleTypeAvailable(TitleType._4KUHD))
			{
				formatSelectionPopupViewModel.ButtonData.Add(new FormatButtonData(Resources.four_k_uhd, TitleType._4KUHD, style));
				num++;
			}
			if (IsDigitalCodeButtonEnabled)
			{
				formatSelectionPopupViewModel.ButtonData.Add(new FormatButtonData(Resources.digital_code.ToUpper(), TitleType.DigitalCode, style));
				num++;
			}
			formatSelectionPopupViewModel.OnFormatButtonClicked = delegate(TitleType type)
			{
				ProcessButtonClick(type, type.GetDisplayName());
			};
			if (num == 3)
			{
				formatSelectionPopupViewModel.DialogWidth = 900;
			}
			else
			{
				formatSelectionPopupViewModel.DialogWidth = 750;
			}
			ConfigureTTS(formatSelectionPopupViewModel);
			viewUserControl.DataContext = formatSelectionPopupViewModel;
		}
	}

	// mods: on the games page PLATFORM > opens a two-step picker in the outlined button style, two columns wide:
	// first the brands that have games here ("Select a platform"), then that brand's consoles, with BACK.
	// A brand with a single console filters straight away, and with only one brand the popup opens on its
	// consoles. The platform being shown, and its brand, carry a check mark; tapping the checked platform
	// shows all games again.
	private enum PlatformBrand
	{
		PlayStation,
		Xbox,
		Nintendo,
		PC
	}

	private static readonly (PlatformBrand Brand, string Name, string Logo)[] PlatformBrands = new(PlatformBrand, string, string)[4]
	{
		(PlatformBrand.PlayStation, "PlayStation", "brand-playstation.png"),
		(PlatformBrand.Xbox, "Xbox", "brand-xbox.png"),
		(PlatformBrand.Nintendo, "Nintendo", "brand-nintendo.png"),
		(PlatformBrand.PC, "PC", "brand-pc.png")
	};

	private static readonly Dictionary<TitleType, string> PlatformLogos = new Dictionary<TitleType, string>
	{
		{ TitleType.PS2, "platform-ps2.png" },
		{ TitleType.PS3, "platform-ps3.png" },
		{ TitleType.PS4, "platform-ps4.png" },
		{ TitleType.PSP, "platform-psp.png" },
		{ TitleType.Xbox360, "platform-xbox-360.png" },
		{ TitleType.XboxOne, "platform-xbox-one.png" },
		{ TitleType.DS, "platform-ds.png" },
		{ TitleType.Wii, "platform-wii.png" },
		{ TitleType.WiiU, "platform-wii-u.png" },
		{ TitleType.NintendoSwitch, "platform-switch.png" },
		{ TitleType.PC, "platform-pc.png" },
		{ TitleType.PS1, "platform-ps1.png" },
		{ TitleType.PS5, "platform-ps5.png" },
		{ TitleType.PSVita, "platform-ps-vita.png" },
		{ TitleType.Xbox, "platform-xbox.png" },
		{ TitleType.XboxSeries, "platform-xbox-series.png" },
		{ TitleType.GameCube, "platform-gamecube.png" },
		{ TitleType.DSi, "platform-dsi.png" },
		{ TitleType._3DS, "platform-3ds.png" },
		{ TitleType.New3DS, "platform-new-3ds.png" },
		{ TitleType.NintendoSwitch2, "platform-switch-2.png" }
	};

	private static PlatformBrand GetPlatformBrand(TitleType platform)
	{
		switch (platform)
		{
		case TitleType.PS1:
		case TitleType.PS2:
		case TitleType.PS3:
		case TitleType.PS4:
		case TitleType.PS5:
		case TitleType.PSP:
		case TitleType.PSVita:
			return PlatformBrand.PlayStation;
		case TitleType.Xbox:
		case TitleType.Xbox360:
		case TitleType.XboxOne:
		case TitleType.XboxSeries:
			return PlatformBrand.Xbox;
		case TitleType.PC:
			return PlatformBrand.PC;
		default:
			return PlatformBrand.Nintendo;
		}
	}

	private static List<TitleType> GetBrandPlatforms(PlatformBrand brand)
	{
		return BrowseViewController.GetAvailableGamePlatforms().Where((TitleType p) => GetPlatformBrand(p) == brand).ToList();
	}

	private static void ShowPlatformBrands()
	{
		List<PlatformBrand> brands = (from b in PlatformBrands
			where GetBrandPlatforms(b.Brand).Count > 0
			select b.Brand).ToList();
		if (brands.Count == 1)
		{
			ShowPlatformConsoles(brands[0], canGoBack: false);
			return;
		}
		FormatSelectionPopupViewModel viewModel = CreatePlatformViewModel(Resources.select_a_platform);
		foreach (PlatformBrand brand in brands)
		{
			(PlatformBrand Brand, string Name, string Logo) info = PlatformBrands.First(((PlatformBrand Brand, string Name, string Logo) b) => b.Brand == brand);
			List<TitleType> consoles = GetBrandPlatforms(brand);
			viewModel.ButtonData.Add(new FormatButtonData(info.Name.ToUpper(), TitleType.All, PlatformButtonStyle)
			{
				Icon = LoadImage(info.Logo),
				IsChecked = consoles.Contains(BrowseState.TitleType),
				OnClick = delegate
				{
					if (consoles.Count == 1)
					{
						SelectPlatform(consoles[0]);
					}
					else
					{
						ShowPlatformConsoles(brand, canGoBack: true);
					}
				}
			});
		}
		ShowPlatformViewModel(viewModel);
	}

	private static void ShowPlatformConsoles(PlatformBrand brand, bool canGoBack)
	{
		FormatSelectionPopupViewModel viewModel = CreatePlatformViewModel(canGoBack ? PlatformBrands.First(((PlatformBrand Brand, string Name, string Logo) b) => b.Brand == brand).Name : Resources.select_a_platform);
		foreach (TitleType platform in GetBrandPlatforms(brand))
		{
			PlatformLogos.TryGetValue(platform, out var logo);
			viewModel.ButtonData.Add(new FormatButtonData(BrowseViewController.GetGamePlatformText(platform), platform, PlatformButtonStyle)
			{
				Icon = LoadImage(logo),
				IsChecked = BrowseState.TitleType == platform
			});
		}
		viewModel.OnFormatButtonClicked = SelectPlatform;
		if (canGoBack)
		{
			viewModel.BackButtonText = Resources.back_button.ToUpper();
			viewModel.BackButtonVisibility = Visibility.Visible;
			viewModel.OnBackButtonClicked = delegate
			{
				BaseViewController.AnalyticsService?.AddButtonPressEvent("FormatFilterPopupFilter", "Back");
				ShowPlatformBrands();
			};
		}
		ShowPlatformViewModel(viewModel);
	}

	private static void SelectPlatform(TitleType platform)
	{
		bool isCurrent = BrowseState.TitleType == platform;
		ProcessButtonClick(isCurrent ? TitleType.All : platform, platform.ToString(), isCurrent);
	}

	private static Style PlatformButtonStyle => WPFFunctions.GetStyle(BaseViewController.GetViewUserControl(), "button_light_large_secondary_style");

	private static FormatSelectionPopupViewModel CreatePlatformViewModel(string title)
	{
		FormatSelectionPopupViewModel viewModel = new FormatSelectionPopupViewModel();
		viewModel.DescriptionText = title;
		viewModel.CancelButtonText = Resources.cancel_button.ToUpper();
		viewModel.OnCancelButtonClicked = delegate
		{
			ProcessButtonClick(TitleType.All, "cancel");
		};
		viewModel.DialogWidth = 650;
		return viewModel;
	}

	// each step is a fresh view model, and restarts the popup's timeout so the customer gets the full time again
	private static void ShowPlatformViewModel(FormatSelectionPopupViewModel viewModel)
	{
		FrameworkElement viewUserControl = BaseViewController.GetViewUserControl();
		if (viewUserControl != null)
		{
			StopAndRemoveTimer();
			CreateAndStartTimer();
			ConfigureTTS(viewModel);
			viewUserControl.DataContext = viewModel;
		}
	}

	private static ImageSource LoadImage(string file)
	{
		if (string.IsNullOrEmpty(file))
		{
			return null;
		}
		try
		{
			return new BitmapImage(new Uri("pack://application:,,,/Redbox.Rental.UI;component/assets/images/" + file));
		}
		catch
		{
			return null;
		}
	}

	private static void ConfigureTTS(FormatSelectionPopupViewModel viewModel)
	{
		ITextToSpeechService service = ServiceLocator.Instance.GetService<ITextToSpeechService>();
		if (service != null && service.TTSEnabled)
		{
			viewModel.OnGetSpeechControl = () => FormatFilterPopupViewTextToSpeech.GetSpeechControl(GetViewModel);
		}
	}

	private static FormatSelectionPopupViewModel GetViewModel()
	{
		FrameworkElement viewUserControl = BaseViewController.GetViewUserControl();
		if (viewUserControl != null)
		{
			return viewUserControl.DataContext as FormatSelectionPopupViewModel;
		}
		return null;
	}

	private static bool IsTitleTypeAvailable(TitleType titleType)
	{
		IDataService service = ServiceLocator.Instance.GetService<IDataService>();
		List<IKioskProduct> products = null;
		service?.GetProducts(BrowseViewFilter.All, TitleFamily.Movies, titleType, BrowseSort.MerchandiseDate, null, null, null, null, isADAView: false, null, null, out products);
		if (products != null)
		{
			return products.Count > 0;
		}
		return false;
	}

	private static void ProcessButtonClick(TitleType filterType, string analysisText, bool clearPlatform = false)
	{
		if (clearPlatform)
		{
			// mods: the checked platform tapped again: back to all games
			BaseViewController.AnalyticsService?.AddButtonPressEvent("FormatFilterPopupFilter", analysisText + ",Deselect");
			BrowseState.TitleType = TitleType.All;
			BrowseState.BrowseSelectedSort = BrowseSelectedSort.Newest;
			BrowseState.BrowseMode = BrowseFunctions.GetBrowseMode(TitleType.All);
			BrowseState.PageNumber = 1;
		}
		else if (!BaseViewController.IsADAMode && filterType == TitleType.All)
		{
			BaseViewController.AnalyticsService?.AddButtonPressEvent("FormatFilterPopupFilter", "Cancel");
		}
		else
		{
			BaseViewController.AnalyticsService?.AddButtonPressEvent("FormatFilterPopupFilter", filterType.ToString());
			BrowseState.TitleType = filterType;
			BrowseState.BrowseSelectedSort = ((BrowseState.TitleFamily == TitleFamily.Games) ? BrowseViewController.GetGamePlatformSort(filterType) : TitleTypeToSelectedSort(filterType));
			BrowseState.BrowseMode = BrowseFunctions.GetBrowseMode(filterType);
			BrowseState.PageNumber = 1;
			BrowseState.BrowsePriceRangeFilter = null;
			BrowseState.BrowseStudio = null;
		}
		OrchestrationService.ViewGoBackSafe("FormatFilterPopupViewController " + analysisText, popOnly: false);
	}

	private static BrowseSelectedSort TitleTypeToSelectedSort(TitleType filterType)
	{
		return filterType switch
		{
			TitleType.Bluray => BrowseSelectedSort.Bluray, 
			TitleType.DVD => BrowseSelectedSort.Dvd, 
			TitleType.DigitalCode => BrowseSelectedSort.DigitalCode, 
			TitleType._4KUHD => BrowseSelectedSort._4KUHD, 
			_ => BrowseSelectedSort.Newest, 
		};
	}

	private static void CreateAndStartTimer()
	{
		ITimerService service = ServiceLocator.Instance.GetService<ITimerService>();
		int timeOut = OrchestrationService.TTSGetTimeout("medium", 15000);
		ServiceLocator.Instance.GetService<IViewService>()?.GetCurrentViewAnalyticsName();
		(service?.CreateTimer("FormatFilterPopupViewTimer", timeOut, timeOut, delegate
		{
			BaseViewController.AnalyticsService?.AddTimeoutEvent(timeOut);
			OrchestrationService.ViewGoBackSafe("FormatFilterPopupViewController time out", popOnly: false);
		}))?.Start();
	}

	private static void StopAndRemoveTimer()
	{
		ITimerService service = ServiceLocator.Instance.GetService<ITimerService>();
		(service?.GetTimer("FormatFilterPopupViewTimer"))?.Stop();
		service?.RemoveTimer("FormatFilterPopupViewTimer");
	}

	public static void LeaveFormatFilterPopupView()
	{
		StopAndRemoveTimer();
		BaseViewController.StartIdleTimer();
	}
}
