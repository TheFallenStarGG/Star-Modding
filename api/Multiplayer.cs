using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using HarmonyLib;
using StardewModdingAPI.Events;
using StardewModdingAPI.Framework.Networking;
using StardewValley;

namespace StardewModdingAPI
{
    public interface IMultiplayerPeerMod
    {
        string Name { get; }
        string ID { get; }
        ISemanticVersion Version { get; }
    }

    public interface IMultiplayerPeer
    {
        long PlayerID { get; }
        bool IsHost { get; }
        bool IsSplitScreen { get; }
        bool HasSmapi { get; }
        int? ScreenID { get; }
        GamePlatform? Platform { get; }
        ISemanticVersion GameVersion { get; }
        ISemanticVersion ApiVersion { get; }
        IEnumerable<IMultiplayerPeerMod> Mods { get; }
        IMultiplayerPeerMod GetMod(string id);
    }

    public interface IMultiplayerHelper : IModLinked
    {
        long GetNewID();
        IEnumerable<GameLocation> GetActiveLocations();
        IMultiplayerPeer GetConnectedPlayer(long id);
        IEnumerable<IMultiplayerPeer> GetConnectedPlayers();
        void SendMessage<TMessage>(TMessage message, string messageType, string[] modIDs = null, long[] playerIDs = null);
    }

    internal class MultiplayerHelper : IMultiplayerHelper
    {
        internal MultiplayerHelper(string id)
        {
            ModID = id;
        }

        public string ModID { get; }

        public long GetNewID()
        {
            var multiplayer = Game.Read("multiplayer");
            return (long)AccessTools.Method(multiplayer.GetType(), "getNewID", Type.EmptyTypes).Invoke(multiplayer, null);
        }

        public IEnumerable<GameLocation> GetActiveLocations()
        {
            var multiplayer = Game.Read("multiplayer");
            var found = (IEnumerable)AccessTools.Method(multiplayer.GetType(), "activeLocations", Type.EmptyTypes).Invoke(multiplayer, null);
            return found.Cast<GameLocation>().ToArray();
        }

        public IMultiplayerPeer GetConnectedPlayer(long id) => Network.Peers.TryGetValue(id, out var peer) ? peer : null;

        public IEnumerable<IMultiplayerPeer> GetConnectedPlayers() => Network.Peers.Values.ToArray();

        public void SendMessage<TMessage>(TMessage message, string messageType, string[] modIDs = null, long[] playerIDs = null)
        {
            if (message == null) throw new ArgumentNullException(nameof(message));
            if (string.IsNullOrWhiteSpace(messageType)) throw new ArgumentException("A message needs a type", nameof(messageType));
            if (!Context.IsWorldReady) throw new InvalidOperationException("Messages can only be sent while a save is loaded");
            Network.Send(new ModMessageModel
            {
                FromPlayerID = Network.LocalID,
                FromModID = ModID,
                ToModIDs = modIDs,
                ToPlayerIDs = playerIDs,
                Type = messageType,
                Data = JsonSerializer.SerializeToElement(message, Json.Options)
            });
        }
    }

    internal class Peer : IMultiplayerPeer
    {
        internal RemoteContextModel Context;
        internal bool Announced;
        internal int Age;

        public long PlayerID { get; internal set; }
        public bool IsHost { get; internal set; }
        public bool IsSplitScreen => false;
        public bool HasSmapi => Context != null;
        public int? ScreenID => null;
        public GamePlatform? Platform => Context?.Platform;
        public ISemanticVersion GameVersion => Context?.GameVersion;
        public ISemanticVersion ApiVersion => Context?.ApiVersion;
        public IEnumerable<IMultiplayerPeerMod> Mods => Context?.Mods ?? Array.Empty<RemoteContextModModel>();

        public IMultiplayerPeerMod GetMod(string id) => Mods.FirstOrDefault(mod => string.Equals(mod.ID, id, StringComparison.OrdinalIgnoreCase));
    }

    internal class RemoteContextModel
    {
        public bool IsHost { get; set; }
        public ISemanticVersion GameVersion { get; set; }
        public ISemanticVersion ApiVersion { get; set; }
        public GamePlatform Platform { get; set; }
        public RemoteContextModModel[] Mods { get; set; }
    }

    internal class ModMessageModel
    {
        public long FromPlayerID { get; set; }
        public string FromModID { get; set; }
        public string[] ToModIDs { get; set; }
        public long[] ToPlayerIDs { get; set; }
        public string Type { get; set; }
        public JsonElement Data { get; set; }
    }

    internal static class Network
    {
        // the same message IDs as SMAPI
        private const byte ContextMessage = 255;
        private const byte ModMessage = 254;
        private const int ContextTimeout = 300;

        internal static readonly Dictionary<long, Peer> Peers = new Dictionary<long, Peer>();

        internal static long LocalID => (long)Game.Member(Game.Read("player"), "UniqueMultiplayerID");

        internal static void Install(Harmony harmony)
        {
            var type = Game.Assembly.GetType("StardewValley.Multiplayer", true);
            var receive = AccessTools.DeclaredMethod(type, "processIncomingMessage")
                ?? throw new MissingMethodException("StardewValley.Multiplayer", "processIncomingMessage");
            harmony.Patch(receive, prefix: new HarmonyMethod(AccessTools.Method(typeof(Network), nameof(Receive))));
        }

        internal static void Update(bool ready)
        {
            // single player has nobody to track
            if (Peers.Count == 0 && !(ready && Context.IsMultiplayer)) return;
            var ids = new HashSet<long>();
            if (ready && Context.IsMultiplayer)
            {
                foreach (var id in (IEnumerable)Game.Member(Game.Read("otherFarmers"), "Keys")) ids.Add(Convert.ToInt64(id));
                ids.Remove(LocalID);
            }

            foreach (var peer in Peers.Values.Where(peer => !ids.Contains(peer.PlayerID)).ToArray())
            {
                Peers.Remove(peer.PlayerID);
                ModEvents.Shared.OnPeerDisconnected(peer);
            }

            foreach (var id in ids)
            {
                var peer = Find(id);
                if (!peer.Announced && ++peer.Age >= ContextTimeout) Announce(peer);
            }
        }

        private static Peer Find(long id)
        {
            if (Peers.TryGetValue(id, out var peer)) return peer;
            var host = (long)Game.Member(Game.Read("MasterPlayer"), "UniqueMultiplayerID");
            Peers[id] = peer = new Peer { PlayerID = id, IsHost = id == host };
            // a farmhand can only reach the host directly
            if (Context.IsMainPlayer || peer.IsHost) SendContext(id);
            return peer;
        }

        private static void Announce(Peer peer)
        {
            peer.Announced = true;
            ModEvents.Shared.OnPeerConnected(peer);
        }

        private static void SendContext(long to)
        {
            var version = (string)Game.Read("version");
            var context = new RemoteContextModel
            {
                IsHost = Context.IsMainPlayer,
                GameVersion = new SemanticVersion(version),
                ApiVersion = Constants.ApiVersion,
                Platform = Constants.TargetPlatform,
                Mods = Loader.Registry.Select(info => new RemoteContextModModel(info.Manifest.UniqueID, info.Manifest.Name, info.Manifest.Version)).ToArray()
            };
            Transmit(ContextMessage, to, JsonSerializer.Serialize(context, Json.Options));
        }

        private static void Transmit(byte kind, long to, string json)
        {
            var type = Game.Assembly.GetType("StardewValley.Network.OutgoingMessage", true);
            var message = Activator.CreateInstance(type, kind, LocalID, new object[] { json });
            if (Context.IsMainPlayer)
            {
                var server = Game.Read("server");
                AccessTools.Method(server.GetType(), "sendMessage", new[] { typeof(long), type }).Invoke(server, new[] { (object)to, message });
            }
            else
            {
                var client = Game.Read("client");
                AccessTools.Method(client.GetType(), "sendMessage", new[] { type }).Invoke(client, new[] { message });
            }
        }

        internal static void Send(ModMessageModel model)
        {
            var self = LocalID;
            if (model.ToPlayerIDs == null || model.ToPlayerIDs.Contains(self)) Deliver(model);
            if (Context.IsMultiplayer) Forward(model, self);
        }

        private static void Forward(ModMessageModel model, long except)
        {
            var wanted = Peers.Values.Where(peer => peer.PlayerID != except && peer.PlayerID != model.FromPlayerID
                && (model.ToPlayerIDs == null || model.ToPlayerIDs.Contains(peer.PlayerID))).ToArray();
            if (wanted.Length == 0) return;
            var json = JsonSerializer.Serialize(model, Json.Options);
            if (Context.IsMainPlayer)
            {
                foreach (var peer in wanted.Where(peer => peer.HasSmapi)) Transmit(ModMessage, peer.PlayerID, json);
            }
            else
            {
                // the host passes it on to the other players
                var host = Peers.Values.FirstOrDefault(peer => peer.IsHost && peer.HasSmapi);
                if (host != null) Transmit(ModMessage, host.PlayerID, json);
            }
        }

        private static void Deliver(ModMessageModel model)
        {
            if (model.ToModIDs != null && model.ToModIDs.Length == 0) return;
            ModEvents.Shared.OnModMessageReceived(model);
        }

        private static bool Receive(object __0)
        {
            try
            {
                var kind = (byte)Game.Member(__0, "MessageType");
                if (kind != ContextMessage && kind != ModMessage) return true;
                var json = ((BinaryReader)Game.Member(__0, "Reader")).ReadString();
                var from = (long)Game.Member(__0, "FarmerID");
                if (kind == ContextMessage)
                {
                    var peer = Find(from);
                    peer.Context = JsonSerializer.Deserialize<RemoteContextModel>(json, Json.Options);
                    ModEvents.Shared.OnPeerContextReceived(peer);
                    if (!peer.Announced) Announce(peer);
                }
                else
                {
                    var model = JsonSerializer.Deserialize<ModMessageModel>(json, Json.Options);
                    if (model.ToPlayerIDs == null || model.ToPlayerIDs.Contains(LocalID)) Deliver(model);
                    if (Context.IsMainPlayer) Forward(model, LocalID);
                }
                return false;
            }
            catch (Exception e)
            {
                Log.Once("Mod network message failed: " + e);
                return true;
            }
        }
    }
}

namespace StardewModdingAPI.Framework.Networking
{
    public class RemoteContextModModel : IMultiplayerPeerMod
    {
        public RemoteContextModModel(string id, string name, ISemanticVersion version)
        {
            ID = id;
            Name = name;
            Version = version;
        }

        public string ID { get; }
        public string Name { get; }
        public ISemanticVersion Version { get; }
    }
}

namespace StardewModdingAPI.Events
{
    public class ModMessageReceivedEventArgs : EventArgs
    {
        private readonly ModMessageModel model;

        internal ModMessageReceivedEventArgs(ModMessageModel model)
        {
            this.model = model;
        }

        public long FromPlayerID => model.FromPlayerID;
        public string FromModID => model.FromModID;
        public string Type => model.Type;
        public TModel ReadAs<TModel>() => model.Data.Deserialize<TModel>(Json.Options);
    }

    public class PeerConnectedEventArgs : EventArgs
    {
        public IMultiplayerPeer Peer { get; internal set; }
    }

    public class PeerContextReceivedEventArgs : EventArgs
    {
        public IMultiplayerPeer Peer { get; internal set; }
    }

    public class PeerDisconnectedEventArgs : EventArgs
    {
        public IMultiplayerPeer Peer { get; internal set; }
    }

    public interface IMultiplayerEvents
    {
        event EventHandler<PeerContextReceivedEventArgs> PeerContextReceived;
        event EventHandler<PeerConnectedEventArgs> PeerConnected;
        event EventHandler<ModMessageReceivedEventArgs> ModMessageReceived;
        event EventHandler<PeerDisconnectedEventArgs> PeerDisconnected;
    }

    internal partial class ModEvents : IMultiplayerEvents
    {
        public IMultiplayerEvents Multiplayer => this;

        public event EventHandler<PeerContextReceivedEventArgs> PeerContextReceived;
        public event EventHandler<PeerConnectedEventArgs> PeerConnected;
        public event EventHandler<ModMessageReceivedEventArgs> ModMessageReceived;
        public event EventHandler<PeerDisconnectedEventArgs> PeerDisconnected;

        internal void OnPeerContextReceived(IMultiplayerPeer peer) => Raise(PeerContextReceived, new PeerContextReceivedEventArgs { Peer = peer });
        internal void OnPeerConnected(IMultiplayerPeer peer) => Raise(PeerConnected, new PeerConnectedEventArgs { Peer = peer });
        internal void OnPeerDisconnected(IMultiplayerPeer peer) => Raise(PeerDisconnected, new PeerDisconnectedEventArgs { Peer = peer });

        // only the mods named by the sender get the message
        internal void OnModMessageReceived(ModMessageModel model)
        {
            if (ModMessageReceived == null) return;
            var args = new ModMessageReceivedEventArgs(model);
            foreach (EventHandler<ModMessageReceivedEventArgs> handler in ModMessageReceived.GetInvocationList())
            {
                var mod = Loader.OwnerOf(handler.Method.Module.Assembly);
                if (model.ToModIDs != null && !model.ToModIDs.Contains(mod?.ModManifest.UniqueID, StringComparer.OrdinalIgnoreCase)) continue;
                Raise(handler, args);
            }
        }
    }
}
