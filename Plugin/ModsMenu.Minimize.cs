#nullable disable
using System.Collections.Generic;
using UnityEngine;

namespace NomadModManager
{
    /// <summary>
    /// The Nexus browser (website edition) or the Nexus download watch (Nexus edition) can be minimized (since 1.17.2).
    /// It keeps running, downloading and installing while you use the rest of the menu or play, and a small card in
    /// the corner shows the download's progress, installing, how many mods are done, and Restore / Close.
    /// "Is the browser showing" (drawing, input, Back, closing the menu) is <see cref="BrowserShown"/>: a minimized
    /// browser counts as closed for the screen and stays open for everything else.
    /// </summary>
    internal sealed partial class ModsMenu
    {
        private bool _browserMin;
        private string _minDlName = "";
        private int _minDlPct;
        private long _minDlBytes;
        private bool _minDownloading;
        private float _minBusyUntil;
        private string _minLastStatus = "";
        private bool _minLastGood;
        private int _minLastDone, _minLastTotal;
        private float _minFinishedAt;
        private bool _minFinished;
        private GUIStyle _minRight;

        /// <summary>The browser is open and not minimized.</summary>
        private bool BrowserShown => _browserOpen && !_browserMin;

        /// <summary>The minimized card is up, so the GUI has to run while the menu is closed.</summary>
        public bool MinimizedCardUp => _browserMin;

        private void Unminimize() { _browserMin = false; _minFinished = false; }

        /// <summary>Every frame: a minimized browser isn't drawn, so its events (or the Downloads watch) are read here.</summary>
        public void MinimizedTick()
        {
            if (!_browserMin || !_browserOpen) return;
#if NEXUS_EDITION
            WatchDownloads();
#else
            foreach (var e in InGameBrowser.Pump()) BrowserEvent(e);
#endif
        }

        /// <summary>Follows the download events for the card (called from BrowserEvent).</summary>
        private void MinimizedFollow(string e)
        {
            if (e == null) return;
            if (e.StartsWith("dl-start ")) { _minDlName = e.Substring(9); _minDlPct = 0; _minDlBytes = 0; _minDownloading = true; }
            else if (e.StartsWith("dl-progress "))
            {
                var a = e.Split(' ');
                if (a.Length > 1 && int.TryParse(a[1], out var p) && p >= 0) _minDlPct = p;
                if (a.Length > 2 && long.TryParse(a[2], out var b)) _minDlBytes = b;
                _minDownloading = true;
            }
            else if (e.StartsWith("dl-done ")) { _minDlPct = 100; _minDownloading = false; _minBusyUntil = Time.unscaledTime + 2f; }
            else if (e.StartsWith("dl-error ")) { _minDownloading = false; _minBusyUntil = Time.unscaledTime + 8f; }
        }

        /// <summary>The Minimize button at the right end of the browser's top bar.</summary>
        private void MinimizeButton(Rect bar)
        {
            var b = new Rect(bar.xMax - 150 * _s, bar.y, 150 * _s, 40 * _s);
#if !NEXUS_EDITION
            Fill(new Rect(b.x - 10 * _s, b.y, b.width + 10 * _s, b.height), CField, 10 * _s);
#endif
#if NEXUS_EDITION
            var hit = Btn(b, "—  Minimize", false);
#else
            var hit = PadBtn(b, "—  Minimize", false);
#endif
            if (hit)
            {
                _browserMin = true; _minFinished = false;
                _minBusyUntil = Time.unscaledTime + 4f;
            }
        }

        /// <summary>The card that stands in for the minimized browser, bottom right.</summary>
        private void DrawMinimized()
        {
            if (!_browserMin) return;
            bool installing = false, prompt = false;
            var status = _minLastStatus;
            var good = _minLastGood;
            int done = _minLastDone, total = _minLastTotal, queued = 0;
            if (_browserOpen)
            {
                _minFinished = false;
                installing = _browserInstalling;
                status = _browserStatus;
                good = _browserStatusGood;
#if !NEXUS_EDITION
                prompt = _browserPrompt;
                if (prompt) { status = DownloadPrompt() + " Restore the browser to press it."; good = true; }
                if (!string.IsNullOrEmpty(_browserError)) { status = _browserError; good = false; }
#endif
                done = _browserDone; total = _browserTotal; queued = _browserQueue.Count;
                _minLastStatus = status; _minLastGood = good; _minLastDone = done; _minLastTotal = total;
                if (installing || _minDownloading) _minBusyUntil = Time.unscaledTime + 8f;
            }
            else
            {
                // It closed by itself once everything was installed: show how it ended for a few seconds.
                if (!_minFinished) { _minFinished = true; _minFinishedAt = Time.unscaledTime; _minDownloading = false; }
                if (Time.unscaledTime - _minFinishedAt > 8f) { Unminimize(); return; }
            }
            var canClick = IsOpen || Cursor.visible;
            // While playing, the card shows only while something is happening (and a little after).
            if (!IsOpen && _browserOpen && !prompt && Time.unscaledTime > _minBusyUntil) return;
            if (_small == null || _smallBold == null) Styles();
            if (_minRight == null || _minRight.fontSize != _small.fontSize) _minRight = new GUIStyle(_small) { alignment = TextAnchor.MiddleRight };

            float w = 480 * _s, h = (canClick ? 158 : 112) * _s;
            var c = new Rect(Screen.width - w - 24 * _s, Screen.height - h - 24 * _s, w, h);
            Fill(new Rect(c.x - 1.5f * _s, c.y - 1.5f * _s, c.width + 3 * _s, c.height + 3 * _s), CAccent, 15 * _s);
            Fill(c, CCard, 14 * _s);
            GUI.Box(c, GUIContent.none, GUIStyle.none);
            float x = c.x + 18 * _s, iw = c.width - 36 * _s, y = c.y + 12 * _s;

            var count = total > 0 ? done + " of " + total + " installed" : done > 0 ? done + " installed" : "";
            if (queued > 0 && total == 0) count = queued + " waiting";
#if NEXUS_EDITION
            const string title = "Nexus install";
#else
            const string title = "Nexus browser";
#endif
            Lbl(new Rect(x, y, iw, 24 * _s), title + (_minFinished ? " · done" : " · minimized"), Tint(_smallBold, CAccent));
            Lbl(new Rect(x, y, iw, 24 * _s), count, Tint(_minRight, CMuted));
            y += 28 * _s;
            Lbl(new Rect(x, y, iw, 42 * _s), status ?? "", Tint(_wrapSmall, good ? CText : CWarn));
            y += 46 * _s;

            // Progress: the download's percentage, a moving bar while installing, full once done.
            var bar = new Rect(x, y, iw, 8 * _s);
            Fill(bar, CField, 4 * _s);
            if (_minDownloading && _minDlPct > 0)
                Fill(new Rect(bar.x, bar.y, Mathf.Max(8 * _s, bar.width * Mathf.Clamp01(_minDlPct / 100f)), bar.height), CAccent, 4 * _s);
            else if (installing || (_minDownloading && _minDlPct == 0))
            {
                var seg = bar.width * 0.28f;
                var sx = bar.x + (bar.width - seg) * Mathf.Repeat(Time.unscaledTime * 0.7f, 1f);
                Fill(new Rect(sx, bar.y, seg, bar.height), CAccent, 4 * _s);
            }
            else if (_minFinished || (total > 0 && done >= total)) Fill(bar, CAccent, 4 * _s);
            y += 16 * _s;

            var detail = "";
            if (_minDownloading) detail = (_minDlPct > 0 ? _minDlPct + "%" : "Starting") + (_minDlBytes > 0 ? "  ·  " + (_minDlBytes / 1048576f).ToString("0.0") + " MB" : "") + (_minDlName.Length > 0 ? "  ·  " + _minDlName : "");
            else if (installing) detail = "Installing" + (_minDlName.Length > 0 ? "  ·  " + _minDlName : "");
            else if (!canClick) detail = "Open the Mods menu to bring it back.";
#if NEXUS_EDITION
            else if (_browserOpen && queued + (total - done) > 0) detail = "Download it on Nexus: it installs from here.";
#endif
            if (canClick)
            {
                float bw = 130 * _s, cw = 112 * _s, by = c.yMax - 50 * _s;
                Lbl(new Rect(x, by, iw - bw - cw - 20 * _s, 40 * _s), detail.Length > 56 ? detail.Substring(0, 55) + "…" : detail, Tint(_small, CMuted));
                if (!_minFinished && Btn(new Rect(c.xMax - 18 * _s - bw, by, bw, 40 * _s), "Restore", true)) RestoreMinimized();
                if (Btn(new Rect(c.xMax - 18 * _s - bw - 10 * _s - cw, by, cw, 40 * _s), _minFinished ? "OK" : "Close", false))
                {
                    if (_browserOpen) CloseBrowser();
                    Unminimize();
                }
            }
            else Lbl(new Rect(x, y, iw, 26 * _s), detail.Length > 70 ? detail.Substring(0, 69) + "…" : detail, Tint(_small, CMuted));
        }

        private void DrawBrowser(Rect r)
        {
            DrawBrowserBody(r);
            if (_browserOpen) MinimizeButton(r);
        }

        private void RestoreMinimized()
        {
            _browserMin = false;
            if (IsOpen) return;
            Open(_host.AtMainMenu ? _host.MainMenu : null);
        }
    }
}
