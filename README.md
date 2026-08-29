# AccessoryStack

AccessoryStack lets you equip identical accessories in Terraria's functional accessory slots and vanity accessory slots at the same time. Each equipped copy is processed through Terraria's normal accessory routines, so compatible effects can stack naturally.

The mod changes duplicate validation only for accessories. Existing wing restrictions and accessory incompatibility groups remain active, while armor, dyes, pets, mounts, and other equipment keep vanilla behavior.

## Configuration

Open TerrariaModder's F6 Mod Menu and toggle **Enabled**. Changes apply immediately for the local player. The default is enabled.

## Installation

Install [TerrariaModder](https://www.nexusmods.com/terraria/mods/135) first. Copy the `accessory-stack` folder into `Terraria/TerrariaModder/mods/`, confirm it contains `AccessoryStack.dll` and `manifest.json`, then launch Terraria through TerrariaModder or TerrariaInjector.

For multiplayer, install the mod on each client that should use duplicate accessories. The mod is client-side and does not modify Terraria's network protocol or server-side anti-cheat rules.

## Compatibility

AccessoryStack targets Terraria 1.4.5 and uses reflection to locate vanilla methods. If a future Terraria build renames a target method, the mod logs a warning and leaves that part of vanilla behavior unchanged instead of crashing.

## Credits

Thanks to Re-Logic for Terraria and its accessory systems, and to Inidar1 and the TerrariaModder project for the runtime mod framework.
