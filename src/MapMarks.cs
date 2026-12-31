using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PikselytMod
{
    /// <summary>
    /// Dwie osobne opcje: nitki na kształcie skończonych lokacji oraz znaczki w miejscach, w których leży jeszcze coś do zebrania.
    /// Skończona to taka, w której zebrane jest wszystko, a za każdym wyjściem gracz już był.
    /// Lista rzeczy (MapItems.txt) powstała z plików gry, a stan każdej czytamy z tego, co gra sama zapamiętała.
    /// Gdy nie da się go pewnie ustalić, nie ma ani znaczka, ani nitek.
    /// </summary>
    public static class MapMarks
    {
        public enum State { None, Left, Cleared }
        private const string MarkName = "PikselytMark";
        public static bool On, ItemsOn;

        private class Item { public string Owned, SavedScene, SavedId; public bool AlwaysThere; public Vector2? Spot; }
        private static Dictionary<string, List<Item>> items;
        private static Dictionary<string, string[]> exits;
        private static HashSet<string> visited;
        private static Sprite diamond;

        public static void Install(Harmony harmony)
        {
            items = Load();
            exits = Lines("MapExits.txt").Where(c => c.Length == 2).ToDictionary(c => c[0], c => c[1].Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries), StringComparer.OrdinalIgnoreCase);
            harmony.PatchAll(typeof(MapReady));
        }

        public static IEnumerable<string> Scenes => items.Keys;

        private static Dictionary<string, List<Item>> Load()
        {
            var all = new Dictionary<string, List<Item>>(StringComparer.OrdinalIgnoreCase);
            foreach (string[] c in Lines("MapItems.txt").Where(c => c.Length == 6))
            {
                int slash = c[2].IndexOf('/');
                if (!all.TryGetValue(c[0], out var list)) all[c[0]] = list = new List<Item>();
                list.Add(new Item { Owned = c[1], SavedScene = slash > 0 ? c[2].Substring(0, slash) : "", SavedId = slash < 0 ? "" : c[2].Substring(slash + 1), AlwaysThere = c[3] == "1", Spot = c[4] == "" ? (Vector2?)null : new Vector2(float.Parse(c[4], CultureInfo.InvariantCulture), float.Parse(c[5], CultureInfo.InvariantCulture)) });
            }
            return all;
        }

        private static IEnumerable<string[]> Lines(string resource)
        {
            using (var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream(resource)))
                for (string line; (line = reader.ReadLine()) != null;) yield return line.Split('\t');
        }

        /// <summary>Większe lokacje mają na mapie kilka kawałków, np. Ant_05c i Ant_05c_top_right. Kawałek należy do lokacji, od której zaczyna się jego nazwa.</summary>
        public static string SceneOf(string piece)
        {
            for (string name = piece; ; name = name.Substring(0, name.LastIndexOf('_')))
            {
                if (exits.ContainsKey(name)) return name;
                if (name.LastIndexOf('_') <= 0) return null;
            }
        }

        /// <summary>Wyjścia, za którymi gracza jeszcze nie było. Pokój z trybu stalowej duszy w zwykłej grze jest niedostępny.</summary>
        public static IEnumerable<string> Unexplored(string scene) => exits[scene].Where(e => !visited.Contains(e)
            && (e != "bone_steel_servant" || PlayerData.instance.permadeathMode != GlobalEnums.PermadeathModes.Off));

        public static void ReadVisited() => visited = new HashSet<string>(PlayerData.instance.scenesVisited, StringComparer.OrdinalIgnoreCase);

        public static State Of(string scene)
        {
            if (!visited.Contains(scene)) return State.None;
            if (!items.TryGetValue(scene, out var list)) return Unexplored(scene).Any() ? State.None : State.Cleared;
            var now = string.Equals(GameManager.instance.sceneName, scene, StringComparison.OrdinalIgnoreCase) ? InThisScene() : null;
            bool unknown = false;
            foreach (Item item in list)
            {
                bool? collected = Collected(item, scene, now);
                if (collected == false) return State.Left;
                unknown |= collected == null;
            }
            return unknown || Unexplored(scene).Any() ? State.None : State.Cleared;
        }

        /// <summary>Miejsca rzeczy, które na pewno jeszcze leżą w odwiedzonej lokacji, jako ułamek jej szerokości i wysokości.</summary>
        public static List<Vector2> Remaining(string scene)
        {
            if (!visited.Contains(scene) || !items.TryGetValue(scene, out var list)) return new List<Vector2>();
            var now = string.Equals(GameManager.instance.sceneName, scene, StringComparison.OrdinalIgnoreCase) ? InThisScene() : null;
            return list.Where(i => i.Spot.HasValue && Collected(i, scene, now) == false).Select(i => i.Spot.Value).Distinct().ToList();
        }

        private static bool? Collected(Item item, string scene, Dictionary<string, bool> now)
        {
            if (item.Owned.Split(';').Any(Owns)) return true;
            if (item.SavedId != "")
            {
                if (now != null && now.TryGetValue(item.SavedId, out bool live)) return live;
                if (SceneData.instance.PersistentBools.TryGetValue(item.SavedScene == "" ? scene : item.SavedScene, item.SavedId, out var saved)) return saved.Value;
            }
            return item.AlwaysThere ? false : (bool?)null;
        }

        /// <summary>T: narzędzie, R: relikt, B: pole zapisu gry, Q: ukończone zadanie, po którym gra usuwa rzecz z lokacji.</summary>
        private static bool Owns(string what)
        {
            if (what.Length < 3) return false;
            string name = what.Substring(2);
            switch (what[0])
            {
                case 'T': return PlayerData.instance.Tools.GetData(name).IsUnlocked;
                case 'R': return PlayerData.instance.Relics.GetData(name).IsCollected;
                case 'Q': return PlayerData.instance.QuestCompletionData.GetData(name).IsCompleted;
                default: return PlayerData.instance.GetBool(name);
            }
        }

        /// <summary>Gra zapamiętuje stan rzeczy dopiero przy wyjściu z lokacji, więc w tej, w której stoimy, pytamy je same.</summary>
        private static Dictionary<string, bool> InThisScene()
        {
            var refresh = AccessTools.Method(typeof(PersistentItem<bool>), "UpdateValue");
            var values = new Dictionary<string, bool>();
            foreach (var p in UnityEngine.Object.FindObjectsByType<PersistentBoolItem>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                var data = p.ItemData;
                refresh.Invoke(p, null);
                values[data.ID] = p.ItemData.Value;
            }
            return values;
        }

        /// <summary>SetupMap włącza wszystko, co leży na lokacjach, a otwarcie mapy go nie woła, więc odświeżamy w obu miejscach.</summary>
        [HarmonyPatch]
        private static class MapReady
        {
            private static IEnumerable<MethodBase> TargetMethods() => new[] { nameof(GameMap.SetupMap), nameof(GameMap.WorldMap), nameof(GameMap.TryOpenQuickMap) }.Select(n => (MethodBase)AccessTools.Method(typeof(GameMap), n));

            private static void Postfix(GameMap __instance)
            {
                try { Refresh(__instance); }
                catch (Exception e) { On = ItemsOn = false; Log.Error("znaki na mapie wyłączone do restartu gry: " + e); }
            }
        }

        public static void Refresh(GameMap map)
        {
            ReadVisited();
            var pieces = map.GetComponentsInChildren<GameMapScene>(true);
            var states = new Dictionary<string, State>(StringComparer.OrdinalIgnoreCase);
            if (On)
                foreach (var group in pieces.Where(p => SceneOf(p.Name) != null).GroupBy(p => SceneOf(p.Name), StringComparer.OrdinalIgnoreCase)) states[group.Key] = Of(group.Key);
            foreach (GameMapScene piece in pieces)
            {
                var room = piece.GetComponent<SpriteRenderer>();
                State state = State.None;
                if (On && piece.IsMapped && room && room.sprite && SceneOf(piece.Name) is string scene) states.TryGetValue(scene, out state);
                Items(map, piece, room);
                Transform mask = piece.transform.Find(MaskName);
                if (state == State.Cleared)
                {
                    if (!mask)
                    {
                        mask = new GameObject(MaskName) { layer = piece.gameObject.layer }.transform;
                        mask.SetParent(piece.transform, false);
                        mask.gameObject.AddComponent<SpriteMask>().alphaCutoff = 0.1f;
                    }
                    mask.GetComponent<SpriteMask>().sprite = room.sprite;
                    mask.gameObject.SetActive(true);
                }
                else if (mask) mask.gameObject.SetActive(false);
            }
            Threads(map, pieces);
        }

        private const string MaskName = "PikselytMask", ThreadsName = "PikselytThreads";

        /// <summary>Miejsce znaczka liczymy tak, jak gra liczy miejsce kompasu: lokacja od brzegu do brzegu to cały jej obrazek na mapie.</summary>
        private static void Items(GameMap map, GameMapScene piece, SpriteRenderer room)
        {
            foreach (Transform old in piece.transform) if (old.name == MarkName) old.gameObject.SetActive(false);
            if (!ItemsOn || !piece.IsMapped || !room || !piece.BoundsSprite || !exits.ContainsKey(piece.Name)) return;
            Vector3 size = piece.BoundsSprite.bounds.size, s = piece.transform.lossyScale, m = map.transform.lossyScale;
            var free = piece.transform.Cast<Transform>().Where(c => c.name == MarkName).ToList();
            foreach (Vector2 spot in Remaining(piece.Name))
            {
                Transform t = free.FirstOrDefault();
                if (t) free.RemoveAt(0);
                else
                {
                    t = new GameObject(MarkName) { layer = piece.gameObject.layer }.transform;
                    t.SetParent(piece.transform, false);
                    t.gameObject.AddComponent<SpriteRenderer>().sprite = diamond = diamond ? diamond : Diamond();
                }
                var r = t.GetComponent<SpriteRenderer>();
                r.sharedMaterial = room.sharedMaterial;
                r.sortingLayerID = room.sortingLayerID;
                r.sortingOrder = room.sortingOrder + 2;
                t.localPosition = new Vector3((spot.x - 0.5f) * size.x, (spot.y - 0.5f) * size.y, -0.01f);
                t.localScale = new Vector3(m.x / s.x, m.y / s.y, 1);
                t.gameObject.SetActive(true);
            }
        }

        /// <summary>Jeden wzór na całą mapę, widoczny tylko przez maski w kształcie skończonych lokacji.</summary>
        private static void Threads(GameMap map, GameMapScene[] pieces)
        {
            Transform t = map.transform.Find(ThreadsName);
            if (!On) { if (t) t.gameObject.SetActive(false); return; }
            var room = pieces.Select(p => p.GetComponent<SpriteRenderer>()).First(r => r);
            if (!t)
            {
                t = new GameObject(ThreadsName) { layer = room.gameObject.layer }.transform;
                t.SetParent(map.transform, false);
                t.localPosition = new Vector3(0, 0, -0.02f);
                var tex = new Texture2D(256, 256, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Repeat };
                for (int y = 0; y < 256; y++) for (int x = 0; x < 256; x++) { float d = Mathf.Abs((x + y) % 16 - 8); tex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(2f - d))); }
                tex.Apply();
                var n = t.gameObject.AddComponent<SpriteRenderer>();
                n.sprite = Sprite.Create(tex, new Rect(0, 0, 256, 256), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
                n.drawMode = SpriteDrawMode.Tiled;
                n.size = new Vector2(60, 40);
                n.maskInteraction = SpriteMaskInteraction.VisibleInsideMask;
                n.color = new Color(1, 1, 1, 0.17f);
            }
            var threads = t.GetComponent<SpriteRenderer>();
            threads.sharedMaterial = room.sharedMaterial;
            threads.sortingLayerID = room.sortingLayerID;
            threads.sortingOrder = room.sortingOrder + 1;
            t.gameObject.SetActive(true);
        }

        /// <summary>Złoty romb z ciemną obwódką.</summary>
        private static Sprite Diamond()
        {
            const int size = 64;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Abs(x - 31.5f) + Mathf.Abs(y - 31.5f);
                    t.SetPixel(x, y, Color.Lerp(new Color(0.05f, 0.03f, 0.02f, Mathf.Clamp01(27 - d)), new Color(1f, 0.8f, 0.35f, 1), Mathf.Clamp01(20 - d)));
                }
            t.Apply();
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 125);
        }
    }
}
