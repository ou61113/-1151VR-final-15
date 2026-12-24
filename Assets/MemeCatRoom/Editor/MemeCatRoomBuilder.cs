using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 放在任何名為 Editor 的資料夾裡（例如 Assets/MemeCatRoom/Editor/）
// Unity 上方選單會多出「MemeCat」，用來一鍵設定貼圖、自動蓋好整個房間、放迷因貓
public static class MemeCatRoomBuilder
{
    static readonly string[] PackNames = { "MemeCatRoomAssets", "MemeCatRoomExtras" };

    // 不加碰撞的物件：太薄、貼在牆上，或貓咪要藏在它裡面／後面（加了會擋住視線瞄準）
    static readonly HashSet<string> NoCollider = new HashSet<string>
    {
        "Rug", "WallOutlet", "NightLight", "Curtain", "CookingPot"
    };

    // 房間大小：12 × 12 公尺（牆壁中心在 ±6，內側牆面在 ±5.75）
    const float RoomSize = 12f;
    const float Half = RoomSize / 2f;
    static readonly Vector3 SpawnPos = new Vector3(0f, 0f, -4.5f);

    // 家具：名稱、位置、Y 軸旋轉
    static readonly (string name, Vector3 pos, float rotY)[] Furniture =
    {
        // ── 北牆 ──
        ("ExitDoor",       new Vector3(0f,     0f,    5.75f),  180f),
        ("Bookshelf",      new Vector3(-3.5f,  0f,    5.5f),   180f),
        ("Curtain",        new Vector3(2.6f,   0f,    5.0f),   180f),
        ("PosterFrame",    new Vector3(-1.6f,  2f,    5.7f),   180f),
        ("PottedPlant",    new Vector3(-5.3f,  0f,    5.3f),     0f),
        ("PottedPlant",    new Vector3(4.3f,   0f,    5.35f),    0f),
        ("FloorLamp",      new Vector3(5.3f,   0f,    5.3f),     0f),
        // ── 西牆：廚房 ──
        ("KitchenCounter", new Vector3(-5.4f,  0f,    1.63f),   90f),
        ("Stove",          new Vector3(-5.4f,  0f,    0.4f),    90f),
        ("CookingPot",     new Vector3(-5.4f,  0.9f,  0.4f),     0f),
        ("FoodBowl",       new Vector3(-4.7f,  0f,   -0.6f),     0f),
        ("Sofa",           new Vector3(-3.0f,  0f,    3.6f),    90f),
        // ── 西南角：電腦角落 ──
        ("ComputerDesk",   new Vector3(-5.42f, 0f,   -3.2f),    90f),
        ("CRTMonitor",     new Vector3(-5.45f, 0.75f,-3.2f),    90f),
        ("Keyboard",       new Vector3(-5.19f, 0.75f,-3.2f),    90f),
        ("DeskStool",      new Vector3(-4.52f, 0f,   -3.2f),     0f),
        ("CatTree",        new Vector3(-5.0f,  0f,   -5.0f),     0f),
        // ── 東牆：臥室 ──
        ("Bed",            new Vector3(4.63f,  0f,    2.6f),   -90f),
        ("Nightstand",     new Vector3(5.48f,  0f,    1.3f),   -90f),
        ("CatCushion",     new Vector3(3.0f,   0f,    3.8f),     0f),
        ("WallShelf",      new Vector3(5.6f,   1.3f, -1.2f),   -90f),
        ("CDStack",        new Vector3(5.6f,   1.32f,-1.2f),   -90f),
        ("WallOutlet",     new Vector3(5.75f,  0.45f,-2.2f),   -90f),
        ("NightLight",     new Vector3(5.75f,  0.62f,-2.2f),   -90f),
        // ── 南邊 ──
        ("CardboardBox",   new Vector3(2.8f,   0f,   -2.6f),     0f),
        ("TreasureChest",  new Vector3(4.6f,   0f,   -5.3f),     0f),
        ("Rug",            new Vector3(0f,     0f,    0f),       0f),
    };

    // 7 隻迷因貓的藏身處：名稱、貓咪腳底的位置、貓咪高度
    // CatImages 裡的圖片依檔名順序（1_、2_…）對應到這裡的第 1、2… 個位置
    static readonly (string spot, Vector3 pos, float height)[] CatSpots =
    {
        ("鍋子裡",     new Vector3(-5.4f,  0.95f,  0.4f),  0.5f),
        ("書櫃頂上",   new Vector3(-3.5f,  2.0f,   5.5f),  0.55f),
        ("紙箱後面",   new Vector3(2.8f,   0f,    -1.9f),  0.65f),
        ("流理台上",   new Vector3(-5.3f,  0.905f, 1.63f), 0.5f),
        ("窗簾後面",   new Vector3(2.6f,   0.05f,  5.4f),  0.55f),
        ("貓跳台頂上", new Vector3(-5.2f,  1.14f, -5.15f), 0.45f),
        ("電腦椅上",   new Vector3(-4.52f, 0.49f, -3.2f),  0.45f),
    };

    // 暖色燈光的位置
    static readonly Vector3[] LightPos =
    {
        new Vector3(0f, 3.5f, 0f), new Vector3(-3.5f, 3.5f, 3.5f), new Vector3(3.5f, 3.5f, -3.5f),
        new Vector3(3.5f, 3.5f, 3.5f), new Vector3(-3.5f, 3.5f, -3.5f)
    };
    const float LightRange = 7f;
    static readonly Vector3 ScreenGlowPos = new Vector3(-4.9f, 1.1f, -3.2f);

    // ───────────────────────── 選單 1：貼圖設定 ─────────────────────────
    [MenuItem("MemeCat/1. 設定復古貼圖")]
    static void FixTextures()
    {
        string[] folders = PackFolders();
        if (folders.Length == 0) { NotFound(); return; }

        int count = 0;
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", folders))
            {
                var imp = AssetImporter.GetAtPath(AssetDatabase.GUIDToAssetPath(guid)) as TextureImporter;
                if (imp == null) continue;
                imp.filterMode = FilterMode.Point;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
                count++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        Debug.Log($"[MemeCat] 已把 {count} 張貼圖設成 Point + 不壓縮");
    }

    // ───────────────────────── 選單 2：自動蓋房間 ─────────────────────────
    [MenuItem("MemeCat/2. 自動蓋好整個房間")]
    static void BuildRoom()
    {
        string[] folders = PackFolders();
        if (folders.Length == 0) { NotFound(); return; }

        if (GameObject.Find("MemeCatRoom") != null)
        {
            EditorUtility.DisplayDialog("MemeCat", "場景裡已經有 MemeCatRoom 了。\n要重建的話，先把它刪掉再按一次。", "好");
            return;
        }

        string matFolder = MatFolder(folders);
        Material floorMat, wallMat, ceilingMat;
        MakeRoomMats(folders, matFolder, out floorMat, out wallMat, out ceilingMat);

        var root = new GameObject("MemeCatRoom");
        Undo.RegisterCreatedObjectUndo(root, "Build MemeCat Room");

        var structure = Child(root, "Structure");
        foreach (var part in StructureParts())
        {
            Material m = part.name == "Floor" ? floorMat : part.name == "Ceiling" ? ceilingMat : wallMat;
            Prim(part.name == "Floor" ? PrimitiveType.Plane : PrimitiveType.Cube, part.name, structure, part.pos, part.scale, m);
        }

        var furnitureRoot = Child(root, "Furniture");
        foreach (var f in Furniture)
        {
            GameObject model = FindModel(folders, f.name);
            if (model == null) { Debug.LogWarning($"[MemeCat] 找不到模型 {f.name}，跳過"); continue; }

            var go = (GameObject)PrefabUtility.InstantiatePrefab(model, furnitureRoot.transform);
            go.transform.localPosition = f.pos;
            go.transform.localRotation = Quaternion.Euler(0, f.rotY, 0);

            if (!NoCollider.Contains(f.name)) AddBoxColliders(go);
            if (f.name == "CardboardBox") go.AddComponent<Rigidbody>().mass = 3f;
        }

        var lights = Child(root, "Lights");
        for (int i = 0; i < LightPos.Length; i++)
        {
            var l = new GameObject($"WarmLight_{i + 1}");
            l.transform.SetParent(lights.transform, false);
            l.transform.localPosition = LightPos[i];
            var light = l.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(1f, 0.82f, 0.62f);
            light.range = LightRange;
            light.intensity = 2f;
        }

        var vr = GameObject.Find("VRPlayer");
        if (vr != null)
        {
            Undo.RecordObject(vr.transform, "Move VRPlayer");
            Vector3 sp = root.transform.TransformPoint(SpawnPos);
            vr.transform.position = new Vector3(sp.x, vr.transform.position.y, sp.z);
            vr.transform.rotation = Quaternion.identity;
        }

        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("[MemeCat] 房間完成！記得按 Ctrl+S 存檔。");
    }

    // ───────────────────────── 選單 3：放迷因貓 ─────────────────────────
    [MenuItem("MemeCat/3. 放迷因貓")]
    static void PlaceCats()
    {
        string[] folders = PackFolders();
        if (folders.Length == 0) { NotFound(); return; }

        var room = GameObject.Find("MemeCatRoom");
        if (room == null)
        {
            EditorUtility.DisplayDialog("MemeCat", "找不到 MemeCatRoom，請先按「2. 自動蓋好整個房間」。", "好");
            return;
        }
        if (room.transform.Find("Cats") != null)
        {
            EditorUtility.DisplayDialog("MemeCat", "MemeCatRoom 裡已經有 Cats 了。\n要重放的話，先把 Cats 刪掉再按一次。", "好");
            return;
        }

        // 貓咪圖片資料夾：Assets/MemeCatRoom/CatImages
        string rootFolder = Path.GetDirectoryName(folders[0]).Replace('\\', '/');
        string imgFolder = rootFolder + "/CatImages";
        if (!AssetDatabase.IsValidFolder(imgFolder)) AssetDatabase.CreateFolder(rootFolder, "CatImages");

        List<string> imgPaths = AssetDatabase.FindAssets("t:Texture2D", new[] { imgFolder })
            .Select(AssetDatabase.GUIDToAssetPath).OrderBy(p => p).ToList();
        if (imgPaths.Count == 0)
        {
            EditorUtility.DisplayDialog("MemeCat",
                $"已建立資料夾：\n{imgFolder}\n\n請把 {CatSpots.Length} 張迷因貓圖片（去背 PNG 最好）放進去，再按一次這個選單。", "好");
            return;
        }

        foreach (string p in imgPaths)
        {
            var imp = AssetImporter.GetAtPath(p) as TextureImporter;
            if (imp == null) continue;
            imp.alphaIsTransparency = true;
            imp.wrapMode = TextureWrapMode.Clamp;
            imp.mipmapEnabled = false;
            imp.SaveAndReimport();
        }

        string matFolder = MatFolder(folders);
        GameObject markerModel = FindModel(folders, "CatMarker");

        var cats = Child(room, "Cats");
        Undo.RegisterCreatedObjectUndo(cats, "Place Meme Cats");

        for (int i = 0; i < CatSpots.Length; i++)
        {
            string imgPath = imgPaths[i % imgPaths.Count];
            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(imgPath);
            float aspect = (tex != null && tex.height > 0) ? (float)tex.width / tex.height : 1f;

            float h = CatSpots[i].height;
            var cat = Child(cats, $"Cat_{i + 1}_{CatSpots[i].spot}");
            cat.transform.localPosition = CatSpots[i].pos;

            var pic = GameObject.CreatePrimitive(PrimitiveType.Quad);
            pic.name = "Picture";
            pic.transform.SetParent(cat.transform, false);
            pic.transform.localPosition = new Vector3(0, h / 2f, 0);
            pic.transform.localScale = new Vector3(h * aspect, h, 1f);
            Object.DestroyImmediate(pic.GetComponent<MeshCollider>());
            var bc = pic.AddComponent<BoxCollider>();
            bc.isTrigger = true;
            bc.size = new Vector3(1f, 1f, 0.3f);
            pic.GetComponent<Renderer>().sharedMaterial =
                MakeCatMat(matFolder, "MC_Cat_" + Path.GetFileNameWithoutExtension(imgPath), tex);
            pic.AddComponent<MemeCatBillboard>();

            // 先讓圖片面向玩家出生點，沒按 Play 時在 Scene 視窗也看得到（按 Play 後 Billboard 會接手）
            var vrPlayer = GameObject.Find("VRPlayer");
            Vector3 eye = vrPlayer != null ? vrPlayer.transform.position : room.transform.TransformPoint(new Vector3(0f, 1.5f, -8f));
            Vector3 dir = pic.transform.position - eye;
            dir.y = 0f;
            if (dir.sqrMagnitude > 0.001f) pic.transform.rotation = Quaternion.LookRotation(dir);

            Transform marker = null;
            if (markerModel != null)
            {
                var mk = (GameObject)PrefabUtility.InstantiatePrefab(markerModel, cat.transform);
                mk.transform.localPosition = new Vector3(0, h + 0.3f, 0);
                marker = mk.transform;
            }

            var col = cat.AddComponent<MemeCatCollectible>();
            col.picture = pic.transform;
            col.marker = marker;
        }

        SetupCamera(matFolder);

        EditorSceneManager.MarkSceneDirty(room.scene);
        Selection.activeGameObject = cats;
        Debug.Log($"[MemeCat] 已放好 {CatSpots.Length} 隻迷因貓（使用 {imgPaths.Count} 張圖片）。記得按 Ctrl+S 存檔。");
    }

    // ───────────────────────── 選單 4：解謎流程 ─────────────────────────
    [MenuItem("MemeCat/4. 設定解謎流程（題目、寶箱、出口）")]
    static void SetupFlow()
    {
        string[] folders = PackFolders();
        if (folders.Length == 0) { NotFound(); return; }

        var room = GameObject.Find("MemeCatRoom");
        if (room == null)
        {
            EditorUtility.DisplayDialog("MemeCat", "找不到 MemeCatRoom，請先按「2. 自動蓋好整個房間」。", "好");
            return;
        }
        Transform chest = FindChildByPrefix(room.transform, "TreasureChest");
        Transform door = FindChildByPrefix(room.transform, "ExitDoor");
        if (chest == null || door == null)
        {
            EditorUtility.DisplayDialog("MemeCat", "MemeCatRoom 裡找不到 TreasureChest 或 ExitDoor。", "好");
            return;
        }

        string matFolder = MatFolder(folders);

        var flow = room.GetComponent<MemeCatEscapeFlow>();
        if (flow == null) flow = Undo.AddComponent<MemeCatEscapeFlow>(room);
        Undo.RecordObject(flow, "Setup MemeCat Flow");
        flow.chest = chest;
        flow.door = door;
        flow.uiMaterial = MakeColorMat(matFolder, "MC_UI", Color.white);
        if (flow.font == null) flow.font = FindChineseFont();
        if (flow.pauseDuringQuiz == null || flow.pauseDuringQuiz.Length == 0)
            flow.pauseDuringQuiz = FindMovementScripts();

        var target = chest.GetComponent<MemeCatFlowTarget>();
        if (target == null) target = Undo.AddComponent<MemeCatFlowTarget>(chest.gameObject);
        target.kind = MemeCatFlowTarget.Kind.Chest;

        if (flow.chestMarker == null)
        {
            GameObject markerModel = FindModel(folders, "CatMarker");
            if (markerModel != null)
            {
                var mk = (GameObject)PrefabUtility.InstantiatePrefab(markerModel, chest);
                Undo.RegisterCreatedObjectUndo(mk, "Chest Marker");
                mk.name = "ChestMarker";
                mk.transform.localPosition = new Vector3(0f, 1.3f, 0f);
                mk.transform.localScale = Vector3.one * 1.5f;
                mk.SetActive(false);
                flow.chestMarker = mk;
            }
        }

        SetupCamera(matFolder);
        EditorUtility.SetDirty(flow);
        EditorSceneManager.MarkSceneDirty(room.scene);
        Selection.activeGameObject = room;

        Debug.Log("[MemeCat] 解謎流程設定完成！記得按 Ctrl+S 存檔。");
    }

    // ───────────────────────── 選單 5：修復遺失的腳本 ─────────────────────────
    // .cs 檔被刪掉再放回去時，場景裡掛著的元件會變成 Missing，這裡一次清掉並重新掛好
    [MenuItem("MemeCat/5. 修復遺失的腳本")]
    static void RepairMissing()
    {
        var room = GameObject.Find("MemeCatRoom");
        if (room == null)
        {
            EditorUtility.DisplayDialog("MemeCat", "找不到 MemeCatRoom。", "好");
            return;
        }

        // 1. 清掉 MemeCatRoom 底下所有 Missing 的元件
        int removed = 0;
        foreach (var t in room.GetComponentsInChildren<Transform>(true))
        {
            if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) == 0) continue;
            Undo.RegisterCompleteObjectUndo(t.gameObject, "Remove Missing Scripts");
            removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject);
        }

        // 2. 貓咪重新掛上收集腳本和 Billboard
        int fixedCats = 0;
        var cats = room.transform.Find("Cats");
        if (cats != null)
        {
            foreach (Transform cat in cats)
            {
                var pic = cat.Find("Picture");
                if (pic != null && pic.GetComponent<MemeCatBillboard>() == null)
                    Undo.AddComponent<MemeCatBillboard>(pic.gameObject);

                if (cat.GetComponent<MemeCatCollectible>() == null)
                {
                    var c = Undo.AddComponent<MemeCatCollectible>(cat.gameObject);
                    c.picture = pic;
                    c.marker = FindChildByPrefix(cat, "CatMarker");
                    fixedCats++;
                }
            }
        }

        // 3. 攝影機：只有在確定是我們的 MemeCatGaze 斷掉時才清（避免動到隊友的腳本）
        string camWarning = null;
        Camera cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (cam != null && cam.GetComponent<MemeCatGaze>() == null)
        {
            int n = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(cam.gameObject);
            if (n == 1 && cam.transform.Find("MemeCatHUD") != null)
            {
                Undo.RegisterCompleteObjectUndo(cam.gameObject, "Remove Missing Scripts");
                removed += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(cam.gameObject);
            }
            else if (n > 0)
            {
                camWarning = $"攝影機「{cam.name}」上還有 {n} 個 Missing 的腳本，可能是隊友的，我沒有動它。\n請點攝影機看一下，如果是 MemeCatGaze 斷掉的，手動 Remove Component 後再按一次選單 5。";
            }
        }

        // 4. 重新設定流程、寶箱、攝影機
        SetupFlow();

        Debug.Log($"[MemeCat] 修復完成：清掉 {removed} 個遺失的元件，重新設定 {fixedCats} 隻貓。記得按 Ctrl+S 存檔。");
        if (camWarning != null) EditorUtility.DisplayDialog("MemeCat", camWarning, "好");
    }

    // 在 VRPlayer 身上找名字像「走路／移動」的腳本，答題時要暫停它們
    static Behaviour[] FindMovementScripts()
    {
        var vr = GameObject.Find("VRPlayer");
        if (vr == null) return new Behaviour[0];

        string[] include = { "Move", "Movement", "Walk", "Locomotion", "Motor", "PlayerController", "FirstPersonController", "CharacterControl" };
        string[] exclude = { "Look", "Camera", "Gaze", "Reticle", "Cardboard", "Tracked", "MemeCat" };

        var found = new List<Behaviour>();
        foreach (var mb in vr.GetComponentsInChildren<MonoBehaviour>(true))
        {
            if (mb == null) continue;
            string n = mb.GetType().Name;
            if (include.Any(k => n.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0) &&
                !exclude.Any(k => n.IndexOf(k, System.StringComparison.OrdinalIgnoreCase) >= 0))
                found.Add(mb);
        }

        if (found.Count > 0)
            Debug.Log("[MemeCat] 答題時會暫停這些腳本：" + string.Join("、", found.Select(f => $"{f.gameObject.name}/{f.GetType().Name}")));
        else
            Debug.LogWarning("[MemeCat] 在 VRPlayer 上找不到像是走路的腳本，請手動把它拖到 MemeCatEscapeFlow 的 Pause During Quiz 欄位。");
        return found.ToArray();
    }

    // ───────────────────────── 選單 6：套用小房間配置 ─────────────────────────
    // 不重蓋房間：把現有的牆、家具、貓、燈、玩家移到 12×12 的位置（已經掛好的腳本、音效、題目都保留）
    [MenuItem("MemeCat/6. 套用小房間配置（12×12）")]
    static void ApplyCompactLayout()
    {
        var room = GameObject.Find("MemeCatRoom");
        if (room == null)
        {
            EditorUtility.DisplayDialog("MemeCat", "找不到 MemeCatRoom，請先按「2. 自動蓋好整個房間」。", "好");
            return;
        }
        Transform root = room.transform;
        float scale = root.lossyScale.x;

        // 地板、牆、天花板
        var structure = root.Find("Structure");
        if (structure != null)
            foreach (var part in StructureParts())
            {
                var t = structure.Find(part.name);
                if (t == null) continue;
                Undo.RecordObject(t, "Compact Room");
                t.localPosition = part.pos;
                t.localScale = part.scale;
            }

        // 地板、牆的花紋密度跟著房間大小調整
        string[] folders = PackFolders();
        if (folders.Length > 0) MakeRoomMats(folders, MatFolder(folders), out _, out _, out _);

        // 家具：依名稱（和同名的出現順序）對應到表格
        int moved = 0;
        var furniture = root.Find("Furniture");
        if (furniture != null)
        {
            var seen = new Dictionary<string, int>();
            foreach (Transform t in furniture)
            {
                string key = System.Text.RegularExpressions.Regex.Replace(t.name, @"\s*\(\d+\)$", "");
                seen.TryGetValue(key, out int n);
                seen[key] = n + 1;
                var matches = Furniture.Where(f => f.name == key).ToList();
                if (n >= matches.Count) continue;
                Undo.RecordObject(t, "Compact Room");
                t.localPosition = matches[n].pos;
                t.localRotation = Quaternion.Euler(0f, matches[n].rotY, 0f);
                moved++;
            }
        }

        // 貓咪：依名字裡的編號（Cat_1_…）對應到藏身處
        var cats = root.Find("Cats");
        if (cats != null)
        {
            Vector3 eye = root.TransformPoint(SpawnPos + Vector3.up * 1.5f);
            foreach (Transform cat in cats)
            {
                var parts = cat.name.Split('_');
                if (parts.Length < 2 || !int.TryParse(parts[1], out int num)) continue;
                if (num < 1 || num > CatSpots.Length) continue;
                Undo.RecordObject(cat, "Compact Room");
                cat.localPosition = CatSpots[num - 1].pos;

                var pic = cat.Find("Picture");
                if (pic != null)
                {
                    Undo.RecordObject(pic, "Compact Room");
                    Vector3 dir = pic.position - eye;
                    dir.y = 0f;
                    if (dir.sqrMagnitude > 0.001f) pic.rotation = Quaternion.LookRotation(dir);
                }
            }
        }

        // 燈光
        var lights = root.Find("Lights");
        if (lights != null)
        {
            for (int i = 0; i < LightPos.Length; i++)
            {
                var t = lights.Find($"WarmLight_{i + 1}");
                if (t == null) continue;
                Undo.RecordObject(t, "Compact Room");
                t.localPosition = LightPos[i];
                var l = t.GetComponent<Light>();
                if (l != null) { Undo.RecordObject(l, "Compact Room"); l.range = LightRange * scale; }
            }
            var glow = lights.Find("ScreenGlow");
            if (glow != null) { Undo.RecordObject(glow, "Compact Room"); glow.localPosition = ScreenGlowPos; }
        }

        // 玩家出生點（只改 X、Z）
        var vr = GameObject.Find("VRPlayer");
        if (vr != null)
        {
            Undo.RecordObject(vr.transform, "Compact Room");
            Vector3 sp = root.TransformPoint(SpawnPos);
            vr.transform.position = new Vector3(sp.x, vr.transform.position.y, sp.z);
            vr.transform.rotation = Quaternion.identity;
        }

        EditorSceneManager.MarkSceneDirty(room.scene);
        Debug.Log($"[MemeCat] 已套用 12×12 小房間配置，移動了 {moved} 件家具。記得按 Ctrl+S 存檔。");
    }

    static (string name, Vector3 pos, Vector3 scale)[] StructureParts()
    {
        return new[]
        {
            ("Floor",      new Vector3(0f, 0.01f, 0f), new Vector3(RoomSize / 10f, 1f, RoomSize / 10f)),
            ("Wall_North", new Vector3(0f, 2f, Half),  new Vector3(RoomSize, 4f, 0.5f)),
            ("Wall_South", new Vector3(0f, 2f, -Half), new Vector3(RoomSize, 4f, 0.5f)),
            ("Wall_East",  new Vector3(Half, 2f, 0f),  new Vector3(0.5f, 4f, RoomSize)),
            ("Wall_West",  new Vector3(-Half, 2f, 0f), new Vector3(0.5f, 4f, RoomSize)),
            ("Ceiling",    new Vector3(0f, 4.1f, 0f),  new Vector3(RoomSize, 0.2f, RoomSize)),
        };
    }

    static void MakeRoomMats(string[] folders, string matFolder, out Material floor, out Material wall, out Material ceiling)
    {
        floor = MakeMat(folders, matFolder, "MC_Floor", "floor_checker", new Vector2(RoomSize / 2f, RoomSize / 2f));
        wall = MakeMat(folders, matFolder, "MC_Wall", "wood_wall", new Vector2(RoomSize / 4f, 1f));
        ceiling = MakeMat(folders, matFolder, "MC_Ceiling", "fabric_cream", new Vector2(RoomSize / 3f, RoomSize / 3f));
    }

    static Transform FindChildByPrefix(Transform root, string prefix)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true))
            if (t.name.StartsWith(prefix)) return t;
        return null;
    }

    // 找一個能顯示中文的 TMP 字型：先看字型裡已經有中文字的，再看名字像中文字型的動態字型
    static TMPro.TMP_FontAsset FindChineseFont()
    {
        var fonts = AssetDatabase.FindAssets("t:TMP_FontAsset")
            .Select(g => AssetDatabase.LoadAssetAtPath<TMPro.TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(g)))
            .Where(f => f != null).ToList();

        foreach (var f in fonts)
            if (f.HasCharacter('貓', true) && f.HasCharacter('答', true)) return f;

        string[] hints = { "TC", "SC", "CJK", "Noto", "Chinese", "jf", "Han", "Hei", "Ming", "中" };
        foreach (var f in fonts)
            if (f.atlasPopulationMode == TMPro.AtlasPopulationMode.Dynamic && hints.Any(h => f.name.Contains(h)))
                return f;
        return null;
    }

    // 在玩家攝影機上加視線收集腳本、眼前的進度文字、中間的小準心
    static void SetupCamera(string matFolder)
    {
        Camera cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (cam == null)
        {
            Debug.LogWarning("[MemeCat] 找不到攝影機，請手動把 MemeCatGaze 加到 VRPlayer 裡的 Camera 上。");
            return;
        }

        var gaze = cam.GetComponent<MemeCatGaze>();
        if (gaze == null) gaze = Undo.AddComponent<MemeCatGaze>(cam.gameObject);

        // 攝影機上已經有 MemeCatHUD 的話直接沿用，不要重複建立
        if (gaze.hudText == null)
        {
            var existing = cam.transform.Find("MemeCatHUD");
            if (existing != null) gaze.hudText = existing.GetComponent<TMPro.TextMeshPro>();
        }

        if (gaze.hudText == null)
        {
            var hud = new GameObject("MemeCatHUD");
            Undo.RegisterCreatedObjectUndo(hud, "MemeCat HUD");
            hud.transform.SetParent(cam.transform, false);
            hud.transform.localPosition = new Vector3(0f, -0.28f, 1.2f);
            var tmp = hud.AddComponent<TMPro.TextMeshPro>();
            tmp.text = $"MEME CATS 0/{CatSpots.Length}";
            tmp.fontSize = 1f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.color = new Color(1f, 0.9f, 0.4f);
            tmp.rectTransform.sizeDelta = new Vector2(1.2f, 0.2f);
            gaze.hudText = tmp;
        }

        if (cam.transform.Find("MemeCatReticle") == null)
        {
            var dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Undo.RegisterCreatedObjectUndo(dot, "MemeCat Reticle");
            dot.name = "MemeCatReticle";
            Object.DestroyImmediate(dot.GetComponent<Collider>());
            dot.transform.SetParent(cam.transform, false);
            dot.transform.localPosition = new Vector3(0f, 0f, 1f);
            dot.transform.localScale = Vector3.one * 0.012f;
            dot.GetComponent<Renderer>().sharedMaterial = MakeColorMat(matFolder, "MC_Reticle", Color.white);
        }
        EditorUtility.SetDirty(gaze);
    }

    // ───────────────────────── 小工具 ─────────────────────────
    static string[] PackFolders()
    {
        var list = new List<string>();
        foreach (string pack in PackNames)
            foreach (string guid in AssetDatabase.FindAssets(pack))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (AssetDatabase.IsValidFolder(p) && Path.GetFileName(p) == pack && !list.Contains(p)) list.Add(p);
            }
        return list.ToArray();
    }

    static string MatFolder(string[] folders)
    {
        string matFolder = folders[0] + "/Materials";
        if (!AssetDatabase.IsValidFolder(matFolder)) AssetDatabase.CreateFolder(folders[0], "Materials");
        return matFolder;
    }

    static GameObject FindModel(string[] folders, string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Model", folders))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(p);
        }
        return null;
    }

    static Texture2D FindTexture(string[] folders, string name)
    {
        foreach (string guid in AssetDatabase.FindAssets(name + " t:Texture2D", folders))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(p) == name) return AssetDatabase.LoadAssetAtPath<Texture2D>(p);
        }
        return null;
    }

    static Material LoadOrCreate(string path, string urpShader, string fallbackShader, out bool isUrp)
    {
        Shader shader = Shader.Find(urpShader);
        isUrp = shader != null;
        if (!isUrp) shader = Shader.Find(fallbackShader);

        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat == null)
        {
            mat = new Material(shader);
            AssetDatabase.CreateAsset(mat, path);
        }
        return mat;
    }

    static Material MakeMat(string[] folders, string matFolder, string matName, string texName, Vector2 tiling)
    {
        var mat = LoadOrCreate($"{matFolder}/{matName}.mat", "Universal Render Pipeline/Lit", "Standard", out _);
        Texture2D tex = FindTexture(folders, texName);
        if (tex != null)
        {
            mat.mainTexture = tex;
            mat.mainTextureScale = tiling;
            if (mat.HasProperty("_BaseMap")) { mat.SetTexture("_BaseMap", tex); mat.SetTextureScale("_BaseMap", tiling); }
        }
        if (mat.HasProperty("_Smoothness")) mat.SetFloat("_Smoothness", 0.1f);
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    // 貓咪圖片用不受光照影響的材質，並把透明的地方挖空
    static Material MakeCatMat(string matFolder, string matName, Texture2D tex)
    {
        var mat = LoadOrCreate($"{matFolder}/{matName}.mat", "Universal Render Pipeline/Unlit", "Unlit/Transparent Cutout", out bool urp);
        if (tex != null)
        {
            mat.mainTexture = tex;
            if (mat.HasProperty("_BaseMap")) mat.SetTexture("_BaseMap", tex);
        }
        if (mat.HasProperty("_Cutoff")) mat.SetFloat("_Cutoff", 0.5f);
        if (urp)
        {
            mat.SetFloat("_AlphaClip", 1f);
            mat.EnableKeyword("_ALPHATEST_ON");
            if (mat.HasProperty("_Cull")) mat.SetFloat("_Cull", 0f);
            mat.renderQueue = 2450;
        }
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    static Material MakeColorMat(string matFolder, string matName, Color color)
    {
        var mat = LoadOrCreate($"{matFolder}/{matName}.mat", "Universal Render Pipeline/Unlit", "Unlit/Color", out _);
        if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
        mat.color = color;
        EditorUtility.SetDirty(mat);
        AssetDatabase.SaveAssets();
        return mat;
    }

    static GameObject Child(GameObject parent, string name)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform, false);
        return go;
    }

    static GameObject Prim(PrimitiveType type, string name, GameObject parent, Vector3 pos, Vector3 scale, Material mat)
    {
        var go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent.transform, false);
        go.transform.localPosition = pos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    static void AddBoxColliders(GameObject go)
    {
        foreach (var mf in go.GetComponentsInChildren<MeshFilter>())
        {
            if (mf.sharedMesh == null || mf.GetComponent<Collider>() != null) continue;
            var col = mf.gameObject.AddComponent<BoxCollider>();
            col.center = mf.sharedMesh.bounds.center;
            col.size = mf.sharedMesh.bounds.size;
        }
    }

    static void NotFound()
    {
        EditorUtility.DisplayDialog("MemeCat", "找不到 MemeCatRoomAssets 或 MemeCatRoomExtras 資料夾，確認它們有放在 Assets 裡。", "好");
    }
}