using TMPro;
using UnityEngine;

/// <summary>
/// World text (names, levels, damage numbers, the arena's lines: every 3D TextMesh Pro text) kept in front of the
/// volumetric clouds. The clouds are laid over the finished scene, and see-through text writes no depth, so wherever
/// the sky was behind a text the clouds covered it (the owner, 2026-11-29). Each text's renderers get a rendering layer
/// bit (<see cref="Bit"/>) the moment TextMesh Pro builds its mesh, and <see cref="SkyClouds"/> draws those renderers
/// into a mask with Hidden/Ravenfall/WorldTextMask before it lays the clouds down, keeping the scene as it was under the
/// mask. Nothing else about the text or the clouds changes.
/// </summary>
public static class WorldTextMask
{
    /// <summary>The rendering layer bit that marks world text; no light or decal uses it.</summary>
    public const uint Bit = 1u << 29;

    private static Shader shader;
    private static bool hooked;

    /// <summary>The override shader that draws the mask, or null when it is missing or unsupported.</summary>
    public static Shader Shader
    {
        get
        {
            if (!shader)
            {
                shader = Resources.Load<Shader>("WorldTextMask");
                if (shader && !shader.isSupported) shader = null;
            }
            return shader;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Hook()
    {
        if (hooked) return;
        hooked = true;
        TMPro_EventManager.TEXT_CHANGED_EVENT.Add(TextChanged);
    }

    private static void TextChanged(Object changed)
    {
        // only 3D text: a canvas's text is UI, drawn after the clouds anyway
        if (changed is not TextMeshPro text || !text) return;
        Mark(text.renderer);
        if (text.textInfo == null || text.textInfo.materialCount <= 1) return;
        // the fallback fonts' and sprites' glyphs are in sub meshes of their own
        foreach (var sub in text.GetComponentsInChildren<TMP_SubMesh>(true))
            if (sub) Mark(sub.renderer);
    }

    private static void Mark(Renderer renderer)
    {
        if (renderer && (renderer.renderingLayerMask & Bit) == 0)
            renderer.renderingLayerMask |= Bit;
    }
}
