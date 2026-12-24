using RiseOn.Platform.Platforms.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace RiseOn.AppUpdate.Platforms.Editor {
    /// <summary>Google Play's update over the whole screen.</summary>
    internal sealed class PlayUpdateStandIn : PlatformStandIn {
        private const float InstallTime = 2.5f;

        private float installing = -1;

        /// <summary>The player let Google Play install the update.</summary>
        internal bool Installed => installing >= 1;

        protected override Place Position => Place.Full;

        protected override void Back() {
            if (installing < 0) Close();
        }

        protected override VisualElement Draw() {
            var bar = Row(new StandInIcon(StandInIcon.Mark.GooglePlay, 24), Text("Google Play", 18, Look.Muted));
            bar[1].style.marginLeft = 8;
            bar[1].style.flexGrow   = 1;
            bar.style.minHeight     = 44;
            if (installing < 0) bar.Add(IconButton(new StandInIcon(StandInIcon.Mark.Close, 18, Look.Ink), Close));

            var title = Text(installing < 0 ? "Update available" : "Installing…", 28, Look.Ink);
            title.style.marginTop = 28;
            var line = Text("To use this app, download the latest version.", 15, Look.Muted);
            line.style.marginTop = 8;
            var names = Column(Text(PlayerSettings.productName, 17, Look.Ink), Text("Everyone", 13, Look.Muted));
            names.style.marginLeft = 16;
            var game = Row(GameIcon(56, 12), names);
            game.style.marginTop = 28;

            var page = Column(bar, title, line, game);
            Pad(page, 24, 8);
            page.style.flexGrow = 1;
            if (installing < 0) DrawOffer();
            else DrawProgress();
            return page;

            void DrawOffer() {
                var news = Row(Text("What's new", 17, Look.Ink, true), new StandInIcon(StandInIcon.Mark.Down, 20, Look.Muted));
                news.style.justifyContent = Justify.SpaceBetween;
                news.style.marginTop      = 28;
                news.style.flexGrow       = 1;
                news.style.alignItems     = Align.FlexStart;
                var more   = Button("More info", 15, Look.Accent, Color.clear, 44, 22, () => { }, Look.Rule);
                var update = Button("Update", 15, Look.OnAccent, Look.Accent, 44, 22, () => {
                    installing = 0;
                    Redraw();
                });
                more.style.flexGrow  = update.style.flexGrow  = 1;
                more.style.flexBasis = update.style.flexBasis = 0;
                update.style.marginLeft = 12;
                var buttons = Row(more, update);
                buttons.style.marginBottom = 16;
                page.Add(news);
                page.Add(buttons);
            }

            void DrawProgress() {
                var fill  = Line(Look.Accent);
                var track = Column(fill);
                fill.style.height = track.style.height = 4;
                track.style.backgroundColor = Look.Rule;
                track.style.marginTop       = 28;
                Round(track, 2, 2);
                Round(fill, 2, 2);
                fill.style.width = Length.Percent(installing * 100);
                fill.schedule.Execute(timer => {
                    installing = Mathf.Min(1, installing + timer.deltaTime / 1000f / InstallTime);
                    fill.style.width = Length.Percent(installing * 100);
                    if (Installed) Close();
                }).Every(16).Until(() => Installed);
                page.Add(track);
            }
        }
    }
}