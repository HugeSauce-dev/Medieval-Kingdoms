#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MedievalKingdoms;

public static class PrototypeSceneBuilder
{
    private const int Resolution = 129;
    private const float WorldSize = 120f;
    private static Transform environmentRoot;

    [MenuItem("Medieval Kingdoms/Build Prototype Scene")]
    public static void Build()
    {
        Random.InitState(7341);
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        EnsureAssetFolder("Assets/MedievalKingdoms");
        EnsureAssetFolder("Assets/MedievalKingdoms/Scenes");
        environmentRoot = new GameObject("World Environment").transform;

        Terrain terrain = CreateTerrain();
        CreateLightingAndAtmosphere();
        CreatePath(terrain);
        CreateRiver(terrain);
        CreateForest(terrain);
        CreateRocksAndGroundDetails(terrain);
        CreateMedievalSettlement(terrain);

        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.transform.position = new Vector3(0f, terrain.SampleHeight(Vector3.zero) + 1.05f, 0f);
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
        player.AddComponent<CharacterController>();
        player.AddComponent<Health>();
        ThirdPersonPlayerController playerController = player.AddComponent<ThirdPersonPlayerController>();

        GameObject pivot = new GameObject("Camera Pivot");
        pivot.transform.SetParent(player.transform);
        pivot.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        Camera cam = Camera.main;
        cam.transform.SetParent(pivot.transform);
        cam.transform.localPosition = new Vector3(0f, 1.2f, -4.5f);
        cam.transform.localRotation = Quaternion.identity;
        SerializedObject controller = new SerializedObject(playerController);
        controller.FindProperty("cameraPivot").objectReferenceValue = pivot.transform;
        controller.ApplyModifiedPropertiesWithoutUndo();

        Vector3 monsterPosition = new Vector3(8f, 0f, 10f);
        monsterPosition.y = terrain.SampleHeight(monsterPosition) + 1f;
        GameObject monster = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        monster.name = "Forest Monster";
        monster.transform.position = monsterPosition;
        monster.GetComponent<Renderer>().sharedMaterial = MakeMaterial("Monster Hide", new Color(0.24f, 0.075f, 0.055f), 0.05f);
        Object.DestroyImmediate(monster.GetComponent<CapsuleCollider>());
        monster.AddComponent<CharacterController>();
        monster.AddComponent<Health>();
        monster.AddComponent<MonsterAI>();

        EditorSceneManager.SaveScene(scene, "Assets/MedievalKingdoms/Scenes/PrototypeForest.unity");
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;
        EditorUtility.DisplayDialog("Medieval Kingdoms", "A new rolling forest test world has been generated. Press Play to explore.", "OK");
    }

    private static void EnsureAssetFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path)) return;
        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\\\", "/");
        string folder = System.IO.Path.GetFileName(path);
        if (!AssetDatabase.IsValidFolder(parent)) EnsureAssetFolder(parent);
        AssetDatabase.CreateFolder(parent, folder);
    }

    private static Terrain CreateTerrain()
    {
        TerrainData data = new TerrainData();
        data.heightmapResolution = Resolution;
        data.size = new Vector3(WorldSize, 34f, WorldSize);
        float[,] heights = new float[Resolution, Resolution];
        for (int z = 0; z < Resolution; z++)
        for (int x = 0; x < Resolution; x++)
        {
            float nx = x / (float)(Resolution - 1);
            float nz = z / (float)(Resolution - 1);
            float broad = Mathf.PerlinNoise(nx * 2.8f + 2.1f, nz * 2.8f + 7.3f);
            float detail = Mathf.PerlinNoise(nx * 9.5f + 18f, nz * 9.5f + 4f);
            float hills = Mathf.Pow(Mathf.Max(0f, broad - 0.34f), 1.35f) * 0.15f;
            float wx = (nx - 0.5f) * WorldSize;
            float wz = (nz - 0.5f) * WorldSize;
            float ridgeA = Mathf.Exp(-((wx + 43f) * (wx + 43f) / 210f + (wz - 12f) * (wz - 12f) / 900f)) * 0.68f;
            float ridgeB = Mathf.Exp(-((wx - 42f) * (wx - 42f) / 260f + (wz + 20f) * (wz + 20f) / 1200f)) * 0.56f;
            float ridgeC = Mathf.Exp(-((wx - 2f) * (wx - 2f) / 500f + (wz - 51f) * (wz - 51f) / 260f)) * 0.42f;
            float mountains = Mathf.Max(ridgeA, Mathf.Max(ridgeB, ridgeC));
            heights[z, x] = Mathf.Clamp01(0.018f + hills + mountains + (detail - 0.5f) * 0.018f);
        }
        data.SetHeights(0, 0, heights);
        Terrain terrain = Terrain.CreateTerrainGameObject(data).GetComponent<Terrain>();
        terrain.name = "Rolling Forest Terrain";
        terrain.transform.position = new Vector3(-WorldSize * 0.5f, 0f, -WorldSize * 0.5f);
        terrain.heightmapPixelError = 5f;
        terrain.basemapDistance = 500f;
        terrain.drawInstanced = true;

        TerrainLayer grass = CreateTerrainLayer("Grass", new Color(0.22f, 0.31f, 0.15f), 0.07f, 16f);
        TerrainLayer soil = CreateTerrainLayer("Soil", new Color(0.30f, 0.22f, 0.13f), 0.11f, 12f);
        TerrainLayer rock = CreateTerrainLayer("Mountain Rock", new Color(0.34f, 0.35f, 0.32f), 0.16f, 10f);
        data.terrainLayers = new[] { grass, soil, rock };
        int alphaRes = data.alphamapResolution;
        float[,,] splat = new float[alphaRes, alphaRes, 3];
        for (int z = 0; z < alphaRes; z++)
        for (int x = 0; x < alphaRes; x++)
        {
            float nx = x / (float)(alphaRes - 1);
            float nz = z / (float)(alphaRes - 1);
            float steep = data.GetSteepness(nx, nz) / 90f;
            float height = data.GetHeight(Mathf.RoundToInt(nz * (Resolution - 1)), Mathf.RoundToInt(nx * (Resolution - 1))) / data.size.y;
            float dirt = Mathf.Clamp01(1f - steep * 5f) * (Mathf.PerlinNoise(nx * 18f, nz * 18f) > 0.63f ? 0.48f : 0.12f);
            float stone = Mathf.Clamp01(steep * 1.7f + Mathf.InverseLerp(0.34f, 0.72f, height) * 0.75f);
            float grassWeight = Mathf.Max(0.02f, 1f - dirt - stone);
            float total = grassWeight + dirt + stone;
            splat[z, x, 0] = grassWeight / total;
            splat[z, x, 1] = dirt / total;
            splat[z, x, 2] = stone / total;
        }
        data.SetAlphamaps(0, 0, splat);
        return terrain;
    }

    private static TerrainLayer CreateTerrainLayer(string name, Color tint, float noiseStrength, float tile)
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, true);
        texture.name = "Procedural " + name + " Albedo";
        texture.wrapMode = TextureWrapMode.Repeat;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = (Mathf.PerlinNoise(x * 0.085f + tile, y * 0.085f) - 0.5f) * noiseStrength;
            float grain = Random.Range(-0.025f, 0.025f);
            texture.SetPixel(x, y, new Color(Mathf.Clamp01(tint.r + n + grain), Mathf.Clamp01(tint.g + n + grain), Mathf.Clamp01(tint.b + n + grain)));
        }
        texture.Apply(true, false);
        string texturePath = "Assets/MedievalKingdoms/Scenes/" + name + "Albedo.asset";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath) != null) AssetDatabase.DeleteAsset(texturePath);
        AssetDatabase.CreateAsset(texture, texturePath);
        TerrainLayer layer = new TerrainLayer();
        layer.name = name + " Terrain Layer";
        layer.diffuseTexture = texture;
        layer.tileSize = new Vector2(tile, tile);
        string layerPath = "Assets/MedievalKingdoms/Scenes/" + name + ".terrainlayer";
        if (AssetDatabase.LoadAssetAtPath<TerrainLayer>(layerPath) != null) AssetDatabase.DeleteAsset(layerPath);
        AssetDatabase.CreateAsset(layer, layerPath);
        return layer;
    }

    private static void CreateLightingAndAtmosphere()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.48f, 0.58f, 0.68f);
        RenderSettings.ambientEquatorColor = new Color(0.32f, 0.38f, 0.29f);
        RenderSettings.ambientGroundColor = new Color(0.16f, 0.14f, 0.11f);
        RenderSettings.fog = true;
        RenderSettings.fogColor = new Color(0.62f, 0.69f, 0.66f);
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.0032f;

        GameObject sunObject = new GameObject("Golden Hour Sun");
        Light sun = sunObject.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.color = new Color(1f, 0.86f, 0.68f);
        sun.intensity = 1.25f;
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.8f;
        sunObject.transform.rotation = Quaternion.Euler(42f, -32f, 0f);
        RenderSettings.sun = sun;

        GameObject fillObject = new GameObject("Cool Sky Fill");
        Light fill = fillObject.AddComponent<Light>();
        fill.type = LightType.Directional;
        fill.color = new Color(0.55f, 0.68f, 0.85f);
        fill.intensity = 0.22f;
        fill.shadows = LightShadows.None;
        fillObject.transform.rotation = Quaternion.Euler(25f, 145f, 0f);
    }

    private static void CreatePath(Terrain terrain)
    {
        Material pathMat = MakeMaterial("Worn Earth Path", new Color(0.29f, 0.22f, 0.14f), 0f);
        for (int i = 0; i < 34; i++)
        {
            float z = -48f + i * 2.9f;
            float x = Mathf.Sin(i * 0.16f) * 5f;
            Vector3 p = new Vector3(x, 0f, z);
            p.y = terrain.SampleHeight(p) + 0.035f;
            GameObject section = GameObject.CreatePrimitive(PrimitiveType.Cube);
            section.name = "Winding Dirt Trail";
            section.transform.SetParent(environmentRoot);
            section.transform.position = p;
            section.transform.rotation = Quaternion.Euler(0f, Mathf.Sin(i * 0.16f) * 12f, 0f);
            section.transform.localScale = new Vector3(4.2f, 0.07f, 3.2f);
            section.GetComponent<Renderer>().sharedMaterial = pathMat;
            Object.DestroyImmediate(section.GetComponent<Collider>());
        }
    }

    private static void CreateForest(Terrain terrain)
    {
        Material bark = MakeMaterial("Pine Bark", new Color(0.22f, 0.13f, 0.075f), 0f);
        Material leafDark = MakeMaterial("Deep Evergreen", new Color(0.045f, 0.16f, 0.085f), 0f);
        Material leafLight = MakeMaterial("Evergreen Tips", new Color(0.085f, 0.25f, 0.12f), 0f);
        for (int i = 0; i < 115; i++)
        {
            Vector3 p = new Vector3(Random.Range(-55f, 55f), 0f, Random.Range(-55f, 55f));
            if (new Vector2(p.x, p.z).magnitude < 10f) continue;
            if (Mathf.Abs(p.x - Mathf.Sin((p.z + 48f) / 2.9f * 0.16f) * 5f) < 4.5f) continue;
            p.y = terrain.SampleHeight(p);
            float scale = Random.Range(0.78f, 1.35f);
            float height = Random.Range(5.5f, 8.5f) * scale;
            GameObject trunk = CreateTaperedTrunk(p, height * 0.58f, scale);
            trunk.transform.SetParent(environmentRoot);
            trunk.GetComponent<Renderer>().sharedMaterial = bark;
            for (int tier = 0; tier < 4; tier++)
            {
                float t = tier / 3f;
                float radius = Mathf.Lerp(2.25f, 0.45f, t) * scale;
                float crownHeight = Mathf.Lerp(3.6f, 2.0f, t) * scale;
                Vector3 crownPos = p + Vector3.up * (height * (0.38f + t * 0.43f));
                GameObject crown = CreateCone("Detailed Pine Foliage", crownPos, radius, crownHeight);
                crown.transform.SetParent(environmentRoot);
                crown.transform.rotation = Quaternion.Euler(Random.Range(-3f, 3f), Random.Range(0f, 360f), Random.Range(-3f, 3f));
                crown.GetComponent<Renderer>().sharedMaterial = (tier % 2 == 0) ? leafDark : leafLight;
            }
        }
    }

    private static GameObject CreateTaperedTrunk(Vector3 ground, float height, float scale)
    {
        const int sides = 9;
        Vector3[] vertices = new Vector3[sides * 2];
        int[] triangles = new int[sides * 6];
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            float wobble = 1f + Mathf.Sin(i * 12.7f) * 0.06f;
            vertices[i] = new Vector3(Mathf.Cos(a) * 0.34f * scale * wobble, 0f, Mathf.Sin(a) * 0.34f * scale * wobble);
            vertices[i + sides] = new Vector3(Mathf.Cos(a) * 0.20f * scale, height, Mathf.Sin(a) * 0.20f * scale);
            int k = i * 6;
            int next = (i + 1) % sides;
            triangles[k] = i; triangles[k + 1] = next; triangles[k + 2] = i + sides;
            triangles[k + 3] = next; triangles[k + 4] = next + sides; triangles[k + 5] = i + sides;
        }
        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        GameObject go = new GameObject("Tapered Pine Trunk");
        go.transform.position = ground;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>();
        return go;
    }

    private static void CreateRocksAndGroundDetails(Terrain terrain)
    {
        Material rockMat = MakeMaterial("Mossy Slate", new Color(0.28f, 0.31f, 0.27f), 0.12f);
        Material grassMat = MakeMaterial("Wild Grass", new Color(0.22f, 0.34f, 0.13f), 0f);
        Material flowerMat = MakeMaterial("Heather Flowers", new Color(0.55f, 0.32f, 0.42f), 0f);
        for (int i = 0; i < 75; i++)
        {
            Vector3 p = new Vector3(Random.Range(-55f, 55f), 0f, Random.Range(-55f, 55f));
            p.y = terrain.SampleHeight(p);
            GameObject rock = CreateRockMesh("Weathered Mossy Boulder");
            rock.transform.SetParent(environmentRoot);
            rock.transform.position = p + Vector3.up * Random.Range(0.25f, 0.55f);
            rock.transform.rotation = Random.rotation;
            rock.transform.localScale = new Vector3(Random.Range(0.65f, 1.5f), Random.Range(0.45f, 0.95f), Random.Range(0.65f, 1.25f));
            rock.GetComponent<Renderer>().sharedMaterial = rockMat;

            if (i % 2 == 0)
            {
                GameObject tuft = new GameObject("Wild Grass Tuft");
                tuft.transform.SetParent(environmentRoot);
                tuft.transform.position = p;
                for (int blade = 0; blade < 3; blade++)
                {
                    GameObject leaf = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    leaf.transform.SetParent(tuft.transform);
                    leaf.transform.localPosition = new Vector3(Random.Range(-0.12f, 0.12f), 0.28f, Random.Range(-0.12f, 0.12f));
                    leaf.transform.localRotation = Quaternion.Euler(Random.Range(-12f, 12f), blade * 60f, Random.Range(-22f, 22f));
                    leaf.transform.localScale = new Vector3(0.07f, 0.55f, 0.045f);
                    leaf.GetComponent<Renderer>().sharedMaterial = (i % 6 == 0) ? flowerMat : grassMat;
                    Object.DestroyImmediate(leaf.GetComponent<Collider>());
                }
            }
        }
    }

    private static GameObject CreateRockMesh(string name)
    {
        const int rings = 8;
        const int sides = 12;
        Vector3[] vertices = new Vector3[(rings + 1) * sides];
        int[] triangles = new int[rings * sides * 6];
        for (int ring = 0; ring <= rings; ring++)
        {
            float v = ring / (float)rings;
            float phi = v * Mathf.PI;
            for (int side = 0; side < sides; side++)
            {
                float theta = side / (float)sides * Mathf.PI * 2f;
                float n = Mathf.PerlinNoise(Mathf.Cos(theta) * 2.7f + 4f, Mathf.Sin(phi) * 2.7f + Mathf.Sin(theta) * 3.1f);
                float r = Mathf.Sin(phi) * (0.82f + n * 0.28f);
                float y = Mathf.Cos(phi) * (0.76f + n * 0.16f);
                vertices[ring * sides + side] = new Vector3(Mathf.Cos(theta) * r, y, Mathf.Sin(theta) * r);
            }
        }
        int tri = 0;
        for (int ring = 0; ring < rings; ring++)
        for (int side = 0; side < sides; side++)
        {
            int a = ring * sides + side;
            int b = ring * sides + (side + 1) % sides;
            int d = (ring + 1) * sides + side;
            int e = (ring + 1) * sides + (side + 1) % sides;
            triangles[tri++] = a; triangles[tri++] = b; triangles[tri++] = d;
            triangles[tri++] = b; triangles[tri++] = e; triangles[tri++] = d;
        }
        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        GameObject go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>();
        return go;
    }

    private static void CreateRiver(Terrain terrain)
    {
        Material water = MakeMaterial("River Water", new Color(0.10f, 0.28f, 0.34f), 0.55f);
        if (water.HasProperty("_Smoothness")) water.SetFloat("_Smoothness", 0.88f);
        const int segments = 48;
        Vector3[] vertices = new Vector3[(segments + 1) * 2];
        int[] triangles = new int[segments * 6];
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            float z = -58f + t * 116f;
            float x = 25f + Mathf.Sin(t * Mathf.PI * 2.4f) * 8f;
            Vector3 center = new Vector3(x, 0f, z);
            float y = terrain.SampleHeight(center) - 0.22f;
            vertices[i * 2] = new Vector3(x - 2.2f, y, z);
            vertices[i * 2 + 1] = new Vector3(x + 2.2f, y, z);
            if (i < segments)
            {
                int k = i * 6;
                int v = i * 2;
                triangles[k] = v; triangles[k + 1] = v + 2; triangles[k + 2] = v + 1;
                triangles[k + 3] = v + 1; triangles[k + 4] = v + 2; triangles[k + 5] = v + 3;
            }
        }
        Mesh mesh = new Mesh();
        mesh.name = "Winding River Mesh";
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        GameObject river = new GameObject("Winding River");
        river.transform.SetParent(environmentRoot);
        river.AddComponent<MeshFilter>().sharedMesh = mesh;
        river.AddComponent<MeshRenderer>().sharedMaterial = water;
    }

    private static void CreateMedievalSettlement(Terrain terrain)
    {
        Material plaster = MakeMaterial("Hand Finished Lime Plaster", new Color(0.69f, 0.60f, 0.44f), 0f);
        Material timber = MakeMaterial("Aged Structural Oak", new Color(0.15f, 0.075f, 0.035f), 0f);
        Material roof = MakeMaterial("Hand Laid Clay Roof Tiles", new Color(0.31f, 0.105f, 0.065f), 0f);
        Material roofAlt = MakeMaterial("Weathered Roof Tile Variation", new Color(0.39f, 0.15f, 0.085f), 0f);
        Material stone = MakeMaterial("Cut Limestone Foundation", new Color(0.39f, 0.38f, 0.33f), 0f);
        Material stoneDark = MakeMaterial("Deep Stone Joint", new Color(0.23f, 0.23f, 0.20f), 0f);
        Material glass = MakeMaterial("Old Leaded Window Glass", new Color(0.12f, 0.20f, 0.22f), 0.25f);
        Material iron = MakeMaterial("Forged Black Iron", new Color(0.075f, 0.085f, 0.08f), 0.72f);
        Material doorWood = MakeMaterial("Oak Plank Doors", new Color(0.22f, 0.105f, 0.045f), 0f);
        Vector3 village = new Vector3(-19f, 0f, -18f);
        village.y = terrain.SampleHeight(village);

        for (int i = 0; i < 5; i++)
        {
            Vector3 p = village + new Vector3((i % 3) * 9f - 8f, 0f, (i / 3) * 10f);
            p.y = terrain.SampleHeight(p);
            float w = Random.Range(4.8f, 5.8f);
            float d = Random.Range(4.8f, 5.8f);
            float wallH = Random.Range(3.15f, 3.65f);
            float eaveY = 0.72f + wallH;
            float roofRise = Random.Range(1.65f, 2.0f);
            float frontZ = -d * 0.5f - 0.075f;

            // Raised stone plinth, visible corner blocks and limewashed wall mass.
            CreateBlock("Raised Cottage Plinth", p + Vector3.up * 0.34f, new Vector3(w + 0.42f, 0.68f, d + 0.42f), stone);
            for (int course = 0; course < 2; course++)
            {
                float y = 0.18f + course * 0.31f;
                CreateBlock("Front Foundation Joint", p + new Vector3(0f, y, -d * 0.5f - 0.225f), new Vector3(w + 0.30f, 0.035f, 0.025f), stoneDark);
                CreateBlock("Side Foundation Joint", p + new Vector3(w * 0.5f + 0.225f, y, 0f), new Vector3(0.025f, 0.035f, d + 0.25f), stoneDark);
            }
            CreateBlock("Lime Plaster Cottage Walls", p + Vector3.up * (0.68f + wallH * 0.5f), new Vector3(w, wallH, d), plaster);

            // Authentic half-timber structure: sill, plates, posts and braces on front and sides.
            CreateBlock("Front Oak Sill Beam", p + new Vector3(0f, 0.86f, frontZ), new Vector3(w + 0.12f, 0.19f, 0.19f), timber);
            CreateBlock("Front Oak Wall Plate", p + new Vector3(0f, eaveY - 0.10f, frontZ), new Vector3(w + 0.18f, 0.22f, 0.20f), timber);
            for (int post = -1; post <= 1; post++)
            {
                float x = post * w * 0.43f;
                CreateBlock("Front Oak Upright", p + new Vector3(x, 0.68f + wallH * 0.5f, frontZ), new Vector3(0.19f, wallH, 0.20f), timber);
            }
            CreateBlock("Front Diagonal Oak Brace", p + new Vector3(-w * 0.26f, 1.72f, frontZ - 0.015f), new Vector3(0.15f, 1.55f, 0.22f), timber, Quaternion.Euler(0f, 0f, -39f));
            CreateBlock("Front Diagonal Oak Brace", p + new Vector3(w * 0.26f, 1.72f, frontZ - 0.015f), new Vector3(0.15f, 1.55f, 0.22f), timber, Quaternion.Euler(0f, 0f, 39f));
            float sideX = w * 0.5f + 0.075f;
            CreateBlock("Side Oak Sill Beam", p + new Vector3(sideX, 0.86f, 0f), new Vector3(0.19f, 0.19f, d), timber);
            CreateBlock("Side Oak Wall Plate", p + new Vector3(sideX, eaveY - 0.10f, 0f), new Vector3(0.20f, 0.22f, d + 0.12f), timber);
            for (int post = -1; post <= 1; post++)
                CreateBlock("Side Oak Upright", p + new Vector3(sideX, 0.68f + wallH * 0.5f, post * d * 0.43f), new Vector3(0.20f, wallH, 0.19f), timber);

            // Proper pitched gable roof with two continuous slopes, overhanging eaves and ridge.
            CreateGableRoof("Pitched Cottage Roof", p, w + 0.85f, d + 0.85f, eaveY, roofRise, roof);
            CreateBlock("Oak Ridge Beam", p + Vector3.up * (eaveY + roofRise), new Vector3(w + 1.0f, 0.18f, 0.20f), timber);
            for (int row = 1; row <= 5; row++)
            {
                float t = row / 6f;
                float z = Mathf.Lerp(-d * 0.43f, 0f, t);
                float y = eaveY + roofRise * t + 0.055f;
                CreateBlock("Front Roof Tile Course", p + new Vector3(0f, y, z), new Vector3(w + 0.92f, 0.075f, 0.12f), row % 2 == 0 ? roofAlt : roof);
                CreateBlock("Rear Roof Tile Course", p + new Vector3(0f, y, -z), new Vector3(w + 0.92f, 0.075f, 0.12f), row % 2 == 0 ? roof : roofAlt);
            }
            CreateBlock("Front Eave Fascia", p + new Vector3(0f, eaveY - 0.02f, -d * 0.5f - 0.43f), new Vector3(w + 0.95f, 0.18f, 0.16f), timber);
            CreateBlock("Rear Eave Fascia", p + new Vector3(0f, eaveY - 0.02f, d * 0.5f + 0.43f), new Vector3(w + 0.95f, 0.18f, 0.16f), timber);

            // Gable infill and exposed decorative bargeboards at both ends.
            CreateGableEnd("Front Plaster Gable", p + new Vector3(0f, eaveY, -d * 0.5f + 0.04f), w, roofRise, plaster, true);
            CreateGableEnd("Rear Plaster Gable", p + new Vector3(0f, eaveY, d * 0.5f - 0.04f), w, roofRise, plaster, false);
            CreateBlock("Front Gable Bargeboard Left", p + new Vector3(-w * 0.25f, eaveY + roofRise * 0.5f, -d * 0.5f - 0.12f), new Vector3(0.16f, roofRise * 1.16f, 0.18f), timber, Quaternion.Euler(0f, 0f, -Mathf.Atan2(roofRise, w * 0.5f) * Mathf.Rad2Deg));
            CreateBlock("Front Gable Bargeboard Right", p + new Vector3(w * 0.25f, eaveY + roofRise * 0.5f, -d * 0.5f - 0.12f), new Vector3(0.16f, roofRise * 1.16f, 0.18f), timber, Quaternion.Euler(0f, 0f, Mathf.Atan2(roofRise, w * 0.5f) * Mathf.Rad2Deg));

            // Tall masonry chimney with cap and dark flue.
            Vector3 chimney = p + new Vector3(w * 0.30f, eaveY + roofRise * 0.72f, d * 0.12f);
            CreateBlock("Stone Chimney Stack", chimney, new Vector3(0.72f, 2.15f, 0.78f), stone);
            CreateBlock("Chimney Cap", chimney + Vector3.up * 1.10f, new Vector3(0.90f, 0.16f, 0.94f), stoneDark);
            CreateBlock("Chimney Flue", chimney + Vector3.up * 1.20f, new Vector3(0.34f, 0.025f, 0.34f), iron);

            // Recessed plank door, heavy jambs, lintel, iron strap hinges and ring handle.
            Vector3 door = p + new Vector3(0f, 1.55f, frontZ - 0.12f);
            CreateBlock("Recessed Oak Plank Door", door, new Vector3(1.05f, 1.82f, 0.13f), doorWood);
            CreateBlock("Door Left Stone Jamb", door + Vector3.left * 0.61f, new Vector3(0.14f, 2.02f, 0.20f), stone);
            CreateBlock("Door Right Stone Jamb", door + Vector3.right * 0.61f, new Vector3(0.14f, 2.02f, 0.20f), stone);
            CreateBlock("Door Oak Lintel", door + Vector3.up * 1.00f, new Vector3(1.42f, 0.17f, 0.22f), timber);
            for (int plank = -2; plank <= 2; plank++)
                CreateBlock("Door Plank Seam", door + new Vector3(plank * 0.19f, 0f, -0.075f), new Vector3(0.018f, 1.68f, 0.012f), timber);
            for (int hinge = -1; hinge <= 1; hinge += 2)
                CreateBlock("Forged Door Hinge Strap", door + new Vector3(hinge * 0.37f, hinge * 0.52f, -0.095f), new Vector3(0.43f, 0.075f, 0.045f), iron);
            CreateBlock("Iron Door Handle", door + new Vector3(0.34f, -0.02f, -0.13f), new Vector3(0.10f, 0.16f, 0.07f), iron);

            // Deep-set leaded windows with cross bars, stone sills and timber shutters.
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 window = p + new Vector3(side * w * 0.29f, 2.30f, frontZ - 0.12f);
                CreateBlock("Deep Set Window Recess", window, new Vector3(0.88f, 1.02f, 0.10f), timber);
                CreateBlock("Leaded Window Glass", window + Vector3.forward * 0.065f, new Vector3(0.66f, 0.78f, 0.035f), glass);
                CreateBlock("Window Vertical Lead", window + Vector3.forward * 0.09f, new Vector3(0.045f, 0.78f, 0.035f), iron);
                CreateBlock("Window Horizontal Lead", window + Vector3.forward * 0.09f, new Vector3(0.66f, 0.045f, 0.035f), iron);
                CreateBlock("Stone Window Sill", window + Vector3.down * 0.52f, new Vector3(1.02f, 0.13f, 0.28f), stone);
                CreateBlock("Oak Window Shutter Left", window + Vector3.left * 0.55f, new Vector3(0.20f, 0.82f, 0.10f), doorWood);
                CreateBlock("Oak Window Shutter Right", window + Vector3.right * 0.55f, new Vector3(0.20f, 0.82f, 0.10f), doorWood);
            }
        }
    }

    private static void CreateGableRoof(string name, Vector3 origin, float width, float depth, float eaveY, float rise, Material material)
    {
        float halfW = width * 0.5f;
        float halfD = depth * 0.5f;
        Vector3[] v =
        {
            new Vector3(-halfW, eaveY, -halfD), new Vector3(halfW, eaveY, -halfD),
            new Vector3(0f, eaveY + rise, -halfD), new Vector3(-halfW, eaveY, halfD),
            new Vector3(halfW, eaveY, halfD), new Vector3(0f, eaveY + rise, halfD)
        };
        int[] triangles = { 0, 2, 5, 0, 5, 3, 2, 1, 4, 2, 4, 5 };
        Mesh mesh = new Mesh();
        mesh.name = name + " Mesh";
        mesh.vertices = v;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        GameObject roofObject = new GameObject(name);
        roofObject.transform.SetParent(environmentRoot);
        roofObject.transform.position = origin;
        roofObject.AddComponent<MeshFilter>().sharedMesh = mesh;
        roofObject.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static void CreateGableEnd(string name, Vector3 origin, float width, float rise, Material material, bool front)
    {
        float half = width * 0.5f;
        float offset = front ? -0.025f : 0.025f;
        Vector3[] vertices =
        {
            new Vector3(-half, 0f, offset), new Vector3(half, 0f, offset), new Vector3(0f, rise, offset)
        };
        Mesh mesh = new Mesh();
        mesh.name = name + " Mesh";
        mesh.vertices = vertices;
        mesh.triangles = front ? new[] { 0, 2, 1 } : new[] { 0, 1, 2 };
        mesh.RecalculateNormals();
        GameObject gable = new GameObject(name);
        gable.transform.SetParent(environmentRoot);
        gable.transform.position = origin;
        gable.AddComponent<MeshFilter>().sharedMesh = mesh;
        gable.AddComponent<MeshRenderer>().sharedMaterial = material;
    }

    private static GameObject CreateBlock(string name, Vector3 position, Vector3 scale, Material material, Quaternion rotation = default(Quaternion))
    {
        GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
        block.name = name;
        block.transform.SetParent(environmentRoot);
        block.transform.position = position;
        block.transform.localScale = scale;
        if (rotation != default(Quaternion)) block.transform.rotation = rotation;
        block.GetComponent<Renderer>().sharedMaterial = material;
        return block;
    }

    private static GameObject CreateCone(string name, Vector3 position, float radius, float height)
    {
        GameObject go = new GameObject(name);
        MeshFilter filter = go.AddComponent<MeshFilter>();
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        const int sides = 9;
        Vector3[] vertices = new Vector3[sides + 1];
        int[] triangles = new int[sides * 3];
        vertices[0] = new Vector3(0f, height, 0f);
        for (int i = 0; i < sides; i++)
        {
            float a = i * Mathf.PI * 2f / sides;
            vertices[i + 1] = new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
            int t = i * 3;
            triangles[t] = 0;
            triangles[t + 1] = (i + 1) % sides + 1;
            triangles[t + 2] = i + 1;
        }
        Mesh mesh = new Mesh();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        filter.sharedMesh = mesh;
        go.transform.position = position;
        return go;
    }

    private static Material MakeMaterial(string name, Color color, float metallic)
    {
        EnsureAssetFolder("Assets/MedievalKingdoms/Scenes/Materials");
        string safeName = name.Replace("/", "_").Replace(" ", "");
        string materialPath = "Assets/MedievalKingdoms/Scenes/Materials/" + safeName + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(materialPath) != null) AssetDatabase.DeleteAsset(materialPath);
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = name, color = Color.white };
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", name.Contains("Water") ? 0.88f : 0.28f);

        const int size = 128;
        Texture2D albedo = new Texture2D(size, size, TextureFormat.RGB24, true);
        albedo.name = safeName + "_Albedo";
        albedo.wrapMode = TextureWrapMode.Repeat;
        Texture2D normal = new Texture2D(size, size, TextureFormat.RGB24, true, true);
        normal.name = safeName + "_Normal";
        normal.wrapMode = TextureWrapMode.Repeat;
        float seed = Mathf.Abs(name.GetHashCode() % 997);
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float u = x / (float)size;
            float v = y / (float)size;
            float n = Mathf.PerlinNoise(u * 18f + seed, v * 18f + seed * 0.37f);
            float fine = Mathf.PerlinNoise(u * 67f + seed * 0.11f, v * 67f + seed) * 0.35f;
            float variation = (n - 0.5f) * 0.22f + (fine - 0.175f) * 0.13f;
            albedo.SetPixel(x, y, color * (1f + variation));
            float left = Mathf.PerlinNoise((u - 1f / size) * 18f + seed, v * 18f + seed * 0.37f);
            float down = Mathf.PerlinNoise(u * 18f + seed, (v - 1f / size) * 18f + seed * 0.37f);
            Vector3 normalVector = new Vector3(-(n - left) * 3.2f, -(n - down) * 3.2f, 1f).normalized;
            normal.SetPixel(x, y, new Color(normalVector.x * 0.5f + 0.5f, normalVector.y * 0.5f + 0.5f, normalVector.z * 0.5f + 0.5f));
        }
        albedo.Apply(true, false);
        normal.Apply(true, false);
        string albedoPath = "Assets/MedievalKingdoms/Scenes/Materials/" + safeName + "_Albedo.asset";
        string normalPath = "Assets/MedievalKingdoms/Scenes/Materials/" + safeName + "_Normal.asset";
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(albedoPath) != null) AssetDatabase.DeleteAsset(albedoPath);
        if (AssetDatabase.LoadAssetAtPath<Texture2D>(normalPath) != null) AssetDatabase.DeleteAsset(normalPath);
        AssetDatabase.CreateAsset(albedo, albedoPath);
        AssetDatabase.CreateAsset(normal, normalPath);
        if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", albedo);
        if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", albedo);
        if (material.HasProperty("_BumpMap"))
        {
            material.SetTexture("_BumpMap", normal);
            material.EnableKeyword("_NORMALMAP");
        }
        AssetDatabase.CreateAsset(material, materialPath);
        return material;
    }
}
#endif