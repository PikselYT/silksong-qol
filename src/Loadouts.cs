using System;
using System.Collections.Generic;
using System.Linq;
using BepInEx.Configuration;
using HarmonyLib;
using InControl;
using TMProOld;
using UnityEngine;
using UnityEngine.InputSystem;
using T = PikselytMod.Texts.T;

namespace PikselytMod
{
    /// <summary>
    /// Trzy zestawy narzędzi na każdy zapis gry: herb, narzędzia w herbie i w miejscach obok niego.
    /// Zakłada je i zapisuje się w ekranie herbu, na ławce, czyli tam, gdzie gra i tak pozwala zmieniać wyposażenie.
    /// Zestawy leżą w pliku ustawień moda, więc znikają razem z nim. Do zapisu gry trafia tylko zwykła zmiana wyposażenia, zrobiona metodami gry.
    /// </summary>
    public class Loadouts : MonoBehaviour
    {
        public const int Count = 3;
        private const float HoldTime = 0.6f, MessageTime = 2.5f;

        public class Set
        {
            public string Crest = "";
            public List<string> Tools = new List<string>();
            public Dictionary<string, string> Extra = new Dictionary<string, string>();
        }

        public static bool On = true;
        private static readonly Dictionary<string, Set> sets = new Dictionary<string, Set>();
        private static ConfigEntry<string> file;
        private static InventoryItemToolManager manager;
        private static InventoryPane pane;
        private static InventoryToolCrestList crests;
        private static InventoryFloatingToolSlots extras;

        private readonly float[] held = new float[Count];
        private float heldPad, messageUntil;
        private int pointer;
        private string message = "";
        private TextMeshPro label;

        public static void Install(Harmony harmony, ConfigEntry<string> saved)
        {
            file = saved;
            Load();
            harmony.PatchAll(typeof(ScreenReady));
            harmony.PatchAll(typeof(SaveCleared));
            var go = new GameObject(ModInfo.Id + ".Loadouts") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<Loadouts>();
        }

        [HarmonyPatch(typeof(InventoryItemToolManager), "Awake")]
        private static class ScreenReady
        {
            private static void Postfix(InventoryItemToolManager __instance, InventoryPane ___pane, InventoryToolCrestList ___crestList, InventoryFloatingToolSlots ___extraSlots)
            {
                manager = __instance; pane = ___pane; crests = ___crestList; extras = ___extraSlots;
            }
        }

        /// <summary>Nowa gra w tym samym slocie zaczyna bez zestawów po poprzedniej.</summary>
        [HarmonyPatch(typeof(GameManager), nameof(GameManager.ClearSaveFile))]
        private static class SaveCleared
        {
            private static void Prefix(int saveSlot)
            {
                bool any = false;
                for (int n = 1; n <= Count; n++) any |= sets.Remove(saveSlot + "/" + n);
                if (any) Store();
            }
        }

        private void Update()
        {
            try { Tick(); }
            catch (Exception e)
            {
                Log.Error("zestawy narzędzi wyłączone do restartu gry: " + e);
                if (label) label.gameObject.SetActive(false);
                enabled = false;
            }
        }

        private void Tick()
        {
            bool ready = On && manager && pane && pane.IsPaneActive && manager.CanChangeEquips() && manager.EquipState == InventoryItemToolManager.EquipStates.None && !manager.IsActionsBlocked;
            if (!ready)
            {
                Array.Clear(held, 0, Count);
                heldPad = 0;
                if (label && label.gameObject.activeSelf) label.gameObject.SetActive(false);
                return;
            }
            Keyboard keyboard = Keyboard.current;
            for (int i = 0; i < Count && keyboard != null; i++)
            {
                float before = held[i];
                bool down = keyboard[UnityEngine.InputSystem.Key.Digit1 + i].isPressed;
                held[i] = down ? before + Time.unscaledDeltaTime : 0;
                if (before < HoldTime && held[i] >= HoldTime) Save(i + 1);
                else if (!down && before > 0 && before < HoldTime) Wear(i + 1);
            }
            var pad = InputManager.ActiveDevice;
            if (pad.LeftStickButton.WasPressed) Wear(pointer % Count + 1);
            float padBefore = heldPad;
            heldPad = pad.RightStickButton.IsPressed ? heldPad + Time.unscaledDeltaTime : 0;
            if (padBefore < HoldTime && heldPad >= HoldTime) Save(Mathf.Max(pointer, 1));
            Show();
        }

        private static string Id(int n) => GameManager.instance.profileID + "/" + n;

        public void Save(int n)
        {
            pointer = n;
            if (Refused()) return;
            sets[Id(n)] = Worn();
            Store();
            Say(T.Saved, n);
        }

        public void Wear(int n)
        {
            pointer = n;
            if (Refused()) return;
            if (!sets.TryGetValue(Id(n), out Set set)) { Say(T.Empty, n); return; }
            ToolCrest crest = Newest(ToolItemManager.GetCrestByName(set.Crest));
            if (!crest || !crest.IsUnlocked) { Say(T.Empty, n); return; }
            bool all = PutOn(set, crest);
            AccessTools.Method(typeof(InventoryToolCrestList), "Setup").Invoke(crests, null);
            if (extras) AccessTools.Method(typeof(InventoryFloatingToolSlots), "Evaluate").Invoke(extras, null);
            ToolItemManager.ReportAllBoundAttackToolsUpdated();
            manager.OnAppliedCrest();
            manager.RefreshTools(true, true);
            Say(all ? T.Worn : T.WornPart, n);
        }

        /// <summary>Przeklęty herb blokuje zmiany także w grze, więc pokazujemy jej własny komunikat.</summary>
        private static bool Refused()
        {
            if (!manager.IsHeroCursed && !(crests.CurrentCrest && crests.CurrentCrest.IsHidden)) return false;
            manager.ShowCursedMsg(true, ToolItemType.Red);
            return true;
        }

        private static Set Worn()
        {
            PlayerData pd = PlayerData.instance;
            var set = new Set { Crest = pd.CurrentCrestID };
            var slots = pd.ToolEquips.GetData(set.Crest).Slots;
            if (slots != null) set.Tools = slots.Select(s => s.EquippedTool ?? "").ToList();
            foreach (string id in pd.ExtraToolEquips.GetValidNames()) set.Extra[id] = pd.ExtraToolEquips.GetData(id).EquippedTool ?? "";
            return set;
        }

        /// <summary>Zwraca fałsz, gdy części narzędzi nie dało się założyć.</summary>
        private static bool PutOn(Set set, ToolCrest crest)
        {
            PlayerData pd = PlayerData.instance;
            bool all = true;
            var used = new HashSet<string>();
            string Fit(string wanted, ToolItemType? type)
            {
                if (string.IsNullOrEmpty(wanted)) return "";
                ToolItem tool = Owned(wanted);
                if (tool && (type == null || tool.Type == type) && used.Add(tool.name)) return tool.name;
                all = false;
                return "";
            }

            var extraIds = pd.ExtraToolEquips.GetValidNames().ToList();
            foreach (string id in extraIds) ToolItemManager.SetExtraEquippedTool(id, "");
            ToolItemManager.SetEquippedCrest(crest.name);
            var saved = pd.ToolEquips.GetData(crest.name).Slots;
            var tools = new List<string>();
            for (int i = 0; i < crest.Slots.Length; i++)
            {
                string wanted = i < set.Tools.Count ? set.Tools[i] : "";
                bool locked = crest.Slots[i].IsLocked && !(saved != null && i < saved.Count && saved[i].IsUnlocked);
                if (locked) { all &= string.IsNullOrEmpty(wanted); wanted = ""; }
                tools.Add(Fit(wanted, crest.Slots[i].Type));
            }
            ToolItemManager.SetEquippedTools(crest.name, tools);
            foreach (var e in set.Extra)
            {
                if (extraIds.Contains(e.Key)) ToolItemManager.SetExtraEquippedTool(e.Key, Fit(e.Value, null));
                else all &= e.Value == "";
            }
            return all;
        }

        /// <summary>Herb ulepszony po zapisaniu zestawu zastępuje swoją starszą wersję.</summary>
        private static ToolCrest Newest(ToolCrest crest)
        {
            while (crest && crest.IsUpgradedVersionUnlocked) crest = Traverse.Create(crest).Field("upgradedVersion").GetValue<ToolCrest>();
            return crest;
        }

        /// <summary>Tak samo narzędzie: gra zabiera starszą wersję, gdy daje nową.</summary>
        private static ToolItem Owned(string name)
        {
            ToolItem tool = ToolItemManager.GetToolByName(name);
            if (!tool || tool.IsUnlocked) return tool;
            return ToolItemManager.GetUnlockedTools().FirstOrDefault(t => Traverse.Create(t).Field("getReplaces").GetValue<ToolItem>() == tool);
        }

        private static bool IsWorn(Set set, Set now) => set.Crest == now.Crest && set.Tools.SequenceEqual(now.Tools)
            && set.Extra.Where(e => e.Value != "").OrderBy(e => e.Key).SequenceEqual(now.Extra.Where(e => e.Value != "").OrderBy(e => e.Key));

        private void Say(T text, int n)
        {
            message = Texts.Of(text).Replace("{0}", n.ToString());
            messageUntil = Time.unscaledTime + MessageTime;
        }

        private void Show()
        {
            if (!label) Build();
            if (!label.gameObject.activeSelf)
            {
                var source = Source();
                label.gameObject.SetActive(true); // czcionkę da się ustawić dopiero w obudzonym napisie
                label.font = source.font;
                label.fontSharedMaterial = source.fontSharedMaterial;
            }
            Set now = Worn();
            bool pad = InputHandler.Instance.lastActiveController == BindingSourceType.DeviceBindingSource;
            var numbers = Enumerable.Range(1, Count).Select(n =>
            {
                bool has = sets.TryGetValue(Id(n), out Set set);
                string number = pad && n == Mathf.Max(pointer, 1) ? "<u>" + n + "</u>" : n.ToString();
                return "<color=" + (!has ? "#6A6A6A" : IsWorn(set, now) ? "#FFD27A" : "#FFFFFF") + ">" + number + "</color>";
            });
            string line = Time.unscaledTime < messageUntil ? message : Texts.Of(pad ? T.HintPad : T.HintKeys);
            string text = Texts.Of(T.Sets) + "   " + string.Join("   ", numbers.ToArray()) + "\n<size=75%><color=#B4B4B4>" + line + "</color></size>";
            if (label.text != text) label.text = text;
        }

        private static TextMeshPro Source() => Traverse.Create(manager).Field("descriptionText").GetValue<TextMeshPro>();

        private void Build()
        {
            TextMeshPro source = Source();
            var go = new GameObject("PikselytLoadouts") { layer = source.gameObject.layer };
            go.transform.SetParent(manager.transform, false);
            go.transform.position = crests.transform.position + new Vector3(0, 4.95f, 0);
            label = go.AddComponent<TextMeshPro>();
            label.textContainer.width = 9;
            label.textContainer.height = 1.6f;
            label.fontSize = source.fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.richText = true;
            label.enableWordWrapping = false;
            var from = source.GetComponent<Renderer>();
            var to = label.GetComponent<Renderer>();
            to.sortingLayerID = from.sortingLayerID;
            to.sortingOrder = from.sortingOrder;
            go.SetActive(false);
        }

        /// <summary>Jeden wiersz to jeden zestaw: slot/numer, herb, narzędzia rozdzielone |, miejsca obok herbu jako id=narzędzie.</summary>
        private static void Load()
        {
            foreach (string line in file.Value.Split('\n'))
            {
                string[] c = line.Split('\t');
                if (c.Length != 4) continue;
                var set = new Set { Crest = c[1], Tools = c[2].Split('|').ToList() };
                foreach (string[] pair in c[3].Split('|').Select(p => p.Split('=')).Where(p => p.Length == 2)) set.Extra[pair[0]] = pair[1];
                sets[c[0]] = set;
            }
        }

        private static void Store() => file.Value = string.Join("\n", sets.OrderBy(s => s.Key, StringComparer.Ordinal).Select(s =>
            string.Join("\t", new[] { s.Key, s.Value.Crest, string.Join("|", s.Value.Tools.ToArray()), string.Join("|", s.Value.Extra.Select(e => e.Key + "=" + e.Value).ToArray()) })).ToArray());
    }
}
