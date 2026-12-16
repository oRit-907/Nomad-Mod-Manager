using System.Collections.Generic;

namespace NomadModManager
{
    /// <summary>Matching a host's multiplayer mods (2.0.0: switches only; mods to get are listed, not installed).</summary>
    internal sealed partial class ModsMenu
    {
        private void MatchHostNow(List<SharedMod> hostMods)
        {
            var msg = MatchHost.Run(_cat, hostMods, out var toGet);
            if (toGet.Count > 0) msg += " To play together you also need (get them with Nomad Mod Downloader or from their pages): " + string.Join(", ", toGet.ToArray()) + ".";
            if (_cat.ReloadItems > 0 && !_host.AtMainMenu) msg += " Press Reload to apply.";
            Toast(msg, toGet.Count == 0);
        }

        private void BackToMyMods() => Toast(MatchHost.Back(_cat), true);
    }
}
