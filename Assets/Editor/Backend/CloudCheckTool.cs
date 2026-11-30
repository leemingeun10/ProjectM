using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Game.Client.Online;
using Game.Client.Save;
using Unity.Services.CloudSave;
using Unity.Services.CloudSave.Models;
using Unity.Services.CloudSave.Models.Data.Player;

namespace Game.Editor.Backend
{
    // Play checks only: reads the signed-in player's Cloud Save data directly, and can try to
    // write a value the game itself never writes. Works only in verify mode on the verify
    // profile, so it can never touch a real player's data. Each call is one Cloud Save request.
    public static class CloudCheckTool
    {
        public static Task Running { get; private set; } = Task.CompletedTask;
        public static string Last { get; private set; } = "";

        private static bool Allowed(out string why)
        {
            why = null;
            if (!SaveLocation.IsVerifyMode)
                why = "확인용 모드가 아닙니다";
            else if (!OnlineService.CanUseCloud || OnlineService.Backend.ActiveProfile != AuthProfileRules.VerifyProfile)
                why = "verify 프로필로 로그인되어 있지 않습니다";
            return why == null;
        }

        // Default keys (what the client syncs) and the Protected "cultivation" (read-only for the client).
        public static void StartRead()
        {
            if (!Allowed(out string why))
            {
                Last = "거부: " + why;
                return;
            }
            Running = Run(async () =>
            {
                var sb = new StringBuilder();
                sb.AppendLine($"플레이어 {OnlineService.PlayerId}");
                var keys = new HashSet<string>(SaveKeys.All()) { SaveKeys.Cultivation };
                Dictionary<string, Item> plain = await CloudSaveService.Instance.Data.Player.LoadAsync(keys);
                foreach (KeyValuePair<string, Item> kv in plain)
                    sb.AppendLine($"Default {kv.Key}: {Short(kv.Value.Value.GetAsString())}");
                Dictionary<string, Item> prot = await CloudSaveService.Instance.Data.Player.LoadAsync(
                    new HashSet<string> { SaveKeys.Cultivation, SaveKeys.PvpRecord, "pvp_last" }, new LoadOptions(new ProtectedReadAccessClassOptions()));
                foreach (KeyValuePair<string, Item> kv in prot)
                    sb.AppendLine($"Protected {kv.Key}: {Short(kv.Value.Value.GetAsString())}");
                if (prot.Count == 0)
                    sb.AppendLine("Protected cultivation: (없음)");
                Last = sb.ToString().TrimEnd();
            });
        }

        // A tampering attempt: writes a raised "cultivation" into the player's Default data, the
        // only class the client can write. The server reads only the Protected key.
        public static void StartTamperDefaultCultivation(string json)
        {
            if (!Allowed(out string why))
            {
                Last = "거부: " + why;
                return;
            }
            Running = Run(async () =>
            {
                await CloudSaveService.Instance.Data.Player.SaveAsync(new Dictionary<string, object> { { SaveKeys.Cultivation, json } });
                Last = "Default cultivation에 씀: " + Short(json);
            });
        }

        private static string Short(string s) => (s ?? "null").Replace("\n", "").Replace("\r", "").Replace("  ", "");

        private static async Task Run(Func<Task> work)
        {
            try
            {
                await work();
            }
            catch (Exception e)
            {
                Last = "실패: " + e.GetType().Name + ": " + e.Message;
            }
        }
    }
}
