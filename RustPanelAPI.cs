using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Carbon.Plugins;
using Facepunch;
using Newtonsoft.Json.Serialization;
using Oxide.Core.Libraries;
using UnityEngine;

namespace Oxide.Plugins
{
    [Info("RustPanelAPI", "ThePitereq", "1.0.0")]
    public class RustPanelAPI : CarbonPlugin
    {
        private string jwtToken = string.Empty;
        private static readonly Dictionary<string, string> headers = new();
        private static bool apiRunning = false;
        private static long wipeId;

        private static readonly JsonSerializerSettings jsonSettings = new()
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            DateTimeZoneHandling = DateTimeZoneHandling.Utc
        };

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
            wipeId = SaveRestore.SaveCreatedTime.ToFileTimeUtc();
            GetResponse();
            timer.Every(10f, SendEvents);
            EnableInventoryLookup();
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
                Subscribe(nameof(OnPlayerDisconnected));
                Subscribe(nameof(OnPlayerDeath));
                Subscribe(nameof(OnEntityBuilt));
            }
            else
            {
                Unsubscribe(nameof(OnPlayerConnected));
                Unsubscribe(nameof(OnPlayerDisconnected));
                Unsubscribe(nameof(OnPlayerDeath));
                Unsubscribe(nameof(OnEntityBuilt));
            }
        }

        private void OnPlayerConnected(BasePlayer player)
        {
            string fixedIp = player.net?.connection?.ipaddress ?? "";
            int colon = fixedIp.LastIndexOf(':');
            if (colon > 0)
                fixedIp = fixedIp.Substring(0, colon);
            AddBasicIngest(player, "Connected", new { ip = fixedIp } );
        }

        private void OnPlayerDisconnected(BasePlayer player, string dcReason) => AddBasicIngest(player, "Disconnected", new { reason = dcReason } );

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
                itemDisplayName = string.Empty;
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
            Clothing = 24,
            BackpackContent = 32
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
            if (!string.IsNullOrEmpty(item.name))
                iip.itemDisplayName = Trim(item.name, MaxNameLength);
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
            public string url = "https://rust.thepitereq.dev";

            [JsonProperty("API Key")]
            public string apiKey = "fill-it-up";
        }
    }
}
