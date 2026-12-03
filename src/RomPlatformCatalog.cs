using System;
using System.Collections.Generic;
using System.Linq;

namespace BR_Libretro;

internal enum RomPhysicalFormat { NesCartridge, SnesCartridge, GenesisCartridge, Cartridge, HandheldCartridge, NativeGameCase, NativeCdCase }

internal sealed class RomPlatform
{
    internal string Id { get; init; }
    internal string DisplayName { get; init; }
    internal string FolderName { get; init; }
    internal RomPhysicalFormat PhysicalFormat { get; init; }
    internal string[] Extensions { get; init; } = Array.Empty<string>();
    internal string[] PreferredCores { get; init; } = Array.Empty<string>();
    internal int IgdbPlatformId { get; init; }
    internal bool Experimental { get; init; }
    internal bool ExpandZipEntries { get; init; } = true;

    internal bool Supports(string extension) => Extensions.Contains(extension.TrimStart('.'), StringComparer.OrdinalIgnoreCase);
}

internal static class RomPlatformCatalog
{
    private static readonly Dictionary<string, RomPlatform> Platforms = new(StringComparer.OrdinalIgnoreCase)
    {
        ["nes"] = New("nes", "Nintendo Entertainment System / Famicom Disk System", "NES", RomPhysicalFormat.NesCartridge, 18, new[] { "nes", "fds", "unf", "unif" }, "mesen", "fceumm", "nestopia", "mesen2", "rustynes", "quicknes", "fixnes"),
        ["snes"] = New("snes", "Super Nintendo", "SNES", RomPhysicalFormat.SnesCartridge, 19, new[] { "sfc", "smc" }, "snes9x", "bsnes", "mesen-s", "mesen2", "mednafen_snes", "mednafen_supafaust", "snes9x2010", "snes9x2005", "snes9x2005_plus", "snes9x2002", "bsnes_hd_beta", "bsnes-jg", "bsnes2014_accuracy", "bsnes2014_balanced", "bsnes2014_performance", "bsnes_cplusplus98", "bsnes_mercury_accuracy", "bsnes_mercury_balanced", "bsnes_mercury_performance", "nside_sfc_balanced"),
        ["genesis"] = New("genesis", "Sega Genesis / Mega Drive", "Genesis", RomPhysicalFormat.GenesisCartridge, 29, new[] { "md", "gen", "smd" }, "genesis_plus_gx", "picodrive", "genesis_plus_gx_wide", "blastem", "clownmdemu"),
        ["gb"] = New("gb", "Game Boy", "Game Boy", RomPhysicalFormat.HandheldCartridge, 33, new[] { "gb" }, "gambatte", "mgba", "sameboy", "mesen2", "gearboy", "tgbdual", "vbam", "skyemu", "fixgb", "irogb", "DoubleCherryGB"),
        ["gbc"] = New("gbc", "Game Boy Color", "Game Boy Color", RomPhysicalFormat.HandheldCartridge, 22, new[] { "gbc" }, "gambatte", "mgba", "sameboy", "mesen2", "gearboy", "tgbdual", "vbam", "fixgb", "irogb", "DoubleCherryGB"),
        ["gba"] = New("gba", "Game Boy Advance", "Game Boy Advance", RomPhysicalFormat.HandheldCartridge, 24, new[] { "gba" }, "mgba", "vbam", "gpsp", "mesen2", "meteor", "mednafen_gba", "skyemu", "vba_next", "noods"),
        ["psx"] = New("psx", "PlayStation", "PlayStation", RomPhysicalFormat.NativeCdCase, 7, new[] { "cue", "chd", "pbp", "m3u" }, "pcsx_rearmed", "swanstation", "mednafen_psx", "mednafen_psx_hw"),
        ["doom"] = New("doom", "Doom", "Doom", RomPhysicalFormat.NativeGameCase, 6, new[] { "wad", "iwad", "pwad", "pk3" }, "prboom", "uzdoom"),
        ["mastersystem"] = New("mastersystem", "Sega Master System", "Master System", RomPhysicalFormat.NativeGameCase, 64, new[] { "sms" }, "genesis_plus_gx", "gearsystem", "picodrive", "genesis_plus_gx_wide", "smsplus", "blastem", "mesen2"),
        ["gamegear"] = New("gamegear", "Sega Game Gear", "Game Gear", RomPhysicalFormat.NativeGameCase, 35, new[] { "gg" }, "genesis_plus_gx", "gearsystem", "picodrive", "genesis_plus_gx_wide", "smsplus", "blastem", "mesen2"),
        ["sg1000"] = New("sg1000", "Sega SG-1000", "SG-1000", RomPhysicalFormat.NativeGameCase, 0, new[] { "sg" }, "gearsystem", "genesis_plus_gx", "genesis_plus_gx_wide", "smsplus", "blastem", "mesen2", "picodrive"),
        ["segacd"] = New("segacd", "Sega CD / Mega-CD", "Sega CD", RomPhysicalFormat.NativeCdCase, 78, new[] { "cue", "chd", "iso", "m3u" }, "genesis_plus_gx", "picodrive", "genesis_plus_gx_wide", "clownmdemu"),
        ["sega32x"] = New("sega32x", "Sega 32X", "Sega 32X", RomPhysicalFormat.NativeGameCase, 30, new[] { "32x" }, "picodrive"),
        ["saturn"] = New("saturn", "Sega Saturn", "Saturn", RomPhysicalFormat.NativeCdCase, 32, new[] { "cue", "chd", "ccd", "m3u" }, "mednafen_saturn", "yabause", "ymir", "yabasanshiro", "kronos"),
        ["dreamcast"] = Experimental("dreamcast", "Sega Dreamcast", "Dreamcast", RomPhysicalFormat.NativeCdCase, 23, new[] { "gdi", "cue", "chd", "cdi", "m3u" }, "flycast", "parallel_dc"),
        ["atari2600"] = New("atari2600", "Atari 2600", "Atari 2600", RomPhysicalFormat.NativeGameCase, 59, new[] { "a26", "bin" }, "stella", "stella2023", "stella2014", "tia"),
        ["atari7800"] = New("atari7800", "Atari 7800", "Atari 7800", RomPhysicalFormat.NativeGameCase, 60, new[] { "a78", "bin" }, "prosystem"),
        ["atarilynx"] = New("atarilynx", "Atari Lynx", "Atari Lynx", RomPhysicalFormat.NativeGameCase, 61, new[] { "lnx", "lyx" }, "handy", "mednafen_lynx", "gearlynx", "holani"),
        ["atarijaguar"] = New("atarijaguar", "Atari Jaguar", "Atari Jaguar", RomPhysicalFormat.NativeGameCase, 62, new[] { "j64", "jag" }, "virtualjaguar"),
        ["atarist"] = New("atarist", "Atari ST", "Atari ST", RomPhysicalFormat.NativeGameCase, 0, new[] { "st", "msa", "stx", "dim", "ipf", "m3u" }, "hatari", "hatarib", "hatari2014"),
        ["pce"] = New("pce", "PC Engine / TurboGrafx-16", "PC Engine", RomPhysicalFormat.NativeGameCase, 86, new[] { "pce" }, "mednafen_pce_fast", "mednafen_pce", "geargrafx", "mesen2"),
        ["pcecd"] = New("pcecd", "PC Engine CD / TurboGrafx-CD", "PC Engine CD", RomPhysicalFormat.NativeCdCase, 0, new[] { "cue", "chd", "ccd", "toc", "m3u" }, "mednafen_pce_fast", "mednafen_pce", "geargrafx", "mesen2", "mednafen_supergrafx"),
        ["supergrafx"] = New("supergrafx", "PC Engine SuperGrafx", "SuperGrafx", RomPhysicalFormat.NativeGameCase, 0, new[] { "sgx" }, "mednafen_supergrafx", "mednafen_pce", "geargrafx"),
        ["pcfx"] = New("pcfx", "NEC PC-FX", "PC-FX", RomPhysicalFormat.NativeCdCase, 0, new[] { "cue", "chd", "ccd", "toc" }, "mednafen_pcfx"),
        ["ngp"] = New("ngp", "Neo Geo Pocket / Color", "Neo Geo Pocket", RomPhysicalFormat.NativeGameCase, 0, new[] { "ngp", "ngc", "ngpc", "npc" }, "mednafen_ngp", "race"),
        ["wonderswan"] = New("wonderswan", "WonderSwan / Color", "WonderSwan", RomPhysicalFormat.NativeGameCase, 0, new[] { "ws", "wsc" }, "mednafen_wswan", "mesen2"),
        ["virtualboy"] = New("virtualboy", "Nintendo Virtual Boy", "Virtual Boy", RomPhysicalFormat.NativeGameCase, 87, new[] { "vb", "vboy" }, "mednafen_vb"),
        ["pokemini"] = New("pokemini", "Pokémon Mini", "Pokemon Mini", RomPhysicalFormat.NativeGameCase, 0, new[] { "min" }, "pokemini"),
        ["colecovision"] = New("colecovision", "ColecoVision", "ColecoVision", RomPhysicalFormat.NativeGameCase, 0, new[] { "col", "cv", "bin", "rom" }, "gearcoleco", "jollycv", "bluemsx"),
        ["intellivision"] = New("intellivision", "Intellivision", "Intellivision", RomPhysicalFormat.NativeGameCase, 0, new[] { "int", "bin", "rom" }, "freeintv"),
        ["msx"] = New("msx", "MSX / MSX2", "MSX", RomPhysicalFormat.NativeGameCase, 0, new[] { "rom", "mx1", "mx2", "dsk", "cas", "m3u" }, "bluemsx", "fmsx", "openmsx"),
        ["arcade"] = New("arcade", "Arcade", "Arcade", RomPhysicalFormat.NativeGameCase, 52, new[] { "zip", "7z" }, "fbneo", "mame", "mame2000", "mame2003", "mame2010", "mame2015", "mame2016", "hbmame", "fbalpha2012", "dice"),
        ["mame2003"] = New("mame2003", "Arcade (MAME 2003-Plus sets)", "MAME 2003-Plus", RomPhysicalFormat.NativeGameCase, 52, new[] { "zip" }, "mame2003_plus"),
        ["neogeo"] = New("neogeo", "Neo Geo MVS / AES", "Neo Geo", RomPhysicalFormat.NativeGameCase, 0, new[] { "zip", "neo" }, "fbalpha2012_neogeo", "geolith"),
        ["dos"] = New("dos", "MS-DOS", "DOS", RomPhysicalFormat.NativeGameCase, 13, new[] { "dosz", "zip", "exe", "com", "bat", "conf", "cue", "chd", "iso", "img", "ima", "vhd", "m3u", "m3u8" }, "dosbox_pure", "rust_dos", "dosbox_core", "dosbox_svn", "dosbox"),
        ["c64"] = New("c64", "Commodore 64", "Commodore 64", RomPhysicalFormat.NativeGameCase, 15, new[] { "d64", "d71", "d81", "g64", "t64", "tap", "prg", "crt", "m3u" }, "vice_x64", "vice_x64sc", "vice_xscpu64", "frodo"),
        ["c128"] = New("c128", "Commodore 128", "Commodore 128", RomPhysicalFormat.NativeGameCase, 0, new[] { "d64", "d71", "d81", "g64", "t64", "tap", "prg", "crt", "m3u" }, "vice_x128"),
        ["vic20"] = New("vic20", "Commodore VIC-20", "VIC-20", RomPhysicalFormat.NativeGameCase, 0, new[] { "prg", "crt", "tap", "20", "40", "60", "a0", "b0", "rom" }, "vice_xvic"),
        ["zxspectrum"] = New("zxspectrum", "ZX Spectrum", "ZX Spectrum", RomPhysicalFormat.NativeGameCase, 0, new[] { "tzx", "tap", "z80", "sna", "szx", "dsk", "m3u" }, "fuse"),
        ["amstradcpc"] = New("amstradcpc", "Amstrad CPC", "Amstrad CPC", RomPhysicalFormat.NativeGameCase, 0, new[] { "dsk", "sna", "cdt", "cpr", "m3u" }, "cap32", "crocods"),
        ["amiga"] = New("amiga", "Commodore Amiga", "Amiga", RomPhysicalFormat.NativeGameCase, 16, new[] { "adf", "adz", "dms", "hdf", "lha", "ipf", "m3u" }, "puae", "puae2021", "amiberry"),
        ["pc98"] = New("pc98", "NEC PC-98", "PC-98", RomPhysicalFormat.NativeGameCase, 0, new[] { "d98", "fdi", "fdd", "d88", "hdm", "hdi", "nhd" }, "np2kai", "nekop2"),
        ["x68000"] = New("x68000", "Sharp X68000", "X68000", RomPhysicalFormat.NativeGameCase, 0, new[] { "dim", "img", "d88", "hdm", "hdf", "m3u" }, "px68k"),
        ["odyssey2"] = New("odyssey2", "Odyssey² / Videopac", "Odyssey2", RomPhysicalFormat.NativeGameCase, 0, new[] { "bin" }, "o2em"),
        ["scummvm"] = DirectOnly("scummvm", "ScummVM", "ScummVM", RomPhysicalFormat.NativeGameCase, 0, new[] { "scummvm" }, "scummvm"),
        ["nds"] = New("nds", "Nintendo DS", "Nintendo DS", RomPhysicalFormat.NativeGameCase, 20, new[] { "nds", "ids" }, "desmume2015", "desmume", "melondsds", "melonds", "noods", "skyemu"),
        ["3do"] = New("3do", "3DO Interactive Multiplayer", "3DO", RomPhysicalFormat.NativeCdCase, 0, new[] { "cue", "chd", "iso" }, "opera"),
        ["cdi"] = New("cdi", "Philips CD-i", "CD-i", RomPhysicalFormat.NativeCdCase, 0, new[] { "cue", "chd", "iso", "m3u" }, "same_cdi", "cdi2015"),
        ["n64"] = Experimental("n64", "Nintendo 64", "Nintendo 64", RomPhysicalFormat.NativeGameCase, 4, new[] { "n64", "v64", "z64" }, "mupen64plus_next", "parallel_n64", "n64emu"),
        ["psp"] = Experimental("psp", "PlayStation Portable", "PSP", RomPhysicalFormat.NativeGameCase, 38, new[] { "iso", "cso", "chd", "pbp" }, "ppsspp"),
        ["ps2"] = Experimental("ps2", "PlayStation 2", "PlayStation 2", RomPhysicalFormat.NativeGameCase, 8, new[] { "iso", "chd", "cso", "cue" }, "play", "pcsx2", "pcee2"),
        ["gamecube"] = Experimental("gamecube", "Nintendo GameCube", "GameCube", RomPhysicalFormat.NativeGameCase, 21, new[] { "iso", "gcm", "rvz", "gcz" }, "dolphin"),
        ["wii"] = Experimental("wii", "Nintendo Wii", "Wii", RomPhysicalFormat.NativeGameCase, 5, new[] { "iso", "wbfs", "rvz", "gcz" }, "dolphin"),
        ["atari5200"] = New("atari5200", "Atari 5200", "Atari 5200", RomPhysicalFormat.NativeGameCase, 0, new[] { "a52" }, "a5200", "atari800"),
        ["atari8bit"] = New("atari8bit", "Atari 8-bit computers", "Atari 8-bit", RomPhysicalFormat.NativeGameCase, 0, new[] { "atr", "atx", "xex", "cas", "car", "xfd", "dcm" }, "atari800"),
        ["arduboy"] = New("arduboy", "Arduboy", "Arduboy", RomPhysicalFormat.NativeGameCase, 0, new[] { "hex", "arduboy" }, "ardens", "arduous"),
        ["apple2"] = New("apple2", "Apple II", "Apple II", RomPhysicalFormat.NativeGameCase, 0, new[] { "dsk", "do", "po", "nib", "woz", "2mg", "2img", "hdv", "m3u" }, "applewin"),
        ["bbcmicro"] = New("bbcmicro", "BBC Micro", "BBC Micro", RomPhysicalFormat.NativeGameCase, 0, new[] { "ssd", "dsd" }, "b2"),
        ["channelf"] = New("channelf", "Fairchild Channel F", "Channel F", RomPhysicalFormat.NativeGameCase, 0, new[] { "chf", "bin" }, "freechaf"),
        ["enterprise"] = New("enterprise", "Enterprise 64/128", "Enterprise 128", RomPhysicalFormat.NativeGameCase, 0, new[] { "128", "dtf", "trn" }, "ep128emu_core"),
        ["fm_towns"] = New("fm_towns", "FM Towns", "FM Towns", RomPhysicalFormat.NativeCdCase, 0, new[] { "cue", "chd", "iso", "d77", "d88", "hdm", "m3u" }, "geartowns"),
        ["adam"] = New("adam", "Coleco ADAM", "Coleco ADAM", RomPhysicalFormat.NativeGameCase, 0, new[] { "ddp", "dsk", "m3u" }, "gearcoleco"),
        ["creativision"] = New("creativision", "CreatiVision / My Vision", "CreatiVision", RomPhysicalFormat.NativeGameCase, 0, new[] { "myv", "bin", "rom" }, "jollycv"),
        ["cps1"] = New("cps1", "Capcom CPS-1", "CPS-1", RomPhysicalFormat.NativeGameCase, 0, new[] { "zip" }, "fbalpha2012_cps1"),
        ["cps2"] = New("cps2", "Capcom CPS-2", "CPS-2", RomPhysicalFormat.NativeGameCase, 0, new[] { "zip" }, "fbalpha2012_cps2"),
        ["cps3"] = New("cps3", "Capcom CPS-3", "CPS-3", RomPhysicalFormat.NativeGameCase, 0, new[] { "zip" }, "fbalpha2012_cps3"),
        ["gx4000"] = New("gx4000", "Amstrad GX4000", "GX4000", RomPhysicalFormat.NativeGameCase, 0, new[] { "cpr" }, "cap32"),
        ["pc88"] = New("pc88", "NEC PC-88", "PC-88", RomPhysicalFormat.NativeGameCase, 0, new[] { "d88", "u88", "m3u" }, "quasi88"),
        ["neogeocd"] = New("neogeocd", "Neo Geo CD", "Neo Geo CD", RomPhysicalFormat.NativeCdCase, 0, new[] { "cue", "chd" }, "neocd"),
        ["svision"] = New("svision", "Watara Supervision", "Supervision", RomPhysicalFormat.NativeGameCase, 0, new[] { "sv" }, "potator"),
        ["vectrex"] = Experimental("vectrex", "Vectrex", "Vectrex", RomPhysicalFormat.NativeGameCase, 0, new[] { "vec", "bin" }, "vecx"),
        ["zx81"] = New("zx81", "Sinclair ZX81", "ZX81", RomPhysicalFormat.NativeGameCase, 0, new[] { "p", "t81", "tzx" }, "81"),
        ["thomson"] = New("thomson", "Thomson MO/TO", "Thomson MO-TO", RomPhysicalFormat.NativeGameCase, 0, new[] { "fd", "sap", "k7", "m7", "m5", "rom" }, "theodore"),
        ["sharp_x1"] = New("sharp_x1", "Sharp X1", "Sharp X1", RomPhysicalFormat.NativeGameCase, 0, new[] { "dx1", "d88", "hdm", "tap" }, "x1"),
        ["commanderx16"] = New("commanderx16", "Commander X16", "Commander X16", RomPhysicalFormat.NativeGameCase, 0, new[] { "img", "prg", "bas", "crt" }, "x16emu"),
        ["pet"] = New("pet", "Commodore PET", "Commodore PET", RomPhysicalFormat.NativeGameCase, 0, new[] { "prg", "d64", "tap" }, "vice_xpet"),
        ["plus4"] = New("plus4", "Commodore Plus/4", "Commodore Plus4", RomPhysicalFormat.NativeGameCase, 0, new[] { "prg", "d64", "tap", "crt" }, "vice_xplus4"),
        ["cbm2"] = New("cbm2", "Commodore CBM-II", "Commodore CBM-II", RomPhysicalFormat.NativeGameCase, 0, new[] { "prg", "d64", "crt" }, "vice_xcbm2", "vice_xcbm5x0"),
        ["palm"] = New("palm", "Palm OS", "Palm OS", RomPhysicalFormat.NativeGameCase, 0, new[] { "prc", "pqa", "pdb", "img" }, "mu"),
        ["mac68k"] = New("mac68k", "Classic Macintosh (68k)", "Classic Macintosh", RomPhysicalFormat.NativeGameCase, 0, new[] { "dsk", "img" }, "minivmac"),
        ["pcxt"] = New("pcxt", "IBM PC/XT", "IBM PC-XT", RomPhysicalFormat.NativeGameCase, 0, new[] { "img", "zip" }, "virtualxt"),
        ["pcem"] = Make("pcem", "PCem", "PCem", RomPhysicalFormat.NativeGameCase, 0, new[] { "conf" }, new[] { "pcem" }, experimental: true, expandZip: false),
        ["chip8"] = New("chip8", "CHIP-8 / SuperChip / XO-Chip", "CHIP-8", RomPhysicalFormat.NativeGameCase, 0, new[] { "ch8", "sc8", "xo8" }, "jaxe"),
        ["pico8"] = New("pico8", "PICO-8", "PICO-8", RomPhysicalFormat.NativeGameCase, 0, new[] { "p8" }, "retro8"),
        ["tic80"] = New("tic80", "TIC-80", "TIC-80", RomPhysicalFormat.NativeGameCase, 0, new[] { "tic" }, "tic80"),
        ["uzebox"] = New("uzebox", "Uzebox", "Uzebox", RomPhysicalFormat.NativeGameCase, 0, new[] { "uze" }, "uzem"),
        ["megaduck"] = New("megaduck", "Mega Duck", "Mega Duck", RomPhysicalFormat.NativeGameCase, 0, new[] { "duck", "bin" }, "sameduck"),
        ["svisionepoch"] = New("svisionepoch", "Epoch Super Cassette Vision", "Super Cassette Vision", RomPhysicalFormat.NativeGameCase, 0, new[] { "cart", "rom", "bin" }, "emuscv"),
        ["cassettevision"] = New("cassettevision", "Epoch Cassette Vision", "Cassette Vision", RomPhysicalFormat.NativeGameCase, 0, new[] { "bin777", "ptn777", "zip" }, "pd777"),
        ["arcadia"] = New("arcadia", "Emerson Arcadia 2001", "Arcadia 2001", RomPhysicalFormat.NativeGameCase, 0, new[] { "bin", "tvc" }, "amiarcadia"),
        ["playdia"] = New("playdia", "Bandai Playdia", "Playdia", RomPhysicalFormat.NativeCdCase, 0, new[] { "cue", "iso", "bin" }, "playdiaemu"),
        ["hyperscan"] = New("hyperscan", "Mattel HyperScan", "HyperScan", RomPhysicalFormat.NativeCdCase, 0, new[] { "cue" }, "hyperscanemu"),
        ["vmu"] = New("vmu", "Dreamcast VMU", "Dreamcast VMU", RomPhysicalFormat.NativeGameCase, 0, new[] { "vms", "dci", "bin" }, "vemulator"),
        ["pokestation"] = New("pokestation", "PocketStation", "PocketStation", RomPhysicalFormat.NativeGameCase, 0, new[] { "gme", "mcd", "mcr", "mcs", "pss" }, "pokket"),
        ["3ds"] = Experimental("3ds", "Nintendo 3DS", "Nintendo 3DS", RomPhysicalFormat.NativeGameCase, 37, new[] { "3ds", "3dsx", "cci", "cxi" }, "azahar", "citra", "panda3ds", "citra2018"),
        ["wiiu"] = Experimental("wiiu", "Nintendo Wii U", "Wii U", RomPhysicalFormat.NativeGameCase, 41, new[] { "wud", "wux", "wua", "iso", "rpx" }, "cemu"),
        ["xbox"] = Experimental("xbox", "Xbox", "Xbox", RomPhysicalFormat.NativeGameCase, 11, new[] { "iso", "xiso" }, "xemu"),
        ["xbox360"] = Experimental("xbox360", "Xbox 360", "Xbox 360", RomPhysicalFormat.NativeGameCase, 12, new[] { "iso", "xex" }, "xenia_edge"),
        ["ps3"] = Make("ps3", "PlayStation 3", "PlayStation 3", RomPhysicalFormat.NativeGameCase, 9, new[] { "iso", "self" }, new[] { "rpcs3" }, experimental: true, expandZip: false),
        ["psvita"] = Make("psvita", "PlayStation Vita", "PlayStation Vita", RomPhysicalFormat.NativeGameCase, 46, new[] { "vpk", "pkg" }, new[] { "vita3k" }, experimental: true, expandZip: false),
        ["model3"] = Experimental("model3", "Sega Model 3", "Sega Model 3", RomPhysicalFormat.NativeGameCase, 0, new[] { "zip", "7z" }, "supermodel"),
        ["laserdisc"] = Make("laserdisc", "Laserdisc arcade", "Laserdisc Arcade", RomPhysicalFormat.NativeCdCase, 0, new[] { "ogv", "dirksimple" }, new[] { "dirksimple" }, experimental: true, expandZip: false),
        ["quake"] = DirectOnly("quake", "Quake", "Quake", RomPhysicalFormat.NativeGameCase, 0, new[] { "pak" }, "tyrquake"),
        ["quake2"] = DirectOnly("quake2", "Quake II", "Quake II", RomPhysicalFormat.NativeGameCase, 0, new[] { "pak" }, "vitaquake2", "vitaquake2-rogue", "vitaquake2-xatrix", "vitaquake2-zaero"),
        ["quake3"] = Make("quake3", "Quake III Arena", "Quake III", RomPhysicalFormat.NativeGameCase, 0, new[] { "pk3" }, new[] { "vitaquake3" }, experimental: true, expandZip: false),
        ["doom3"] = Make("doom3", "Doom 3", "Doom 3", RomPhysicalFormat.NativeGameCase, 0, new[] { "pk4" }, new[] { "boom3" }, experimental: true, expandZip: false),
        ["wolf3d"] = DirectOnly("wolf3d", "Wolfenstein 3D", "Wolfenstein 3D", RomPhysicalFormat.NativeGameCase, 0, new[] { "wl6", "wl1", "sod", "sdm", "n3d" }, "ecwolf"),
        ["build"] = Make("build", "Build Engine", "Build Engine", RomPhysicalFormat.NativeGameCase, 0, new[] { "grp" }, new[] { "eduke32" }, experimental: true, expandZip: false),
        ["easyrpg"] = New("easyrpg", "RPG Maker 2000 / 2003", "EasyRPG", RomPhysicalFormat.NativeGameCase, 0, new[] { "easyrpg", "ldb", "zip", "lzh" }, "easyrpg"),
        ["cavestory"] = DirectOnly("cavestory", "Cave Story", "Cave Story", RomPhysicalFormat.NativeGameCase, 0, new[] { "exe" }, "nxengine", "doukutsu_rs"),
        ["tombraider"] = Make("tombraider", "Classic Tomb Raider", "Classic Tomb Raider", RomPhysicalFormat.NativeGameCase, 0, new[] { "phd", "psx", "tr2" }, new[] { "openlara" }, experimental: true, expandZip: false),
        ["handheldgw"] = New("handheldgw", "LCD handhelds / Game & Watch", "LCD Handhelds", RomPhysicalFormat.NativeGameCase, 0, new[] { "mgw" }, "gw"),
        ["lowresnx"] = New("lowresnx", "LowRes NX", "LowRes NX", RomPhysicalFormat.NativeGameCase, 0, new[] { "nx" }, "lowresnx"),
        ["vircon32"] = Experimental("vircon32", "Vircon32", "Vircon32", RomPhysicalFormat.NativeGameCase, 0, new[] { "v32" }, "vircon32"),
        ["wasm4"] = New("wasm4", "WASM-4", "WASM-4", RomPhysicalFormat.NativeGameCase, 0, new[] { "wasm" }, "wasm4"),
        ["nuon"] = Experimental("nuon", "NUON", "NUON", RomPhysicalFormat.NativeCdCase, 0, new[] { "run", "cof", "nuon", "iso", "chd" }, "nuance"),
        ["tamagotchi"] = New("tamagotchi", "Tamagotchi P1", "Tamagotchi", RomPhysicalFormat.NativeGameCase, 0, new[] { "b", "bin", "rom" }, "tamalibretro"),
        ["squirreljme"] = Make("squirreljme", "Java ME", "Java ME", RomPhysicalFormat.NativeGameCase, 0, new[] { "jar", "jad" }, new[] { "squirreljme" }, experimental: true, expandZip: false),
        ["bbk"] = New("bbk", "BBK Electronic Dictionary", "BBK", RomPhysicalFormat.NativeGameCase, 0, new[] { "gam" }, "bbkemu"),
        ["bk"] = New("bk", "Elektronika BK", "Elektronika BK", RomPhysicalFormat.NativeGameCase, 0, new[] { "bin" }, "bk"),
        ["cannonball"] = DirectOnly("cannonball", "CannonBall / OutRun", "CannonBall", RomPhysicalFormat.NativeGameCase, 0, new[] { "game", "88" }, "cannonball"),
        ["chailove"] = New("chailove", "ChaiLove", "ChaiLove", RomPhysicalFormat.NativeGameCase, 0, new[] { "chai", "chailove" }, "chailove"),
        ["dingoo"] = New("dingoo", "Dingoo A320", "Dingoo A320", RomPhysicalFormat.NativeGameCase, 0, new[] { "app", "cc", "c2s", "c3s" }, "dingooemu"),
        ["galaksija"] = New("galaksija", "Galaksija", "Galaksija", RomPhysicalFormat.NativeGameCase, 0, new[] { "gal" }, "galaksija"),
        ["longman"] = New("longman", "Longman 4980", "Longman 4980", RomPhysicalFormat.NativeGameCase, 0, new[] { "gam" }, "gam4980"),
        ["gametank"] = New("gametank", "GameTank", "GameTank", RomPhysicalFormat.NativeGameCase, 0, new[] { "gtr" }, "gametank"),
        ["p2000t"] = New("p2000t", "Philips P2000T", "Philips P2000T", RomPhysicalFormat.NativeGameCase, 0, new[] { "cas" }, "m2000"),
        ["midwaymame"] = New("midwaymame", "MAME 2003 Midway sets", "MAME 2003 Midway", RomPhysicalFormat.NativeGameCase, 0, new[] { "zip" }, "mame2003_midway"),
        ["zmachine"] = New("zmachine", "Z-Machine", "Z-Machine", RomPhysicalFormat.NativeGameCase, 0, new[] { "dat", "z1", "z3" }, "mojozork"),
        ["ti83"] = New("ti83", "TI-83", "TI-83", RomPhysicalFormat.NativeGameCase, 0, new[] { "8xp", "8xk", "8xg" }, "numero"),
        ["oberon"] = New("oberon", "Oberon RISC", "Oberon", RomPhysicalFormat.NativeGameCase, 0, new[] { "dsk" }, "oberon"),
        ["piece"] = New("piece", "P/ECE", "P-ECE", RomPhysicalFormat.NativeGameCase, 0, new[] { "pfi" }, "piece"),
        ["spmp8000"] = New("spmp8000", "Sunplus SPMP8000", "SPMP8000", RomPhysicalFormat.NativeGameCase, 0, new[] { "bin" }, "spmp8000emu"),
        ["microw8"] = New("microw8", "MicroW8", "MicroW8", RomPhysicalFormat.NativeGameCase, 0, new[] { "uw8", "wasm" }, "uw8"),
        ["vaporspec"] = New("vaporspec", "VaporSpec", "VaporSpec", RomPhysicalFormat.NativeGameCase, 0, new[] { "vaporbin" }, "vaporspec"),
        ["lutro"] = New("lutro", "Lutro", "Lutro", RomPhysicalFormat.NativeGameCase, 0, new[] { "lutro", "love", "lua" }, "lutro"),
        ["flashback"] = DirectOnly("flashback", "Flashback", "Flashback", RomPhysicalFormat.NativeGameCase, 0, new[] { "map", "aba", "seq", "lev" }, "reminiscence"),
        ["dinothawr"] = DirectOnly("dinothawr", "Dinothawr", "Dinothawr", RomPhysicalFormat.NativeGameCase, 0, new[] { "game" }, "dinothawr"),
        ["rickdangerous"] = New("rickdangerous", "Rick Dangerous", "Rick Dangerous", RomPhysicalFormat.NativeGameCase, 0, new[] { "zip" }, "xrick"),
        ["bennu"] = DirectOnly("bennu", "BennuGD", "BennuGD", RomPhysicalFormat.NativeGameCase, 0, new[] { "dcb", "dat", "exe" }, "bennugd"),
        ["coolbar"] = New("coolbar", "Coolbar", "Coolbar", RomPhysicalFormat.NativeGameCase, 0, new[] { "cbe" }, "coolbaremu"),
        ["jumpnbump"] = New("jumpnbump", "Jump 'n Bump", "Jump n Bump", RomPhysicalFormat.NativeGameCase, 0, new[] { "dat" }, "jumpnbump"),
        ["superbroswar"] = DirectOnly("superbroswar", "Super Mario War / Super Bros War", "Super Bros War", RomPhysicalFormat.NativeGameCase, 0, new[] { "game" }, "superbroswar"),
    };

    internal static IEnumerable<RomPlatform> All => Platforms.Values;
    internal static bool TryGet(string id, out RomPlatform platform) => Platforms.TryGetValue(id ?? string.Empty, out platform);

    // A core often handles multiple systems. On shared extensions, only use a global
    // mapping if the chosen platform actually lists that core as compatible.
    internal static bool AllowsGlobalCore(RomPlatform platform, string extension, string core) =>
        platform == null ||
        (platform.PreferredCores.Contains(core, StringComparer.OrdinalIgnoreCase)
            ? ConfiguredCoreFormats.Supports(core, extension)
            : !Platforms.Values.Any(other => !ReferenceEquals(other, platform) && other.Supports(extension)));

    internal static bool PassZipIntact(string platformId) =>
        TryGet(platformId, out RomPlatform platform) && platform.Supports("zip");

    internal static bool NeedsArchiveCompanions(string extension) => extension.ToLowerInvariant() is
        ".cue" or ".m3u" or ".m3u8" or ".gdi" or ".ccd" or ".toc" or ".mds";

    private static RomPlatform Experimental(string id, string name, string folder, RomPhysicalFormat format,
        int igdbPlatformId, string[] extensions, params string[] cores) =>
        Make(id, name, folder, format, igdbPlatformId, extensions, cores, experimental: true, expandZip: true);

    private static RomPlatform DirectOnly(string id, string name, string folder, RomPhysicalFormat format,
        int igdbPlatformId, string[] extensions, params string[] cores) =>
        Make(id, name, folder, format, igdbPlatformId, extensions, cores, experimental: false, expandZip: false);

    private static RomPlatform New(string id, string name, string folder, RomPhysicalFormat format,
        int igdbPlatformId, string[] extensions, params string[] cores) =>
        Make(id, name, folder, format, igdbPlatformId, extensions, cores, experimental: false, expandZip: true);

    private static RomPlatform Make(string id, string name, string folder, RomPhysicalFormat format,
        int igdbPlatformId, string[] extensions, string[] cores, bool experimental, bool expandZip) => new()
    {
        Id = id, DisplayName = name, FolderName = folder, PhysicalFormat = format,
        Extensions = extensions, PreferredCores = cores, IgdbPlatformId = igdbPlatformId,
        Experimental = experimental, ExpandZipEntries = expandZip
    };
}
