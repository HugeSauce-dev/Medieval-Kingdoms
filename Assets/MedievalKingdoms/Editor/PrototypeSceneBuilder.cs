#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using MedievalKingdoms;

public static class PrototypeSceneBuilder
{
    [MenuItem("Medieval Kingdoms/Build Prototype Scene")]
    public static void Build()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
        ground.name = "Forest Test Ground";
        ground.transform.localScale = new Vector3(8f, 1f, 8f);
        ground.GetComponent<Renderer>().sharedMaterial = Material("Ground", new Color(0.18f, 0.28f, 0.16f));

        GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        player.name = "Player";
        player.transform.position = new Vector3(0f, 1f, 0f);
        Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
        player.AddComponent<CharacterController>();
        player.AddComponent<Health>();
        player.AddComponent<ThirdPersonPlayerController>();

        GameObject pivot = new GameObject("Camera Pivot");
        pivot.transform.SetParent(player.transform);
        pivot.transform.localPosition = new Vector3(0f, 1.5f, 0f);
        Camera cam = Camera.main;
        cam.transform.SetParent(pivot.transform);
        cam.transform.localPosition = new Vector3(0f, 1.2f, -4.5f);
        cam.transform.localRotation = Quaternion.identity;
        player.GetComponent<ThirdPersonPlayerController>().SendMessage("SetCameraPivot", pivot.transform, SendMessageOptions.DontRequireReceiver);
        SerializedObject controller = new SerializedObject(player.GetComponent<ThirdPersonPlayerController>());
        controller.FindProperty("cameraPivot").objectReferenceValue = pivot.transform;
        controller.ApplyModifiedPropertiesWithoutUndo();

        GameObject monster = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        monster.name = "Forest Monster";
        monster.transform.position = new Vector3(4f, 1f, 5f);
        monster.GetComponent<Renderer>().sharedMaterial = Material("Monster", new Color(0.35f, 0.12f, 0.1f));
        Object.DestroyImmediate(monster.GetComponent<CapsuleCollider>());
        monster.AddComponent<CharacterController>();
        monster.AddComponent<Health>();
        monster.AddComponent<MonsterAI>();

        for (int i = 0; i < 28; i++)
        {
            Vector3 p = new Vector3(Random.Range(-30f, 30f), 0f, Random.Range(-30f, 30f));
            if (p.magnitude < 7f) continue;
            GameObject trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Pine Trunk";
            trunk.transform.position = p + Vector3.up * 1.5f;
            trunk.transform.localScale = new Vector3(0.35f, 1.5f, 0.35f);
            trunk.GetComponent<Renderer>().sharedMaterial = Material("Bark", new Color(0.25f, 0.16f, 0.09f));
            GameObject crown = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            crown.name = "Pine Canopy";
            crown.transform.position = p + Vector3.up * 4f;
            crown.transform.localScale = new Vector3(2.3f, 3f, 2.3f);
            crown.GetComponent<Renderer>().sharedMaterial = Material("Leaves", new Color(0.08f, 0.24f, 0.12f));
        }

        EditorSceneManager.SaveScene(scene, "Assets/MedievalKingdoms/Scenes/PrototypeForest.unity");
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = player;
        EditorUtility.DisplayDialog("Medieval Kingdoms", "Prototype forest scene created. Press Play to test movement and combat.", "OK");
    }

    private static Material Material(string name, Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Standard");
        Material material = new Material(shader) { name = name, color = color };
        return material;
    }
}
#endif