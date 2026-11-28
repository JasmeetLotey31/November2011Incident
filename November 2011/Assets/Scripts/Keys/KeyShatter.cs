using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A dead key bursts into the parts it is built from (the separate objects of the hand-made key
/// model). The parts are thrown apart, tumble, drop to the floor and stay where they land.
/// Once a part has settled its physics is switched off, and only so many parts are kept in the
/// room at once, so a long fight costs nothing.
/// </summary>
public static class KeyShatter
{
    const int MaxPieces = 40;
    const float SettleAfter = 4f;

    static KeyPieceSet set;
    static bool looked;
    static readonly Queue<GameObject> pieces = new Queue<GameObject>();

    /// <summary>Burst a key. <paramref name="visual"/> is hidden; <paramref name="push"/> is the way the killing blow was going.</summary>
    public static bool Break(Transform visual, Vector3 push)
    {
        if (!looked) { looked = true; set = Resources.Load<KeyPieceSet>("KeyPieces"); }
        if (set == null || set.keyPrefab == null || visual == null) return false;

        // The size of the key as it is drawn now (they grow when they feed).
        Renderer[] shown = visual.GetComponentsInChildren<Renderer>();
        if (shown.Length == 0) return false;
        Bounds body = shown[0].bounds;
        for (int i = 1; i < shown.Length; i++) body.Encapsulate(shown[i].bounds);

        GameObject model = Object.Instantiate(set.keyPrefab, body.center, visual.rotation);
        Renderer[] parts = model.GetComponentsInChildren<Renderer>();
        if (parts.Length == 0) { Object.Destroy(model); return false; }
        Bounds made = parts[0].bounds;
        for (int i = 1; i < parts.Length; i++) made.Encapsulate(parts[i].bounds);
        float scale = Mathf.Clamp(body.size.y / Mathf.Max(.01f, made.size.y), .2f, 20f);
        model.transform.localScale *= scale;
        // Scaled about its own origin: slide it so its middle sits on the dead key's middle.
        model.transform.position = body.center - (made.center - body.center) * scale;

        CharacterController player = KeyTarget.Current != null ? KeyTarget.Current.Body : null;
        foreach (Renderer part in parts)
        {
            GameObject go = part.gameObject;
            go.transform.SetParent(null, true);
            go.layer = 2; // Ignore Raycast: shots and line-of-sight checks pass through the debris
            var box = go.AddComponent<BoxCollider>();
            if (player != null) Physics.IgnoreCollision(box, player);
            var rb = go.AddComponent<Rigidbody>();
            rb.mass = .6f;
            rb.angularDamping = .4f;
            Vector3 away = (part.bounds.center - body.center).normalized + Random.insideUnitSphere * .5f;
            rb.linearVelocity = away * Random.Range(2.5f, 5f) + push.normalized * 2.5f + Vector3.up * Random.Range(2f, 4f);
            rb.angularVelocity = Random.insideUnitSphere * 12f;
            go.AddComponent<KeyPiece>().settleAt = Time.time + SettleAfter + Random.value;
            pieces.Enqueue(go);
        }
        Object.Destroy(model);
        foreach (Renderer r in shown) r.enabled = false;

        while (pieces.Count > MaxPieces)
        {
            GameObject old = pieces.Dequeue();
            if (old != null) Object.Destroy(old);
        }
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { set = null; looked = false; pieces.Clear(); }
}
