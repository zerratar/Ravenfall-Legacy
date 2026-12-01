using UnityEngine;

/// <summary>
///     The streak a Charge or a Lunge leaves (PlayerCombat.CloseGap): a line of light from where the fighter stood to
///     where it lands, thinning out and gone in a third of a second. With Weapon effects on, not in potato mode.
/// </summary>
public static class GapCloserFx
{
    private static Material material;

    public static void Streak(Vector3 from, Vector3 to, Color color)
    {
        var game = GameManager.Instance;
        if (!GraphicsToggler.GraphicsEnabled || (game && game.PotatoMode)) return;
        var go = new GameObject("Gap Closer Streak");
        go.AddComponent<Fader>().Begin(from, to, color);
    }

    private sealed class Fader : MonoBehaviour
    {
        private const float Seconds = 0.35f;
        private LineRenderer line;
        private Color color;
        private float born;

        public void Begin(Vector3 from, Vector3 to, Color c)
        {
            color = c;
            born = Time.time;
            line = gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = true;
            line.positionCount = 2;
            line.SetPosition(0, from);
            line.SetPosition(1, to);
            line.alignment = LineAlignment.View;
            // thin where it started, wide where the fighter is
            line.widthCurve = new AnimationCurve(new Keyframe(0f, 0.05f), new Keyframe(1f, 0.55f));
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            line.receiveShadows = false;
            if (!material)
            {
                var template = Resources.Load<Material>("HeroTrail");
                material = template ? new Material(template) : new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit") ?? Shader.Find("Sprites/Default"));
                material.name = "Gap Closer Streak";
                material.hideFlags = HideFlags.DontSave;
            }
            line.sharedMaterial = material;
            Update();
        }

        private void Update()
        {
            var t = (Time.time - born) / Seconds;
            if (t >= 1f)
            {
                Destroy(gameObject);
                return;
            }
            var fade = 1f - t;
            var head = color * fade;
            head.a = fade;
            var tail = color * (fade * fade * 0.4f);
            tail.a = fade * fade * 0.4f;
            line.startColor = tail;
            line.endColor = head;
        }
    }
}
