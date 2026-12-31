using System;
using System.Collections;
using System.Linq;
using GlobalEnums;
using HarmonyLib;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace PikselytMod
{
    /// <summary>
    /// Powrót do ostatniej ławki z takim skutkiem jak wyjście do menu i wczytanie gry, tylko bez czekania.
    /// Robi po kolei to samo co gra: przesuwa czas w świecie, zapisuje, odnawia tymczasowe rzeczy i odradza w ostatnim punkcie.
    /// </summary>
    public class BenchReturn : MonoBehaviour
    {
        private const float HoldTime = 1f;

        public static bool InMenu = true;
        public static bool HotkeyEnabled;
        public static Key Hotkey = Key.F4;
        public static bool Running { get; private set; }

        private static BenchReturn instance;
        private static PauseMenuButton button;
        private static Text label;
        private float held;

        public static void Install(Harmony harmony)
        {
            var go = new GameObject(ModInfo.Id + ".BenchReturn") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<BenchReturn>();
            harmony.PatchAll(typeof(ButtonPressed));
            harmony.PatchAll(typeof(PauseOpened));
            harmony.PatchAll(typeof(ButtonsLinked));
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            bool down = HotkeyEnabled && keyboard != null && keyboard[Hotkey].isPressed && !keyboard.altKey.isPressed;
            float before = held;
            held = down ? held + Time.unscaledDeltaTime : 0;
            if (before < HoldTime && held >= HoldTime) TryGo();
        }

        /// <summary>Kiedy gra pozwala wyjść do menu, wtedy pozwala też na powrót. Null oznacza zgodę, inaczej powód odmowy.</summary>
        public static string WhyNot()
        {
            GameManager gm = GameManager.SilentInstance;
            HeroController hero = HeroController.SilentInstance;
            if (Running) return "powrót już trwa";
            if (!gm || !hero || gm.playerData == null || !gm.IsGameplayScene()) return "poza rozgrywką";
            if (gm.GameState != GameState.PLAYING && gm.GameState != GameState.PAUSED) return "stan gry " + gm.GameState;
            if (gm.IsInSceneTransition || !gm.HasFinishedEnteringScene) return "trwa przejście między lokacjami";
            if (gm.playerData.disablePause || gm.playerData.disableSaveQuit) return "gra nie pozwala teraz wyjść";
            if (InteractManager.BlockingInteractable && !gm.playerData.atBench) return "trwa rozmowa albo scenka";
            if (hero.cState.dead || hero.cState.hazardDeath || hero.cState.hazardRespawning) return "śmierć postaci";
            if (GenericMessageCanvas.IsActive) return "otwarty komunikat";
            if (gm.playerData.permadeathMode == PermadeathModes.Dead) return "koniec gry w trybie stalowej duszy";
            if (gm.playerData.IsAct3IntroQueued || BossSequenceController.IsInSequence) return "to miejsce wymaga zwykłego wyjścia z gry";
            return null;
        }

        public static bool TryGo()
        {
            string reason = WhyNot();
            if (reason != null) { Log.Info("powrót do ławki odrzucony: " + reason); return false; }
            Running = true;
            instance.StartCoroutine(instance.Go(GameManager.instance, HeroController.instance));
            return true;
        }

        private IEnumerator Go(GameManager gm, HeroController hero)
        {
            bool started = false;
            try
            {
                gm.inputHandler.StopUIInput();
                gm.TimePasses();
                bool? saved = null;
                gm.SaveGame(ok => saved = ok);
                while (!saved.HasValue) yield return null;
                if (!saved.Value) { Log.Error("gra nie zapisała postępu, powrót przerwany"); gm.inputHandler.StartUIInput(); yield break; }

                hero.playerData.isInvincible = true; // zdejmuje to odrodzenie na ławce
                if (gm.GameState == GameState.PAUSED) yield return gm.PauseGameToggleByMenu();
                hero.playerData.disablePause = true;
                hero.IgnoreInput();
                hero.RelinquishControl();
                gm.cameraCtrl.FreezeInPlace(true);
                gm.cameraCtrl.FadeOut(CameraFadeType.LEVEL_TRANSITION);
                yield return new WaitForSeconds(0.5f);

                // To, co przy zwykłym wyjściu znika razem z rozgrywką.
                gm.AwardQueuedAchievements();
                gm.ResetSemiPersistentItems();
                StaticVariableList.Clear();
                GlobalSettings.Reelbugs.ResetProbabilities();
                hero.playerData.silk = 0;
                hero.playerData.silkParts = 0;
                EventRegister.SendEvent("MAGGOT RESET");
                hero.ClearEffects();
                gm.TimePassesLoadedIn();
                started = true;
                gm.ReadyForRespawn(true);
                float limit = Time.realtimeSinceStartup + 60;
                yield return null;
                while ((gm.IsInSceneTransition || !gm.HasFinishedEnteringScene) && Time.realtimeSinceStartup < limit) yield return null;
                SilkSpool spool = GameCameras.instance ? GameCameras.instance.silkSpool : null;
                if (spool) spool.RefreshSilk();
            }
            finally
            {
                if (!started && hero) hero.playerData.isInvincible = false;
                Running = false;
            }
        }

        [HarmonyPatch(typeof(PauseMenuButton), nameof(PauseMenuButton.OnSubmit))]
        private static class ButtonPressed
        {
            /// <summary>Nasz przycisk jest kopią przycisku gry i ma jego typ, więc bez tego otworzyłby pytanie o wyjście.</summary>
            private static bool Prefix(PauseMenuButton __instance)
            {
                if (__instance != button) return true;
                if (__instance.interactable && TryGo()) { __instance.ForceDeselect(); AccessTools.Method(typeof(MenuSelectable), "PlaySubmitSound")?.Invoke(__instance, null); }
                return false;
            }
        }

        [HarmonyPatch(typeof(GameManager), "SetPausedState")]
        private static class PauseOpened
        {
            private static void Postfix(bool value)
            {
                if (!value) return;
                try { ShowButton(); }
                catch (Exception e) { Log.Error("nie da się dodać powrotu do menu pauzy: " + e); }
            }
        }

        /// <summary>Gra łączy przyciski dopiero po otwarciu pierwszej pauzy i nasz pomija, więc pad go przeskakiwał. Łączymy je jeszcze raz po niej.</summary>
        [HarmonyPatch(typeof(MenuButtonList), nameof(MenuButtonList.SetupActive))]
        private static class ButtonsLinked
        {
            private static void Postfix(MenuButtonList __instance)
            {
                MenuScreen pause = UIManager.instance ? UIManager.instance.pauseMenuScreen : null;
                if (!button || !pause || !(__instance.transform.IsChildOf(pause.transform) || pause.transform.IsChildOf(__instance.transform))) return;
                try { Link(pause); }
                catch (Exception e) { Log.Error("pad może pomijać powrót na ławkę: " + e); }
            }
        }

        public static void ShowButton()
        {
            UIManager ui = UIManager.instance;
            if (!ui || !ui.pauseMenuScreen) return;
            if (!button) Build(ui.pauseMenuScreen);
            if (!button) return;
            label.text = Texts.Of(Texts.T.Bench);
            Row(button.transform, ui.pauseMenuScreen.transform).gameObject.SetActive(InMenu);
            Link(ui.pauseMenuScreen);
        }

        private static void Build(MenuScreen screen)
        {
            var all = screen.GetComponentsInChildren<PauseMenuButton>(true);
            PauseMenuButton quit = all.First(b => b.pauseButtonType == PauseMenuButton.PauseButtonType.Quit);
            Transform row = Row(quit.transform, screen.transform);
            var workshop = new GameObject("warsztat");
            workshop.SetActive(false);
            GameObject copy = Instantiate(row.gameObject, workshop.transform, false);
            copy.name = "BenchReturn";
            foreach (var l in copy.GetComponentsInChildren<AutoLocalizeTextUI>(true)) DestroyImmediate(l);
            button = copy.GetComponentInChildren<PauseMenuButton>(true);
            button.interactable = true;
            label = button.GetComponentInChildren<Text>(true);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            copy.transform.SetParent(row.parent, false);
            // Druga pozycja, zaraz pod „Kontynuuj”.
            PauseMenuButton resume = all.First(b => b.pauseButtonType == PauseMenuButton.PauseButtonType.Continue);
            copy.transform.SetSiblingIndex(Row(resume.transform, screen.transform).GetSiblingIndex() + 1);
            Destroy(workshop);
        }

        /// <summary>Wiersz to obiekt, który leży w tym samym rodzicu co wiersze pozostałych przycisków.</summary>
        private static Transform Row(Transform t, Transform screen)
        {
            var others = screen.GetComponentsInChildren<PauseMenuButton>(true).Where(b => b.transform != t).ToArray();
            while (t.parent && t.parent != screen && !others.Any(o => o.transform.IsChildOf(t.parent))) t = t.parent;
            return t;
        }

        /// <summary>Strzałki i pad chodzą po widocznych przyciskach w kolejności z ekranu.</summary>
        private static void Link(MenuScreen screen)
        {
            var shown = screen.GetComponentsInChildren<PauseMenuButton>(true).Where(b => Row(b.transform, screen.transform).gameObject.activeSelf)
                .OrderBy(b => Row(b.transform, screen.transform).GetSiblingIndex()).ToArray();
            for (int i = 0; i < shown.Length; i++)
            {
                Navigation n = shown[i].navigation;
                n.mode = Navigation.Mode.Explicit;
                n.selectOnUp = shown[(i + shown.Length - 1) % shown.Length];
                n.selectOnDown = shown[(i + 1) % shown.Length];
                shown[i].navigation = n;
            }
        }
    }
}
