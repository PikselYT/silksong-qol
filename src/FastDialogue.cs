using System.Linq;
using HarmonyLib;
using InControl;
using UnityEngine;

namespace PikselytMod
{
    /// <summary>
    /// Przytrzymanie przycisku, którym gra przewija dialog, pokazuje od razu całe strony i samo przechodzi dalej.
    /// Liczy się tylko przycisk wciśnięty w trakcie rozmowy, a okna z wyborem reagują na nowe wciśnięcie, więc niczego nie zatwierdzi.
    /// </summary>
    public static class FastDialogue
    {
        private const float HoldTime = 0.35f, PageTime = 0.12f, Instant = 100000f;
        public static bool On;
        private static OneAxisInputControl held;
        private static float since, shown;

        public static void Install(Harmony harmony) => harmony.PatchAll(typeof(Skip));

        [HarmonyPatch(typeof(DialogueBox), "Update")]
        private static class Skip
        {
            private static void Postfix(bool ___isDialogueRunning, bool ___isPrintingText, ref bool ___waitingToAdvance, ref float ___currentRevealSpeed, float ___regularRevealSpeed)
            {
                if (!___isDialogueRunning) { held = null; return; }
                HeroActions a = InputHandler.Instance.inputActions;
                if (held == null || !held.IsPressed)
                {
                    if (___currentRevealSpeed == Instant) ___currentRevealSpeed = ___regularRevealSpeed;
                    held = On && InputHandler.Instance.WasSkipButtonPressed
                        ? new OneAxisInputControl[] { a.MenuSubmit, a.Jump, a.Attack, a.Cast, a.QuickCast, a.SuperDash, a.Dash, a.QuickMap, a.MenuExtra, a.MenuCancel }.FirstOrDefault(b => b != null && b.WasPressed) : null;
                    since = Time.unscaledTime;
                    return;
                }
                if (!On || Time.unscaledTime - since < HoldTime) return;
                ___currentRevealSpeed = Instant;
                if (___isPrintingText || !___waitingToAdvance) { shown = Time.unscaledTime; return; }
                if (Time.unscaledTime - shown >= PageTime) ___waitingToAdvance = false;
            }
        }
    }
}
