using System.Linq;

namespace StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6
{
    public abstract class MeleeWeaponFacade : global::StardewValley.Tools.MeleeWeapon, IRewriteFacade
    {
        private MeleeWeaponFacade() { }

        public bool isScythe(int a0)
        {
            return Reach.Call<bool>(this, "isScythe");
        }

        public static global::Microsoft.Xna.Framework.Rectangle getSourceRect(int a0)
        {
            var data = Reach.Call<object>(Reach.Find("StardewValley.ItemRegistry"), "GetDataOrErrorItem", "(W)" + a0); return Reach.Call<global::Microsoft.Xna.Framework.Rectangle>(data, "GetSourceRect", 0, null);
        }

        public static global::StardewValley.Tools.MeleeWeapon Constructor(int a0)
        {
            return Reach.New<global::StardewValley.Tools.MeleeWeapon>(a0);
        }
    }

    public abstract class MineShaftFacade : global::StardewValley.Locations.MineShaft, IRewriteFacade
    {
        private MineShaftFacade() { }

        public int getRandomGemRichStoneForThisLevel(int a0)
        {
            return Reach.Call<int>(this, "getRandomGemRichStoneForThisLevel", a0);
        }
    }

    public abstract class MultiplayerFacade : global::StardewValley.Multiplayer, IRewriteFacade
    {
        private MultiplayerFacade() { }

        public void broadcastGlobalMessage(string a0, bool a1, string[] a2)
        {
            Reach.Call(this, "broadcastGlobalMessage", a0, a1, a2);
        }

        public void broadcastSprites(global::StardewValley.GameLocation a0, global::System.Collections.Generic.List<global::StardewValley.TemporaryAnimatedSprite> a1)
        {
            Reach.Call(this, "broadcastSprites", a0, a1);
        }
    }

    public abstract class NetFieldBaseFacade<TValue, TSelf> : global::Netcode.NetFieldBase<TValue, TSelf>, IRewriteFacade where TSelf : global::Netcode.NetFieldBase<TValue, TSelf>
    {
        private NetFieldBaseFacade() { }

        public static TValue op_Implicit(global::Netcode.NetFieldBase<TValue, TSelf> a0)
        {
            return Reach.Get<TValue>(a0, "Value");
        }
    }

    public abstract class NetFieldsFacade : global::Netcode.NetFields, IRewriteFacade
    {
        private NetFieldsFacade() { }

        public void AddFields(global::Netcode.INetSerializable[] a0)
        {
            foreach (var field in a0) Reach.Call<object>(this, "AddField", field);
        }
    }

    public abstract class NetLongFacade : global::Netcode.NetFieldBase<long, global::Netcode.NetLong>, IRewriteFacade
    {
        private NetLongFacade() { }

        public static long op_Implicit(global::Netcode.NetLong a0)
        {
            return Reach.Get<long>(a0, "Value");
        }
    }

    public abstract class NetPausableFieldFacade<TValue, TField, TBaseField> : global::StardewValley.Network.NetPausableField<TValue, TField, TBaseField>, IRewriteFacade where TField : global::Netcode.NetFieldBase<TValue, TField>, new() where TBaseField : global::Netcode.NetFieldBase<TValue, TBaseField>, new()
    {
        private NetPausableFieldFacade() { }

        public static TValue op_Implicit(global::StardewValley.Network.NetPausableField<TValue, TField, TBaseField> a0)
        {
            return Reach.Get<TValue>(a0, "Value");
        }
    }

    public abstract class NetWorldStateFacade : global::StardewValley.Network.NetWorldState, IRewriteFacade
    {
        private NetWorldStateFacade() { }

        public global::Netcode.NetBool GoldenCoconutCracked
        {
            get { return new global::Netcode.NetBool(Reach.Get<bool>(this, "GoldenCoconutCracked")); }
        }

        public global::Netcode.NetBool ParrotPlatformsUnlocked
        {
            get { return new global::Netcode.NetBool(Reach.Get<bool>(this, "ParrotPlatformsUnlocked")); }
        }

        public global::Netcode.NetIntDelta GoldenWalnuts
        {
            get { return new global::Netcode.NetIntDelta(Reach.Get<int>(this, "GoldenWalnuts")); }
        }

        public global::Netcode.NetIntDelta GoldenWalnutsFound
        {
            get { return new global::Netcode.NetIntDelta(Reach.Get<int>(this, "GoldenWalnutsFound")); }
        }

        public global::Netcode.NetIntDelta LostBooksFound
        {
            get { return new global::Netcode.NetIntDelta(Reach.Get<int>(this, "LostBooksFound")); }
        }

        public global::Netcode.NetIntDelta MiniShippingBinsObtained
        {
            get { return new global::Netcode.NetIntDelta(Reach.Get<int>(this, "MiniShippingBinsObtained")); }
        }
    }

    public abstract class NpcFacade : global::StardewValley.NPC, IRewriteFacade
    {
        private NpcFacade() { }

        public bool isBirthday(string a0, int a1)
        {
            return Reach.Call<bool>(this, "isBirthday") ;
        }

        public void showTextAboveHead(string a0, int a1, int a2, int a3, int a4)
        {
            Reach.Call(this, "showTextAboveHead", a0, a1 < 0 ? null : (object)Tint(a1), a2, a3, a4);
        }

        public static global::StardewValley.NPC Constructor(global::StardewValley.AnimatedSprite a0, global::Microsoft.Xna.Framework.Vector2 a1, string a2, int a3, string a4, bool a5, global::System.Collections.Generic.Dictionary<int, int[]> a6, global::Microsoft.Xna.Framework.Graphics.Texture2D a7)
        {
            return Reach.New<global::StardewValley.NPC>(a0, a1, a2, a3, a4, a7, false);
        }

        public static global::StardewValley.NPC Constructor(global::StardewValley.AnimatedSprite a0, global::Microsoft.Xna.Framework.Vector2 a1, string a2, int a3, string a4, global::System.Collections.Generic.Dictionary<int, int[]> a5, global::Microsoft.Xna.Framework.Graphics.Texture2D a6, bool a7, string a8)
        {
            return Reach.New<global::StardewValley.NPC>(a0, a1, a2, a3, a4, a6, a7);
        }

        public static void populateRoutesFromLocationToLocationList()
        {
            Reach.Call(Reach.Find("StardewValley.Pathfinding.WarpPathfindingCache"), "PopulateCache");
        }

        public bool eventActor
        {
            get { return Reach.Get<bool>(this, "EventActor"); }
            set { Reach.Set(this, "EventActor", value); }
        }

        public int Gender
        {
            get { return Reach.Get<int>(this, "Gender"); }
            set { Reach.Set(this, "Gender", value); }
        }

        private static object Tint(int color) => Reach.Call<object>(Reach.Find("StardewValley.BellsAndWhistles.SpriteText"), "getColorFromIndex", color);
    }

    public abstract class ObjectFacade : global::StardewValley.Object, IRewriteFacade
    {
        private ObjectFacade() { }

        public global::Microsoft.Xna.Framework.Rectangle getBoundingBox(global::Microsoft.Xna.Framework.Vector2 a0)
        {
            return Reach.Call<global::Microsoft.Xna.Framework.Rectangle>(this, "GetBoundingBox");
        }

        public bool isForage(global::StardewValley.GameLocation a0)
        {
            return Reach.Call<bool>(this, "isForage", a0);
        }

        public bool minutesElapsed(int a0, global::StardewValley.GameLocation a1)
        {
            return Reach.Call<bool>(this, "minutesElapsed", a0, a1);
        }

        public bool onExplosion(global::StardewValley.Farmer a0, global::StardewValley.GameLocation a1)
        {
            return Reach.Call<bool>(this, "onExplosion", a0, a1);
        }

        public bool performToolAction(global::StardewValley.Tool a0, global::StardewValley.GameLocation a1)
        {
            return Reach.Call<bool>(this, "performToolAction", a0, a1);
        }

        public void ApplySprinkler(global::StardewValley.GameLocation a0, global::Microsoft.Xna.Framework.Vector2 a1)
        {
            Reach.Call(this, "ApplySprinkler", a0, a1);
        }

        public void ApplySprinklerAnimation(global::StardewValley.GameLocation a0)
        {
            Reach.Call(this, "ApplySprinklerAnimation", a0);
        }

        public void ConsumeInventoryItem(global::StardewValley.Farmer a0, global::StardewValley.Item a1, int a2)
        {
            Reach.Call<object>(Reach.Path(a0, "Items"), "ReduceId", Reach.Get<string>(a1, "QualifiedItemId"), global::System.Math.Abs(a2));
        }

        public void DayUpdate(global::StardewValley.GameLocation a0)
        {
            Reach.Call(this, "DayUpdate", a0);
        }

        public void farmerAdjacentAction(global::StardewValley.GameLocation a0)
        {
            Reach.Call(this, "farmerAdjacentAction", a0);
        }

        public void performRemoveAction(global::Microsoft.Xna.Framework.Vector2 a0, global::StardewValley.GameLocation a1)
        {
            Reach.Call(this, "performRemoveAction", a0, a1);
        }

        public void updateWhenCurrentLocation(global::Microsoft.Xna.Framework.GameTime a0, global::StardewValley.GameLocation a1)
        {
            Reach.Call(this, "updateWhenCurrentLocation", a0, a1);
        }

        public static global::StardewValley.Object Constructor(global::Microsoft.Xna.Framework.Vector2 a0, int a1, bool a2)
        {
            var item = Reach.New<global::StardewValley.Object>(a1.ToString(), 1); Reach.Set(item, "TileLocation", a0); Reach.Set(item, "isRecipe.Value", a2); return item;
        }

        public static global::StardewValley.Object Constructor(global::Microsoft.Xna.Framework.Vector2 a0, int a1, int a2)
        {
            var item = Reach.New<global::StardewValley.Object>(a1.ToString(), a2); Reach.Set(item, "TileLocation", a0); return item;
        }

        public static global::StardewValley.Object Constructor(global::Microsoft.Xna.Framework.Vector2 a0, int a1, string a2, bool a3, bool a4, bool a5, bool a6)
        {
            var item = Reach.New<global::StardewValley.Object>(a1.ToString(), 1); Reach.Set(item, "TileLocation", a0); Reach.Set(item, "canBeSetDown.Value", a3); Reach.Set(item, "canBeGrabbed.Value", a4); Reach.Set(item, "isSpawnedObject.Value", a6); return item;
        }

        public static global::StardewValley.Object Constructor(int a0, int a1, bool a2, int a3, int a4)
        {
            return Reach.New<global::StardewValley.Object>(a0.ToString(), a1, a2, a3, a4);
        }
    }

    public abstract class OverlaidDictionaryFacade : global::StardewValley.Network.OverlaidDictionary, IRewriteFacade
    {
        private OverlaidDictionaryFacade() { }

        public global::StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6.OverlaidDictionaryFacade.KeysCollection Keys
        {
            get { return new KeysCollection(this); }
        }

        public global::StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6.OverlaidDictionaryFacade.PairsCollection Pairs
        {
            get { return new PairsCollection(this); }
        }

        public global::StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6.OverlaidDictionaryFacade.ValuesCollection Values
        {
            get { return new ValuesCollection(this); }
        }

        public struct KeysCollection : global::System.Collections.Generic.IEnumerable<global::Microsoft.Xna.Framework.Vector2>, global::System.Collections.IEnumerable
        {
            public global::StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6.OverlaidDictionaryFacade.KeysCollection.Enumerator GetEnumerator()
            {
                return new Enumerator(source);
            }

            public int Count()
            {
                return Reach.Get<global::System.Collections.IEnumerable>(source, "Keys").Cast<object>().Count();
            }

            private readonly global::StardewValley.Network.OverlaidDictionary source;
            public KeysCollection(global::StardewValley.Network.OverlaidDictionary a0) { source = a0;  }

            global::System.Collections.Generic.IEnumerator<global::Microsoft.Xna.Framework.Vector2> global::System.Collections.Generic.IEnumerable<global::Microsoft.Xna.Framework.Vector2>.GetEnumerator() => GetEnumerator();

            global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

            public struct Enumerator : global::System.Collections.Generic.IEnumerator<global::Microsoft.Xna.Framework.Vector2>, global::System.Collections.IEnumerator, global::System.IDisposable
            {
                public bool MoveNext()
                {
                    items ??= Reach.Get<global::System.Collections.IEnumerable>(source, "Keys").Cast<global::Microsoft.Xna.Framework.Vector2>().ToList(); return ++index < items.Count;
                }

                private readonly global::StardewValley.Network.OverlaidDictionary source;
                public Enumerator(global::StardewValley.Network.OverlaidDictionary a0) { source = a0; items = null; index = -1; }

                public void Dispose()
                {
                    items = null;
                }

                public global::Microsoft.Xna.Framework.Vector2 Current
                {
                    get { return items[index]; }
                }

                private global::System.Collections.Generic.List<global::Microsoft.Xna.Framework.Vector2> items;
                private int index;

                object global::System.Collections.IEnumerator.Current => Current;

                void global::System.Collections.IEnumerator.Reset() { items = null; index = -1; }
            }
        }

        public struct PairsCollection : global::System.Collections.Generic.IEnumerable<global::System.Collections.Generic.KeyValuePair<global::Microsoft.Xna.Framework.Vector2, global::StardewValley.Object>>, global::System.Collections.IEnumerable
        {
            public global::StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6.OverlaidDictionaryFacade.PairsCollection.Enumerator GetEnumerator()
            {
                return new Enumerator(source);
            }

            public global::System.Collections.Generic.KeyValuePair<global::Microsoft.Xna.Framework.Vector2, global::StardewValley.Object> ElementAt(int a0)
            {
                return Reach.Get<global::System.Collections.IEnumerable>(source, "Pairs").Cast<global::System.Collections.Generic.KeyValuePair<global::Microsoft.Xna.Framework.Vector2, global::StardewValley.Object>>().ElementAt(a0);
            }

            private readonly global::StardewValley.Network.OverlaidDictionary source;
            public PairsCollection(global::StardewValley.Network.OverlaidDictionary a0) { source = a0;  }

            global::System.Collections.Generic.IEnumerator<global::System.Collections.Generic.KeyValuePair<global::Microsoft.Xna.Framework.Vector2, global::StardewValley.Object>> global::System.Collections.Generic.IEnumerable<global::System.Collections.Generic.KeyValuePair<global::Microsoft.Xna.Framework.Vector2, global::StardewValley.Object>>.GetEnumerator() => GetEnumerator();

            global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

            public struct Enumerator : global::System.Collections.Generic.IEnumerator<global::System.Collections.Generic.KeyValuePair<global::Microsoft.Xna.Framework.Vector2, global::StardewValley.Object>>, global::System.Collections.IEnumerator, global::System.IDisposable
            {
                public bool MoveNext()
                {
                    items ??= Reach.Get<global::System.Collections.IEnumerable>(source, "Pairs").Cast<global::System.Collections.Generic.KeyValuePair<global::Microsoft.Xna.Framework.Vector2, global::StardewValley.Object>>().ToList(); return ++index < items.Count;
                }

                private readonly global::StardewValley.Network.OverlaidDictionary source;
                public Enumerator(global::StardewValley.Network.OverlaidDictionary a0) { source = a0; items = null; index = -1; }

                public void Dispose()
                {
                    items = null;
                }

                public global::System.Collections.Generic.KeyValuePair<global::Microsoft.Xna.Framework.Vector2, global::StardewValley.Object> Current
                {
                    get { return items[index]; }
                }

                private global::System.Collections.Generic.List<global::System.Collections.Generic.KeyValuePair<global::Microsoft.Xna.Framework.Vector2, global::StardewValley.Object>> items;
                private int index;

                object global::System.Collections.IEnumerator.Current => Current;

                void global::System.Collections.IEnumerator.Reset() { items = null; index = -1; }
            }
        }

        public struct ValuesCollection : global::System.Collections.Generic.IEnumerable<global::StardewValley.Object>, global::System.Collections.IEnumerable
        {
            public global::StardewModdingAPI.Framework.ModLoading.Rewriters.StardewValley_1_6.OverlaidDictionaryFacade.ValuesCollection.Enumerator GetEnumerator()
            {
                return new Enumerator(source);
            }

            private readonly global::StardewValley.Network.OverlaidDictionary source;
            public ValuesCollection(global::StardewValley.Network.OverlaidDictionary a0) { source = a0;  }

            global::System.Collections.Generic.IEnumerator<global::StardewValley.Object> global::System.Collections.Generic.IEnumerable<global::StardewValley.Object>.GetEnumerator() => GetEnumerator();

            global::System.Collections.IEnumerator global::System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();

            public struct Enumerator : global::System.Collections.Generic.IEnumerator<global::StardewValley.Object>, global::System.Collections.IEnumerator, global::System.IDisposable
            {
                public bool MoveNext()
                {
                    items ??= Reach.Get<global::System.Collections.IEnumerable>(source, "Values").Cast<global::StardewValley.Object>().ToList(); return ++index < items.Count;
                }

                private readonly global::StardewValley.Network.OverlaidDictionary source;
                public Enumerator(global::StardewValley.Network.OverlaidDictionary a0) { source = a0; items = null; index = -1; }

                public void Dispose()
                {
                    items = null;
                }

                public global::StardewValley.Object Current
                {
                    get { return items[index]; }
                }

                private global::System.Collections.Generic.List<global::StardewValley.Object> items;
                private int index;

                object global::System.Collections.IEnumerator.Current => Current;

                void global::System.Collections.IEnumerator.Reset() { items = null; index = -1; }
            }
        }
    }

    public abstract class PathFindControllerFacade : global::StardewValley.Pathfinding.PathFindController, IRewriteFacade
    {
        private PathFindControllerFacade() { }

        public static global::StardewValley.Pathfinding.PathFindController Constructor(global::StardewValley.Character a0, global::StardewValley.GameLocation a1, global::Microsoft.Xna.Framework.Point a2, int a3, bool a4, bool a5)
        {
            return Reach.New<global::StardewValley.Pathfinding.PathFindController>(a0, a1, a2, a3, a5);
        }

        public static global::StardewValley.Pathfinding.PathFindController Constructor(global::StardewValley.Character a0, global::StardewValley.GameLocation a1, global::StardewValley.Pathfinding.PathFindController.isAtEnd a2, int a3, bool a4, global::StardewValley.Pathfinding.PathFindController.endBehavior a5, int a6, global::Microsoft.Xna.Framework.Point a7, bool a8)
        {
            return Reach.New<global::StardewValley.Pathfinding.PathFindController>(a0, a1, a2, a3, a4, a5, a6, a7, a8);
        }
    }

    public abstract class ProfileMenuFacade : global::StardewValley.Menus.ProfileMenu, IRewriteFacade
    {
        private ProfileMenuFacade() { }

        public global::StardewValley.Character GetCharacter()
        {
            return Reach.Get<global::StardewValley.Character>(this, "Current.Character");
        }
    }

    public abstract class ProjectileFacade : global::StardewValley.Projectiles.Projectile, IRewriteFacade
    {
        private ProjectileFacade() { }

        public static int boundingBoxHeight
        {
            get { return 21; }
            set {  }
        }
    }

    public abstract class QuestFacade : global::StardewValley.Quests.Quest, IRewriteFacade
    {
        private QuestFacade() { }

        public static global::StardewValley.Quests.Quest getQuestFromId(int a0)
        {
            return Reach.Call<global::StardewValley.Quests.Quest>(Reach.Find("StardewValley.Quests.Quest"), "getQuestFromId", a0.ToString());
        }
    }

    public abstract class ResourceClumpFacade : global::StardewValley.TerrainFeatures.ResourceClump, IRewriteFacade
    {
        private ResourceClumpFacade() { }

        public global::Netcode.NetVector2 tile
        {
            get { return Reach.Get<global::Netcode.NetVector2>(this, "netTile"); }
        }
    }

    public abstract class RingFacade : global::StardewValley.Objects.Ring, IRewriteFacade
    {
        private RingFacade() { }

        public static global::StardewValley.Objects.Ring Constructor(int a0)
        {
            return Reach.New<global::StardewValley.Objects.Ring>(a0);
        }

        public virtual bool GetsEffectOfRing(int a0)
        {
            return Reach.Call<bool>(this, "GetsEffectOfRing", a0);
        }

        public virtual void onEquip(global::StardewValley.Farmer a0, global::StardewValley.GameLocation a1)
        {
            Reach.Call(this, "onEquip", a0, a1);
        }

        public virtual void onUnequip(global::StardewValley.Farmer a0, global::StardewValley.GameLocation a1)
        {
            Reach.Call(this, "onUnequip", a0, a1);
        }
    }
}
