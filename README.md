# QuickGPS for GTA IV

**Download:** [Nexus Mods](https://www.nexusmods.com/gta4/mods/1568) · [GitHub releases](https://github.com/Darjjj/QuickGPS/releases/latest)

https://github.com/user-attachments/assets/03403113-1d76-4a25-851e-cadb427409fd

Also on [YouTube](https://youtu.be/Rcf8HrFTgCk).

A quick GPS for GTA IV. Hold **Tab** for a second and a panel opens in the top-left corner listing:

- **Mission givers:** every contact on the map (Roman, Little Jacob, Brucie, strangers, assassination jobs and so on), nearest first.
- **Suggested:** the nearest Pay 'n' Spray while you're wanted, and the nearest hospital when your health is low, right at the top.
- **Nearest services:** the three closest of each kind (Hospital, Gun Shop, Pay 'n' Spray, Clothes Shop, Burger Shot, Internet Cafe, Safehouse, Train Station, Taxi Rank, Bar, Bowling and more), labelled with their area.
- **Saved places:** spots you've saved yourself. "+ Save this spot" stores where you're standing.

Scroll to one and left click. A yellow destination marker appears on the map with a GPS route to it, and a small line in the top-left shows the place, the distance and which way to go ("ahead-left"). If the target is a person on the move, the marker follows them. The route clears itself when you arrive, with a short chime.

![The QuickGPS menu listing mission givers and the nearest services with distances](docs/menu.jpg)

| Hold Tab: a bar fills, then the menu opens | After picking a destination |
|---|---|
| ![The QuickGPS hold bar filling in the top-left corner](docs/hold-to-open.jpg) | ![The route hint "GPS: Little Jacob 756 m behind-left" in the top-left corner](docs/route-hint.jpg) |

## Controls

| Keyboard and mouse | Controller | Action |
|---|---|---|
| Hold Tab (1 s) | Hold D-pad left (1 s) | Open the menu. A bar fills while you hold, so a quick tap does nothing. |
| Mouse wheel | D-pad up / down (hold to scroll) | Move the selection |
| Left click | A | Set a route to the selected entry |
| Right click, or Tab | B | Close the menu |
| Delete | X | Remove the highlighted saved place |
| | Hold D-pad right (1 s) | Route straight to the nearest Pay 'n' Spray, without opening the menu |
| F9 | | Add a list of every map blip to `scripts\QuickGPS_blips_<episode>.txt` (for bug reports; one file per episode, each press appended) |

Niko keeps walking or driving while the menu is open. The game doesn't see the clicks, scroll wheel or the controller buttons the menu uses, so he won't shoot, aim, sprint, switch weapons or take out his phone. A quick tap of D-pad left or right still switches weapons (or radio stations in a car): it just happens when you let go instead of when you press.

**Changing the hotkey in game:** open the menu, scroll to **SETTINGS > Change hotkey** at the bottom, left click it and press the key you want. It's saved to `QuickGPS.ini` straight away. GTA IV's own pause-menu settings can't be extended by scripts, so this option lives in the QuickGPS menu. **Route after a phone call:** when you arrange to meet someone on the phone, the game puts a marker on the map but no route. QuickGPS sets the route for you and removes it when you arrive or the meeting is off. It leaves missions alone, and it doesn't replace a route or waypoint you set yourself. Switch it on or off under **SETTINGS** in the menu, or with `RouteAfterCall` in `QuickGPS.ini`.

The controller buttons to hold can be changed with `ControllerMenuButton` and `ControllerPayNSprayButton` in `QuickGPS.ini`. Everything else (hold time, mouse buttons, scroll direction, miles, how many of each service, suggestions, sounds, rumble and more) is in `QuickGPS.ini`, with a comment on each line.

**Saved places** are kept in `scripts\QuickGPS_places.txt`, one `name;x;y;z` per line. Each one is named after its area; rename them by editing that file.

The coloured square on each row shows its type: red for suggested, yellow for mission givers, blue for services, green for saved places.

## Requirements

- GTA IV: The Complete Edition **1.2.0.59**. Tested there; 1.0.7.0 / 1.0.8.0 should work with a matching ScriptHookDotNet but haven't been tested.
- An ASI loader (`dinput8.dll` from Ultimate ASI Loader; FusionFix setups already have one).
- **ScriptHookDotNet with Complete Edition support**: [Tomasak's fork](https://github.com/Tomasak/gta4_scripthookdotnet/releases) (tested with v1.7.1.8). [Priler's fork](https://www.nexusmods.com/gta4/mods/1217) should also work.
- .NET Framework 4.x (preinstalled on Windows 10 and 11).

## Install

1. Back up your saves (`Documents\Rockstar Games\GTA IV\`).
2. Install ScriptHookDotNet into the folder that holds `GTAIV.exe` (`...\Grand Theft Auto IV\GTAIV\`), following its own readme.
3. Download QuickGPS from [Nexus Mods](https://www.nexusmods.com/gta4/mods/1568) or the [GitHub releases](https://github.com/Darjjj/QuickGPS/releases/latest) and extract the zip into that same folder. It puts `QuickGPS.net.dll` and `QuickGPS.ini` in `GTAIV\scripts\`.
4. Start the game, load a save and hold Tab.

If nothing shows up, check `ScriptHookDotNet.log` in the GTAIV folder.

**Uninstall:** delete `scripts\QuickGPS.net.dll` and `scripts\QuickGPS.ini`.

## Automatic routes

- **After a phone call:** when you agree to meet a friend or date, or to pick someone up, the route goes to them, whoever called. A call about a mission only puts its marker on the map. Other markers that appear after a call only get a route when you have none. If the marker of a friend or date goes away and comes back at the same point, the route comes back too.
- **To the agreed place:** when you go to a strip club, bar, restaurant and so on with a friend, the game highlights that place but sets no route, so QuickGPS does, once your friend is with you. With several places of that kind, it takes the nearest. Shops that the game highlights, such as gun shops, do not count. When you can choose between different kinds of places, as on some dates, it sets no route.
- **In missions:** most missions set their own route, and QuickGPS leaves it alone. When a mission shows one destination without a route, QuickGPS sets one. The same goes for a companion or car that you left behind. If they move, the route follows.

The newest choice wins. An automatic route replaces an older route and removes your waypoint. To go somewhere else, set a waypoint or pick another destination in the menu. To remove any route, set a waypoint on the map: the yellow marker goes away at once, and you can remove the waypoint again. The automatic route then stays away until the game sends you somewhere again. The first can be switched off with `RouteAfterCall`, the other two with `RouteToDestinations`, in `QuickGPS.ini` or under SETTINGS in the menu. The last two need version 1.2.0.59 of the game.

## Notes and limits

- GTA IV only draws the GPS route line while you're in a vehicle. On foot, follow the yellow marker on the radar and the direction hint in the top-left.
- GTA IV has no script function for placing your own map waypoint, and it ignores route requests on the mission scripts' blips, so QuickGPS places its own destination marker instead.
- Only blips the game has placed are listed. Story contacts appear as they unlock, and some services only appear on the map after certain missions.
- Contacts from The Lost and Damned and The Ballad of Gay Tony are named by where their missions start (Billy Grey, Jim Fitzgerald, Ashley Butler, Tony Prince, Yusuf Amir and so on). A contact that doesn't match a known mission start shows the area it's in, for example "Contact (Acter)".
- Random characters ("Stranger" markers) and "?" contacts are named too when they're at a known spot (Brian Meech, Mel, Ilyena and so on); otherwise they keep their generic label.
- QuickGPS ships precompiled. Don't also put `QuickGPS.cs` in the game's `scripts` folder: it would load twice, and ScriptHookDotNet's on-the-fly compiling of `.cs` scripts can crash the game on 1.2.0.59.
- Single-player only.

## Building from source

The source is `QuickGPS\src\QuickGPS.cs`. Run `QuickGPS\build.cmd` (optionally passing your GTAIV folder) to rebuild `QuickGPS\scripts\QuickGPS.net.dll`, and `QuickGPS\package.ps1` to build the release zip. It compiles against the game's own `ScriptHookDotNet.asi` with the C# compiler that ships with the .NET Framework, so no Visual Studio is needed.

## Credits

- ScriptHookDotNet by HazardX, with Complete Edition support by Tomasak; GTA IV Script Hook by Aru; `aCompleteEditionHook.asi` by LMS.
- Mission-giver, random-character and hospital locations and neighbourhood names come from [Map Genie's GTA IV map](https://mapgenie.io/grand-theft-auto-4/maps/liberty-city), converted to game coordinates (`QuickGPS/tools/`).
- QuickGPS was written with the help of Claude (Anthropic's AI assistant) and tested in game by Darj.

## License

QuickGPS is released under the [MIT License](LICENSE). ScriptHookDotNet and the other tools above have their own licenses.
