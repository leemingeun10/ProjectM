using System;
using System.Reflection;
using UnityEditor;

namespace Game.Editor
{
    // Reads (never changes) the Unity AI account state the generator windows show: whether the
    // generator terms are agreed and the points balance. The package keeps these internal, so
    // this goes through reflection. Used to note the balance before and after a generation.
    public static class AiAccountProbe
    {
        private const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;

        private static Type AccountType()
        {
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType("Unity.AI.Toolkit.Accounts.Services.Account");
                if (t != null)
                    return t;
            }
            return null;
        }

        private static object State(string field) => AccountType()?.GetField(field, Any)?.GetValue(null);

        // Asks the service for a fresh balance (async; read Report a moment later).
        public static void RefreshBalance()
        {
            object balance = State("pointsBalance");
            balance?.GetType().GetMethod("RefreshPointsBalance", Any)?.Invoke(balance, null);
        }

        // Asks the service again for the account settings (where the terms state comes from)
        // and re-derives the terms state. Reads only; nothing is accepted or changed here.
        public static void RefreshSettings()
        {
            foreach (string field in new[] { "settings", "legalAgreement" })
            {
                object state = State(field);
                state?.GetType().GetMethod("Refresh", Any, null, Type.EmptyTypes, null)?.Invoke(state, null);
            }
        }

        public static string Report()
        {
            if (AccountType() == null)
                return "Unity AI account service not found.";
            object legal = State("legalAgreement");
            object agreed = legal?.GetType().GetProperty("IsAgreed", Any)?.GetValue(legal);
            object balance = State("pointsBalance");
            object record = balance?.GetType().GetProperty("Value", Any)?.GetValue(balance);
            object available = record?.GetType().GetField("PointsAvailable", Any)?.GetValue(record);
            object allocated = record?.GetType().GetField("PointsAllocated", Any)?.GetValue(record);
            object signIn = State("signIn");
            object signedValue = signIn?.GetType().GetProperty("Value", Any)?.GetValue(signIn);
            object generators = State("settings");
            object enabled = generators?.GetType().GetProperty("AiGeneratorsEnabled", Any)?.GetValue(generators);
            object settingsValue = generators?.GetType().GetProperty("Value", Any)?.GetValue(generators);
            object tos = settingsValue?.GetType().GetProperty("IsTermsOfServiceAccepted", Any)?.GetValue(settingsValue)
                ?? settingsValue?.GetType().GetField("IsTermsOfServiceAccepted", Any)?.GetValue(settingsValue);
            object engineTerms = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type cfg = asm.GetType("UnityEditor.Toolbars.AIDropdownConfig");
                if (cfg == null)
                    continue;
                object inst = cfg.GetProperty("instance", Any)?.GetValue(null) ?? cfg.BaseType?.GetProperty("instance", Any)?.GetValue(null);
                engineTerms = cfg.GetField("termsAccepted", Any)?.GetValue(inst) ?? cfg.GetProperty("termsAccepted", Any)?.GetValue(inst);
                break;
            }
            return $"agreed={agreed} settingsTerms={tos} enginePopupTerms={engineTerms} pointsAvailable={available} pointsAllocated={allocated} signIn={signedValue} generatorsEnabled={enabled}";
        }

        // What the generator knows about an image model: the sizes it offers, its aspect ratios and
        // how many reference images it takes. Read from the generator's own model list (nothing
        // is generated or changed).
        public static string ImageModelInfo(string modelId)
        {
            Type storeType = null, selectors = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                storeType ??= asm.GetType("Unity.AI.Image.Services.SessionPersistence.SharedStore");
                selectors ??= asm.GetType("Unity.AI.ModelSelector.Services.Stores.Selectors.ModelSelectorSelectors");
            }
            if (storeType == null || selectors == null)
                return "Model list not found.";
            object store = storeType.GetProperty("Store", Any)?.GetValue(null);
            object state = store?.GetType().GetProperty("State", Any)?.GetValue(store);
            MethodInfo select = null;
            foreach (MethodInfo m in selectors.GetMethods(Any))
            {
                if (m.Name == "SelectModelSettingsWithModelId" && m.GetParameters().Length == 2)
                    select = m;
            }
            object model = select?.Invoke(null, new[] { state, modelId });
            if (model == null)
                return $"{modelId}: not in the model list (open the image generator once to load it).";
            Type t = model.GetType();
            string List(string field)
            {
                object value = t.GetField(field, Any)?.GetValue(model);
                if (value is System.Collections.IEnumerable items && !(value is string))
                {
                    var parts = new System.Collections.Generic.List<string>();
                    foreach (object item in items)
                    {
                        FieldInfo w = item?.GetType().GetField("width", Any), h = item?.GetType().GetField("height", Any);
                        parts.Add(w != null && h != null ? $"{w.GetValue(item)}x{h.GetValue(item)}" : item?.ToString());
                    }
                    return string.Join(", ", parts);
                }
                return value?.ToString();
            }
            object native = t.GetField("nativeResolution", Any)?.GetValue(model);
            string nativeText = native == null ? "?" : $"{native.GetType().GetField("width", Any)?.GetValue(native)}x{native.GetType().GetField("height", Any)?.GetValue(native)}";
            return $"{modelId}: name={List("name")} sizingMode={List("sizingMode")} native={nativeText}\n  sizes: {List("imageSizes")}\n  aspectRatios: {List("aspectRatios")}\n  constants: {List("constants")}\n  operations: {List("operations")}\n  maxReferenceImages={List("maxReferenceImages")} limitations: {List("limitations")}";
        }

        // Price quotes: what the generator window shows on its Generate button, asked without
        // generating anything (the package's own AssetGenerators.QuoteAsync). Quotes are asked one
        // after another; read QuoteReport once they have come back.
        private static readonly System.Collections.Generic.List<string> quoteLabels = new System.Collections.Generic.List<string>();
        private static readonly System.Collections.Generic.List<object[]> quoteArgs = new System.Collections.Generic.List<object[]>();
        private static readonly System.Collections.Generic.List<string> quoteResults = new System.Collections.Generic.List<string>();
        private static System.Threading.Tasks.Task quoteRunning;

        // referenceImageInstanceId: -1 for none.
        public static void QueueImageQuote(string modelId, string prompt, int width, int height, long referenceImageInstanceId = -1)
        {
            quoteLabels.Add($"{modelId} {width}x{height}{(referenceImageInstanceId != -1 ? " +reference" : "")}");
            quoteArgs.Add(new object[] { modelId, prompt, width, height, referenceImageInstanceId, "GenerateImage", null });
            EditorApplication.update -= PumpQuotes;
            EditorApplication.update += PumpQuotes;
        }

        // Any other command (GenerateMesh, RigMesh, RemoveImageBackground, ...): targetAssetPath is
        // the asset the command works on (mesh prefab, image), referenceImageInstanceId the image
        // a mesh is made from.
        public static void QueueQuote(string command, string modelId, string prompt, long referenceImageInstanceId = -1, string targetAssetPath = null)
        {
            quoteLabels.Add($"{command} {modelId}{(referenceImageInstanceId != -1 ? " +reference" : "")}{(targetAssetPath != null ? " " + targetAssetPath : "")}");
            quoteArgs.Add(new object[] { modelId, prompt, 0, 0, referenceImageInstanceId, command, targetAssetPath });
            EditorApplication.update -= PumpQuotes;
            EditorApplication.update += PumpQuotes;
        }

        public static string QuoteReport()
            => $"done {quoteResults.Count}, waiting {quoteArgs.Count}{(quoteRunning != null ? " (one running)" : "")}\n" + string.Join("\n", quoteResults);

        private static void PumpQuotes()
        {
            if (quoteRunning != null)
            {
                if (!quoteRunning.IsCompleted)
                    return;
                string label = quoteLabels[0];
                quoteLabels.RemoveAt(0);
                string text;
                if (quoteRunning.IsFaulted)
                    text = "failed: " + quoteRunning.Exception?.GetBaseException().Message;
                else
                    text = (quoteRunning.GetType().GetProperty("Result")?.GetValue(quoteRunning)?.ToString() ?? "no quote") + " points";
                quoteResults.Add($"{label}: {text}");
                quoteRunning = null;
            }
            if (quoteArgs.Count == 0)
            {
                EditorApplication.update -= PumpQuotes;
                return;
            }
            object[] args = quoteArgs[0];
            quoteArgs.RemoveAt(0);
            try
            {
                quoteRunning = StartQuote((string)args[0], (string)args[1], (int)args[2], (int)args[3], (long)args[4], (string)args[5], (string)args[6]);
            }
            catch (Exception e)
            {
                quoteRunning = System.Threading.Tasks.Task.FromException(e);
            }
        }

        private static System.Threading.Tasks.Task StartQuote(string modelId, string prompt, int width, int height, long reference, string command, string targetAssetPath)
        {
            Type generators = null, commands = null;
            foreach (var asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                generators ??= asm.GetType("Unity.AI.Generators.Tools.AssetGenerators");
                commands ??= asm.GetType("Unity.AI.Generators.Tools.GenerationCommands");
            }
            if (generators == null || commands == null)
                throw new InvalidOperationException("Quote API not found.");
            Type parametersType = generators.GetNestedType("QuoteParameters", Any);
            object parameters = Activator.CreateInstance(parametersType);
            parametersType.GetField("Command", Any).SetValue(parameters, Enum.Parse(commands, command));
            parametersType.GetField("TargetAssetPath", Any).SetValue(parameters, targetAssetPath);
            parametersType.GetField("Prompt", Any).SetValue(parameters, prompt);
            parametersType.GetField("ModelId", Any).SetValue(parameters, modelId);
            parametersType.GetField("ReferenceImageInstanceId", Any).SetValue(parameters, reference);
            parametersType.GetField("Width", Any).SetValue(parameters, width);
            parametersType.GetField("Height", Any).SetValue(parameters, height);
            MethodInfo quote = generators.GetMethod("QuoteAsync", Any);
            return (System.Threading.Tasks.Task)quote.Invoke(null, new[] { parameters, (object)System.Threading.CancellationToken.None });
        }
    }
}
