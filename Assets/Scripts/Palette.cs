using UnityEngine;

/// <summary>
/// Neon arcade art bible — every material/light/UI color reads from here.
/// Style: Flat-shaded neon arcade; pieces that score glow.
/// Mood: No sun — dim cool key; emissives and glow carry the frame.
/// </summary>
public static class Palette
{
    public static readonly Color Floor = Hex("#141A2E");
    public static readonly Color Bounds = Hex("#253057");
    public static readonly Color CharacterPrimary = Hex("#19D3F0");
    public static readonly Color CharacterSecondary = Hex("#F037A5");
    public static readonly Color Props = Hex("#7A5CF0");
    public static readonly Color Shadow = Hex("#0B0F1E");
    public static readonly Color Accent = Hex("#F7E04B");
    public static readonly Color Hazard = Hex("#FF3B5C");
    public static readonly Color KeyLight = Hex("#CFE6FF");
    public static readonly Color Sky = Hex("#1A2240");
    public static readonly Color Equator = Hex("#253057");
    public static readonly Color Ground = Hex("#0B0F1E");

    public static Color Hex(string hex)
    {
        if (ColorUtility.TryParseHtmlString(hex, out var c)) return c;
        return Color.magenta;
    }

    public static Material MakeLit(Color color, float emission = 0f)
    {
        var shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null) shader = Shader.Find("Universal Render Pipeline/Simple Lit");
        var mat = new Material(shader);
        mat.color = color;
        mat.SetColor("_BaseColor", color);
        if (emission > 0f)
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * emission);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
        }
        return mat;
    }
}
