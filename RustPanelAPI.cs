using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using Carbon.Plugins;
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
            SendBasicIngest(player, "Connected", new { ip = fixedIp } );
        }

        private void OnPlayerDisconnected(BasePlayer player, string dcReason) => SendBasicIngest(player, "Disconnected", new { reason = dcReason } );
        
        private void OnPlayerDeath(BasePlayer player, HitInfo info)
        {
            if (player.IsNpc) return;
            BasePlayer killer = info?.InitiatorPlayer;
            bool killerIsPlayer = killer != null && !killer.IsNpc && killer != player;
            string weapon = info?.Weapon?.GetItem()?.info?.shortname ?? info?.WeaponPrefab?.ShortPrefabName;
            float distance = info != null ? info.ProjectileDistance : 0f;
            string cause = info?.damageTypes?.GetMajorityDamageType().ToString();
            SendBasicIngest(player, "Death", new {
                killer = killerIsPlayer ? killer.displayName : info?.Initiator?.ShortPrefabName,
                killerSteamId = killerIsPlayer ? killer.userID.ToString() : null,
                weapon = weapon,
                cause = cause,
                distance = Math.Round(distance, 1)
            });
            if (!killerIsPlayer) return;
            SendBasicIngest(killer, "Kill", new {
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
            SendBasicIngest(player, "Built", new {
                prefab = entity.ShortPrefabName,
                x = Math.Round(pos.x, 2),
                y = Math.Round(pos.y, 2),
                z = Math.Round(pos.z, 2)
            });
        }

        private void SendBasicIngest(BasePlayer player, string eventName, object eventData)
        {
            var payload = new {
                events = new[] {
                    new
                    {
                        steamId = (long)player.userID.Get(),
                        displayName = player.displayName,
                        type = eventName,
                        occurredAt = DateTime.UtcNow,
                        data = eventData
                    }
                }
            };
            string body = JsonConvert.SerializeObject(payload, jsonSettings);
            webrequest.Enqueue(config.url + "/api/ingest/events", body, (code, response) =>
            {
                if (code != 200)
                {
                    Puts($"Failed to send ingest. ({code}) Response: {response}");
                    Puts("Disabling API Calls...");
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
