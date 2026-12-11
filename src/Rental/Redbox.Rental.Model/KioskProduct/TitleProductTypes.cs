namespace Redbox.Rental.Model.KioskProduct;

public static class TitleProductTypes
{
	public static TitleType[] GameFamilyTitleTypes = new TitleType[21]
	{
		TitleType.PS1,
		TitleType.PS5,
		TitleType.PSVita,
		TitleType.Xbox,
		TitleType.XboxSeries,
		TitleType.GameCube,
		TitleType.DSi,
		TitleType._3DS,
		TitleType.New3DS,
		TitleType.NintendoSwitch2,
		TitleType.Xbox360,
		TitleType.PS2,
		TitleType.PS3,
		TitleType.PSP,
		TitleType.Wii,
		TitleType.DS,
		TitleType.PC,
		TitleType.WiiU,
		TitleType.PS4,
		TitleType.XboxOne,
		TitleType.NintendoSwitch
	};

	// mods: the consoles added past what Redbox stocked, with the name their settings use: system.config
	// Games/GameEnable<name> and the registry's GameHasContent<name>, like Redbox's own platforms
	public static readonly (TitleType Type, string SettingName)[] AddedGameTitleTypes = new(TitleType, string)[10]
	{
		(TitleType.PS1, "PS1"),
		(TitleType.PS5, "PS5"),
		(TitleType.PSVita, "PSVita"),
		(TitleType.Xbox, "Xbox"),
		(TitleType.XboxSeries, "XboxSeries"),
		(TitleType.GameCube, "GameCube"),
		(TitleType.DSi, "DSi"),
		(TitleType._3DS, "3DS"),
		(TitleType.New3DS, "New3DS"),
		(TitleType.NintendoSwitch2, "NintendoSwitch2")
	};

	public static TitleType[] MovieFamilyTitleTypes = new TitleType[4]
	{
		TitleType.DVD,
		TitleType.Bluray,
		TitleType.DigitalCode,
		TitleType._4KUHD
	};
}
