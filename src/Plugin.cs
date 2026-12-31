using System;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine.InputSystem;
using T = PikselytMod.Texts.T;

namespace PikselytMod
{
    [BepInPlugin(ModInfo.Id, ModInfo.Nazwa, ModInfo.Wersja)]
    public class Plugin : BaseUnityPlugin
    {
        private readonly Harmony harmony = new Harmony(ModInfo.Id);

        /// <summary>Części moda startują osobno. Gdy aktualizacja gry zepsuje jedną, pozostałe działają dalej, a w logu jest powód.</summary>
        private void Awake()
        {
            Start("włącznik", () => Switch.Install(Config));
            Start("powrót na ławkę", StartBench);
            Start("szybkie dialogi", StartDialogue);
            Start("znaki na mapie", StartMarks);
            Start("zestawy narzędzi", StartLoadouts);
            Start("pomijanie osłabienia", StartWeakness);
            Start("sprint od początku", StartSprint);
            PatchCheck.Watch(harmony);
            Log.Info("załadowany, wersja " + ModInfo.Wersja);
        }

        private static bool Start(string part, Action start)
        {
            try { start(); return true; }
            catch (Exception e)
            {
                Log.Error("część „" + part + "” nie działa z tą wersją gry, reszta moda działa dalej: " + e);
                return false;
            }
        }

        private void StartDialogue()
        {
            var on = Config.Bind("Rozgrywka", "SzybkieDialogi", false, new ConfigDescription(Texts.Polish(T.DialogueInfo), null, Texts.Tags(T.Dialogue, T.DialogueInfo, "", T.Off, T.On)));
            FastDialogue.Install(harmony);
            Switch.Follow(on, () => FastDialogue.On = Switch.On && on.Value);
        }

        private void StartMarks()
        {
            var on = Config.Bind("Rozgrywka", "ZnakiNaMapie", false, new ConfigDescription(Texts.Polish(T.MarksInfo), null, Texts.Tags(T.Marks, T.MarksInfo, "", T.Off, T.On)));
            MapMarks.Install(harmony);
            Switch.Follow(on, () => MapMarks.On = Switch.On && on.Value);
            var left = Config.Bind("Rozgrywka", "RzeczyNaMapie", false, new ConfigDescription(Texts.Polish(T.LeftInfo), null, Texts.Tags(T.Left, T.LeftInfo, "", T.Off, T.On)));
            Switch.Follow(left, () => MapMarks.ItemsOn = Switch.On && left.Value);
        }

        private void StartLoadouts()
        {
            var on = Config.Bind("Rozgrywka", "Zestawy", true, new ConfigDescription(Texts.Polish(T.LoadoutsInfo), null, Texts.Tags(T.Loadouts, T.LoadoutsInfo, "", T.Off, T.On)));
            Loadouts.Install(harmony, Config.Bind("Rozgrywka", "ZestawyDane", "", "Zapisane zestawy narzędzi. Mod zapisuje je sam."));
            Switch.Follow(on, () => Loadouts.On = Switch.On && on.Value);
        }

        private void StartWeakness()
        {
            var on = Config.Bind("Poczatek", "BezOslabienia", false, new ConfigDescription(Texts.Polish(T.WeakInfo), null, Texts.Tags(T.Weak, T.WeakInfo, "", T.Off, T.On)));
            SkipWeakness.Install();
            Switch.Follow(on, () => SkipWeakness.On = Switch.On && on.Value);
        }

        private void StartSprint()
        {
            var on = Config.Bind("Poczatek", "Sprint", false, new ConfigDescription(Texts.Polish(T.SprintInfo), null, Texts.Tags(T.Sprint, T.SprintInfo, "", T.Off, T.On)));
            EarlySprint.Install(harmony);
            Switch.Follow(on, () => EarlySprint.On = Switch.On && on.Value);
        }

        private void StartBench()
        {
            var menu = Config.Bind("Lawka", "WMenuPauzy", true, new ConfigDescription(Texts.Polish(T.BenchInfo), null, Texts.Tags(T.Bench, T.BenchInfo, "", T.Off, T.On)));
            Key key = Config.Bind("Lawka", "Klawisz", Key.F4, new ConfigDescription("Klawisz powrotu na ławkę.", null, "nazwa=" + Texts.Polish(T.Hotkey))).Value;
            var hotkey = Config.Bind("Lawka", "Skrot", false, new ConfigDescription(Texts.Polish(T.HotkeyInfo), null, Texts.Tags(T.Hotkey, T.HotkeyInfo, key.ToString(), T.Off, T.Hold)));
            BenchReturn.Install(harmony);
            BenchReturn.Hotkey = key;
            Switch.Follow(menu, () => { BenchReturn.InMenu = Switch.On && menu.Value; BenchReturn.ShowButton(); });
            Switch.Follow(hotkey, () => BenchReturn.HotkeyEnabled = Switch.On && hotkey.Value);
        }
    }
}
