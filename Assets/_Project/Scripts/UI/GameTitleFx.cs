using UnityEngine;

/// <summary>
/// Idle life for the game title (GameTitle prefab): each word floats up and down and tilts a little, the second
/// one half a beat behind the first, so the title sways like it hangs from the pipe. Pure visuals, unscaled time.
/// </summary>
public class GameTitleFx : MonoBehaviour
{
    [Tooltip("The words, top to bottom (PIPE, MESS)")]
    [SerializeField] private RectTransform[] words;

    [Tooltip("Seconds of one sway")]
    public float period = 2.4f;
    [Tooltip("How far a word floats up and down (canvas units)")]
    public float bob = 10f;
    [Tooltip("Tilt at the ends of the sway (degrees)")]
    public float tilt = 2.5f;
    [Tooltip("Delay of each word behind the previous one, in sways (0.5 = opposite)")]
    public float phaseStep = 0.5f;

    private Vector2[] _rest;

    private void Awake()
    {
        _rest = new Vector2[words != null ? words.Length : 0];
        for (int i = 0; i < _rest.Length; i++)
        {
            if (words[i] != null) _rest[i] = words[i].anchoredPosition;
        }
    }

    private void Update() => Apply(Time.unscaledTime);

    private void OnDisable()
    {
        if (_rest == null) return;
        for (int i = 0; i < _rest.Length; i++)
        {
            if (words[i] == null) continue;
            words[i].anchoredPosition = _rest[i];
            words[i].localRotation = Quaternion.identity;
        }
    }

    private void Apply(float time)
    {
        if (_rest == null) return;
        for (int i = 0; i < _rest.Length; i++)
        {
            if (words[i] == null) continue;
            float wave = Wave(time, period, i * phaseStep);
            words[i].anchoredPosition = _rest[i] + new Vector2(0f, bob * wave);
            // Tilts a quarter of a sway behind the float, so it leans while it moves, not at the top
            words[i].localRotation = Quaternion.Euler(0f, 0f, tilt * Wave(time, period, i * phaseStep + 0.25f));
        }
    }

    /// <summary>-1..1 sine wave of that period, delayed by phase (in periods).</summary>
    public static float Wave(float time, float period, float phase)
    {
        if (period <= 0f) return 0f;
        return Mathf.Sin((time / period - phase) * Mathf.PI * 2f);
    }
}
