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
        CreateForest(terrain);
        CreateRocksAndGroundDetails(terrain);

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
        data.size = new Vector3(WorldSize, 13f, WorldSize);
        float[,] heights = new float[Resolution, Resolution];
        for (int z = 0; z < Resolution; z++)
        for (int x = 0; x < Resolution; x++)
        {
            float nx = x / (float)(Resolution - 1);
            float nz = z / (float)(Resolution - 1);
            float broad = Mathf.PerlinNoise(nx * 2.8f + 2.1f, nz * 2.8f + 7.3f);
            float detail = Mathf.PerlinNoise(nx * 9.5f + 18f, nz * 9.5f + 4f);
            float hills = Mathf.Pow(Mathf.Max(0f, broad - 0.34f), 1.35f) * 0.15f;
            heights[z, x] = Mathf.Clamp01(0.025f + hills + (detail - 0.5f) * 0.018f);
        }
        data.SetHeights(0, 0, heights);
        Terrain terrain = Terrain.CreateTerrainGameObject(data).GetComponent<Terrain>();
        terrain.name = "Rolling Forest Terrain";
        terrain.transform.position = new Vector3(-WorldSize * 0.5f, 0f, -WorldSize * 0.5f);
        terrain.heightmapPixelError = 5f;
        terrain.basemapDistance = 500f;
        terrain.drawInstanced = true;

        TerrainLayer layer = new TerrainLayer();
        layer.diffuseTexture = CreateGroundTexture();
        layer.tileSize = new Vector2(18f, 18f);
        AssetDatabase.CreateAsset(layer, "Assets/MedievalKingdoms/Scenes/ForestGround.terrainlayer");
        data.terrainLayers = new[] { layer };
        return terrain;
    }

    private static Texture2D CreateGroundTexture()
    {
        const int size = 128;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGB24, true);
        texture.name = "Procedural Forest Soil";
        texture.wrapMode = TextureWrapMode.Repeat;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float n = Mathf.PerlinNoise(x * 0.075f, y * 0.075f) * 0.13f + Random.Range(-0.035f, 0.035f);
            Color c = new Color(0.19f + n, 0.27f + n, 0.12f + n * 0.65f);
            texture.SetPixel(x, y, c);
        }
        texture.Apply(true, false);
        AssetDatabase.CreateAsset(texture, "Assets/MedievalKingdoms/Scenes/ForestGroundTexture.asset");
        return texture;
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
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Forest Pine Trunk";
            trunk.transform.SetParent(environmentRoot);
            trunk.transform.position = p + Vector3.up * (1.65f * scale);
            trunk.transform.localScale = new Vector3(0.32f, 1.65f, 0.32f) * scale;
            trunk.GetComponent<Renderer>().sharedMaterial = bark;

            for (int tier = 0; tier < 3; tier++)
            {
                float h = (3.1f - tier * 0.38f) * scale;
                GameObject crown = CreateCone("Layered Pine Crown", p + Vector3.up * ((2.2f + tier * 1.12f) * scale), (2.1f - tier * 0.35f) * scale, h);
                crown.transform.SetParent(environmentRoot);
                crown.GetComponent<Renderer>().sharedMaterial = tier == 1 ? leafLight : leafDark;
            }
        }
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
            GameObject rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            rock.name = "Mossy Forest Rock";
            rock.transform.SetParent(environmentRoot);
            rock.transform.position = p + Vector3.up * Random.Range(0.25f, 0.55f);
            rock.transform.rotation = Random.rotation;
            rock.transform.localScale = new Vector3(Random.Range(0.45f, 1.3f), Random.Range(0.35f, 0.85f), Random.Range(0.45f, 1.1f));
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
            triangles[t + 1] = i + 1;
            triangles[t + 2] = (i + 1) % sides + 1;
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
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = name, color = color };
        if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", metallic);
        if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", 0.22f);
        return material;
    }
}
#endif