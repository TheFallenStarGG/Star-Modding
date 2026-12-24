using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using xTile;

namespace StardewModdingAPI
{
    public enum PatchMapMode { Overlay = 0, ReplaceByLayer = 1, Replace = 2 }

    public interface IAssetDataForMap : IAssetData<Map>
    {
        void PatchMap(Map source, Rectangle? sourceArea = null, Rectangle? targetArea = null, PatchMapMode patchMode = PatchMapMode.Overlay);
        bool ExtendMap(int minWidth = 0, int minHeight = 0);
    }

    // the map types are used through 'dynamic', so this only depends on the names of the game's xTile members
    internal class MapData : AssetData<Map>, IAssetDataForMap
    {
        internal MapData(AssetBox box, IAssetName name, Type dataType) : base(box, name, dataType)
        {
        }

        private static object Create(object near, string typeName, params object[] args)
        {
            var type = near.GetType().Assembly.GetType(typeName, true);
            return Activator.CreateInstance(type, args);
        }

        private static object Size(object map, int width, int height) => Create(map, "xTile.Dimensions.Size", width, height);

        public bool ExtendMap(int minWidth = 0, int minHeight = 0)
        {
            dynamic map = Data;
            var changed = false;
            foreach (dynamic layer in map.Layers)
            {
                int width = layer.LayerSize.Width;
                int height = layer.LayerSize.Height;
                if (width >= minWidth && height >= minHeight) continue;
                dynamic size = Size(map, Math.Max(width, minWidth), Math.Max(height, minHeight));
                layer.LayerSize = size;
                changed = true;
            }
            return changed;
        }

        public void PatchMap(Map source, Rectangle? sourceArea = null, Rectangle? targetArea = null, PatchMapMode patchMode = PatchMapMode.Overlay)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            dynamic from = source;
            dynamic to = Data;

            int width = 0, height = 0;
            foreach (dynamic layer in from.Layers)
            {
                width = Math.Max(width, (int)layer.LayerSize.Width);
                height = Math.Max(height, (int)layer.LayerSize.Height);
            }
            var area = sourceArea ?? new Rectangle(0, 0, width, height);
            var target = targetArea ?? new Rectangle(0, 0, area.Width, area.Height);
            if (area.Width != target.Width || area.Height != target.Height) throw new InvalidOperationException("The source and target areas must be the same size");
            if (area.X < 0 || area.Y < 0 || area.Right > width || area.Bottom > height) throw new ArgumentOutOfRangeException(nameof(sourceArea));
            if (target.X < 0 || target.Y < 0) throw new ArgumentOutOfRangeException(nameof(targetArea));
            ExtendMap(target.Right, target.Bottom);

            var sheets = new Dictionary<object, object>(ReferenceEqualityComparer.Instance);
            foreach (dynamic sheet in from.TileSheets)
            {
                sheets[(object)sheet] = MatchSheet(to, sheet);
            }

            var patched = new HashSet<string>();
            foreach (dynamic layer in from.Layers)
            {
                string id = layer.Id;
                patched.Add(id);
                dynamic other = to.GetLayer(id);
                if (other == null)
                {
                    dynamic size = Size(to, Math.Max(target.Right, width), Math.Max(target.Bottom, height));
                    other = Create(to, "xTile.Layers.Layer", id, (object)to, (object)size, (object)layer.TileSize);
                    to.AddLayer(other);
                }
                for (var x = 0; x < area.Width; x++)
                {
                    for (var y = 0; y < area.Height; y++)
                    {
                        var inside = area.X + x < (int)layer.LayerSize.Width && area.Y + y < (int)layer.LayerSize.Height;
                        dynamic tile = inside ? layer.Tiles[area.X + x, area.Y + y] : null;
                        if (tile != null) other.Tiles[target.X + x, target.Y + y] = (dynamic)Copy(tile, other, sheets);
                        else if (patchMode != PatchMapMode.Overlay) other.Tiles[target.X + x, target.Y + y] = null;
                    }
                }
            }

            if (patchMode != PatchMapMode.Replace) return;
            foreach (dynamic layer in to.Layers)
            {
                if (patched.Contains((string)layer.Id)) continue;
                for (var x = target.X; x < target.Right; x++)
                {
                    for (var y = target.Y; y < target.Bottom; y++) layer.Tiles[x, y] = null;
                }
            }
        }

        private static object MatchSheet(dynamic map, dynamic sheet)
        {
            string source = sheet.ImageSource;
            string id = sheet.Id;
            foreach (dynamic other in map.TileSheets)
            {
                if (string.Equals((string)other.ImageSource, source, StringComparison.OrdinalIgnoreCase)) return other;
            }
            while (map.GetTileSheet(id) != null) id = "z_" + id;
            dynamic added = Create(map, "xTile.Tiles.TileSheet", id, (object)map, source, (object)sheet.SheetSize, (object)sheet.TileSize);
            foreach (dynamic property in sheet.Properties) added.Properties[property.Key] = property.Value;
            map.AddTileSheet(added);
            return added;
        }

        private static object Copy(dynamic tile, dynamic layer, Dictionary<object, object> sheets)
        {
            var type = (string)tile.GetType().Name;
            dynamic copy;
            if (type == "AnimatedTile")
            {
                var frames = (Array)tile.TileFrames;
                var copies = Array.CreateInstance(frames.GetType().GetElementType(), frames.Length);
                for (var i = 0; i < frames.Length; i++) copies.SetValue(Copy(frames.GetValue(i), layer, sheets), i);
                copy = Create((object)layer, "xTile.Tiles.AnimatedTile", (object)layer, copies, (long)tile.FrameInterval);
            }
            else
            {
                copy = Create((object)layer, "xTile.Tiles.StaticTile", (object)layer, sheets[(object)tile.TileSheet], (object)tile.BlendMode, (int)tile.TileIndex);
            }
            foreach (dynamic property in tile.Properties) copy.Properties[property.Key] = property.Value;
            return copy;
        }
    }
}
