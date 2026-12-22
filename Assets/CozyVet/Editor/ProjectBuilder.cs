using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace CozyVet.EditorTools
{
    /// <summary>
    /// Tüm veri dosyalarını, prefab'ları ve Clinic sahnesini sıfırdan kurar.
    /// Konumlar 1600x900 lobi görselinin piksel koordinatlarıyla verilir (100 px = 1 birim).
    /// DİKKAT: Çalıştırılırsa Clinic sahnesinde elle yapılan değişiklikler silinir.
    /// </summary>
    public static class ProjectBuilder
    {
        const string Root = "Assets/CozyVet/";
        const string Art = Root + "Art/";
        public const string ScenePath = Root + "Scenes/Clinic.unity";
        static Font font;

        [MenuItem("Cozy Vet/Sahneyi Sıfırdan Kur")]
        static void BuildFromMenu()
        {
            if (EditorUtility.DisplayDialog("Cozy Vet",
                    "Clinic sahnesi, prefab'lar ve veri dosyaları sıfırdan kurulacak. Sahnede elle yaptığın değişiklikler silinir.",
                    "Kur", "Vazgeç"))
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) Build();
        }

        [MenuItem("Cozy Vet/Kayıtlı İlerlemeyi Sil")]
        static void ClearSave() => SaveData.Clear();

        public static void Build()
        {
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (string dir in new[] { Root + "Data", Root + "Prefabs", Root + "Scenes", Root + "Materials" })
                Directory.CreateDirectory(dir);
            ImportArt();
            ConfigurePlayer();
            BuildScene();
            AssetDatabase.SaveAssets();
            Debug.Log("COZYVET: kurulum tamam");
        }

        // ================================================================== Görseller

        static void ImportArt()
        {
            AssetDatabase.Refresh();
            AssetDatabase.StartAssetEditing(); // hepsi tek seferde içe aktarılsın (hızlı)
            try { ConfigureTextures(); }
            finally { AssetDatabase.StopAssetEditing(); }
        }

        static void ConfigureTextures()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Root + "Art" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string name = Path.GetFileNameWithoutExtension(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.mipmapEnabled = path.Contains("/Characters/") || path.Contains("/Decor/") || path.Contains("/Tools/");
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 2048;
                importer.textureCompression = TextureImporterCompression.CompressedHQ;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                settings.spriteAlignment = (int)SpriteAlignment.Center;
                settings.spritePixelsPerUnit = 100;
                if (path.Contains("/Backgrounds/")) settings.spritePixelsPerUnit = 168;
                if (path.Contains("/Room/")) settings.spritePixelsPerUnit = name.StartsWith("isik_") ? 42 : 168;
                if (path.Contains("/Characters/") || path.Contains("/Decor/"))
                {
                    settings.spritePixelsPerUnit = 130;
                    if (name != "shadow") settings.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                }
                if (name.StartsWith("panel_")) settings.spriteBorder = Vector4.one * 34;
                if (name == "bubble") settings.spriteBorder = new Vector4(74, 62, 34, 34);
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
        }

        static Sprite S(string path)
        {
            foreach (string ext in new[] { ".png", ".jpg" })
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + path + ext);
                if (sprite != null) return sprite;
            }
            throw new FileNotFoundException("Görsel bulunamadı: " + path);
        }

        public static void ConfigurePlayer()
        {
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            // Yön ayarları tek başına dosyayı "değişti" saymıyor; kaydedilmesi için işaretle.
            EditorUtility.SetDirty(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        }

        // ================================================================== Veriler

        static T Asset<T>(string name) where T : ScriptableObject
        {
            string path = $"{Root}Data/{name}.asset";
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<T>();
                AssetDatabase.CreateAsset(asset, path);
            }
            EditorUtility.SetDirty(asset);
            return asset;
        }

        static CharacterData Character(string file, string title, bool pet = false, Species species = Species.Kedi,
                                       bool walkLeft = false, string happy = "")
        {
            var c = Asset<CharacterData>("Karakter_" + file);
            c.displayName = title;
            c.isPet = pet;
            c.species = species;
            c.walkFacesLeft = walkLeft;
            c.happyWord = happy;
            c.front = S($"Characters/{file}_front");
            c.walk = S($"Characters/{file}_walk");
            c.sit = S($"Characters/{file}_sit");
            Vector2 head = file == "kedi" ? new Vector2(50, 50) : file == "kopek" ? new Vector2(56, 42)
                         : file == "kus" ? new Vector2(40, 50) : new Vector2(55, 46);
            if (pet) c.headSpot = new Vector2(head.x - c.sit.rect.width / 2f, c.sit.rect.height - head.y) / c.sit.pixelsPerUnit;
            c.big = S($"Characters/{file}_big");
            return c;
        }

        /// <summary>Hayvanın mini oyun görselleri ve bunların üzerindeki noktalar (çerçevenin merkezine göre).</summary>
        static CharacterData Pet(CharacterData c, int level, string file, Vector2 thermometer, Vector2 mouth, params Vector2[] wounds)
        {
            c.unlockLevel = level;
            c.pawScene = S("MiniGame/pati_" + file);
            c.feverScene = S("MiniGame/ates_" + file);
            c.thermometerSpot = thermometer;
            c.mouthSpot = mouth;
            c.woundSpots = wounds;
            return c;
        }

        static Tangle Tangle(string file, Vector2 position, Vector2 focus) =>
            new Tangle { sprite = S("MiniGame/tuy_" + file), position = position, focus = focus };

        static void Fur(CharacterData c, string file, params Tangle[] tangles)
        {
            c.combScene = S("MiniGame/tarak_" + file);
            c.combDoneScene = S("MiniGame/tarak_" + file + "_son");
            c.tangles = tangles;
        }

        static ToolData Tool(ToolType type, string file, string title, string treatment, string howTo, int level, int price)
        {
            var t = Asset<ToolData>("Arac_" + type);
            t.type = type;
            t.displayName = title;
            t.treatmentName = treatment;
            t.howTo = howTo;
            t.icon = S("Tools/" + file);
            t.lockedIcon = price > 0 ? S("Tools/" + file + "_kilitli") : null;
            t.unlockLevel = level;
            t.price = price;
            return t;
        }

        static TreatmentCase Case(string file, string title, string hint, string wrong, Species[] species, ToolType tool, string success)
        {
            var c = Asset<TreatmentCase>("Hastalik_" + file);
            c.title = title;
            c.ownerHint = hint;
            c.wrongText = wrong;
            c.allowedSpecies = species;
            c.tool = tool;
            c.successText = success;
            return c;
        }

        static DecorItem Decor(string id, string title, int price, string sprite, float height, Vector2 footprint, bool seat)
        {
            var d = Asset<DecorItem>("Dekor_" + id);
            d.id = id;
            d.title = title;
            d.price = price;
            d.sprite = S(sprite);
            d.height = height;
            d.footprint = footprint;
            d.isSeat = seat;
            return d;
        }

        // ================================================================== Dünya yardımcıları

        static float Number(string text) => float.Parse(text, System.Globalization.CultureInfo.InvariantCulture);

        static Vector2 Px(float x, float y) => new Vector2((x - 800f) / 100f, (450f - y) / 100f);

        static Transform Point(string name, Transform parent, float x, float y)
        {
            Transform t = new GameObject(name).transform;
            t.SetParent(parent);
            t.position = Px(x, y);
            return t;
        }

        static SpriteRenderer WorldSprite(string name, Transform parent, Sprite sprite, float x, float y, int order)
        {
            var r = new GameObject(name).AddComponent<SpriteRenderer>();
            r.transform.SetParent(parent);
            r.transform.position = Px(x, y);
            r.sprite = sprite;
            r.sortingOrder = order;
            return r;
        }

        /// <summary>Eksene paralel engel (sol, üst, sağ, alt piksel).</summary>
        static BoxCollider Block(Transform parent, string name, float x0, float y0, float x1, float y1)
        {
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(parent);
            box.transform.SetPositionAndRotation(Px((x0 + x1) / 2f, (y0 + y1) / 2f), Quaternion.identity);
            box.size = new Vector3((x1 - x0) / 100f, (y1 - y0) / 100f, 1f);
            return box;
        }

        /// <summary>İki nokta arasındaki duvar; kalınlık çizginin üst ya da alt tarafına taşar.</summary>
        static void Wall(Transform parent, string name, float x0, float y0, float x1, float y1, float thickness, bool above)
        {
            Vector2 a = Px(x0, y0), b = Px(x1, y1), dir = (b - a).normalized;
            Vector2 normal = new Vector2(-dir.y, dir.x) * (above ? 1f : -1f);
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(parent);
            box.transform.SetPositionAndRotation((a + b) / 2f + normal * thickness / 2f,
                Quaternion.Euler(0, 0, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg));
            box.size = new Vector3((b - a).magnitude + 0.05f, thickness, 1f);
        }

        static Seat MakeSeat(Transform parent, string name, Vector2 sit, Vector2 approach, Vector2 pet, PetBed bed)
        {
            var seat = new GameObject(name).AddComponent<Seat>();
            seat.transform.SetParent(parent);
            seat.transform.position = Px(sit.x, sit.y);
            seat.ownerSit = Point("Oturma", seat.transform, sit.x, sit.y);
            seat.ownerApproach = Point("Yaklasma", seat.transform, approach.x, approach.y);
            seat.petRest = Point("Hayvan", seat.transform, pet.x, pet.y);
            seat.bed = bed;
            return seat;
        }

        static AgentBody AgentPrefabRoot(string name, float speed, int priority)
        {
            var go = new GameObject(name);
            var agent = go.AddComponent<NavMeshAgent>();
            agent.enabled = false; // NavMesh üzerine konunca AgentBody etkinleştirir
            agent.radius = 0.12f;
            agent.height = 0.5f;
            agent.speed = speed;
            agent.acceleration = 14f;
            agent.angularSpeed = 0f;
            agent.autoBraking = true;
            agent.avoidancePriority = priority;
            agent.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance;

            var body = go.AddComponent<AgentBody>();
            body.baseSpeed = speed;
            body.shadow = new GameObject("Golge").AddComponent<SpriteRenderer>();
            body.shadow.transform.SetParent(go.transform, false);
            body.shadow.sprite = S("Characters/shadow");
            body.visual = new GameObject("Gorsel").AddComponent<SpriteRenderer>();
            body.visual.transform.SetParent(go.transform, false);
            return body;
        }

        // ================================================================== Sahne

        static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // --- Kamera
            var camera = new GameObject("Main Camera").AddComponent<Camera>();
            camera.tag = "MainCamera";
            camera.gameObject.AddComponent<AudioListener>();
            camera.gameObject.AddComponent<ScreenFitter>();
            camera.orthographic = true;
            camera.orthographicSize = 4.5f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.36f, 0.22f, 0.14f);
            camera.transform.position = new Vector3(0, 0, -10);

            var bars = new GameObject("Kenar Serit Kamerasi").AddComponent<Camera>();
            bars.clearFlags = CameraClearFlags.SolidColor;
            bars.backgroundColor = camera.backgroundColor;
            bars.cullingMask = 0;
            bars.orthographic = true;
            bars.depth = -5;

            // --- Lobi görselleri
            Transform lobby = new GameObject("Lobi").transform;
            // --- Kliniğin değiştirilebilen eşyaları (3 stil). Yerler görsellerle birlikte üretilen dosyadan okunur.
            var spots = new Dictionary<string, Vector2>();
            foreach (string line in File.ReadAllLines(Art + "Room/yerler.txt"))
            {
                string[] q = line.Split(' ');
                spots[q[0]] = Px(Number(q[1]), Number(q[2]));
            }
            spots["duvar_sade"] = spots["duvar_modern"] = spots["duvar_suslu"] = Vector2.zero;
            RoomSlot Slot(string id, string title, string icon, int order, int modern, int fancy)
            {
                string[] styles = { "sade", "modern", "suslu" };
                int[] prices = { 0, modern, fancy };
                bool surfaceOnly = id == "duvar" || id == "zemin", ownThumbnail = surfaceOnly || id == "masa";
                var slot = new RoomSlot { id = id, title = title, icon = S("UI/menu_ikon_" + icon), options = new RoomOption[3] };
                for (int i = 0; i < 3; i++)
                {
                    string file = id + "_" + styles[i];
                    slot.options[i] = new RoomOption
                    {
                        sprite = S("Room/" + file),
                        position = spots[file],
                        glow = surfaceOnly ? null : S("Room/isik_" + file),
                        glowPosition = surfaceOnly ? Vector2.zero : spots["isik_" + file],
                        thumbnail = S(ownThumbnail ? "Room/kucuk_" + file : "Room/" + file),
                        price = prices[i]
                    };
                }
                slot.target = WorldSprite("Esya_" + id, lobby, slot.options[0].sprite, 0, 0, order);
                slot.target.transform.position = spots[id + "_sade"];
                if (surfaceOnly) return slot;
                slot.glow = WorldSprite("Isik_" + id, lobby, slot.options[0].glow, 0, 0, order - 1);
                slot.glow.transform.position = spots["isik_" + id + "_sade"];
                slot.glow.gameObject.SetActive(false);
                return slot;
            }
            // Hayvanların yattığı eşyalar: yatma noktası (sade, modern, süslü; görsel pikseli), çizim sırası ve hayvan boyu
            PetBed Bed(RoomSlot slot, float bottom, float petScale, bool house, params Vector2[] rest)
            {
                var bed = new GameObject("Hayvan Yeri_" + slot.id).AddComponent<PetBed>();
                bed.transform.SetParent(lobby);
                bed.petScale = petScale;
                bed.showHead = house;
                for (int i = 0; i < 3; i++)
                {
                    RoomOption option = slot.options[i];
                    Vector2 size = option.sprite.rect.size;
                    option.front = S("Room/on_" + option.sprite.name);
                    option.restPoint = option.position + new Vector2(rest[i].x - size.x / 2f, size.y / 2f - rest[i].y) / 168f;
                    if (house) option.restPoint = option.position + new Vector2(size.x * -0.01f, size.y * -0.05f) / 168f;
                }
                bed.transform.position = slot.options[0].restPoint;
                bed.front = WorldSprite("On Kenar", slot.target.transform, slot.options[0].front, 0, 0, AgentBody.DepthOrder(Px(0, bottom).y));
                bed.front.transform.localPosition = Vector3.zero;
                slot.bed = bed;
                return bed;
            }
            RoomSlot[] roomSlots = // öndeki önce: dokunma bu sırayla denenir
            {
                Slot("bilgisayar", "BİLGİSAYAR", "bilgisayar", 1002, 600, 950),
                Slot("masa", "RESEPSİYON MASASI", "masa", 1000, 800, 1150),
                Slot("yatak_sol", "HAYVAN YATAĞI", "yatak", -974, 180, 280),
                Slot("agac", "KEDİ OYUN AĞACI", "agac", AgentBody.DepthOrder(Px(0, 535).y), 300, 550),
                Slot("yatak_sag", "HAYVAN YATAĞI", "yatak", -978, 180, 280),
                Slot("yuva", "KEDİ EVİ", "yatak", -980, 180, 280),
                Slot("koltuk_sol", "TEKLİ KOLTUK", "koltuk", -982, 450, 750),
                Slot("koltuk_orta", "TEKLİ KOLTUK", "koltuk", -984, 450, 750),
                Slot("kanepe", "KANEPE", "kanepe", -986, 750, 1050),
                Slot("sebil", "SU SEBİLİ", "sebil", -988, 250, 420),
                Slot("zemin", "ZEMİN KAPLAMASI", "zemin", -996, 600, 850),
                Slot("duvar", "DUVAR BOYASI", "duvar", -1000, 450, 700)
            };
            RoomSlot Find(string id) => System.Array.Find(roomSlots, s => s.id == id);
            PetBed leftBed = Bed(Find("yatak_sol"), 550, 0.92f, false, new Vector2(140, 84), new Vector2(128, 84), new Vector2(140, 120));
            PetBed rightBed = Bed(Find("yatak_sag"), 502, 0.74f, false, new Vector2(84, 76), new Vector2(98, 68), new Vector2(106, 58));
            PetBed house = Bed(Find("yuva"), 492, 0.56f, true, Vector2.zero, Vector2.zero, Vector2.zero);
            var openDoor = WorldSprite("Acik Kapi", lobby, S("Backgrounds/door_open"), 95 + 85, 95 + 275, -900);
            openDoor.color = new Color(1, 1, 1, 0);
            var door = new GameObject("Giris Kapisi").AddComponent<ClinicDoor>();
            door.transform.SetParent(lobby);
            door.openDoor = openDoor;

            // --- 2D NavMesh: yüzey X ekseninde -90 derece, yani XY düzleminde
            var surface = new GameObject("NavMesh 2D").AddComponent<NavMeshSurface>();
            surface.transform.rotation = Quaternion.Euler(-90, 0, 0);
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.overrideVoxelSize = true;
            surface.voxelSize = 0.03f;
            surface.minRegionArea = 0.1f;
            var navigation = surface.gameObject.AddComponent<ClinicNavigation>();

            var floor = new GameObject("Zemin (Walkable)").AddComponent<BoxCollider>();
            floor.transform.SetParent(surface.transform);
            floor.transform.SetPositionAndRotation((Vector3)Px(800, 590) + Vector3.forward * 0.05f, Quaternion.identity);
            floor.size = new Vector3(16f, 3.4f, 0.1f);

            Transform blocks = new GameObject("Engeller (Not Walkable)").transform;
            blocks.SetParent(surface.transform);
            blocks.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var modifier = blocks.gameObject.AddComponent<NavMeshModifier>();
            modifier.overrideArea = true;
            modifier.area = 1;
            modifier.applyToChildren = true;

            Wall(blocks, "Sol Duvar", 60, 663, 465, 452, 2f, true);
            Block(blocks, "Arka Duvar", 420, 400, 1180, 456);
            Wall(blocks, "Sag Duvar", 1122, 452, 1295, 545, 1.5f, true);
            Wall(blocks, "Muayene Duvari", 1290, 543, 1620, 612, 2f, true);
            // Stili değişen eşya: Sade engel verilir, öbür stillerinki görselin kenar farkı kadar büyür ya da küçülür
            void Follow(string id, float x0, float y0, float x1, float y1)
            {
                RoomSlot slot = Find(id);
                slot.obstacle = Block(blocks, slot.title + " " + id, x0, y0, x1, y1);
                Rect Edges(RoomOption o) => new Rect(o.position - o.sprite.rect.size / 336f, o.sprite.rect.size / 168f);
                Rect plain = Edges(slot.options[0]);
                Vector2 low = Px(x0, y1), high = Px(x1, y0);
                foreach (RoomOption option in slot.options)
                {
                    Rect edges = Edges(option);
                    option.footprint = Rect.MinMaxRect(low.x + edges.xMin - plain.xMin, low.y + edges.yMin - plain.yMin,
                                                       high.x + edges.xMax - plain.xMax, high.y);
                }
            }
            Follow("koltuk_sol", 385, 420, 570, 498);
            Follow("yatak_sol", 292, 470, 434, 545);
            Block(blocks, "Su Sebili", 556, 420, 627, 464);
            Follow("koltuk_orta", 630, 420, 783, 474);
            Follow("yuva", 748, 420, 866, 490);
            Follow("kanepe", 836, 420, 1062, 470);
            Block(blocks, "Bitki", 1062, 420, 1172, 470);
            Follow("yatak_sag", 1062, 440, 1172, 500);
            Block(blocks, "Kedi Agaci", 1132, 498, 1233, 535);
            Block(blocks, "Bank", 1432, 480, 1620, 608);
            Block(blocks, "Giris Saksisi", -10, 560, 112, 770);
            Block(blocks, "Sag Kose", 1470, 600, 1620, 770);
            Wall(blocks, "Banko 1", -10, 752, 300, 678, 2f, false);
            Wall(blocks, "Banko 2", 300, 678, 560, 649, 2f, false);
            Wall(blocks, "Banko 3", 560, 649, 800, 641, 2f, false);
            Wall(blocks, "Banko 4", 800, 641, 1060, 651, 2f, false);
            Wall(blocks, "Banko 5", 1060, 651, 1370, 692, 2f, false);
            Wall(blocks, "Banko 6", 1370, 692, 1610, 748, 2f, false);

            // --- Hedef noktaları ve koltuklar
            Transform points = new GameObject("Hedef Noktalari").transform;
            Transform entrance = Point("Giris", points, 195, 625);
            Transform examDoor = Point("Muayene Kapisi", points, 1372, 590);
            Transform counter = Point("Banko Onu", points, 760, 622);
            Transform counterPet = Point("Banko Onu Hayvan", points, 875, 625);

            var seats = new GameObject("SeatManager").AddComponent<SeatManager>();
            seats.seats.Add(MakeSeat(seats.transform, "Kirmizi Koltuk", new Vector2(480, 488), new Vector2(490, 522), new Vector2(400, 562), leftBed));
            seats.seats.Add(MakeSeat(seats.transform, "Mavi Koltuk", new Vector2(705, 466), new Vector2(705, 498), new Vector2(806, 508), house));
            seats.seats.Add(MakeSeat(seats.transform, "Sari Koltuk", new Vector2(930, 462), new Vector2(925, 492), new Vector2(1045, 506), rightBed));

            // --- Prefab'lar
            AgentBody ownerBody = AgentPrefabRoot("Sahip", 1.9f, 40);
            ownerBody.gameObject.AddComponent<PatientAgent>();
            var ownerPrefab = PrefabUtility.SaveAsPrefabAsset(ownerBody.gameObject, Root + "Prefabs/Sahip.prefab").GetComponent<PatientAgent>();
            Object.DestroyImmediate(ownerBody.gameObject);

            AgentBody petBody = AgentPrefabRoot("Hayvan", 2.3f, 60);
            petBody.gameObject.AddComponent<PetFollower>();
            var petPrefab = PrefabUtility.SaveAsPrefabAsset(petBody.gameObject, Root + "Prefabs/Hayvan.prefab").GetComponent<PetFollower>();
            Object.DestroyImmediate(petBody.gameObject);

            // --- Sunum modu (NavMesh + rota çizimi)
            const string materialPath = Root + "Materials/NavDebug.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Sprites/Default"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            var navDebug = new GameObject("NavMesh Gosterimi", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<NavDebugView>();
            navDebug.GetComponent<MeshRenderer>().sharedMaterial = material;
            navDebug.lineMaterial = material;

            var ghost = WorldSprite("Yerlestirme Onizleme", null, null, 800, 600, 0);

            // --- Yöneticiler
            Transform managers = new GameObject("Yoneticiler").transform;
            T Manager<T>(string name) where T : Component
            {
                var go = new GameObject(name);
                go.transform.SetParent(managers);
                return go.AddComponent<T>();
            }
            var clinic = Manager<ClinicManager>("ClinicManager");
            var exam = Manager<ExamManager>("ExamManager");
            var treats = Manager<TreatManager>("TreatManager");
            var decor = Manager<DecorManager>("DecorManager");
            var room = Manager<RoomManager>("RoomManager");
            var ui = Manager<UIManager>("UIManager");
            seats.transform.SetParent(managers);

            clinic.seats = seats;
            clinic.exam = exam;
            clinic.treats = treats;
            clinic.decor = decor;
            clinic.room = room;
            clinic.ui = ui;
            clinic.door = door;
            clinic.entrance = entrance;
            clinic.examDoor = examDoor;
            clinic.counter = counter;
            clinic.counterPet = counterPet;
            clinic.ownerPrefab = ownerPrefab;
            clinic.petPrefab = petPrefab;
            clinic.owners = new[]
            {
                Character("kadin1", "Elif"), Character("kadin2", "Deniz"), Character("erkek1", "Can")
            };
            // Kedi, köpek ve tavşan patileri aynı hizada çizildi: yaralar da aynı yerde
            Vector2[] paw = { new Vector2(-52, 80), new Vector2(33, 99), new Vector2(112, -48) };
            clinic.pets = new[]
            {
                Pet(Character("kedi", "Kedi", true, Species.Kedi, true, "Miyav! Teşekkürler!"),
                    1, "kedi", new Vector2(36, 37), new Vector2(-79, -15), paw),
                Pet(Character("kopek", "Köpek", true, Species.Kopek, true, "Hav! Teşekkürler!"),
                    1, "kopek", new Vector2(48, 25), new Vector2(-88, -11), paw),
                Pet(Character("kus", "Kuş", true, Species.Kus, false, "Cik cik! Teşekkürler!"),
                    3, "kus", new Vector2(36, 56), new Vector2(-55, 44), new Vector2(-37, 103), new Vector2(52, 114), new Vector2(75, -4)),
                Pet(Character("tavsan", "Tavşan", true, Species.Tavsan, true, "Kıtır! Teşekkürler!"),
                    2, "tavsan", new Vector2(52, 37), new Vector2(-86, -70), paw)
            };
            // Karışık tüy parçaları: görselin yeri ve taranacak nokta
            Fur(clinic.pets[0], "kedi",
                Tangle("kedi1", new Vector2(1.2f, 167.0f), new Vector2(-4, 171)),
                Tangle("kedi2", new Vector2(1.8f, 43.8f), new Vector2(-11, 48)),
                Tangle("kedi3", new Vector2(-6.5f, -44.9f), new Vector2(5, -39)),
                Tangle("kedi4", new Vector2(-94.9f, -125.0f), new Vector2(-82, -132)),
                Tangle("kedi5", new Vector2(86.9f, -134.8f), new Vector2(76, -157)));
            Fur(clinic.pets[1], "kopek",
                Tangle("kopek1", new Vector2(-22.3f, 172.9f), new Vector2(-20, 173)),
                Tangle("kopek2", new Vector2(-62.8f, 40.8f), new Vector2(-59, 36)),
                Tangle("kopek3", new Vector2(88.1f, 19.9f), new Vector2(76, -12)),
                Tangle("kopek4", new Vector2(-90.8f, -145.8f), new Vector2(-62, -132)),
                Tangle("kopek5", new Vector2(107.1f, -150.3f), new Vector2(115, -172)));
            Fur(clinic.pets[3], "tavsan",
                Tangle("tavsan1", new Vector2(-57.1f, 49.4f), new Vector2(-49, 43)),
                Tangle("tavsan2", new Vector2(107.7f, 44.9f), new Vector2(109, 47)),
                Tangle("tavsan3", new Vector2(55.7f, -27.4f), new Vector2(51, -11)),
                Tangle("tavsan4", new Vector2(150.3f, -49.7f), new Vector2(150, -52)),
                Tangle("tavsan5", new Vector2(-18.2f, -114.9f), new Vector2(1, -99)));
            clinic.tools = new[]
            {
                Tool(ToolType.Cimbiz, "cimbiz", "Cımbız", "Kıymık & Bandaj", "Kıymıkları cımbızla çek, yaralara bant yapıştır.", 1, 0),
                Tool(ToolType.AtesOlcer, "ates_olcer", "Ateş Ölçer", "Ateş & Şurup", "Ateşini doğru anda ölç, şurubunu kaşıkla içir.", 2, 300),
                Tool(ToolType.Tarak, "tarak", "Tarak", "Tüy Bakımı", "Karışık tüyleri tarakla tek tek aç.", 1, 0),
                Tool(ToolType.Rontgen, "rontgen", "Röntgen", "Röntgen & Alçı", "Kırığı röntgende bul, alçıyı karıştırıp dök.", 3, 600)
            };
            Species[] furry = { Species.Kedi, Species.Kopek, Species.Tavsan };
            Species[] all = { Species.Kedi, Species.Kopek, Species.Kus, Species.Tavsan };
            clinic.cases = new[]
            {
                Case("Kiymik", "Kıymık / Yara",
                    "Bahçede oynarken patisine bir şey battı, basamıyor...",
                    "Hmm... Sanırım bu işe yaramadı, patisinde bir şey batmış gibi duruyor...", all,
                    ToolType.Cimbiz, "Artık basabiliyor! Çok teşekkürler!"),
                Case("SogukAlginligi", "Soğuk Algınlığı",
                    "Sabahtan beri çok halsiz, burnu sıcak ve hapşırıp duruyor...",
                    "Hmm... Hâlâ hapşırıyor. Belki önce ateşine bakmalıyız?", all,
                    ToolType.AtesOlcer, "Burnu serinledi bile! Çok teşekkürler!"),
                Case("TuyBakimi", "Tüy Bakımı",
                    "Tüyleri iyice birbirine girdi, şöyle güzelce bir taranmaya ihtiyacı var!",
                    "Hmm... Tüyleri hâlâ karmakarışık duruyor...", furry,
                    ToolType.Tarak, "Pırıl pırıl oldu! Çok teşekkürler!"),
                Case("Kirik", "Kırık Kanat",
                    "Pencereye çarptı, kanadını hiç açamıyor. Acaba kırık mı?",
                    "Hmm... Kanadını hâlâ oynatamıyor. İçine bakabilsek keşke...", new[] { Species.Kus },
                    ToolType.Rontgen, "Kanadı artık güvende! Çok teşekkürler!")
            };

            decor.clinic = clinic;
            decor.ui = ui;
            decor.navigation = navigation;
            decor.ghost = ghost;
            decor.items = new[]
            {
                Decor("bitki", "Saksı Bitkisi", 100, "Decor/bitki", 1.5f, new Vector2(0.5f, 0.25f), false),
                Decor("baskul", "Baskül", 200, "Decor/baskul", 1.35f, new Vector2(1.1f, 0.35f), false),
                Decor("koltuk", "Bekleme Koltuğu", 300, "Decor/koltuk_mavi", 2.0f, new Vector2(1.6f, 0.4f), true)
            };
            room.clinic = clinic;
            room.ui = ui;
            room.slots = roomSlots;
            room.navigation = navigation;
            room.sparkles = new SpriteRenderer[6];
            for (int i = 0; i < room.sparkles.Length; i++)
            {
                room.sparkles[i] = WorldSprite("Parilti" + (i + 1), room.transform, S("UI/icon_sparkle"), 800, 450, 1500);
                room.sparkles[i].color = Color.clear;
            }
            treats.clinic = clinic;
            treats.ui = ui;
            exam.ui = ui;
            exam.clinic = clinic;
            ui.navDebug = navDebug;

            BuildUI(camera, ui, exam, treats, decor, room);

            EditorSceneManager.SaveScene(scene, ScenePath);
            ProjectSetup.AddSceneToBuild();
        }

        // ================================================================== Arayüz yardımcıları

        static readonly Color Brown = new Color(0.40f, 0.22f, 0.13f);

        /// <summary>1600x900 tuvalde, merkezi (x, y) pikselinde olan boş bir kutu.</summary>
        static RectTransform Box(string name, Transform parent, float x, float y, float w, float h)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.sizeDelta = new Vector2(w, h);
            rect.anchoredPosition = new Vector2(x - 800f, 450f - y);
            return rect;
        }

        /// <summary>Üst nesnenin merkezine göre konumlanan kutu (y yukarı pozitif).</summary>
        static RectTransform Child(string name, Transform parent, float x, float y, float w, float h)
        {
            RectTransform rect = Box(name, parent, 800, 450, w, h);
            rect.anchoredPosition = new Vector2(x, y);
            return rect;
        }

        static Image Img(RectTransform rect, string sprite, bool raycast = false)
        {
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = S(sprite);
            image.raycastTarget = raycast;
            if (image.sprite.border.sqrMagnitude > 0)
            {
                image.type = Image.Type.Sliced;
                image.pixelsPerUnitMultiplier = 1.3f;
            }
            return image;
        }

        /// <summary>Görselin oranını koruyup genişliğe göre boyutlandırır.</summary>
        static RectTransform Pic(string name, Transform parent, string sprite, float x, float y, float w, bool raycast = false)
        {
            Sprite s = S(sprite);
            RectTransform rect = Box(name, parent, x, y, w, w * s.rect.height / s.rect.width);
            Img(rect, sprite, raycast);
            return rect;
        }

        static Text Label(RectTransform rect, string text, int size, Color color, TextAnchor anchor = TextAnchor.MiddleCenter, bool outline = false)
        {
            var t = rect.gameObject.AddComponent<Text>();
            t.font = font;
            t.text = text;
            t.fontSize = size;
            t.fontStyle = FontStyle.Bold;
            t.color = color;
            t.alignment = anchor;
            t.raycastTarget = false;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 10;
            t.resizeTextMaxSize = size;
            if (outline)
            {
                var o = rect.gameObject.AddComponent<Outline>();
                o.effectColor = Brown;
                o.effectDistance = new Vector2(2f, -2f);
            }
            return t;
        }

        static Button Btn(RectTransform rect, bool dimWhenOff = false)
        {
            var b = rect.gameObject.AddComponent<Button>();
            b.targetGraphic = rect.GetComponent<Image>();
            b.targetGraphic.raycastTarget = true;
            ColorBlock colors = b.colors;
            colors.highlightedColor = Color.white;
            colors.selectedColor = Color.white;
            colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
            colors.disabledColor = dimWhenOff ? new Color(0.7f, 0.7f, 0.7f, 0.65f) : Color.white;
            b.colors = colors;
            Navigation nav = b.navigation;
            nav.mode = Navigation.Mode.None;
            b.navigation = nav;
            return b;
        }

        static Button TextButton(string name, Transform parent, string panel, string text, float x, float y, float w, float h, out Text label)
        {
            RectTransform rect = Child(name, parent, x, y, w, h);
            Img(rect, panel, true);
            label = Label(Child("Yazi", rect, 0, 2, w - 36, h - 16), text, 28, Color.white, TextAnchor.MiddleCenter, true);
            return Btn(rect, true);
        }

        static Image Fill(Transform parent, float x, float y, float w, float h)
        {
            Image image = Img(Child("Dolum", parent, x, y, w, h), "UI/bar_fill");
            image.type = Image.Type.Filled;
            image.fillMethod = Image.FillMethod.Horizontal;
            image.fillAmount = 0f;
            return image;
        }

        static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        static GameObject Window(string name, Transform canvas, float w, float h, string title, out RectTransform panel, out Text titleText)
        {
            RectTransform root = Box(name, canvas, 800, 450, 1600, 900);
            Stretch(root);
            Image dim = Img(root, "UI/white", true);
            dim.color = new Color(0.25f, 0.13f, 0.07f, 0.55f);
            panel = Child("Panel", root, 0, 0, w, h);
            Img(panel, "UI/panel_cream", true);
            RectTransform header = Child("Baslik", panel, 0, h / 2f - 12f, Mathf.Min(w - 60f, 460f), 78);
            Img(header, "UI/panel_wood");
            titleText = Label(Child("Yazi", header, 0, 2, header.sizeDelta.x - 50, 60), title, 34, Color.white, TextAnchor.MiddleCenter, true);
            root.gameObject.SetActive(false);
            return root.gameObject;
        }

        // ================================================================== Arayüz

        static void BuildUI(Camera camera, UIManager ui, ExamManager exam, TreatManager treats, DecorManager decor, RoomManager roomManager)
        {
            var canvas = new GameObject("Kanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = 5f;
            canvas.sortingOrder = 2000;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = 1f;
            Transform c = canvas.transform;
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));

            // Klinik düzenlenirken eşyalara dokunmayı yakalayan görünmez katman (HUD butonlarının altında kalır)
            RectTransform touch = Box("Duzenleme Dokunma", c, 800, 450, 1600, 900);
            Img(touch, "UI/white", true).color = Color.clear;
            roomManager.pad = touch.gameObject.AddComponent<PlacementPad>();

            // ---------------------------------------------------------- Lobi HUD
            RectTransform hud = Box("Lobi HUD", c, 800, 450, 1600, 900);

            RectTransform day = Pic("Gun", hud, "UI/plate_day", 180, 85, 330);
            ui.dayText = Label(Child("GunYazi", day, 50, 33, 190, 46), "GÜN 1", 34, Color.white, TextAnchor.MiddleCenter, true);
            ui.levelText = Label(Child("Seviye", day, 5, -16, 96, 28), "Seviye 1", 20, Brown);
            RectTransform levelBack = Child("SeviyeCubuk", day, 100, -16, 86, 18);
            Img(levelBack, "UI/bar_fill").color = new Color(0.5f, 0.3f, 0.2f);
            levelBack.GetComponent<Image>().color = new Color(0.55f, 0.36f, 0.3f);
            ui.levelFill = Fill(levelBack, 0, 0, 82, 14);

            RectTransform dayGroup = Child("Gunduz Butonlari", hud, 0, 0, 1600, 900);
            ui.dayGroup = dayGroup.gameObject;
            RectTransform goal = Pic("Hedef", dayGroup, "UI/plate_goal", 800, 70, 345);
            ui.goalText = Label(Child("HedefYazi", goal, 25, 23, 240, 36), "HEDEF: 0/4 HASTA", 25, Brown);
            ui.goalFill = Fill(goal, -20, -18, 258, 23);
            ui.goalPercent = Label(Child("Yuzde", goal, -20, -18, 120, 26), "%0", 19, Color.white, TextAnchor.MiddleCenter, true);

            ui.pawsPlate = Pic("Pati Puani", hud, "UI/plate_paws", 1140, 62, 220);
            ui.pawsText = Label(Child("Puan", ui.pawsPlate, 32, 0, 125, 44), "0", 30, Color.white, TextAnchor.MiddleCenter, true);

            ui.settingsButton = Btn(Pic("Ayarlar", hud, "UI/btn_settings", 1540, 62, 72));
            ui.nextButton = Btn(Pic("Siradaki Hasta", dayGroup, "UI/btn_kapi", 1383, 334, 166));
            ui.nextButton.image.preserveAspect = true;
            ui.nextOn = S("UI/btn_kapi");
            ui.nextOff = S("UI/btn_next_off");
            ui.bookButton = Btn(Pic("Rehber", hud, "UI/btn_book", 95, 812, 112));
            RectTransform alert = Child("Yeni Arac Isareti", ui.bookButton.transform, 46, 48, 52, 52);
            Img(alert, "UI/icon_sparkle").preserveAspect = true;
            ui.guideAlert = alert.gameObject;

            // Ödül Ver!
            RectTransform treat = Box("Odul Ver", hud, 800, 735, 250, 92);
            Img(treat, "UI/panel_cream", true);
            Img(Child("Kurabiye", treat, 72, 0, 74, 40), "UI/cookie");
            Label(Child("Yazi", treat, -38, 0, 140, 50), "Ödül Ver!", 30, Brown);
            treats.treatButton = Btn(treat);
            treats.cookie = Child("Ucan Kurabiye", hud, 0, 0, 110, 59);
            Img(treats.cookie, "UI/cookie");

            // Konuşma balonu
            ui.sayBubble = Child("Balon", hud, 0, 0, 290, 112);
            Img(ui.sayBubble, "UI/bubble");
            ui.sayText = Label(Child("Yazi", ui.sayBubble, 0, 11, 250, 66), "", 24, Brown);
            ui.sayBubble.gameObject.SetActive(false);

            BuildRoomUI(c, roomManager);

            // ---------------------------------------------------------- Dekor yerleştirme
            RectTransform place = Box("Dekor Yerlestirme", c, 800, 450, 1600, 900);
            Stretch(place);
            Image padImage = Img(place, "UI/white", true);
            padImage.color = Color.clear;
            decor.pad = place.gameObject.AddComponent<PlacementPad>();
            decor.placementRoot = place.gameObject;
            decor.confirmButton = TextButton("Yerlestir", place, "UI/panel_green", "Yerleştir", -130, -370, 230, 84, out _);
            decor.cancelButton = TextButton("Iptal", place, "UI/panel_red", "İptal", 130, -370, 230, 84, out _);

            // ---------------------------------------------------------- Muayene odası
            RectTransform room = Box("Muayene Odasi", c, 800, 450, 1600, 900);
            exam.root = room.gameObject;
            Img(room, "Backgrounds/exam", true);
            exam.ownerImage = Img(Box("Sahip", room, 610, 800, 342, 520), "Characters/kadin1_big");
            exam.ownerImage.rectTransform.pivot = new Vector2(0.5f, 0f);
            RectTransform table = Box("Masa", room, 800, 742.5f, 1120, 315);
            Img(table, "Backgrounds/exam_table");
            exam.petImage = Img(Box("Hayvan", room, 850, 700, 270, 300), "Characters/kopek_big");
            exam.petImage.rectTransform.pivot = new Vector2(0.5f, 0f);
            exam.dropZone = Box("Birakma Alani", room, 840, 545, 400, 400);
            exam.questionMark = Img(Box("Soru", room, 1010, 420, 60, 93), "UI/icon_question");

            float[] slots = { 480.7f, 694, 907, 1120 };
            ToolData[] tools = exam.clinic.tools;
            exam.tools = new ToolCard[tools.Length];
            for (int i = 0; i < tools.Length; i++)
            {
                RectTransform cardRect = Box("Arac_" + tools[i].type, room, slots[i], 826, 180, 112);
                var card = cardRect.gameObject.AddComponent<ToolCard>();
                card.tool = tools[i].type;
                card.card = Img(cardRect, "UI/panel_cream", true);
                card.card.color = Color.clear;
                card.icon = Child("Ikon", cardRect, 0, 6, 112, 112);
                card.picture = Img(card.icon, "Tools/cimbiz");
                card.picture.sprite = tools[i].icon;
                card.picture.preserveAspect = true;
                Label(Child("Ad", cardRect, 0, -44, 160, 26), tools[i].displayName, 20, Color.white, TextAnchor.MiddleCenter, true);
                exam.tools[i] = card;
            }

            exam.bubble = Box("Diyalog", room, 1010, 175, 420, 160);
            Img(exam.bubble, "UI/bubble");
            exam.dialogue = Label(Child("Yazi", exam.bubble, 0, 12, 364, 108), "", 26, Brown);
            exam.correctBanner = Pic("Dogru Uygulama", room, "UI/banner_correct", 545, 150, 420);
            exam.wrongBanner = Pic("Yanlis Uygulama", room, "UI/banner_wrong", 545, 145, 430);
            exam.backButton = Btn(Pic("Geri Don", room, "UI/btn_back", 140, 66, 225), true);
            RectTransform treatment = Pic("Tedavi", room, "UI/plate_treatment", 1460, 88, 225);
            exam.progressText = Label(Child("Yazi", treatment, 0, 22, 180, 36), "Tedavi: 0/1", 25, Brown);
            exam.progressFill = Fill(treatment, 1, -18, 108, 17);
            exam.retryButton = Btn(Pic("Tekrar Dene", room, "UI/btn_retry", 1460, 180, 210));
            exam.stage = BuildMiniGames(room, ui);
            room.gameObject.SetActive(false);

            // ---------------------------------------------------------- Pencereler
            ui.infoWindow = Window("Bilgi Penceresi", c, 820, 470, "", out RectTransform info, out ui.infoTitle);
            ui.infoBody = Label(Child("Metin", info, 0, 20, 720, 270), "", 30, Brown);
            ui.infoBody.lineSpacing = 1.3f;
            ui.infoButton = TextButton("Tamam", info, "UI/panel_green", "TAMAM", 0, -172, 310, 84, out ui.infoButtonText);

            ui.guideWindow = Window("Tedavi Rehberi", c, 1270, 580, "TEDAVİ REHBERİ", out RectTransform guide, out _);
            ui.guideCards = new ToolShopCard[4];
            for (int i = 0; i < 4; i++)
            {
                RectTransform cardRect = Child("Kart" + (i + 1), guide, (i - 1.5f) * 300, -20, 280, 460);
                Img(cardRect, "UI/panel_cream");
                var card = cardRect.gameObject.AddComponent<ToolShopCard>();
                card.picture = Img(Child("Resim", cardRect, 0, 120, 170, 170), "Tools/cimbiz");
                card.picture.preserveAspect = true;
                card.title = Label(Child("Ad", cardRect, 0, 8, 250, 40), "", 27, Brown);
                card.howTo = Label(Child("Nasil", cardRect, 0, -68, 240, 100), "", 21, Brown);
                card.state = Label(Child("Durum", cardRect, 0, -170, 240, 50), "Açık", 25, new Color(0.28f, 0.5f, 0.2f));
                card.button = TextButton("Al", cardRect, "UI/panel_green", "0", 0, -170, 200, 78, out card.price);
                card.price.rectTransform.anchoredPosition = new Vector2(24, 2);
                card.price.rectTransform.sizeDelta = new Vector2(110, 60);
                Img(Child("Pati", card.button.transform, -54, 2, 46, 46), "UI/icon_coin");
                ui.guideCards[i] = card;
            }
            ui.guideClose = TextButton("Kapat", guide, "UI/panel_red", "X", 625, 280, 74, 74, out _);

            ui.settingsWindow = Window("Ayarlar Penceresi", c, 620, 480, "AYARLAR", out RectTransform settings, out _);
            ui.soundButton = TextButton("Ses", settings, "UI/panel_wood", "Ses: Açık", 0, 100, 470, 88, out ui.soundText);
            ui.navButton = TextButton("AI Rotalari", settings, "UI/panel_wood", "AI rotalarını göster", 0, -10, 470, 88, out ui.navText);
            ui.resetButton = TextButton("Sifirla", settings, "UI/panel_red", "Oyunu sıfırla", 0, -120, 470, 88, out ui.resetText);
            ui.settingsClose = TextButton("Kapat", settings, "UI/panel_red", "X", 300, 230, 74, 74, out _);

            // ---------------------------------------------------------- En üst katman
            ui.floatTemplate = Child("Puan Ucusu", c, 0, 0, 190, 76);
            Img(ui.floatTemplate, "UI/panel_wood");
            Img(Child("Pati", ui.floatTemplate, -52, 2, 50, 50), "UI/icon_coin");
            Label(Child("Yazi", ui.floatTemplate, 26, 2, 110, 54), "+150", 34, new Color(1f, 0.9f, 0.45f), TextAnchor.MiddleCenter, true);
            ui.floatTemplate.gameObject.SetActive(false);

            ui.effects = Child("Efektler", c, 0, 0, 0, 0);
            ui.burstSprites = new[] { S("UI/icon_hearts"), S("UI/icon_sparkle"), S("UI/icon_note"), S("UI/icon_heart") };

            ui.toast = Box("Bildirim", c, 800, 172, 640, 74);
            Img(ui.toast, "UI/panel_wood");
            ui.toastGroup = ui.toast.gameObject.AddComponent<CanvasGroup>();
            ui.toastGroup.blocksRaycasts = false;
            ui.toastText = Label(Child("Yazi", ui.toast, 0, 2, 590, 54), "", 27, Color.white, TextAnchor.MiddleCenter, true);
            ui.toast.gameObject.SetActive(false);

            RectTransform fade = Box("Karartma", c, 800, 450, 1600, 900);
            Stretch(fade);
            Img(fade, "UI/white", true).color = new Color(0.22f, 0.12f, 0.07f);
            ui.fader = fade.gameObject.AddComponent<CanvasGroup>();
            ui.fader.alpha = 1f;
        }

        // ================================================================== Klinik düzenleme

        static void BuildRoomUI(Transform c, RoomManager room)
        {
            RectTransform bar = Box("Duzenleme Cubugu", c, 800, 450, 1600, 900);
            room.bar = bar.gameObject;
            room.startButton = TextButton("Gunu Baslat", bar, "UI/panel_green", "GÜNÜ BAŞLAT", 0, 378, 380, 98, out Text start);
            start.resizeTextMaxSize = start.fontSize = 36;
            start.rectTransform.anchoredPosition = new Vector2(28, 2);
            start.rectTransform.sizeDelta = new Vector2(276, 70);
            Img(Child("Pati", room.startButton.transform, -144, 2, 54, 50), "UI/icon_paw").preserveAspect = true;
            RectTransform hint = Child("Ipucu", bar, 0, -412, 640, 58);
            Img(hint, "UI/panel_wood");
            Label(Child("Yazi", hint, 0, 2, 600, 44), "Değiştirmek istediğin eşyaya dokun!", 27, Color.white, TextAnchor.MiddleCenter, true);

            RectTransform root = Box("Mini Menu", c, 800, 450, 1600, 900);
            var popup = room.popup = root.gameObject.AddComponent<RoomPopup>();
            RectTransform panel = popup.panel = Child("Panel", root, 0, 0, 600, 323);
            Img(panel, "UI/menu_panel", true);
            popup.arrow = Child("Ok", panel, 0, -165, 46, 28);
            Img(popup.arrow, "UI/menu_ok");
            popup.icon = Img(Child("Ikon", panel, -215, 129, 52, 44), "UI/menu_ikon_masa");
            popup.icon.preserveAspect = true;
            popup.title = Label(Child("Baslik", panel, 0, 128, 360, 44), "", 29, Brown);
            RectTransform close = Child("Kapat", panel, 262, 129, 60, 52);
            Img(close, "UI/white").color = Color.clear;
            Label(Child("Yazi", close, 0, 0, 50, 46), "X", 32, new Color(0.62f, 0.42f, 0.29f));
            popup.closeButton = Btn(close);

            popup.cards = new RoomCard[3];
            for (int i = 0; i < 3; i++)
            {
                RectTransform rect = Child("Kart" + (i + 1), panel, (i - 1) * 188, -31, 176, 235);
                var card = popup.cards[i] = rect.gameObject.AddComponent<RoomCard>();
                card.frame = Img(rect, "UI/menu_kart", true);
                card.normalFrame = S("UI/menu_kart");
                card.activeFrame = S("UI/menu_kart_secili");
                card.button = Btn(rect);
                card.picture = Img(Child("Resim", rect, 0, 51, 146, 106), "UI/white");
                card.picture.preserveAspect = true;
                card.title = Label(Child("Ad", rect, 0, -23, 150, 30), "", 24, Brown);
                RectTransform price = Child("Fiyat", rect, 0, -51, 150, 30);
                card.priceRow = price.gameObject;
                Img(Child("Pati", price, -36, 0, 28, 28), "UI/icon_coin");
                card.price = Label(Child("Yazi", price, 22, 0, 84, 30), "", 24, Brown, TextAnchor.MiddleLeft);
                card.owned = Label(Child("Durum", rect, 0, -54, 150, 28), "", 20, new Color(0.28f, 0.5f, 0.2f));
                RectTransform buy = Child("Satin Al", rect, 0, -88, 146, 40);
                Image buyImage = Img(buy, "UI/panel_green");
                buyImage.pixelsPerUnitMultiplier = 2.2f;
                Label(Child("Yazi", buy, 0, 1, 130, 32), "SATIN AL", 21, Color.white, TextAnchor.MiddleCenter, true);
                card.buyTag = buy.gameObject;
                RectTransform ribbon = Child("Secili", rect, 57, 87, 80, 82);
                Img(ribbon, "UI/menu_secili").preserveAspect = true;
                card.selectedRibbon = ribbon.gameObject;
            }
        }

        // ================================================================== Mini oyunlar

        static Image NaturalImage(string name, Transform parent, string sprite, float x, float y, float scale = 1f)
        {
            Vector2 size = S(sprite).rect.size / TouchItem.ArtScale * scale;
            return Img(Child(name, parent, x, y, size.x, size.y), sprite);
        }

        static TouchItem Touch(Image image, RectTransform frame, bool ghost)
        {
            var item = image.gameObject.AddComponent<TouchItem>();
            item.image = image;
            item.space = frame;
            if (ghost)
            {
                item.ghost = Img(Child(image.name + " (elde)", frame, 0, 0, 100, 100), "UI/white");
                item.ghost.gameObject.SetActive(false);
            }
            return item;
        }

        static T Game<T>(string name, RectTransform world, ToolType tool) where T : MiniGame
        {
            var game = Child(name, world, 0, 0, 0, 0).gameObject.AddComponent<T>();
            game.tool = tool;
            game.gameObject.SetActive(false);
            return game;
        }

        static MiniGameStage BuildMiniGames(RectTransform room, UIManager ui)
        {
            const string M = "MiniGame/";
            RectTransform root = Box("Mini Oyun Sahnesi", room, 800, 450, 1600, 900);
            Img(root, M + "arkaplan", true);
            var stage = new GameObject("MiniGameStage").AddComponent<MiniGameStage>();
            stage.transform.SetParent(ui.transform.parent);
            stage.ui = ui;
            stage.root = root.gameObject;
            RectTransform frame = stage.frame = Box("Cerceve", root, 800, 450.6f, 529.8f, 531f);

            RectTransform world = stage.world = Child("Dunya", frame, 0, 0, 529.8f, 531f);
            stage.scene = NaturalImage("Sahne", world, M + "pati_kedi", 0, 0);
            stage.sceneFade = NaturalImage("Sahne Gecisi", world, M + "pati_kedi", 0, 0);
            stage.sceneFade.gameObject.SetActive(false);

            Image tapArea = Img(Child("Dokunma Alani", world, 0, 0, 529.8f, 531f), "UI/white");
            tapArea.color = Color.clear;
            stage.frameTap = Touch(tapArea, frame, false);
            stage.frameTap.pulses = false;

            // --- Kıymık & Bandaj
            var splinter = Game<SplinterGame>("Kiymik ve Bandaj", world, ToolType.Cimbiz);
            splinter.tweezersTray = S(M + "tepsi_cimbiz");
            splinter.bandTray = S(M + "tepsi_bant");
            splinter.tweezers = S(M + "cimbiz");
            splinter.band = S(M + "bant");
            splinter.tweezersTip = new Vector2(-76, 96);
            splinter.splinterOffsets = new[] { new Vector2(-9, 27), new Vector2(-5.5f, 33), new Vector2(19, -13) };
            splinter.wounds = new Image[3];
            splinter.splinters = new Image[3];
            splinter.bands = new Image[3];
            for (int i = 0; i < 3; i++) splinter.wounds[i] = NaturalImage("Yara" + (i + 1), splinter.transform, M + "yara", 0, 0, 0.8f);
            for (int i = 0; i < 3; i++) splinter.bands[i] = NaturalImage("Bant" + (i + 1), splinter.transform, M + "bant", 0, 0, 0.3f);
            for (int i = 0; i < 3; i++) splinter.splinters[i] = NaturalImage("Kiymik" + (i + 1), splinter.transform, M + "kiymik" + (i + 1), 0, 0, 1.4f);

            // --- Ateş & Şurup
            var fever = Game<FeverGame>("Ates ve Surup", world, ToolType.AtesOlcer);
            fever.thermometerTray = S(M + "tepsi_derece");
            fever.syrupClosed = S(M + "tepsi_surup");
            fever.syrupOpen = S(M + "tepsi_surup_acik");
            fever.syrupPouring = S(M + "tepsi_surup_dokme");
            fever.syrupFull = S(M + "tepsi_surup_dolu");
            fever.syrupNoSpoon = S(M + "tepsi_surup_kasiksiz");
            fever.thermometer = S(M + "derece");
            fever.thermometerTip = new Vector2(-90, 56);
            fever.spoon = S(M + "kasik_dolu");
            fever.spoonTip = new Vector2(60, -18);
            fever.bar = NaturalImage("Zamanlama Bari", fever.transform, M + "bar", 0, 208).rectTransform;
            fever.marker = Child("Ibre", fever.bar, 0, 0, 27, 61);
            Img(fever.marker, M + "bar_ibre");

            // --- Röntgen & Alçı
            var fracture = Game<FractureGame>("Rontgen ve Alci", world, ToolType.Rontgen);
            fracture.xrayTray = S(M + "tepsi_rontgen");
            fracture.plasterTray = S(M + "tepsi_alci");
            fracture.xrayDevice = S(M + "rontgen");
            fracture.wing = S(M + "kanat");
            fracture.wingXray = S(M + "kanat_rontgen");
            fracture.wingPouring = S(M + "kanat_dokme");
            fracture.wingBandaged = S(M + "kanat_sargili");
            fracture.fractureSpot = new Vector2(-54, -8);
            fracture.bowlEmpty = S(M + "kase_bos");
            fracture.bowlPowder = S(M + "kase_toz");
            fracture.bowlMixed = S(M + "kase_karisim");
            // Yerler orijinal çizimdeki piksellerden (tuval koordinatı - çerçeve merkezi)
            fracture.powder = Touch(NaturalImage("Alci Tozu", fracture.transform, M + "alci_tozu", 628.9f - 800, 450.6f - 720.8f), frame, false);
            fracture.bowl = Touch(NaturalImage("Kase", fracture.transform, M + "kase_bos", 0.3f, 450.6f - 732.1f), frame, true);
            fracture.spoon = Touch(NaturalImage("Kasik", fracture.transform, M + "alci_kasigi", 975.9f - 800, 450.6f - 725.6f), frame, false);
            fracture.powderPouring = NaturalImage("Toz Dokme", fracture.transform, M + "toz_dokme", 742.6f - 800, 450.6f - 657.1f);
            fracture.stirring = NaturalImage("Karistirma", fracture.transform, M + "karistirma", 9.5f, 450.6f - 693.5f);

            // --- Tüy Bakımı
            var comb = Game<CombGame>("Tuy Bakimi", world, ToolType.Tarak);
            comb.brushTray = S(M + "tepsi_tarak");
            comb.emptyTray = S(M + "tepsi_tarak_bos");
            comb.brush = S(M + "tarak");
            comb.brushTip = new Vector2(-42, -18);
            comb.pieces = new Image[5];
            for (int i = 0; i < 5; i++) comb.pieces[i] = NaturalImage("Karisik Tuy" + (i + 1), comb.transform, M + "tuy_kedi" + (i + 1), 0, 0);
            comb.hint = Img(Child("Ipucu", comb.transform, 0, 0, 78, 78), "UI/icon_sparkle");
            comb.hint.preserveAspect = true;

            stage.games = new MiniGame[] { splinter, fever, fracture, comb };

            // --- "Bulundu!" efekti
            stage.flash = Img(Child("Parlama", world, 0, 0, 529.8f, 531f), "UI/white");
            stage.ring = Img(Child("Halka", world, 0, 0, 150, 150), "UI/halka");
            stage.label = Child("Etiket", world, 0, 0, 270, 66);
            Img(stage.label, "UI/panel_green");
            stage.label.gameObject.AddComponent<Canvas>();
            stage.labelGood = S("UI/panel_green");
            stage.labelBad = S("UI/panel_red");
            stage.labelText = Label(Child("Yazi", stage.label, 0, 2, 236, 48), "", 28, Color.white, TextAnchor.MiddleCenter, true);

            // --- Tepsiler: görsel boyu değişse de alt kenar sabit kalsın diye pivot altta
            Image top = NaturalImage("Ust Tepsi", frame, M + "tepsi_cimbiz", 432.7f, 11.9f);
            Image bottom = NaturalImage("Alt Tepsi", frame, M + "tepsi_bant", 432.7f, -123.8f);
            top.rectTransform.pivot = bottom.rectTransform.pivot = new Vector2(0.5f, 0f);
            stage.topTray = Touch(top, frame, true);
            stage.bottomTray = Touch(bottom, frame, true);
            splinter.emptyTray = fever.emptyTray = fracture.emptyTray = S(M + "tepsi_bos");

            stage.banner = Box("Yonerge", root, 800, 84, 800, 82);
            Img(stage.banner, "UI/panel_wood");
            stage.instruction = Label(Child("Yazi", stage.banner, 0, 2, 740, 58), "", 31, Color.white, TextAnchor.MiddleCenter, true);
            root.gameObject.SetActive(false);
            return stage;
        }
    }
}
