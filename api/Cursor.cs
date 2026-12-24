using System;
using System.Collections.Generic;
using System.Linq;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using StardewModdingAPI.Events;

namespace StardewModdingAPI
{
    public interface ICursorPosition : IEquatable<ICursorPosition>
    {
        Vector2 AbsolutePixels { get; }
        Vector2 ScreenPixels { get; }
        Vector2 Tile { get; }
        Vector2 GrabTile { get; }
        Vector2 GetScaledAbsolutePixels();
        Vector2 GetScaledScreenPixels();
    }

    internal class CursorPosition : ICursorPosition
    {
        private readonly float scale;

        private CursorPosition(Vector2 absolute, Vector2 screen, Vector2 grab, float scale)
        {
            AbsolutePixels = absolute;
            ScreenPixels = screen;
            Tile = TileOf(absolute);
            GrabTile = grab;
            this.scale = scale;
        }

        public Vector2 AbsolutePixels { get; }
        public Vector2 ScreenPixels { get; }
        public Vector2 Tile { get; }
        public Vector2 GrabTile { get; }
        public Vector2 GetScaledAbsolutePixels() => AbsolutePixels * scale;
        public Vector2 GetScaledScreenPixels() => ScreenPixels * scale;
        public bool Equals(ICursorPosition other) => other != null && AbsolutePixels == other.AbsolutePixels;
        public override bool Equals(object other) => other is ICursorPosition cursor && Equals(cursor);
        public override int GetHashCode() => AbsolutePixels.GetHashCode();

        private static Vector2 TileOf(Vector2 pixels) => new Vector2((int)Math.Floor(pixels.X / 64), (int)Math.Floor(pixels.Y / 64));

        internal static CursorPosition Read(MouseState mouse)
        {
            var zoom = 1f;
            var scale = 1f;
            var view = Vector2.Zero;
            var options = Game.Read("options");
            if (options != null)
            {
                zoom = (float)Game.Member(options, "zoomLevel");
                if ((bool)Game.Read("uiMode")) scale = zoom / (float)Game.Member(options, "uiScale");
            }
            var viewport = Game.Read("viewport");
            view = new Vector2((int)Game.Member(viewport, "X"), (int)Game.Member(viewport, "Y"));
            var screen = new Vector2(mouse.X, mouse.Y) / zoom;
            var absolute = screen + view;

            var tile = TileOf(absolute);
            var grab = tile;
            var player = Game.Read("player");
            if (player != null && Context.IsWorldReady)
            {
                var here = (Vector2)Game.Member(player, "Tile");
                if (Math.Abs(tile.X - here.X) > 1 || Math.Abs(tile.Y - here.Y) > 1)
                {
                    grab = (Vector2)AccessTools.Method(player.GetType(), "GetGrabTile", Type.EmptyTypes).Invoke(player, null);
                }
            }
            return new CursorPosition(absolute, screen, grab, scale);
        }
    }
}

namespace StardewModdingAPI.Events
{
    public class CursorMovedEventArgs : EventArgs
    {
        public ICursorPosition OldPosition { get; internal set; }
        public ICursorPosition NewPosition { get; internal set; }
    }

    internal partial class ModEvents
    {
        public event EventHandler<CursorMovedEventArgs> CursorMoved;

        internal void OnCursorMoved(ICursorPosition before, ICursorPosition after) => Raise(CursorMoved, new CursorMovedEventArgs { OldPosition = before, NewPosition = after });
    }
}
