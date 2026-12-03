# BR-Libretro 0.6.37

- Expands the catalog to 143 platform and content entries, with 236 mapped core IDs. See [Platform support](PLATFORM_SUPPORT.md) for the complete mappings and limitations. Configuration does not imply every core has been tested in BOXROOM.
- Adds core installer search by console, core name or ID, and file extension. For example, PSX and PS1 return the configured original PlayStation cores. Search works with Enter or the Search button.
- Shows which BOXROOM consoles each core is mapped to. Console library tabs appear only when a compatible core is installed and paginate when more than ten are available.
- Uses native BOXROOM cases for supported optical media and other platforms without a dedicated model. Adds the Sega Genesis / Mega Drive cartridge, with per-ROM cover artwork. See the included third-party notices.
- Fixes ROM launch controls becoming stale after switching rooms.
- BoxMate resolves the updated BR-MediaAPI and ModsPanel dependencies. No ROMs, BIOS files, or emulator core DLLs are included.
