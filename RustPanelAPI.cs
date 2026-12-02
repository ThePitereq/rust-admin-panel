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
            GetResponse();
            timer.Every(10f, SendEvents);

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

        private readonly List<EventPayload> sendList = new();
        private static readonly Queue<EventPayload> queue = new();

        private class EventPayload : Pool.IPooled
        {
            public long steamId;
            public string displayName;
            public string type;
            public DateTime occurredAt;
            public object data;
            
            public void EnterPool() { }

            public void LeavePool() { }
        }

        private void AddBasicIngest(BasePlayer player, string eventName, object eventData)
        {
            EventPayload payload = Pool.Get<EventPayload>();
            payload.steamId = (long)player.userID.Get();
            payload.displayName = player.displayName;
            payload.type = eventName;
            payload.occurredAt = DateTime.UtcNow;
            payload.data = eventData;
            queue.Enqueue(payload);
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
