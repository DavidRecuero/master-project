using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Flash of the whole tube when the player takes an item from the pipe: every tube piece turns to the flash colour
/// at once and fades back to its own tint, so the path of that pipe stands out for a moment, also under crossings.
/// PipeView adds it with its tube pieces. Only enabled while flashing. A new tap restarts it.
/// </summary>
public class PipeFlashFx : MonoBehaviour
{
    private readonly List<SpriteRenderer> _pieces = new List<SpriteRenderer>();
    private readonly List<Color> _baseColors = new List<Color>();
    private Color _flashColor;
    private float _duration;
    private float _elapsed;

    public bool IsPlaying { get; private set; }

    /// <param name="flashColor">Colour at the start of the flash. Alpha = how much of it (1 = full colour).</param>
    public void Initialize(IEnumerable<SpriteRenderer> pieces, Color flashColor, float seconds)
    {
        _pieces.Clear();
        _baseColors.Clear();
        foreach (SpriteRenderer piece in pieces)
        {
            if (piece == null) continue;
            _pieces.Add(piece);
            _baseColors.Add(piece.color);
        }

        _flashColor = flashColor;
        _duration = Mathf.Max(0.01f, seconds);
        Stop();
    }

    /// <summary>Flashes from the start (restarts it if it was still fading).</summary>
    public void Play()
    {
        if (_pieces.Count == 0) return;
        _elapsed = 0f;
        IsPlaying = true;
        enabled = true;
        Apply(0f);
    }

    /// <summary>Puts every piece back to its own tint.</summary>
    public void Stop()
    {
        IsPlaying = false;
        enabled = false;
        Apply(1f);
    }

    private void Update()
    {
        if (!IsPlaying) return;

        _elapsed += Time.deltaTime;
        float t = _elapsed / _duration;
        if (t >= 1f)
        {
            Stop();
            return;
        }
        Apply(t);
    }

    private void Apply(float t)
    {
        float amount = Amount(t, _flashColor.a);
        for (int i = 0; i < _pieces.Count; i++)
        {
            if (_pieces[i] != null) _pieces[i].color = ColorAt(_baseColors[i], _flashColor, amount);
        }
    }

    /// <summary>
    /// How much flash colour there is at progress t (0..1): all of it (strength) at the start, fading out
    /// quickly at first and softly at the end.
    /// </summary>
    public static float Amount(float t, float strength)
    {
        float left = 1f - Mathf.Clamp01(t);
        return Mathf.Clamp01(strength) * left * left;
    }

    /// <summary>
    /// The piece's tint mixed with the flash colour. The flash keeps the piece's depth tint (a lower layer flashes
    /// a bit darker) and its alpha.
    /// </summary>
    public static Color ColorAt(Color baseColor, Color flashColor, float amount)
    {
        Color flash = new Color(flashColor.r * baseColor.r, flashColor.g * baseColor.g, flashColor.b * baseColor.b, baseColor.a);
        return Color.Lerp(baseColor, flash, Mathf.Clamp01(amount));
    }
}
