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
    }
}
