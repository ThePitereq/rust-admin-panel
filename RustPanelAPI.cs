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

        private void Init()
        {
            apiRunning = true;
            TryToggleAPI(false);
        }
        
        private void OnServerInitialized()
        {
            LoadConfig();
            headers["X-Api-Key"] = config.apiKey;
            headers["Content-Type"] = "application/json";
            wipeId = SaveRestore.SaveCreatedTime.ToFileTimeUtc();
            GetResponse();
            timer.Every(10f, SendEvents);
            EnableInventoryLookup();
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
            bool killerIsPlayer = killer != null && !killer.IsNpc && killer != player;
            string weapon = info?.Weapon?.GetItem()?.info?.shortname ?? info?.WeaponPrefab?.ShortPrefabName;
            float distance = info != null ? info.ProjectileDistance : 0f;
            string cause = info?.damageTypes?.GetMajorityDamageType().ToString();
            AddBasicIngest(player, "Death", new {
                killer = killerIsPlayer ? killer.displayName : info?.Initiator?.ShortPrefabName,
                killerSteamId = killerIsPlayer ? killer.userID.ToString() : null,
                weapon = weapon,
                cause = cause,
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
                for (int i = 0; i < items.Count; i++)
                {
                    InventoryItemPayload iip = items[0];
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
            EventPayload payload = Pool.Get<EventPayload>();
            payload.wipeId = wipeId;
            payload.steamId = (long)player.userID.Get();
            payload.displayName = player.displayName;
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
            timer.Every(30f, SendInventories);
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
            InventoryPayload payload = Pool.Get<InventoryPayload>();
            payload.wipeId = wipeId;
            payload.steamId = (long)player.userID.Get();
            payload.displayName = player.displayName;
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
            inventoryQueue.Enqueue(payload);
        }

        private InventoryItemPayload GetInventoryItemPayload(Item item, InventorySlotOffsets offset)
        {
            InventoryItemPayload iip = Pool.Get<InventoryItemPayload>();
            iip.itemShortname = item.info.shortname;
            iip.amount = item.amount;
            iip.slot = (int)InventorySlotOffsets.Belt + item.position;
            iip.itemSkin = (long)item.skin;
            if (!string.IsNullOrEmpty(item.name))
                iip.itemDisplayName = item.name;
            if (!string.IsNullOrEmpty(item.text))
                iip.itemText = item.text;
            return iip;
        }

        private void SendEvents()
        {
            if (!apiRunning || queue.Count == 0) return;
            for (int i = 0; i < Math.Min(queue.Count, 200); i++)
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
            for (int i = 0; i < Math.Min(inventoryQueue.Count, 50); i++)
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
                    Puts($"Failed to send event ingest. ({code}) Response: {response}");
                    Puts("Disabling API calls...");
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
