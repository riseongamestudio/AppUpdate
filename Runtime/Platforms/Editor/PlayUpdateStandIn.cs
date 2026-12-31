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

            var title = Text(installing < 0 ? "Update available" : "Installing…", 24, Look.Ink);
            title.style.marginTop = 44;
            var line = Text("To use this app, download the latest version.", 15, Look.Muted);
            line.style.marginTop = 24;
            var names = Column(Text(PlayerSettings.productName, 17, Look.Ink), Text("Everyone", 13, Look.Muted));
            names.style.marginLeft = 16;
            var game = Row(GameIcon(36, 8), names);
            game.style.marginTop = 20;

            var page = Column(bar, title, line, game);
            Pad(page, 24, 8);
            page.style.flexGrow = 1;
            GoogleTypeface(page);
            if (installing < 0) DrawOffer();
            else DrawProgress();
            return page;

            void DrawOffer() {
                var news = Row(Text("What's new", 17, Look.Ink, true), new StandInIcon(StandInIcon.Mark.Down, 20, Look.Muted));
                news.style.justifyContent = Justify.SpaceBetween;
                news.style.marginTop      = 28;
                news.style.flexGrow       = 0;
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
                buttons.style.marginTop = 32;
                buttons.style.marginBottom = 16;
                page.Add(news);
                page.Add(buttons);
            }

            void DrawProgress() {
                page.Clear();
                var dots = new VisualElement();
                dots.style.width = dots.style.height = 128;
                dots.style.alignSelf = Align.Center;
                dots.style.marginTop = 180;
                foreach (var item in new[] {
                    (x: 24f, y: 8f, radius: 9f, color: new Color(.2f, .76f, .94f)),
                    (x: 60f, y: 8f, radius: 4f, color: new Color(.65f, .73f, .75f)),
                    (x: 96f, y: 8f, radius: 9f, color: new Color(.65f, .73f, .75f)),
                    (x: 60f, y: 44f, radius: 13f, color: new Color(.18f, .68f, .85f)),
                    (x: 132f, y: 44f, radius: 9f, color: new Color(1, .55f, .2f)),
                    (x: 24f, y: 80f, radius: 4f, color: new Color(.17f, .65f, .3f)),
                    (x: 60f, y: 80f, radius: 4f, color: new Color(1, .83f, .2f)),
                    (x: 96f, y: 116f, radius: 9f, color: new Color(1, .83f, .2f))
                }) {
                    var dot = new VisualElement();
                    dot.style.position = UnityEngine.UIElements.Position.Absolute;
                    dot.style.left = item.x - item.radius;
                    dot.style.top = item.y - item.radius;
                    dot.style.width = dot.style.height = item.radius * 2;
                    dot.style.backgroundColor = item.color;
                    Round(dot, item.radius, item.radius);
                    dots.Add(dot);
                }
                page.Add(dots);
                game.style.marginTop = 160;
                page.Add(game);
                var caption = Text("Installing…", 14, Look.Muted);
                caption.style.marginTop = 16;
                page.Add(caption);
                var fill  = Line(Look.Accent);
                var track = Column(fill);
                fill.style.height = track.style.height = 4;
                track.style.backgroundColor = Look.Rule;
                track.style.marginTop       = 16;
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