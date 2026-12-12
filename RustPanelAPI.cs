using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Carbon.Plugins;
using Facepunch;
using System.Text.RegularExpressions;
using Carbon;
using Newtonsoft.Json.Serialization;
using Oxide.Core.Libraries;
using Oxide.Core.Plugins;
using UnityEngine;

namespace Oxide.Plugins
{
    [Info("RustPanelAPI", "ThePitereq", "1.0.0")]
    public class RustPanelAPI : CarbonPlugin
    {
        [PluginReference] private readonly Plugin ChatNations;
        private string jwtToken = string.Empty;
        private static readonly Dictionary<string, string> headers = new();
        private static bool apiRunning = false;
        private static long wipeId;

        private static readonly JsonSerializerSettings jsonSettings = new()
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            DateTimeZoneHandling = DateTimeZoneHandling.Utc
        };
        
        private static readonly Dictionary<ulong, BuildingPrivlidge> buildings = new();

        private const ulong MinSteamId = 76561197960265729UL;
        private const ulong MaxSteamId = 76561202255233023UL;
        private const int MaxNameLength = 64;
        private static readonly Dictionary<long, long> lastInventoryHash = new();

        private static string Trim(string value, int max) => string.IsNullOrEmpty(value) ? string.Empty : value.Length <= max ? value : value.Substring(0, max);

        private static bool TryGetSteamId(BasePlayer player, out long steamId)
        {
            ulong id = player.userID.Get();
            steamId = (long)id;
            return id >= MinSteamId && id <= MaxSteamId;
        }

        private void Init()
        {
            apiRunning = true;
            TryToggleAPI(false);
        }

        private void OnServerInitialized()
        {
            headers["X-Api-Key"] = config.apiKey;
            headers["Content-Type"] = "application/json";
            wipeId = SaveRestore.SaveCreatedTime.ToFileTimeUtc() / TimeSpan.TicksPerSecond * TimeSpan.TicksPerSecond;
            SetupMonuments();
            GetResponse();
            timer.Every(10f, SendChangedMonuments);
            timer.Every(10f, SendEvents);
            timer.Every(2f, SendChat);
            timer.Every(2f, FetchWebChat);
            if (ChatNations != null) 
                Unsubscribe(nameof(OnPlayerChat));
            timer.Every(60f, SendStatus);
            timer.Every(5f, SendPlayerMarkers);
            timer.Every(60f, SendSleeperMarkers);
            timer.Once(3f, SendCupboardMarkers);
            timer.Every(120f, SendCupboardMarkers);
            EnableInventoryLookup();
            foreach (var tc in BaseNetworkable.serverEntities.OfType<BuildingPrivlidge>())
                buildings[tc.net.ID.Value] = tc;
        }

        private void Unload()
        {
            if (!apiRunning) return;
            SendEvents();
            SendInventories();
        }

        private void GetResponse()
        {
            webrequest.Enqueue(config.url + "/api/health", "", (code, response) =>
            {
                if (code != 200)
                {
                    Puts($"Can't reach RustAdminPanel. ({code}) Response: {response}");
                    return;
                }
                Puts("RustAdminPanel reached. Enabling API sending requests...");
                TryToggleAPI(true);
                SendStatus();
                SendSleeperMarkers();
                SendMonumentMarkers();
                if (unwantedMonuments.Count > 0)
                    PostIngest("/api/ingest/markers/remove", new { markers = unwantedMonuments.Take(500) }, "unwanted marker removal");
            }, this, RequestMethod.GET, headers, 10f);
        }

        private void TryToggleAPI(bool enable)
        {
            if (enable && apiRunning) return;
            if (!enable && !apiRunning) return;
            apiRunning = enable;
            if (enable)
            {
                Subscribe(nameof(OnPlayerConnected));
                if (ChatNations == null) 
                    Subscribe(nameof(OnPlayerChat));
                Subscribe(nameof(OnPlayerDisconnected));
                Subscribe(nameof(OnPlayerDeath));
                Subscribe(nameof(OnEntityBuilt));
            }
            else
            {
                Unsubscribe(nameof(OnPlayerConnected));
                Unsubscribe(nameof(OnPlayerChat));
                Unsubscribe(nameof(OnPlayerDisconnected));
                Unsubscribe(nameof(OnPlayerDeath));
                Unsubscribe(nameof(OnEntityBuilt));
            }
        }

        private void SendStatus()
        {
            if (!apiRunning) return;
            StatusPayload status = Pool.Get<StatusPayload>();
            status.capturedAt = DateTime.UtcNow;
            status.wipeId = wipeId;
            status.mapSize = (int)World.Size;
            status.mapSeed = World.Seed;
            status.mapUrl = MapUploader.ImageUrl ?? string.Empty;
            status.onlineCount = BasePlayer.activePlayerList.Count;
            status.sleeperCount = BasePlayer.sleepingPlayerList.Count;
            status.fps = Mathf.RoundToInt(Performance.report.frameRateAverage);
            string body = JsonConvert.SerializeObject(status, jsonSettings);
            Pool.Free(ref status);
            webrequest.Enqueue(config.url + "/api/ingest/status", body, (code, response) =>
            {
                if (code != 200)
                {
                    Puts($"Failed to send server status. ({code}) Response: {response}");
                    Puts("Disabling API calls...");
                    TryToggleAPI(false);
                }
            }, this, RequestMethod.POST, headers, 10f);
        }

        private void OnPlayerConnected(BasePlayer player)
        {
            AddBasicIngest(player, "Connected", new { });
            RemoveMarker("Sleeper", player);
        }

        private void OnPlayerDisconnected(BasePlayer player, string dcReason)
        {
            AddBasicIngest(player, "Disconnected", new { reason = dcReason } );
            RemoveMarker("Player", player);
        }

        private void OnEntitySpawned(BuildingPrivlidge bp) => buildings[bp.net.ID.Value] = bp;
        
        private void OnEntityKill(BuildingPrivlidge bp) => buildings.Remove(bp.net.ID.Value);

        private void SendPlayerMarkers() => SendMarkers(BasePlayer.activePlayerList, "Player", 10);

        private void SendSleeperMarkers() => SendMarkers(BasePlayer.sleepingPlayerList, "Sleeper", 90);

        private static readonly List<BuildingPrivlidge> bpList = new();
        
        private void SendCupboardMarkers()
        { 
            bpList.Clear();
            bpList.AddRange(buildings.Values);
            SendEntityMarkers(bpList, "Cupboard", 150);
        }

        private static readonly List<string> blacklistedMarkers = new()
        {
            "",
            "X",
            "Substation",
            "Train Tunnel",
            "Ice Lake",
            "Underground Cave",
            "DungeonBase",
            "Water Well",
            "Oasis A",
            "Oasis B",
            "Oasis C",
            "Canyon A",
            "Canyon B",
            "Canyon C"
        };
        
        private static readonly List<string> trackedLoot = new()
        {
            "crate_basic",
            "crate_normal",
            "crate_normal_2",
            "crate_normal_2_food",
            "crate_normal_2_medical",
            "crate_elite",
            "crate_tools",
            "crate_mine",
            "trash-pile-1",
            "crate_ammunition",
            "crate_fuel",
            "crate_medical",
            "loot_barrel_1",
            "loot_barrel_2",
            "loot-barrel-1",
            "loot-barrel-2",
            "oil_barrel",
            "crate_underwater_basic",
            "crate_underwater_advanced",
            "codelockedhackablecrate",
            "codelockedhackablecrate_oilrig",
            "codelockedhackablecrate_ghostship",
            "foodbox",
        };

        private static readonly Dictionary<string, string> lootGroups = new()
        {
            { "loot_barrel_1", "barrel" },
            { "loot_barrel_2", "barrel" },
            { "loot-barrel-1", "barrel" },
            { "loot-barrel-2", "barrel" }
        };

        private class MonumentLoot
        {
            public LandmarkInfo landmark;
            public string key;
            public string name;
            public Vector3 position;
            public readonly Dictionary<string, int> counts = new();
            public bool changed;
        }

        private readonly List<MonumentLoot> monuments = new();
        private readonly List<object> unwantedMonuments = new();
        private readonly Dictionary<ulong, (MonumentLoot monument, string loot)> trackedContainers = new();

        private void SetupMonuments()
        {
            monuments.Clear();
            unwantedMonuments.Clear();
            trackedContainers.Clear();
            foreach (var landmark in TerrainMeta.Path.Landmarks)
            {
                string name = GetMonumentName(landmark);
                if (string.IsNullOrWhiteSpace(name)) continue;
                Vector3 position = landmark.transform.position;
                if (name.StartsWith('[') || blacklistedMarkers.Contains(name))
                {
                    unwantedMonuments.Add(new { type = "Monument", key = $"{Mathf.RoundToInt(position.x)}_{Mathf.RoundToInt(position.z)}" });
                    continue;
                }
                monuments.Add(new MonumentLoot
                {
                    landmark = landmark,
                    key = $"{Mathf.RoundToInt(position.x)}_{Mathf.RoundToInt(position.z)}",
                    name = Trim(name.Replace("\n", " ").Trim(), MaxNameLength),
                    position = position
                });
            }
            foreach (var container in BaseNetworkable.serverEntities.OfType<LootContainer>())
                TrackLoot(container);
        }

        private void OnEntitySpawned(LootContainer container) => TrackLoot(container);

        private void OnEntityKill(LootContainer container)
        {
            if (container == null || container.net == null) return;
            if (!trackedContainers.Remove(container.net.ID.Value, out var tracked)) return;
            tracked.monument.counts[tracked.loot]--;
            tracked.monument.changed = true;
        }

        private void TrackLoot(LootContainer container)
        {
            if (container == null || container.net == null) return;
            string loot = container.ShortPrefabName;
            if (!trackedLoot.Contains(loot) || trackedContainers.ContainsKey(container.net.ID.Value)) return;
            if (lootGroups.TryGetValue(loot, out string renameLoot))
                loot = renameLoot;
            MonumentLoot monument = FindMonument(container.transform.position);
            if (monument == null) return;
            trackedContainers[container.net.ID.Value] = (monument, loot);
            monument.counts.TryGetValue(loot, out int count);
            monument.counts[loot] = count + 1;
            monument.changed = true;
        }

        private MonumentLoot FindMonument(Vector3 position)
        {
            MonumentLoot closest = null;
            float closestDistance = float.MaxValue;
            foreach (var monument in monuments)
            {
                float distance = Vector3Ex.Distance2D(position, monument.position);
                bool inside = monument.landmark is MonumentInfo info && info.Bounds.size != Vector3.zero ? info.IsInBounds(position) : config.distanceOverrides.TryGetValue(monument.name, out float radius) ? distance < radius : distance < 50f;
                if (!inside || distance >= closestDistance) continue;
                closest = monument;
                closestDistance = distance;
            }
            return closest;
        }

        private void SendMonumentMarkers() => SendMonuments(onlyChanged: false);

        private void SendChangedMonuments() => SendMonuments(onlyChanged: true);

        private void SendMonuments(bool onlyChanged)
        {
            if (!apiRunning) return;
            List<MarkerPayload> payload = new();
            foreach (var monument in monuments)
            {
                if (onlyChanged && !monument.changed) continue;
                monument.changed = false;
                MarkerPayload marker = new()
                {
                    type = "Monument",
                    key = monument.key,
                    x = Mathf.Round(monument.position.x),
                    z = Mathf.Round(monument.position.z),
                    label = monument.name,
                    lifetimeSeconds = 0
                };
                foreach (var loot in monument.counts)
                    if (loot.Value > 0)
                        marker.details[loot.Key] = loot.Value.ToString();
                payload.Add(marker);
                if (payload.Count < 500) continue;
                PostMarkers(payload);
                payload.Clear();
            }
            if (payload.Count > 0) PostMarkers(payload);
        }

        private static string GetMonumentName(LandmarkInfo monument)
        {
            if (monument.displayPhrase.IsValid()) return monument.displayPhrase.translated;
            foreach (var prefab in World.SpawnedPrefabs)
                if (prefab.Value.Contains(monument.transform.gameObject)) 
                    return prefab.Key;
            return string.Empty;
        }

        private static readonly List<MarkerPayload> markers = new();

        private void SendMarkers(IEnumerable<BasePlayer> players, string type, int lifetimeSeconds)
        {
            if (!apiRunning) return;
            foreach (BasePlayer player in players)
            {
                if (!TryGetSteamId(player, out long steamId)) continue;
                Vector3 position = player.transform.position;
                MarkerPayload marker = Pool.Get<MarkerPayload>();
                marker.type = type;
                marker.key = steamId.ToString();
                marker.x = Mathf.Round(position.x);
                marker.z = Mathf.Round(position.z);
                marker.label = Trim(player.displayName, MaxNameLength);
                marker.lifetimeSeconds = lifetimeSeconds;
                marker.details["health"] = Mathf.CeilToInt(player.health).ToString();
                markers.Add(marker);
                if (markers.Count < 500) continue;
                PostMarkers(markers);
                for (int i = markers.Count - 1; i >= 0; i--)
                {
                    MarkerPayload tempMarker = markers[i];
                    Pool.Free(ref tempMarker);
                }
                markers.Clear();
            }

            if (markers.Count > 0)
            {
                PostMarkers(markers);
                for (int i = markers.Count - 1; i >= 0; i--)
                {
                    MarkerPayload tempMarker = markers[i];
                    Pool.Free(ref tempMarker);
                }
                markers.Clear();
            }
        }

        private static readonly Dictionary<string, string> labelTranslations = new()
        {
            { "cupboard.tool.deployed", "Tool Cupboard" },
            { "cupboard.tool.retro.deployed", "Tool Cupboard" },
            { "cupboard.tool.shockbyte.deployed", "Tool Cupboard" }
        };
        
        private void SendEntityMarkers(IEnumerable<BaseEntity> entities, string type, int lifetimeSeconds)
        {
            if (!apiRunning) return;
            foreach (BaseEntity ent in entities)
            {
                Vector3 position = ent.transform.position;
                MarkerPayload marker = Pool.Get<MarkerPayload>();
                marker.type = type;
                marker.key = ent.net.ID.Value.ToString();
                marker.owner = ent.OwnerID.ToString();
                marker.x = Mathf.Round(position.x);
                marker.z = Mathf.Round(position.z);
                marker.label = labelTranslations.TryGetValue(ent.ShortPrefabName, out string label) ? label : ent.ShortPrefabName;
                marker.lifetimeSeconds = lifetimeSeconds;
                if (ent is BuildingPrivlidge bp)
                    marker.details["Decays In"] = FormatDecay(bp.GetProtectedMinutes());
                markers.Add(marker);
                if (markers.Count < 500) continue;
                PostMarkers(markers);
                for (int i = markers.Count - 1; i >= 0; i--)
                {
                    MarkerPayload tempMarker = markers[i];
                    Pool.Free(ref tempMarker);
                }
                markers.Clear();
            }

            if (markers.Count > 0)
            {
                PostMarkers(markers);
                for (int i = markers.Count - 1; i >= 0; i--)
                {
                    MarkerPayload tempMarker = markers[i];
                    Pool.Free(ref tempMarker);
                }
                markers.Clear();
            }
        }
        
        private static string FormatDecay(float minutes)
        {
            TimeSpan time = TimeSpan.FromMinutes(minutes);
            if (time.TotalMinutes < 1) return "Decaying!";
            if (time.TotalDays >= 1) return $"{(int)time.TotalDays}d {time.Hours}h";
            if (time.TotalHours >= 1) return $"{time.Hours}h {time.Minutes}m";
            return $"{time.Minutes}m";
        }

        private void PostMarkers(List<MarkerPayload> markers) => PostIngest("/api/ingest/markers", new { wipeId, savedAt = DateTime.UtcNow, markers }, "map markers");

        private void RemoveMarker(string type, BasePlayer player)
        {
            if (!apiRunning || !TryGetSteamId(player, out long steamId)) return;
            PostIngest("/api/ingest/markers/remove", new { markers = new[] { new { type, key = steamId.ToString() } } }, "marker removal");
        }

        private void PostIngest(string path, object payload, string what)
        {
            string body = JsonConvert.SerializeObject(payload, jsonSettings);
            webrequest.Enqueue(config.url + path, body, (code, response) =>
            {
                if (code != 200)
                {
                    Puts($"Failed to send {what}. ({code}) Response: {response}");
                    Puts("Disabling API calls...");
                    TryToggleAPI(false);
                }
            }, this, RequestMethod.POST, headers, 10f);
        }

        private void OnPlayerDeath(BasePlayer player, HitInfo info)
        {
            if (player.IsNpc) return;
            BasePlayer killer = info?.InitiatorPlayer;
            bool suicide = killer == player;
            bool killerIsPlayer = killer != null && !killer.IsNpc && !suicide;
            string weapon = info?.Weapon?.GetItem()?.info?.shortname ?? info?.WeaponPrefab?.ShortPrefabName;
            float distance = info != null ? info.ProjectileDistance : 0f;
            string cause = info?.damageTypes?.GetMajorityDamageType().ToString();
            AddBasicIngest(player, "Death", new {
                killer = suicide ? null : killerIsPlayer ? killer.displayName : info?.Initiator?.ShortPrefabName,
                killerSteamId = killerIsPlayer ? killer.userID.ToString() : null,
                weapon = weapon,
                cause = cause,
                suicide = suicide,
                distance = Math.Round(distance, 1)
            });
            if (!killerIsPlayer) return;
            AddBasicIngest(killer, "Kill", new {
                victim = player.displayName,
                victimSteamId = player.userID.ToString(),
                weapon = weapon,
                distance = Math.Round(distance, 1)
            });
        }

        private static readonly List<GameChatMessage> chatList = new();
        private static bool fetchingChat;

        //Regular chat
        private void OnPlayerChat(BasePlayer player, string message, ConVar.Chat.ChatChannel channel)
        {
            if (channel != ConVar.Chat.ChatChannel.Global || !TryGetSteamId(player, out long steamId)) return;
            string text = Trim(message, 256);
            if (string.IsNullOrWhiteSpace(text) || chatList.Count >= 100) return;
            string name = Trim(player.displayName, MaxNameLength);
            GameChatMessage mess = Pool.Get<GameChatMessage>();
            mess.id = Guid.NewGuid();
            mess.steamId = steamId;
            mess.displayName = name.Length > 0 ? name : steamId.ToString();
            mess.text = text;
            mess.sentAt = DateTime.UtcNow;
            chatList.Add(mess);
        }
        
        //ChatNations chat
        private void OnNationsChat(BasePlayer player, string message, ConVar.Chat.ChatChannel channel, string internalChannel, bool isGlobal, bool isOfficial)
        {
            if (!isOfficial) return;
            if (channel != ConVar.Chat.ChatChannel.Global || !TryGetSteamId(player, out long steamId)) return;
            string text = Trim(message, 256);
            if (string.IsNullOrWhiteSpace(text) || chatList.Count >= 100) return;
            string name = Trim($"{internalChannel}:{player.displayName}", MaxNameLength);
            GameChatMessage mess = Pool.Get<GameChatMessage>();
            mess.id = Guid.NewGuid();
            mess.steamId = steamId;
            mess.displayName = name.Length > 0 ? name : steamId.ToString();
            mess.text = text;
            mess.sentAt = DateTime.UtcNow;
            chatList.Add(mess);
        }

        private void SendChat()
        {
            if (!apiRunning || chatList.Count == 0) return;
            PostIngest("/api/ingest/chat", new { wipeId, messages = chatList }, "chat");
            for (int i = chatList.Count - 1; i >= 0; i--)
            {
                GameChatMessage tempMess = chatList[i];
                Pool.Free(ref tempMess);
            }
            chatList.Clear();
        }

        private void FetchWebChat()
        {
            if (!apiRunning || fetchingChat) return;
            fetchingChat = true;
            webrequest.Enqueue(config.url + "/api/ingest/chat/pending", "", (code, response) =>
            {
                fetchingChat = false;
                if (code != 200) return;
                WebChatResponse chat = JsonConvert.DeserializeObject<WebChatResponse>(response);
                if (chat?.messages == null) return;
                foreach (WebChatMessage message in chat.messages)
                {
                    string name = Regex.Replace(message.name, "[<>]", string.Empty);
                    ConsoleNetwork.BroadcastToAllClients("chat.add", 0, message.steamId, $"<color=#aaee32>[WEB]</color> <color=#787878>{name}</color> » {message.text}");
                    Puts($"[WEB CHAT] {name}: {message.text}");
                }
            }, this, RequestMethod.GET, headers, 10f);
        }

        private class WebChatResponse
        {
            public List<WebChatMessage> messages;
        }

        private class WebChatMessage
        {
            public string steamId;
            public string name;
            public string text;
        }

        private class GameChatMessage : Pool.IPooled
        {
            public Guid id;
            public long steamId;
            public string displayName;
            public string text;
            public DateTime sentAt;

            public void EnterPool() { }

            public void LeavePool() { }
        }

        private void OnEntityBuilt(Planner plan, GameObject go)
        {
            BasePlayer player = plan?.GetOwnerPlayer();
            BaseEntity entity = go?.ToBaseEntity();
            if (player == null || player.IsNpc || entity == null) return;
            Vector3 pos = entity.transform.position;
            AddBasicIngest(player, "Built", new {
                prefab = entity.ShortPrefabName,
                x = Math.Round(pos.x, 2),
                y = Math.Round(pos.y, 2),
                z = Math.Round(pos.z, 2)
            });
        }

        private readonly List<InventoryPayload> inventoryList = new();
        private static readonly Queue<InventoryPayload> inventoryQueue = new();

        private readonly List<EventPayload> sendList = new();
        private static readonly Queue<EventPayload> queue = new();
        
        private class StatusPayload : Pool.IPooled
        {
            public long wipeId;
            public DateTime capturedAt;
            public int mapSize;
            public long mapSeed;
            public string mapUrl;
            public int onlineCount;
            public int sleeperCount;
            public int fps;

            public void EnterPool() { }

            public void LeavePool() { }
        }

        private class MarkerPayload : Pool.IPooled
        {
            public string type;
            public string key;
            public string owner;
            public float x;
            public float z;
            public string label;
            public int lifetimeSeconds;
            public Dictionary<string, string> details = new();

            public void EnterPool()
            {
                details.Clear();
                owner = null;
            }

            public void LeavePool() { }
        }

        private class EventPayload : Pool.IPooled
        {
            public Guid eventId;
            public long wipeId;
            public long steamId;
            public string displayName;
            public string type;
            public DateTime occurredAt;
            public object data;

            public void EnterPool() { }

            public void LeavePool() { }
        }

        private class InventoryPayload : Pool.IPooled
        {
            public long wipeId;
            public long steamId;
            public string displayName;
            public DateTime capturedAt;
            public List<InventoryItemPayload> items = new();

            public void EnterPool()
            {
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    InventoryItemPayload iip = items[i];
                    Pool.Free(ref iip);
                }
                items.Clear();
            }

            public void LeavePool() { }
        }

        private class InventoryItemPayload : Pool.IPooled
        {
            public string itemShortname;
            public int amount;
            public int slot;
            public long itemSkin;
            public string itemDisplayName;
            public string itemText;

            public void EnterPool() { }

            public void LeavePool()
            {
                itemText = string.Empty;
            }
        }

        private void AddBasicIngest(BasePlayer player, string eventName, object eventData)
        {
            if (!TryGetSteamId(player, out long steamId)) return;
            EventPayload payload = Pool.Get<EventPayload>();
            payload.eventId = Guid.NewGuid();
            payload.wipeId = wipeId;
            payload.steamId = steamId;
            string name = Trim(player.displayName, MaxNameLength);
            payload.displayName = name.Length > 0 ? name : steamId.ToString();
            payload.type = eventName;
            payload.occurredAt = DateTime.UtcNow;
            payload.data = eventData;
            queue.Enqueue(payload);
        }

        private enum InventorySlotOffsets
        {
            Belt = 0,
            Main = 6,
            Clothing = 30,
            BackpackContent = 40
        }

        private void EnableInventoryLookup()
        {
            timer.Every(300f, FetchSleeperInventories);
            timer.Every(60f, FetchOnlineInventories);
            timer.Every(5f, SendInventories);
        }

        private void FetchSleeperInventories()
        {
            if (!apiRunning) return;
            foreach (var player in BasePlayer.sleepingPlayerList)
                AddInventorySnapshot(player);
        }

        private void FetchOnlineInventories()
        {
            if (!apiRunning) return;
            foreach (var player in BasePlayer.activePlayerList)
                AddInventorySnapshot(player);
        }

        private void AddInventorySnapshot(BasePlayer player)
        {
            if (!TryGetSteamId(player, out long steamId)) return;
            InventoryPayload payload = Pool.Get<InventoryPayload>();
            payload.wipeId = wipeId;
            payload.steamId = steamId;
            string name = Trim(player.displayName, MaxNameLength);
            payload.displayName = name.Length > 0 ? name : steamId.ToString();
            payload.capturedAt = DateTime.UtcNow;
            foreach (var item in player.inventory.containerBelt.itemList)
                payload.items.Add(GetInventoryItemPayload(item, InventorySlotOffsets.Belt));
            foreach (var item in player.inventory.containerMain.itemList)
                payload.items.Add(GetInventoryItemPayload(item, InventorySlotOffsets.Main));
            foreach (var item in player.inventory.containerWear.itemList)
                payload.items.Add(GetInventoryItemPayload(item, InventorySlotOffsets.Clothing));
            ItemContainer cont = player.inventory.GetContainer(PlayerInventory.Type.BackpackContents);
            if (cont != null)
                foreach (var item in cont.itemList)
                    payload.items.Add(GetInventoryItemPayload(item, InventorySlotOffsets.BackpackContent));
            long hash = HashInventory(payload);
            if (lastInventoryHash.TryGetValue(steamId, out long previous) && previous == hash)
            {
                Pool.Free(ref payload);
                return;
            }
            lastInventoryHash[steamId] = hash;
            inventoryQueue.Enqueue(payload);
        }

        private static long HashInventory(InventoryPayload payload)
        {
            unchecked
            {
                long hash = 17;
                for (int i = 0; i < payload.items.Count; i++)
                {
                    InventoryItemPayload item = payload.items[i];
                    hash = hash * 31 + item.itemShortname.GetHashCode();
                    hash = hash * 31 + item.amount;
                    hash = hash * 31 + item.slot;
                    hash = hash * 31 + item.itemSkin;
                    hash = hash * 31 + (item.itemDisplayName?.GetHashCode() ?? 0);
                    hash = hash * 31 + (item.itemText?.GetHashCode() ?? 0);
                }
                return hash;
            }
        }

        private InventoryItemPayload GetInventoryItemPayload(Item item, InventorySlotOffsets offset)
        {
            InventoryItemPayload iip = Pool.Get<InventoryItemPayload>();
            iip.itemShortname = Trim(item.info.shortname, MaxNameLength);
            iip.amount = item.amount;
            iip.slot = (int)offset + item.position;
            iip.itemSkin = (long)item.skin;
            iip.itemDisplayName = Trim(string.IsNullOrEmpty(item.name) ? item.info.displayName.english : item.name, MaxNameLength);
            if (!string.IsNullOrEmpty(item.text))
                iip.itemText = item.text;
            return iip;
        }

        private void SendEvents()
        {
            if (!apiRunning || queue.Count == 0) return;
            int requestCount = Math.Min(queue.Count, 200);
            for (int i = 0; i < requestCount; i++)
                sendList.Add(queue.Dequeue());
            var payload = new { events = sendList };
            string body = JsonConvert.SerializeObject(payload, jsonSettings);
            for (int i = 0; i < sendList.Count; i++)
            {
                EventPayload request = sendList[i];
                Pool.Free(ref request);
            }
            sendList.Clear();
            webrequest.Enqueue(config.url + "/api/ingest/events", body, (code, response) =>
            {
                if (code != 200)
                {
                    Puts($"Failed to send event ingest. ({code}) Response: {response}");
                    Puts("Disabling API calls...");
                    TryToggleAPI(false);
                }
            }, this, RequestMethod.POST, headers, 10f);
        }

        private void SendInventories()
        {
            if (!apiRunning || inventoryQueue.Count == 0) return;
            int requestCount = Math.Min(inventoryQueue.Count, 50);
            for (int i = 0; i < requestCount; i++)
                inventoryList.Add(inventoryQueue.Dequeue());
            var payload = new { inventories = inventoryList };
            string body = JsonConvert.SerializeObject(payload, jsonSettings);
            for (int i = 0; i < inventoryList.Count; i++)
            {
                InventoryPayload request = inventoryList[i];
                Pool.Free(ref request);
            }
            inventoryList.Clear();
            webrequest.Enqueue(config.url + "/api/ingest/inventories", body, (code, response) =>
            {
                if (code != 200)
                {
                    Puts($"Failed to send inventory ingest. ({code}) Response: {response}");
                    Puts("Disabling API calls...");
                    lastInventoryHash.Clear();
                    TryToggleAPI(false);
                }
            }, this, RequestMethod.POST, headers, 10f);
        }

        private static PluginConfig config = new();

        protected override void LoadConfig()
        {
            base.LoadConfig();
            config = Config.ReadObject<PluginConfig>();
            Config.WriteObject(config);
        }

        protected override void LoadDefaultConfig() => Config.WriteObject(config = new(), true);

        private class PluginConfig
        {
            [JsonProperty("API URL")]
            public string url = "https://rust-ingest.thepitereq.dev";

            [JsonProperty("API Key")]
            public string apiKey = "fill-it-up";

            [JsonProperty("Monument Distance Overrides")]
            public Dictionary<string, float> distanceOverrides = new();
        }
    }
}
