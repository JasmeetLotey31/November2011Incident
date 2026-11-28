using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// POD 3, the way out (with ArmoryHoldout open):
/// - cuts a doorway through the south wall behind the blast door (the wall becomes three pieces round it);
/// - builds the escape pod behind it: a small capsule in the station's own surfaces, two seats, a control
///   panel with lit buttons, a hand rail, warm light, and a porthole looking out on the stars;
/// - gives the blast door a collider (it's what keeps you out until wave 10 is beaten);
/// - sets up EscapeSequence, which runs the ending.
/// Menu: Tools / Armory / Build Escape Pod. Saves the scene. Safe to run again.
/// </summary>
public static class EscapePodBuilder
{
    const string Mats = "Assets/Materials/Station/";
    const string Tex = "Assets/Textures/Station/";
    const float DoorHalf = 1.57f, DoorTop = 2.78f;
    const float WallFront = -9f, WallBack = -9.4f, PodBack = -13f;

    [MenuItem("Tools/Armory/Build Escape Pod")]
    static void BuildMenu() => Debug.Log(Build());

    public static string Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (scene.name != "ArmoryHoldout") return "Open ArmoryHoldout first (active scene is " + scene.name + ")";
        string log = SoundForge.BuildEscape();
        Transform level = GameObject.Find("Level").transform;
        Material wall = Load("Station_Wall"), floor = Load("Station_Floor"), ceiling = Load("Station_Ceiling"), metal = Load("Station_Rack");

        // ---- a doorway through the south wall ----
        Transform south = level.Find("Wall S");
        if (south != null)
        {
            float x0 = -11.4f, x1 = 11.4f, y = south.position.y, h = south.lossyScale.y, z = south.position.z, d = south.lossyScale.z;
            WallPiece(level, "Wall S West", new Vector3((x0 - DoorHalf) * .5f, y, z), new Vector3(-DoorHalf - x0, h, d), wall);
            WallPiece(level, "Wall S East", new Vector3((x1 + DoorHalf) * .5f, y, z), new Vector3(x1 - DoorHalf, h, d), wall);
            WallPiece(level, "Wall S Lintel", new Vector3(0f, (DoorTop + 4f) * .5f, z), new Vector3(DoorHalf * 2f, 4f - DoorTop, d), wall);
            Object.DestroyImmediate(south.gameObject);
            log += "south wall: doorway cut\n";
        }

        // ---- the pod ----
        Transform old = level.Find("POD 3");
        if (old != null) Object.DestroyImmediate(old.gameObject);
        Transform pod = new GameObject("POD 3").transform;
        pod.SetParent(level, false);
        float zMid = (WallFront + PodBack) * .5f, depth = WallFront - PodBack;
        Box("Floor", pod, new Vector3(0f, -.1f, zMid), new Vector3(DoorHalf * 2f + .4f, .2f, depth), floor, true);
        Box("Ceiling", pod, new Vector3(0f, DoorTop + .1f, (WallBack + PodBack) * .5f), new Vector3(DoorHalf * 2f + .4f, .2f, WallBack - PodBack), ceiling, true);
        foreach (float sx in new[] { -1f, 1f })
            Box("Side", pod, new Vector3(sx * (DoorHalf + .1f), DoorTop * .5f, (WallBack + PodBack) * .5f), new Vector3(.2f, DoorTop, WallBack - PodBack), wall, true);
        // back wall with a porthole (a square hole, cornered into an octagon by its frame)
        const float Hole = .4f, HoleY = 1.6f;
        float bz = PodBack - .1f;
        Box("Back", pod, new Vector3(-(DoorHalf + Hole) * .5f, DoorTop * .5f, bz), new Vector3(DoorHalf - Hole, DoorTop, .2f), wall, true);
        Box("Back", pod, new Vector3((DoorHalf + Hole) * .5f, DoorTop * .5f, bz), new Vector3(DoorHalf - Hole, DoorTop, .2f), wall, true);
        Box("Back", pod, new Vector3(0f, (HoleY - Hole) * .5f, bz), new Vector3(Hole * 2f, HoleY - Hole, .2f), wall, true);
        Box("Back", pod, new Vector3(0f, (HoleY + Hole + DoorTop) * .5f, bz), new Vector3(Hole * 2f, DoorTop - HoleY - Hole, .2f), wall, true);
        for (int k = 0; k < 4; k++)
        {
            float ang = 45f + 90f * k;
            Vector2 c = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad)) * Hole * 1.02f;
            var brace = Box("Porthole Frame", pod, new Vector3(c.x, HoleY + c.y, PodBack + .02f), new Vector3(.26f, .14f, .08f), metal, false);
            brace.transform.rotation = Quaternion.Euler(0f, 0f, ang + 90f);
        }
        foreach (var (p, s) in new[] { (new Vector3(0f, HoleY + Hole + .04f, PodBack + .03f), new Vector3(Hole * 2f + .1f, .08f, .1f)),
                                       (new Vector3(0f, HoleY - Hole - .04f, PodBack + .03f), new Vector3(Hole * 2f + .1f, .08f, .1f)),
                                       (new Vector3(-Hole - .04f, HoleY, PodBack + .03f), new Vector3(.08f, Hole * 2f + .1f, .1f)),
                                       (new Vector3(Hole + .04f, HoleY, PodBack + .03f), new Vector3(.08f, Hole * 2f + .1f, .1f)) })
            Box("Porthole Frame", pod, p, s, metal, false);
        var porthole = new GameObject("Porthole").transform;
        porthole.SetParent(pod, false);
        porthole.position = new Vector3(0f, HoleY, PodBack);
        porthole.rotation = Quaternion.LookRotation(Vector3.forward);      // looking into the pod

        // inside: two seats facing the porthole, a control panel under it, a hand rail
        Material cushion = Plain("Pod_Cushion", new Color(.42f, .2f, .09f));
        foreach (float sx in new[] { -.75f, .75f })
        {
            Box("Seat", pod, new Vector3(sx, .45f, -11.9f), new Vector3(.6f, .12f, .55f), cushion, true);
            Box("Seat Back", pod, new Vector3(sx, .95f, -11.6f), new Vector3(.6f, .9f, .12f), cushion, false);
            Box("Seat Frame", pod, new Vector3(sx, .22f, -11.9f), new Vector3(.08f, .44f, .4f), metal, false);
            Box("Harness", pod, new Vector3(sx - .15f, .95f, -11.67f), new Vector3(.06f, .85f, .02f), Plain("Pod_Harness", new Color(.12f, .12f, .13f)), false);
            Box("Harness", pod, new Vector3(sx + .15f, .95f, -11.67f), new Vector3(.06f, .85f, .02f), Plain("Pod_Harness", new Color(.12f, .12f, .13f)), false);
        }
        var panel = Box("Control Panel", pod, new Vector3(0f, .85f, PodBack + .35f), new Vector3(1.6f, .12f, .55f), metal, true);
        panel.transform.rotation = Quaternion.Euler(-25f, 0f, 0f);
        Color[] lamps = { new Color(.3f, 1f, .4f), new Color(1f, .7f, .2f), new Color(1f, .2f, .15f), new Color(.3f, 1f, .4f), new Color(.4f, .8f, 1f), new Color(1f, .7f, .2f) };
        for (int i = 0; i < lamps.Length; i++)
        {
            var b = Box("Button", panel.transform, Vector3.zero, Vector3.one, Glow($"Pod_Lamp_{i}", lamps[i] * .3f, lamps[i] * 1.6f), false);
            b.transform.localPosition = new Vector3(-.36f + i * .145f, .6f, -.1f + (i % 2) * .2f);
            b.transform.localScale = new Vector3(.05f, .5f, .09f);
        }
        Box("Hand Rail", pod, new Vector3(-DoorHalf + .05f, 1.4f, -11.2f), new Vector3(.05f, .05f, 2.6f), metal, false);
        Box("Hand Rail", pod, new Vector3(DoorHalf - .05f, 1.4f, -11.2f), new Vector3(.05f, .05f, 2.6f), metal, false);
        var lightGo = new GameObject("Pod Light");
        lightGo.transform.SetParent(pod, false);
        lightGo.transform.position = new Vector3(0f, 2.4f, -11.2f);
        var podLight = lightGo.AddComponent<Light>();
        podLight.type = LightType.Point; podLight.range = 4.5f; podLight.intensity = 1.8f; podLight.color = new Color(1f, .7f, .45f); podLight.shadows = LightShadows.None;

        // outside the porthole: stars
        var stars = GameObject.CreatePrimitive(PrimitiveType.Quad);
        stars.name = "Stars";
        Object.DestroyImmediate(stars.GetComponent<Collider>());
        stars.transform.SetParent(pod, false);
        stars.transform.position = new Vector3(0f, HoleY, PodBack - 2.6f);
        stars.transform.rotation = Quaternion.LookRotation(Vector3.back);     // its front faces into the pod
        stars.transform.localScale = new Vector3(7f, 7f, 1f);
        Material starMat = Plain("Escape_Stars", Color.white);
        starMat.SetTexture("_BaseMap", PaintStars());
        starMat.SetTextureScale("_BaseMap", new Vector2(2f, 2f));
        starMat.SetFloat("_Lighting", 0f);
        starMat.SetFloat("_Affine", 0f);
        EditorUtility.SetDirty(starMat);
        stars.GetComponent<MeshRenderer>().sharedMaterial = starMat;
        log += "pod: built\n";

        // ---- the blast door keeps you out until it opens ----
        Transform blast = level.Find("Dressing/Blast Door POD 3");
        Transform door = blast.Find("Door");
        var col = door.GetComponent<BoxCollider>();
        if (col == null) col = door.gameObject.AddComponent<BoxCollider>();
        col.enabled = true;
        EmergencyLight lamp = blast.GetComponentInChildren<EmergencyLight>(true);

        // ---- the ending ----
        Transform oldSeq = level.Find("POD 3 Escape");
        if (oldSeq != null) Object.DestroyImmediate(oldSeq.gameObject);
        var seqGo = new GameObject("POD 3 Escape");
        seqGo.transform.SetParent(level, false);
        var seq = seqGo.AddComponent<EscapeSequence>();
        var so = new SerializedObject(seq);
        so.FindProperty("door").objectReferenceValue = door;
        so.FindProperty("doorCollider").objectReferenceValue = col;
        so.FindProperty("lamp").objectReferenceValue = lamp;
        so.FindProperty("pod").boundsValue = new Bounds(new Vector3(0f, 1.3f, (WallBack - .3f + PodBack) * .5f), new Vector3(DoorHalf * 2f - .2f, 2.6f, WallBack - .3f - PodBack));
        so.FindProperty("porthole").objectReferenceValue = porthole;
        so.FindProperty("stars").objectReferenceValue = stars.GetComponent<MeshRenderer>();
        so.FindProperty("podLight").objectReferenceValue = podLight;
        so.FindProperty("keyPrefab").objectReferenceValue = AssetDatabase.LoadAssetAtPath<KeyFlyer>("Assets/Prefabs/Keys/KeyFlyer.prefab");
        string a = "Assets/Audio/Escape/";
        so.FindProperty("doorGrind").objectReferenceValue = Clip(a + "Door_Grind.wav");
        so.FindProperty("doorSlam").objectReferenceValue = Clip(a + "Door_Slam.wav");
        so.FindProperty("bolts").objectReferenceValue = Clip(a + "Pod_Bolts.wav");
        so.FindProperty("launch").objectReferenceValue = Clip(a + "Pod_Launch.wav");
        so.FindProperty("podHum").objectReferenceValue = Clip(a + "Pod_Hum.wav");
        var taps = so.FindProperty("taps");
        taps.arraySize = 3;
        for (int i = 0; i < 3; i++) taps.GetArrayElementAtIndex(i).objectReferenceValue = Clip(a + $"Glass_Tap_{(char)('A' + i)}.wav");
        so.FindProperty("staticBurst").objectReferenceValue = Clip(a + "Static_Burst.wav");
        so.ApplyModifiedPropertiesWithoutUndo();
        log += "ending: wired\n";

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return log + "saved";
    }

    static AudioClip Clip(string path) => AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    static Material Load(string name) => AssetDatabase.LoadAssetAtPath<Material>(Mats + name + ".mat");

    static void WallPiece(Transform parent, string name, Vector3 centre, Vector3 size, Material mat)
    {
        Transform old = parent.Find(name);
        if (old != null) Object.DestroyImmediate(old.gameObject);
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = centre;
        go.transform.localScale = size;
        go.GetComponent<MeshFilter>().sharedMesh = ArmorySurfaceBuilder.SaveMesh(ArmorySurfaceBuilder.GridBox(size, 1f, Vector2.zero), "Shell_" + name.Replace(" ", ""));
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        go.isStatic = true;
    }

    static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, bool solid)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        if (!solid) Object.DestroyImmediate(go.GetComponent<Collider>());
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.localScale = size;
        if (solid && (size.x > 1.2f || size.y > 1.2f || size.z > 1.2f))
            go.GetComponent<MeshFilter>().sharedMesh = ArmorySurfaceBuilder.SaveMesh(ArmorySurfaceBuilder.GridBox(size, 1f, Vector2.zero), $"Pod_{name}_{size.x:F1}x{size.y:F1}x{size.z:F1}".Replace('.', '_'));
        go.GetComponent<MeshRenderer>().sharedMaterial = mat;
        return go;
    }

    static Material Plain(string name, Color c)
    {
        string path = Mats + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Retro/PS1 Lit")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_BaseColor", c);
        m.SetVector("_SnapResolution", new Vector4(320f, 240f, 0f, 0f));
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    static Material Glow(string name, Color baseColor, Color emission)
    {
        var m = Plain(name, baseColor);
        m.SetColor("_EmissionColor", emission);
        m.SetFloat("_Lighting", 0f);
        EditorUtility.SetDirty(m);
        return m;
    }

    /// <summary>Space: black, sparse stars in a few soft colours, a faint smear of nebula.</summary>
    static Texture2D PaintStars()
    {
        const int s = 128;
        var px = new Color[s * s];
        var rng = new System.Random(1113);
        for (int i = 0; i < px.Length; i++)
        {
            int x = i % s, y = i / s;
            float neb = PixelFont.Blotch(x * .05f, y * .05f, 77);
            px[i] = Color.Lerp(new Color(.01f, .01f, .02f), new Color(.06f, .03f, .07f), Mathf.Round(Mathf.Clamp01((neb - .55f) * 3f) * 3f) / 3f);
        }
        Color[] tints = { new Color(1f, .97f, .9f), new Color(.75f, .85f, 1f), new Color(1f, .8f, .6f) };
        for (int k = 0; k < 70; k++)
        {
            int x = rng.Next(s), y = rng.Next(s);
            Color c = tints[rng.Next(tints.Length)] * (rng.NextDouble() < .2 ? 1f : .55f);
            px[y * s + x] = c;
            if (rng.NextDouble() < .12) { px[y * s + (x + 1) % s] = c * .5f; px[((y + 1) % s) * s + x] = c * .5f; }
        }
        return PixelFont.Save(px, s, s, Tex + "Escape_Stars.png");
    }
}
