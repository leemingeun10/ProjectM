using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Core.Editor.Environments;
using Unity.Services.DeploymentApi.Editor;
using UnityEditor;
using UnityEngine;

namespace Game.Editor.Backend
{
    // Deploys the ProjectMTraining Cloud Code module to the development environment with the
    // editor's own Unity login (no service account key). Refuses any other environment.
    public static class CloudCodeDeployTool
    {
        public const string ModuleReference = "Assets/CloudCode/ProjectMTraining.ccmr";
        public const string Environment = "development";

        private static Task running;
        public static string LastResult { get; private set; } = "아직 배포하지 않음";

        public static bool IsRunning => running != null && !running.IsCompleted;

        public static string Report()
        {
            var sb = new StringBuilder();
            IEnvironmentsApi env = EnvironmentsApi.Instance;
            sb.AppendLine($"선택된 환경: {env.ActiveEnvironmentName ?? "(없음)"} {env.ActiveEnvironmentId}");
            if (env.Environments != null)
            {
                foreach (EnvironmentInfo e in env.Environments)
                    sb.AppendLine($"환경 목록: {e.Name} {e.Id}");
            }
            sb.AppendLine($"배포 창 API: {(Deployments.Instance.DeploymentWindow != null ? "있음" : "없음")}");
            sb.Append($"마지막 결과: {LastResult}{(IsRunning ? " (진행 중)" : "")}");
            return sb.ToString();
        }

        public static void RefreshEnvironments()
        {
            running = Run(async () =>
            {
                await EnvironmentsApi.Instance.RefreshAsync();
                LastResult = "환경 목록을 새로 받았습니다";
            });
        }

        // Selects development only if it exists; never creates or selects any other environment.
        public static string SelectDevelopment()
        {
            IEnvironmentsApi env = EnvironmentsApi.Instance;
            if (env.Environments == null)
                return "환경 목록이 없습니다. RefreshEnvironments 먼저";
            foreach (EnvironmentInfo e in env.Environments)
            {
                if (e.Name == Environment)
                {
                    env.SetActiveEnvironment(e);
                    return $"{Environment} 선택됨 ({e.Id})";
                }
            }
            return $"{Environment} 환경이 목록에 없습니다";
        }

        [MenuItem("Tools/Backend/단련 모듈 development 배포")]
        public static void Deploy()
        {
            if (IsRunning)
                return;
            if (EnvironmentsApi.Instance.ActiveEnvironmentName != Environment)
            {
                LastResult = $"선택된 환경이 '{EnvironmentsApi.Instance.ActiveEnvironmentName}'이라 배포하지 않습니다 ({Environment}만 허용)";
                Debug.LogError("[Deploy] " + LastResult);
                return;
            }
            IDeploymentWindow window = Deployments.Instance.DeploymentWindow;
            if (window == null)
            {
                LastResult = "배포 창 API가 없습니다";
                return;
            }

            // The deployment API only works while the Deployment window is open.
            window.OpenWindow();
            running = Run(async () =>
            {
                await Task.Delay(500);
                // Opening the window replaces the placeholder implementation; read it again.
                window = Deployments.Instance.DeploymentWindow;
                List<IDeploymentItem> items = window.GetFromFiles(new[] { ModuleReference });
                if (items.Count == 0)
                {
                    LastResult = "배포할 항목을 찾지 못했습니다";
                    return;
                }
                DeploymentResult<IDeploymentItem> result = await window.Deploy(items);
                var sb = new StringBuilder();
                sb.Append($"배포 끝: 배포된 항목 {result.Deployed.Count}/{items.Count}");
                foreach (IDeploymentItem item in items)
                {
                    sb.Append($"\n- {item.Name}: {item.Status.Message} {item.Status.MessageDetail}");
                    foreach (AssetState s in item.States)
                        sb.Append($"\n    {s.Level}: {s.Description} {s.Detail}");
                }
                LastResult = sb.ToString();
                Debug.Log("[Deploy] " + LastResult);
            });
        }

        private static async Task Run(Func<Task> work)
        {
            try
            {
                await work();
            }
            catch (Exception e)
            {
                LastResult = "실패: " + e;
                Debug.LogError("[Deploy] " + LastResult);
            }
        }
    }
}
