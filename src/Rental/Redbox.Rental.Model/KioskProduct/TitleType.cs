using System.ComponentModel.DataAnnotations;

namespace Redbox.Rental.Model.KioskProduct;

public enum TitleType
{
	[TitleFamily(TitleFamily = TitleFamily.All)]
	[Display(Name = "All", Description = "All")]
	All = 0,
	[TitleFamily(TitleFamily = TitleFamily.Movies)]
	[Display(Name = "DVD", Description = "DVD")]
	DVD = 1,
	[TitleFamily(TitleFamily = TitleFamily.Movies)]
	[Display(Name = "Bluray", Description = "Blu-ray")]
	Bluray = 2,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "Xbox360", Description = "Xbox 360")]
	Xbox360 = 3,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "PS2", Description = "PS2")]
	PS2 = 4,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "PS3", Description = "PS3")]
	PS3 = 5,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "PSP", Description = "PSP")]
	PSP = 6,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "Wii", Description = "Wii")]
	Wii = 7,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "DS", Description = "Nintendo DS")]
	DS = 8,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "PC", Description = "PC")]
	PC = 9,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "WiiU", Description = "Wii U")]
	WiiU = 10,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "PS4", Description = "PS4")]
	PS4 = 11,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "XboxOne", Description = "Xbox One")]
	XboxOne = 12,
	[TitleFamily(TitleFamily = TitleFamily.Movies)]
	[Display(Name = "DigitalCode", Description = "Digital Code")]
	DigitalCode = 17,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "NintendoSwitch", Description = "Nintendo Switch")]
	NintendoSwitch = 18,
	[TitleFamily(TitleFamily = TitleFamily.Movies)]
	[Display(Name = "4K UHD", Description = "4K UHD")]
	_4KUHD = 19,
	// mods: consoles Redbox never stocked. Numbered from 101 so they can't collide with a product type id Redbox
	// might have used later; the backend sends these ids as ProductTypeId.
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "PS1", Description = "PlayStation")]
	PS1 = 101,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "PS5", Description = "PS5")]
	PS5 = 102,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "PSVita", Description = "PS Vita")]
	PSVita = 103,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "Xbox", Description = "Xbox")]
	Xbox = 104,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "XboxSeries", Description = "Xbox Series X|S")]
	XboxSeries = 105,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "GameCube", Description = "GameCube")]
	GameCube = 106,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "DSi", Description = "DSi")]
	DSi = 107,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "3DS", Description = "3DS")]
	_3DS = 108,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "New3DS", Description = "New 3DS")]
	New3DS = 109,
	[TitleFamily(TitleFamily = TitleFamily.Games)]
	[Display(Name = "NintendoSwitch2", Description = "Nintendo Switch 2")]
	NintendoSwitch2 = 110
}
