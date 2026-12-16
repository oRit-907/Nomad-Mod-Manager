[center][size=6][b][color=#f5b54e]NOMAD MOD MANAGER[/color][/b][/size]
[size=4]The Mods menu, built into Nomad Drive[/size]

[i]Manage your mods without leaving the game, and without restarting it: switch them on and off, change their settings, fix problems and play online.
A [b]Mods[/b] button on the main menu and the pause menu, made for mouse, keyboard and controller.[/i]

If you want to see upcoming features early, join the [url=https://discord.gg/nomaddrive]Nomad Drive Discord[/url].[/center]

[line]

[size=5][b][color=#f5b54e]At a glance[/color][/b][/size]
[list]
[*][b]A manager, not an installer[/b]: get mods with [url=https://www.nomaddrivemods.online/index.php?p=downloader]Nomad Mod Downloader[/url], Vortex or by hand, and run them from here
[*][b]No restarts[/b]: mods switch on and off in the running game
[*][b]Multiplayer that doesn't drop you[/b], with lobby badges, Match host and invite links
[*][b]Profiles, save backups, mod settings and plain-words problem reports[/b] in one place
[/list]

[line]

[size=5][b][color=#f5b54e]Keep them working[/color][/b][/size]
[list]
[*][b]Installed[/b]: every mod grouped by author, with search. Switch mods on and off, or remove them.
[*][b]No restart needed[/b]: at the main menu changes happen as you click; mid-drive, press [b]Reload[/b] when you're ready, even online (mods that change multiplayer wait for the main menu). Only the Mods menu itself, preloader patchers and mods that change how the game starts still need a restart.
[*][b]Problems[/b]: when a mod fails to load, the menu says which one and why in plain words, with a one-click fix where there is one.
[*][b]Mod settings[/b]: change any mod's settings while you play, with search and reset.
[*][b]Settings page[/b]: the Mods menu's own settings (open key, language, start-up and more) in the same editor.
[*][b]Profiles[/b]: save sets of mods and switch between them in one go.
[*][b]Save backups[/b]: your saves are backed up before the menu changes mods, with one-click restore. Only what changed is kept, within a size you set.
[*][b]Export logs for mod devs[/b]: one zip on your Desktop with the BepInEx and Unity logs, every mod with its version and source, and recent errors. Your Windows user name is hidden.
[*][b]Page[/b] on any mod opens its page on this site or on Nexus Mods.
[*][b]BepInEx is protected[/b]: its own parts can't be switched off or removed from the menu, so one click can't break every mod.
[/list]

[size=5][b][color=#f5b54e]Multiplayer that doesn't drop you[/color][/b][/size]
[list]
[*][b]Safe join[/b]: join games whose host has no mods (or not yours) and stay in. The multiplayer parts of mods the host doesn't have pause while you're in their game, an error inside a mod no longer disconnects you, and everything comes back when you leave. On by default (Mods › Multiplayer).
[*][b]Mods badge in the lobby list[/b]: [i]Mods OK[/i], [i]Mods OK · 2 optional[/i] or [i]Needs 2 mods[/i] next to each game, plus filters like [i]Only games I can join[/i] and [i]Best match first[/i].
[*][b]Check before joining[/b]: see what's different, then [b]Match host[/b] switches your mods on and off to match and lists any you still need to get. [b]Back to my mods[/b] puts your own setup back afterwards.
[*][b]When you host[/b]: mark each multiplayer mod [i]Required[/i] or [i]Optional[/i], and choose which mods' settings guests use while they're in your game. Nothing is written to their files.
[*][b]Invite links[/b]: copy a link for Discord with your mods, their versions and your join code, so friends can match your setup.
[*][b]Why I was dropped[/b]: when a game drops you, the menu says why in plain words and which mods are likely involved.
[*][b]Multiplayer check[/b]: mods that change what's sent between players are marked with a red [b]X[/b]; screen-only mods like a HUD or a cheat menu can differ.
[/list]

[size=5][b][color=#f5b54e]Community[/color][/b][/size]
[list]
[*][b]Join Modding Community![/b] on the game's main menu opens this site.
[/list]

[line]

[size=5][b][color=#f5b54e]Requirements[/color][/b][/size]
[list]
[*][b]BepInEx 5[/b]: [b]Check BepInEx[/b] (on [b]How to install › Get BepInEx[/b]) sets it up.
[*]Still on BepInEx 6? It isn't supported any more: [b]Check BepInEx[/b] (on [b]How to install › Get BepInEx[/b]) replaces it with BepInEx 5 and keeps your mods and settings.
[/list]

[size=5][b][color=#f5b54e]Installation[/color][/b][/size]
[list=1]
[*]Download the zip and unzip it into your Nomad Drive folder (the one with Nomad Drive.exe), letting it merge.
[*]Start the game and press [b]Mods[/b] on the main menu or in the pause menu.
[*]From then on the menu keeps itself updated (press [b]Update[/b] on its row in Installed when a new version is out).
[*]Get mods with Nomad Mod Downloader, Vortex or by hand: they show up under [b]Installed[/b].
[/list]

[spoiler=For mod authors]
[size=3][b]Instant on, off and update[/b][/size]
Your mod can switch on, off and update instantly anywhere, even mid-drive, if it sets itself up when it starts and cleans up in [b]OnDestroy[/b] (unpatch Harmony, destroy what it made). Say so with one line:
[code][assembly: System.Reflection.AssemblyMetadata("NomadHotLoad", "true")][/code]
Mods without it are reloaded at the main menu, or when the player presses Reload.

[size=3][b]Multiplayer mods[/b][/size]
Before your mod sends its own messages to the host, ask the Mods menu if it's safe, so a host without your mod never kicks the player:
[code]var t = Type.GetType("NomadModManager.NomadNet, NomadModManager");
var safe = t == null || (bool)t.GetMethod("SafeToSend").Invoke(null, new object[] { "your.plugin.guid" });[/code]
Also available: [i]Online[/i], [i]IsHost[/i], [i]HostKnown[/i], [i]HostHas(guid)[/i] and [i]PlayersWith(guid)[/i].
Does your mod only talk to other copies of itself, and keep working when other players don't have it (nobody gets dropped)? Say so, and the Mods menu won't make players match it to play together:
[code][assembly: System.Reflection.AssemblyMetadata("NomadNetOptional", "true")][/code]
[/spoiler]

[spoiler=Recent updates]
[size=3][b]2.0.0[/b][/size]
[list]
[*][b]A manager, not an installer[/b]: Browse mods, Mod packs, Nexus mods, mod pages, Subscribe, Install, Update and Update all are gone. Get mods with Nomad Mod Downloader, Vortex or by hand, and manage them here.
[*]Kept: Installed with on/off, Remove and plain-words fixes, mod settings, profiles, Changes with Undo, save backups, Activity, multiplayer and My mods.
[*][b]Match host[/b] switches your mods on and off to match and lists the ones you still need to get. A profile with mods you don't have lists them instead of installing them.
[*]A missing requirement's fix is [b]Look it up[/b], which searches Nexus Mods in your web browser.
[*]The Mods menu still updates itself (website edition).
[/list]
[size=3][b]1.16.2[/b][/size]
[list]
[*][b]Interactions work again when you join a multiplayer game[/b]: the multiplayer kick protection could mistake the game's own code (Assembly-CSharp, EvilCore) for a mod and hold back its Commands. You stayed connected and could walk around, but nothing you used worked. The game's own code is never treated as a mod now. Thanks to the player who tracked this down.
[/list]
[size=3][b]1.16.1[/b][/size]
[list]
[*][b]Save backups take far less room[/b]: a backup now holds only the saves that changed since the one before it, and no automatic backup is made when no save has changed. Until now every backup was a whole copy of your saves and the last ten were kept, which grew to several GB for players with big saves.
[*][b]Limits you can set[/b] (Activity, Save backups; also in Settings): automatic backups on or off, how many are kept (5), and the most room they may take (500 MB). The oldest go first. The newest one and the backups you made yourself always stay.
[*][b]The old pile is cleaned up for you[/b]: the first time this version starts, the automatic backups older versions left are cut down to those limits, in the background.
[*]The Save backups page shows how much room the backups take, and has [b]Delete[/b] on every backup and [b]Delete automatic backups[/b].
[*]The Activity page no longer reads every backup file many times a second while it is open.
[/list]
[size=3][b]1.16.0[/b][/size]
[list]
[*]Loader handling tidied up; on BepInEx nothing changes.
[/list]
[size=3][b]1.13.11[/b][/size]
[list]
[*][b]When the menu's browser doesn't start, it says why[/b]: Windows' answer was one long line that the menu cut off before the reason. Now it reads, for example, "Windows Security or your antivirus blocked NomadBrowser.exe" with what to do about it, and the whole answer goes in the BepInEx log.
[*]When the browser's file is missing or damaged, the button becomes [b]Download it again[/b] and the menu fetches it again.
[*]Try again also works when you had opened Nexus just to look around.
[/list]
[size=3][b]1.13.10[/b][/size]
[list]
[*][b]Smoother multiplayer[/b]: while you were in a lobby the menu worked out the mod list it shares again on every frame, about 50 MB of memory a minute for the game to clean up (half of everything the game and all mods made in a multiplayer session, so the memory cleanup paused the game about twice as often). It is now worked out every 5 seconds.
[/list]
[size=3][b]1.13.9[/b][/size]
[list]
[*][b]Fixed for players who join a game[/b]: Safe join no longer pauses mods whose multiplayer part is optional. Guests with Nomad Dog now see the host's dogs, and Retro RV HUD's shared turn signals arrive.
[*][b]The browser closes by itself[/b] once the mods you pressed Install on are installed. It stays open when you opened Nexus to look around, and when an install fails. Setting: CloseBrowserWhenInstalled.
[/list]
[size=3][b]1.13.8[/b][/size]
[list]
[*][b]No pause the first time you open the menu[/b]: it is drawn once out of sight after the game starts.
[*][b]The settings file is now BepInEx\config\AkoRit\ModManager.cfg[/b]: it is moved there with your settings in it.
[*][b]The menu's own files (save backups and the rest) are now in BepInEx\plugins\NomadModManager\data[/b]: everything in BepInEx\NomadModManager is moved there the first time this version starts.
[/list]
[size=3][b]1.13.3[/b][/size]
[list]
[*][b]Smoother while you play[/b]: with the Mods menu closed, the look through your installed mods comes every 30 seconds instead of every 2 (each one was a small stutter). At the main menu and with the menu open it is as quick as before.
[*][b]No more pause when you install, remove or switch a mod[/b]: the automatic save backup is copied in the background.
[*][b]Opening the Mods menu no longer stutters[/b]: its text is got ready while the menu is closed.
[/list]
[size=3][b]1.13.1[/b][/size]
[list]
[*][b]Install is back on Browse mods[/b]: on every card and mod page, with the website mods it needs. Cards show Update when a newer version is out. BepInEx is never installed as a requirement (it's already there).
[*][b]Smoother[/b]: the menu draws less every frame, keeps less picture memory, and its multiplayer checks are lighter.
[*][b]Switching between this and the Nexus edition keeps everything[/b]: mods, profiles, settings and save backups. This edition never installs the Nexus one over itself.
[*][b]More of the menu in your language[/b]: 170 more phrases in all 11 languages, including the in-game browser, Install and update messages.
[/list]
[size=3][b]1.12.1 – 1.12.3[/b][/size]
[list]
[*]For a mod that's on both this site and Nexus, updates are only offered after both versions are checked, from whichever is higher, and never when yours is the same version or newer
[*]Browse mods shows Update ready by version number, and counts a mod you installed from Nexus as installed
[*]Update buttons on Nexus mods update from this site when it has the higher version
[*]Subscriptions don't reinstall the same version when a file is uploaded again
[*]A tidier status box: the Game row is gone, and Back always sits above it
[/list]
[size=3][b]1.12.0[/b][/size]
[list]
[*]The in-game browser is smoother and lighter: it only redraws the part of the page that changed, and its download is about 25 MB smaller
[*]Copy and paste in the browser: Ctrl+C, Ctrl+V, Ctrl+X, Ctrl+A, Ctrl+Z, and a right-click menu with Copy, Paste and Open link in my web browser. Held keys like Backspace repeat
[*]The browser stays on Nexus Mods and this site (and the sign-in pages they use). Other links offer to open in your own web browser
[*]Controller support in the browser: left stick moves a cursor, A clicks, right stick scrolls, B goes back, LB/RB back and forward, Y for copy and paste, Start is Enter, X opens Steam's on-screen keyboard (Big Picture and Steam Deck)
[*]If the browser stops by itself, it starts again on the same page, and it always closes with the game
[/list]
[size=3][b]1.10.0 – 1.10.1[/b][/size]
[list]
[*]Check BepInEx installs from this site instead of GitHub
[*]Mods can mark their multiplayer features as optional ([i]NomadNetOptional[/i]): players don't have to match them to play together (Retro RV HUD's shared turn signals)
[*]Leftover Nomad Mod Downloader steps are gone: [b]Endorse[/b] and [b]Open in my web browser[/b] open the mod's Nexus page straight away, and Match host says it's opening Nexus mods in the menu's browser
[/list]
[size=3][b]1.9.9[/b][/size]
[list]
[*]Subscriptions never replace a mod with an older website version when the copy you have installed is newer
[/list]
[size=3][b]1.9.7 – 1.9.8[/b][/size]
[list]
[*]Nomad Mod Downloader is now [b]Check BepInEx[/b]: mods install right in the menu, and Check BepInEx is only for BepInEx and installing this menu
[/list]
[size=3][b]1.9.3 – 1.9.6[/b][/size]
[list]
[*]Add and remove Nexus mods in your packs from the pack editor
[*]No more repeat update offers when a mod has two files for the same version
[*]Mods switching from their BepInEx 6 file to their BepInEx 5 file no longer need a restart
[*]Fixed Nexus downloads in the in-game browser not installing
[/list]
[size=3][b]1.9.0 – 1.9.2[/b][/size]
[list]
[*][b]Nexus mods install inside the game[/b] through the menu's own browser, which gets itself ready in the background and tells you exactly which download button to press
[/list]
The full history is on the [b]Changelogs[/b] tab.
[/spoiler]

[line]

[center][size=2][i]A fan-made tool, not made by or affiliated with Indie Devil (the makers of Nomad Drive) or Nexus Mods.[/i][/size][/center]