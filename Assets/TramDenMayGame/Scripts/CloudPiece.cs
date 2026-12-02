using UnityEngine;

public sealed class CloudPiece : MonoBehaviour
{
    public enum Kind { Scenery, Island, Fox, Coin, Prism, Flag, Beacon }
    public Kind kind;
    public Sprite[] frames;
    public float framesPerSecond = 6;
    [HideInInspector] public Vector3 origin;
    [HideInInspector] public bool activated;
    SpriteRenderer art;
    void Awake() { art = GetComponent<SpriteRenderer>(); origin = transform.position; }
    public void Frame(int index)
    {
        if (frames != null && frames.Length > 0) art.sprite = frames[Mathf.Clamp(index, 0, frames.Length-1)];
    }
    void Update()
    {
        if (kind != Kind.Coin && kind != Kind.Prism) return;
        float phase = Time.time + origin.x * .31f;
        transform.position = origin + Vector3.up * (.075f * Mathf.Sin(phase * 3));
        if (frames.Length > 1) Frame(Mathf.FloorToInt(phase * framesPerSecond) % frames.Length);
    }
}
