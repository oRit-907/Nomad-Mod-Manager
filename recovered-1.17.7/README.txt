Nomad Mod Manager 1.17.7 - source

Site\   the website edition (NomadModManager-1.17.7-BepInEx5.zip)
Nexus\  the Nexus edition (NomadModManager-1.17.7-Nexus-BepInEx5.zip)

The two editions are built from separate folders: the edition switch (Edition.cs) is a constant, so each
folder only has its own edition's code.

This source was recovered from the released 1.17.5 DLLs (Plugin\ at the top of this repo is the hand-written
source up to 1.17.0 and isn't changed by this), then changed:
  1.17.6  no drawing work while playing with the menu closed (MmGui), old copies turned off after updates
          (OldCopies.cs), the newest version always shown for updates, the Performance page hidden
  1.17.7  a mod installed from Nexus for the first time no longer fails with "Value cannot be null" (Community.cs)

Build: dotnet build -c Release in Site or Nexus.
Directory.Build.props says where the game's DLLs are found; point its paths at your game:
  ...\Nomad Drive\Nomad Drive_Data\Managed
  ...\Nomad Drive\BepInEx\core
  a folder with NomadModManager.SharpCompress.dll (from the release zip)
