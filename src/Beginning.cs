using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using HarmonyLib;
using HutongGames.PlayMaker;
using HutongGames.PlayMaker.Actions;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PikselytMod
{
    /// <summary>
    /// Pomija wyreżyserowany wolny chód w lokacjach startowych. Scena kończy się od razu swoim własnym zakończeniem:
    /// gra przełącza muzykę, oddaje sterowanie i ekwipunek i sama zapamiętuje, że scena już była.
    /// </summary>
    public class SkipWeakness : MonoBehaviour
    {
        public static bool On;
        private const string Slow = "Weak Walk Start", End = "Get Up";
        private PlayMakerFSM scene;
        private bool skipping;

        public static void Install()
        {
            var go = new GameObject(ModInfo.Id + ".SkipWeakness") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            var skip = go.AddComponent<SkipWeakness>();
            SceneManager.sceneLoaded += (s, mode) => skip.Look(s);
        }

        private void Look(Scene loaded)
        {
            if (!loaded.name.StartsWith("Tut_", StringComparison.OrdinalIgnoreCase)) return;
            scene = loaded.GetRootGameObjects().SelectMany(o => o.GetComponentsInChildren<PlayMakerFSM>(true))
                .FirstOrDefault(f => f.gameObject.name == "Weakness Scene" && f.FsmName == "Control");
            skipping = false;
        }

        private void Update()
        {
            if (!scene || skipping == On || !scene.Fsm.Initialized) return;
            try { Redirect(On); }
            catch (Exception e) { scene = null; Log.Error("nie da się pominąć sceny osłabienia, zostaje bez zmian: " + e); }
        }

        /// <summary>
        /// Zmienia tylko drogę między stanami. Początek (przejęcie sterowania po lądowaniu) i koniec (oddanie go) wykonuje gra,
        /// bo wyrwanie automatu w środku przejmowania zostawia Hornet w bezruchu.
        /// </summary>
        private void Redirect(bool skip)
        {
            string from = skip ? Slow : End, to = skip ? End : Slow;
            FsmState target = scene.FsmStates.First(s => s.Name == to), getUp = scene.FsmStates.First(s => s.Name == End);
            var roads = scene.FsmStates.Where(s => s.Name == "Weakness Start" || s.Name == "Walk In Extra").SelectMany(s => s.Transitions).Where(t => t.ToState == from).ToArray();
            if (roads.Length != 2) throw new InvalidOperationException("scena wygląda inaczej niż w znanej wersji gry");
            foreach (FsmTransition t in roads) { t.ToState = to; t.ToFsmState = target; }
            // z podnoszenia się zostaje tylko przełączenie muzyki, bez animacji i odgłosów
            foreach (FsmStateAction a in getUp.Actions) if (a is Tk2dPlayAnimationWithEvents || a.GetType().Name.StartsWith("Play")) a.Enabled = !skip;
            skipping = skip;
            Log.Info(skip ? "scena osłabienia będzie pominięta" : "scena osłabienia przywrócona");
        }
    }

    /// <summary>
    /// Sprint przed zdobyciem zdolności. Widzi go tylko Hornet: zapis, kapliczka i procent ukończenia dalej znają prawdę,
    /// więc zdolność zdobywa się normalnie, a po wyłączeniu opcji nic nie zostaje.
    /// </summary>
    public static class EarlySprint
    {
        public static bool On;

        public static void Install(Harmony harmony)
        {
            harmony.PatchAll(typeof(HeroCode));
            harmony.PatchAll(typeof(HeroBool));
            harmony.PatchAll(typeof(HeroVariable));
        }

        public static bool Has(PlayerData data) => data.hasDash || On;

        private static bool Asks(FsmStateAction action, FsmString name) =>
            On && name?.Value == nameof(PlayerData.hasDash) && action.Fsm?.GameObject && action.Fsm.GameObject.GetComponentInParent<HeroController>(true);

        [HarmonyPatch]
        private static class HeroCode
        {
            private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(HeroController), nameof(HeroController.CanDash));
                yield return AccessTools.Method(typeof(HeroController), nameof(HeroController.GetCanAirDashCancel));
            }

            private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> code)
            {
                var field = AccessTools.Field(typeof(PlayerData), nameof(PlayerData.hasDash));
                var list = code.ToList();
                int changed = 0;
                foreach (CodeInstruction c in list)
                    if (c.LoadsField(field)) { c.opcode = OpCodes.Call; c.operand = AccessTools.Method(typeof(EarlySprint), nameof(Has)); changed++; }
                if (changed != 1) throw new InvalidOperationException("sprawdzanie zdolności wygląda inaczej niż w znanej wersji gry");
                return list;
            }
        }

        [HarmonyPatch(typeof(GetPlayerDataBool), nameof(GetPlayerDataBool.OnEnter))]
        private static class HeroBool
        {
            private static void Postfix(GetPlayerDataBool __instance) { if (Asks(__instance, __instance.boolName)) __instance.storeValue.Value = true; }
        }

        [HarmonyPatch(typeof(GetPlayerDataVariable), nameof(GetPlayerDataVariable.OnEnter))]
        private static class HeroVariable
        {
            private static void Postfix(GetPlayerDataVariable __instance) { if (Asks(__instance, __instance.VariableName)) __instance.StoreValue.SetValue(true); }
        }
    }
}
