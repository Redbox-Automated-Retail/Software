using System.Windows.Input;

namespace Redbox.Rental.UI;

public class Commands
{
	public static readonly RoutedCommand GeneralClickCommand = new RoutedCommand();

	public static readonly RoutedCommand RentOrBuyMoviesCommand = new RoutedCommand();

	public static readonly RoutedCommand RentOrBuyGamesCommand = new RoutedCommand();

	public static readonly RoutedCommand BuyMoviesCommand = new RoutedCommand();

	public static readonly RoutedCommand BuyGamesCommand = new RoutedCommand();

	public static readonly RoutedCommand ReturnProductCommand = new RoutedCommand();

	public static readonly RoutedCommand PickupProductCommand = new RoutedCommand();

	public static readonly RoutedCommand ToggleADAModeCommand = new RoutedCommand();

	public static readonly RoutedCommand ToggleLanguageModeCommand = new RoutedCommand();

	public static readonly RoutedCommand HelpCommand = new RoutedCommand();

	public static readonly RoutedCommand SignInCommand = new RoutedCommand();

	public static readonly RoutedCommand SignOutCommand = new RoutedCommand();

	public static readonly RoutedCommand SignInTooltipCommand = new RoutedCommand();

	public static readonly RoutedCommand ExitBurnInViewCommand = new RoutedCommand();

	public static readonly RoutedCommand BannerClickCommand = new RoutedCommand();

	public static readonly RoutedCommand RentAndBuyMoviesCommand = new RoutedCommand();

	public static readonly RoutedCommand RentAndBuyGamesCommand = new RoutedCommand();

	public static readonly RoutedCommand MoreInfoCommand = new RoutedCommand();

	public static readonly RoutedCommand BuyCommand = new RoutedCommand();

	public static readonly RoutedCommand PrimaryCommand = new RoutedCommand();

	public static readonly RoutedCommand BluRayCommand = new RoutedCommand();

	public static readonly RoutedCommand SeeFullDetailsCommand = new RoutedCommand();

	public static readonly RoutedCommand RedboxPlusInfoCommand = new RoutedCommand();

	public static readonly RoutedCommand DualInStockLearnMoreCommand = new RoutedCommand();

	public static readonly RoutedCommand BrowseItemSelectedCommand = new RoutedCommand();

	public static readonly RoutedCommand BrowseItemAddCommand = new RoutedCommand();

	public static readonly RoutedCommand BrowseItemCancelCommand = new RoutedCommand();

	public static readonly RoutedCommand MoreLikeThisCommand = new RoutedCommand();

	public static readonly RoutedCommand AddDVDCommand = new RoutedCommand();

	public static readonly RoutedCommand AddBluRayCommand = new RoutedCommand();

	public static readonly RoutedCommand Add4kUhdCommand = new RoutedCommand();

	public static readonly RoutedCommand CancelTitleRollupOverlayCommand = new RoutedCommand();

	public static readonly RoutedCommand TitleRollupOverlayTimeoutCommand = new RoutedCommand();

	public static readonly RoutedCommand StatisticsPopupCommand = new RoutedCommand();

	public static readonly RoutedCommand CheckOutCommand = new RoutedCommand();

	public static readonly RoutedCommand BrowseFilterCommand = new RoutedCommand();

	public static readonly RoutedCommand BrowseTopMenuCommand = new RoutedCommand();

	public static readonly RoutedCommand ResetIdleTimerCommand = new RoutedCommand();

	public static readonly RoutedCommand PageLeftCommand = new RoutedCommand();

	public static readonly RoutedCommand PageRightCommand = new RoutedCommand();

	public static readonly RoutedCommand BrowseGroupSelectedCommand = new RoutedCommand();

	public static readonly RoutedCommand ToggleTitleFamily1Command = new RoutedCommand();

	public static readonly RoutedCommand MyPerksCommand = new RoutedCommand();

	public static readonly RoutedCommand HomeCommand = new RoutedCommand();

	public static readonly RoutedCommand BrowseMessagePopupInfoCommand = new RoutedCommand();

	public static readonly RoutedCommand BrowseMessagePopupCloseCommand = new RoutedCommand();

	public static readonly RoutedCommand BrowseRedboxPlusTooltipCommand = new RoutedCommand();

	public static readonly RoutedCommand TermsAndPrivacyCommand = new RoutedCommand();

	public static readonly RoutedCommand PromoCodeCommand = new RoutedCommand();

	public static readonly RoutedCommand PayCommand = new RoutedCommand();

	public static readonly RoutedCommand UsePointsCommand = new RoutedCommand();

	public static readonly RoutedCommand PointsBalanceInfoCommand = new RoutedCommand();

	public static readonly RoutedCommand AddMovieCommand = new RoutedCommand();

	public static readonly RoutedCommand AddGameCommand = new RoutedCommand();

	public static readonly RoutedCommand UpdateBagCommand = new RoutedCommand();

	public static readonly RoutedCommand ViewOfferDetailsCommand = new RoutedCommand();

	public static readonly RoutedCommand ScanRedboxPlusQRCodeCommand = new RoutedCommand();

	public static readonly RoutedCommand ViewRedboxPlusOfferCommand = new RoutedCommand();

	public static readonly RoutedCommand Button1Command = new RoutedCommand();

	public static readonly RoutedCommand Button2Command = new RoutedCommand();

	public static readonly RoutedCommand StartOverCommand = new RoutedCommand();

	public static readonly RoutedCommand GoBackCommand = new RoutedCommand();

	public static readonly RoutedCommand MoreCollectionsCommand = new RoutedCommand();

	public static readonly RoutedCommand CancelDialogCommand = new RoutedCommand();

	public static readonly RoutedCommand FormatFilterPopupCommand = new RoutedCommand();

	public static readonly RoutedCommand ForSaleFilterPopupCommand = new RoutedCommand();

	public static readonly RoutedCommand NoThanksCommand = new RoutedCommand();

	public static readonly RoutedCommand UpgradeCommand = new RoutedCommand();

	public static readonly RoutedCommand ToggleUpsellCommand = new RoutedCommand();

	public static readonly DynamicRoutedCommand KeyButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand BackButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand ClearButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand DomainButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand DotComButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand SpaceButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand ForgotPasswordButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand CancelButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand ContinueButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand CapButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand EmailSelectedCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand TermsButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand SelectedButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand SnapshotButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand PerksButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand PromoButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand OtherButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand SeeRedboxPlusMoviesButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand PhonePinButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand EmailCodeButtonCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand PointsIncludeCommand = new DynamicRoutedCommand();

	public static readonly DynamicRoutedCommand PointsExcludeCommand = new DynamicRoutedCommand();

	public static readonly RoutedCommand PickupCommand = new RoutedCommand();

	public static readonly RoutedCommand OkCommand = new RoutedCommand();
}
