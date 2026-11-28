using UnityEngine;

/// <summary>One part of a broken key: tumbles for a few seconds, then stays put for good.</summary>
public sealed class KeyPiece : MonoBehaviour
{
    public float settleAt;

    void Update()
    {
        if (Time.time < settleAt) return;
        var rb = GetComponent<Rigidbody>();
        // Still falling or rolling? Give it a little longer.
        if (rb != null && rb.linearVelocity.sqrMagnitude > .05f && Time.time < settleAt + 4f) return;
        if (rb != null) Destroy(rb);
        var box = GetComponent<Collider>();
        if (box != null) Destroy(box);
        Destroy(this);
    }
}
