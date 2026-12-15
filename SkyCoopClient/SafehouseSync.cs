using Il2Cpp;
using Il2CppTLD.Placement;
using Il2CppNewtonsoft.Json;
using MelonLoader;
using SkyCoop;
using SkyCoopServer;
using System;
using System.Text.Json;

namespace SkyCoopClient
{
    public static class SafehouseSync
    {
        public class SnapshotPayload
        {
            public string Placeables { get; set; } = "";
            public string Decorations { get; set; } = "";
            public string Broken { get; set; } = "";
        }

        private static bool s_Applying = false;
        private static string s_Pending = "";

        public static string CaptureCompressed()
        {
            SnapshotPayload Payload = new SnapshotPayload();

            Il2CppSystem.Collections.Generic.List<PlaceableInfoSaveData> Placeables = PlaceableManager.SerializeScenePlacements();
            Payload.Placeables = JsonConvert.SerializeObject(Placeables, (JsonSerializerSettings)null);

            DecorationItemData Decorations = DecorationItem.SerializeAll();
            Payload.Decorations = JsonConvert.SerializeObject(Decorations, (JsonSerializerSettings)null);

            BrokenDecorationSaveData Broken = BrokenDecorationInteraction.SerializeAll();
            Payload.Broken = JsonConvert.SerializeObject(Broken, (JsonSerializerSettings)null);

            return DataStr.CompressString(System.Text.Json.JsonSerializer.Serialize(Payload));
        }

        public static void SendSnapshot()
        {
            if (!ModMain.IsMultiplayer() || ModMain.Client == null || !ModMain.Client.m_IsReady)
            {
                return;
            }

            try
            {
                string Scene = ModMain.GetCurrentSceneName();
                if (!ModMain.IsGameplayScene(Scene))
                {
                    return;
                }
                string Compressed = CaptureCompressed();
                ClientSend.SendSafehouseSnapshot(Scene, Compressed);
                SkyCoop.Logger.Log($"[Safehouse] Sent snapshot for {Scene} ({Compressed.Length} chars)");
            }
            catch (Exception e)
            {
                SkyCoop.Logger.Log($"[Safehouse] Capture failed: {e.Message}\n{e.StackTrace}");
            }
        }

        public static void HandleSnapshot(string Scene, string Compressed)
        {
            if (string.IsNullOrEmpty(Compressed) || !ModMain.IsGameplayScene() || Scene != ModMain.GetCurrentSceneName())
            {
                return;
            }

            SafehouseManager Manager = UnityEngine.Object.FindObjectOfType<SafehouseManager>();
            if (Manager != null && Manager.IsCustomizing())
            {
                s_Pending = Compressed;
                return;
            }

            Apply(Compressed);
        }

        public static void Apply(string Compressed)
        {
            if (string.IsNullOrEmpty(Compressed) || !DataStr.IsBase64String(Compressed))
            {
                return;
            }

            s_Applying = true;
            try
            {
                string Json = DataStr.DecompressString(Compressed);
                SnapshotPayload Payload = System.Text.Json.JsonSerializer.Deserialize<SnapshotPayload>(Json);

                if (!string.IsNullOrEmpty(Payload.Placeables))
                {
                    var Placeables = JsonConvert.DeserializeObject<Il2CppSystem.Collections.Generic.List<PlaceableInfoSaveData>>(Payload.Placeables, (JsonSerializerSettings)null);
                    if (Placeables != null)
                    {
                        PlaceableManager.DeserializeScenePlacements(Placeables);
                    }
                }

                if (!string.IsNullOrEmpty(Payload.Decorations))
                {
                    DecorationItemData Decorations = JsonConvert.DeserializeObject<DecorationItemData>(Payload.Decorations, (JsonSerializerSettings)null);
                    if (Decorations != null)
                    {
                        DecorationItem.DeserializeAll(Decorations);
                    }
                }

                if (!string.IsNullOrEmpty(Payload.Broken))
                {
                    BrokenDecorationSaveData Broken = JsonConvert.DeserializeObject<BrokenDecorationSaveData>(Payload.Broken, (JsonSerializerSettings)null);
                    if (Broken != null)
                    {
                        BrokenDecorationInteraction.DeserializeAll(Broken);
                    }
                }

                SkyCoop.Logger.Log($"[Safehouse] Applied snapshot for {ModMain.GetCurrentSceneName()}");
            }
            catch (Exception e)
            {
                SkyCoop.Logger.Log($"[Safehouse] Apply failed: {e.Message}\n{e.StackTrace}");
            }
            finally
            {
                s_Applying = false;
            }
        }

        [HarmonyLib.HarmonyPatch(typeof(SafehouseManager), "StopCustomizing")]
        private static class SafehouseManager_StopCustomizing
        {
            private static void Postfix(SafehouseManager __instance)
            {
                if (s_Applying || !ModMain.IsMultiplayer())
                {
                    return;
                }

                if (!string.IsNullOrEmpty(s_Pending))
                {
                    string Pending = s_Pending;
                    s_Pending = "";
                    Apply(Pending);
                }

                SendSnapshot();
            }
        }
    }
}
