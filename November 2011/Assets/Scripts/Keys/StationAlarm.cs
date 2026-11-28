using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The station alarm while a wave is on:
/// - every big red emergency light becomes a siren: a beacon on the ceiling whose beam sweeps
///   round the room;
/// - the whole room swings between normal lighting and fully red and back, over and over;
/// - a muffled alarm swell on each red swing, a deck drone under everything, and your heartbeat
///   when you are nearly dead.
/// Between waves the room is lit normally and the sirens idle. Finds the lights itself (no scene
/// setup) and reuses them, so it adds no lights to the room.
/// </summary>
public sealed class StationAlarm : MonoBehaviour
{
    [Tooltip("Seconds for one swing: normal, red, back to normal.")]
    [SerializeField] float cycleSeconds = 3.6f;
    [SerializeField] float spinDegreesPerSecond = 210f;
    [SerializeField] float idleSpinDegreesPerSecond = 35f;
    [SerializeField] Color redLight = new Color(1f, .07f, .04f, 1f);
    [SerializeField] Color redAmbient = new Color(.34f, .02f, .015f, 1f);
    [Range(0, 1)] [SerializeField] float whoopVolume = .06f;
    [Range(0, 1)] [SerializeField] float droneVolume = .05f;
    [Range(0, 1)] [SerializeField] float heartVolume = .22f;

    /// <summary>How red the room is right now (0 = normal lighting, 1 = fully red).</summary>
    public static float Red { get; private set; }

    struct Siren { public Light light; public Renderer dome; public float angle; }
    struct RoomLight { public Light light; public Color colour; }

    static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");

    readonly List<Siren> sirens = new List<Siren>();
    readonly List<RoomLight> roomLights = new List<RoomLight>();
    MaterialPropertyBlock block;
    Color baseAmbient, baseFog;
    float alarm, cycleStart;
    bool wasRed;
    AudioSource whoop, drone, heart;
    PlayerVitals vitals;
    float nextBeat;

    void Start()
    {
        baseAmbient = RenderSettings.ambientLight;
        baseFog = RenderSettings.fogColor;
        block = new MaterialPropertyBlock();
        vitals = FindAnyObjectByType<PlayerVitals>();

        Material domeMaterial = null;
        Mesh domeMesh = null;
        foreach (EmergencyLight fixture in FindObjectsByType<EmergencyLight>())
        {
            Light l = fixture.GetComponent<Light>();
            if (l == null) continue;
            bool red = l.color.r > .8f && l.color.g < .35f;
            if (red && l.range >= 8f)
            {
                if (domeMesh == null) { domeMesh = BeaconMesh(); domeMaterial = BeaconMaterial(); }
                // The same light, now a beam that turns.
                l.type = LightType.Spot;
                l.spotAngle = 115f;
                l.innerSpotAngle = 60f;
                l.range *= 1.5f;
                sirens.Add(new Siren { light = l, dome = MakeBeacon(l.transform.position, domeMesh, domeMaterial), angle = Random.value * 360f });
            }
            else if (!red) roomLights.Add(new RoomLight { light = l, colour = l.color });
        }

        whoop = Source(Synth.Whoop, false, whoopVolume);
        drone = Source(Synth.Drone, true, 0f);
        drone.Play();
        heart = Source(Synth.Heartbeat, false, heartVolume);
    }

    void OnDestroy()
    {
        Red = 0f;
        RenderSettings.ambientLight = baseAmbient;
        RenderSettings.fogColor = baseFog;
    }

    AudioSource Source(AudioClip clip, bool loop, float volume)
    {
        var s = gameObject.AddComponent<AudioSource>();
        s.clip = clip; s.loop = loop; s.volume = volume;
        s.playOnAwake = false; s.spatialBlend = 0f; s.priority = 64;
        return s;
    }

    // After EmergencyLight.Update, which sets each light's brightness (pulse, flicker, blackout).
    void LateUpdate()
    {
        KeyHordeDirector director = KeyHordeDirector.Active;
        bool fighting = director != null && director.isActiveAndEnabled
                        && (director.Current == KeyHordeDirector.Phase.Wave || director.Current == KeyHordeDirector.Phase.Escape);
        // Full alarm in a wave; between waves it keeps turning over at half strength.
        bool begun = director != null && director.Wave > 0;
        alarm = Mathf.MoveTowards(alarm, fighting ? 1f : begun ? .5f : 0f, Time.deltaTime * .6f);

        // Normal -> fully red -> normal, holding at both ends.
        float swing = .5f - .5f * Mathf.Cos((Time.time - cycleStart) / cycleSeconds * Mathf.PI * 2f);
        Red = alarm * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.12f, .5f, swing));
        bool dark = EmergencyLight.IsBlackout;

        RenderSettings.ambientLight = Color.Lerp(baseAmbient, dark ? redAmbient * .25f : redAmbient, Red);
        RenderSettings.fogColor = Color.Lerp(baseFog, redAmbient * .5f, Red);
        for (int i = 0; i < roomLights.Count; i++)
        {
            RoomLight r = roomLights[i];
            if (r.light != null) r.light.color = Color.Lerp(r.colour, redLight, Red);
        }

        float spin = Mathf.Lerp(idleSpinDegreesPerSecond, spinDegreesPerSecond, alarm) * Time.deltaTime;
        float brightness = Mathf.Lerp(.9f, Mathf.Lerp(2.2f, 6f, Red), alarm);
        for (int i = 0; i < sirens.Count; i++)
        {
            Siren s = sirens[i];
            if (s.light == null) continue;
            s.angle = Mathf.Repeat(s.angle + spin, 360f);
            sirens[i] = s;
            s.light.transform.rotation = Quaternion.Euler(38f, s.angle, 0f);
            s.light.intensity *= brightness;
            if (s.dome != null)
            {
                float glow = dark ? .05f : Mathf.Lerp(.35f, 1.5f, Red) * (.75f + .25f * Mathf.Sin(s.angle * Mathf.Deg2Rad * 2f));
                block.SetColor(EmissionId, redLight * glow);
                s.dome.SetPropertyBlock(block);
            }
        }

        // Sound: a swell as the room goes red, the drone, the heartbeat.
        bool nowRed = Red > .3f;
        if (nowRed && !wasRed && !dark) whoop.Play();
        wasRed = nowRed;
        drone.volume = Mathf.MoveTowards(drone.volume, droneVolume * (dark ? .5f : 1f), Time.deltaTime * .1f);
        if (vitals != null && !vitals.IsDead && vitals.Health.Fraction < .35f && Time.time >= nextBeat)
        {
            heart.Play();
            nextBeat = Time.time + Mathf.Lerp(.55f, .95f, vitals.Health.Fraction / .35f);
        }
    }

    // ---------------- the beacon ----------------

    /// <summary>A beacon on the ceiling above the light (or just above it if there is no ceiling).</summary>
    static Renderer MakeBeacon(Vector3 lightPosition, Mesh mesh, Material material)
    {
        Vector3 top = Physics.Raycast(lightPosition, Vector3.up, out RaycastHit hit, 3f, ~0, QueryTriggerInteraction.Ignore)
            ? hit.point : lightPosition + Vector3.up * .25f;
        var go = new GameObject("Siren Beacon");
        go.transform.position = top;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        var r = go.AddComponent<MeshRenderer>();
        r.sharedMaterial = material;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return r;
    }

    static Material BeaconMaterial()
    {
        Shader shader = Shader.Find("Retro/PS1 Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
        var m = new Material(shader) { name = "Siren Beacon", enableInstancing = true };
        m.SetColor("_BaseColor", new Color(.45f, .05f, .04f, 1f));
        m.SetFloat("_Cull", 0f);
        return m;
    }

    /// <summary>A six-sided lamp hanging from its top: a wide base plate, then a tapered dome (32 triangles).</summary>
    static Mesh BeaconMesh()
    {
        const int sides = 6;
        var rings = new[] { new Vector2(.2f, 0f), new Vector2(.2f, -.05f), new Vector2(.14f, -.05f), new Vector2(.12f, -.24f), new Vector2(0f, -.3f) };
        var verts = new List<Vector3>();
        var tris = new List<int>();
        for (int r = 0; r < rings.Length - 1; r++)
            for (int s = 0; s < sides; s++)
            {
                float a0 = s * Mathf.PI * 2f / sides, a1 = (s + 1) * Mathf.PI * 2f / sides;
                Vector3 p00 = Ring(rings[r], a0), p01 = Ring(rings[r], a1), p10 = Ring(rings[r + 1], a0), p11 = Ring(rings[r + 1], a1);
                int i = verts.Count;
                // Each face has its own corners, so it is flat shaded.
                verts.Add(p00); verts.Add(p01); verts.Add(p10); verts.Add(p11);
                tris.Add(i); tris.Add(i + 1); tris.Add(i + 2);
                if (rings[r + 1].x > 0f) { tris.Add(i + 1); tris.Add(i + 3); tris.Add(i + 2); }
            }
        var mesh = new Mesh { name = "Siren Beacon" };
        mesh.SetVertices(verts);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
        return mesh;
    }

    static Vector3 Ring(Vector2 ring, float angle) => new Vector3(Mathf.Cos(angle) * ring.x, ring.y, Mathf.Sin(angle) * ring.x);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() => Red = 0f;
}
