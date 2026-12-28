using TMPro;
using UnityEngine;

/// <summary>
/// A boat's name painted on it (docs/own-boats.md, "Boat names"): on both sides of the hull, in
/// cream letters with a dark edge. Put on by <see cref="BoatAssembler.Apply"/>, and again when the owner renames it.
/// </summary>
public static class BoatNamePlate
{
    private const string HolderName = "Boat name";
    private static readonly Color Paint = new Color(0.96f, 0.9f, 0.74f);

    /// <summary>
    /// Where a name goes on a boat, against its pivot (the water line, bow along +Z): the middle of the letters, the way
    /// they face and the room they have. Measured on the hulls by tools/sailing/measure-name-plates.cs.
    /// </summary>
    private readonly struct Spot
    {
        public readonly Vector3 At, Out;
        public readonly float Width, Height;
        public Spot(Vector3 at, Vector3 @out, float width, float height) { At = at; Out = @out; Width = width; Height = height; }
        public Spot Mirrored => new Spot(new Vector3(-At.x, At.y, At.z), new Vector3(-Out.x, Out.y, Out.z), Width, Height);
    }

    /// <summary>The starboard side; the port side is its mirror.</summary>
    private static Spot Side(BoatItems.Tier tier) => tier switch
    {
        BoatItems.Tier.Galleon => new Spot(new Vector3(5.199f, 3.109f, 9.425f), new Vector3(0.929f, 0.341f, 0.146f), 9.00f, 1.25f),
        BoatItems.Tier.Brigantine => new Spot(new Vector3(3.396f, 1.930f, 7.008f), new Vector3(0.935f, 0.343f, 0.093f), 7.00f, 0.95f),
        BoatItems.Tier.Sloop => new Spot(new Vector3(2.615f, 1.715f, 3.353f), new Vector3(0.981f, 0.170f, 0.091f), 4.60f, 0.58f),
        BoatItems.Tier.FishingBoat => new Spot(new Vector3(1.385f, 0.522f, 0.500f), new Vector3(0.985f, -0.168f, 0.012f), 2.10f, 0.28f),
        _ => new Spot(new Vector3(0.957f, 0.358f, 0.730f), new Vector3(0.928f, -0.367f, 0.068f), 1.50f, 0.24f),
    };

    /// <summary>Paints the name from the boat's recipe on it, or takes an old one off.</summary>
    public static void Put(GameObject boat, BoatItems.Tier tier, string tag)
    {
        if (!boat) return;
        var old = boat.transform.Find(HolderName);
        if (old)
        {
            old.name = "gone";
            if (Application.isPlaying) Object.Destroy(old.gameObject);
            else Object.DestroyImmediate(old.gameObject);
        }
        var name = BoatLook.NameOf(tag);
        if (string.IsNullOrEmpty(name)) return;

        var holder = new GameObject(HolderName).transform;
        holder.SetParent(boat.transform, false);
        var parts = OwnBoatPrefabs.Parts;
        var side = Side(tier);
        // the Sloop's bone hull has ribs standing out over its planks: the name hangs on a board outside them
        if (tier == BoatItems.Tier.Sloop && parts && parts.NameBoard && BoatLook.Parse(tag, tier)["hull"] == 2)
        {
            side = new Spot(side.At + side.Out * BoneRibs, side.Out, side.Width, side.Height);
            Board(holder, side, parts.NameBoard);
            Board(holder, side.Mirrored, parts.NameBoard);
        }
        Write(holder, side, name, parts ? parts.NameFont : null);
        Write(holder, side.Mirrored, name, parts ? parts.NameFont : null);
    }

    private static Material edged;

    /// <summary>The game's font with a dark edge, so the letters read on light planks and dark; one for every boat.</summary>
    private static Material Edged(TMP_FontAsset font)
    {
        if (edged || !font) return edged;
        edged = new Material(font.material) { name = "Boat name" };
        edged.EnableKeyword("OUTLINE_ON");
        edged.SetFloat(ShaderUtilities.ID_OutlineWidth, 0.07f);
        edged.SetFloat(ShaderUtilities.ID_FaceDilate, 0.08f);
        edged.SetFloat(ShaderUtilities.ShaderTag_CullMode, 2f);   // not seen from behind, over the far rail
        edged.SetColor(ShaderUtilities.ID_OutlineColor, new Color(0.13f, 0.08f, 0.05f));
        return edged;
    }

    /// <summary>How far the bone hull's ribs stand out from where the wooden hull's planks are.</summary>
    private const float BoneRibs = 0.42f;

    private static void Board(Transform holder, Spot spot, GameObject prefab)
    {
        var board = Object.Instantiate(prefab, holder, false).transform;
        board.localRotation = Quaternion.LookRotation(-spot.Out, Vector3.up);
        board.localPosition = spot.At - spot.Out * 0.06f;
        board.localScale = new Vector3(spot.Width * 0.92f, spot.Height * 1.1f, 0.1f);
    }

    private static void Write(Transform holder, Spot spot, string name, TMP_FontAsset font)
    {
        var text = new GameObject("Letters").AddComponent<TextMeshPro>();
        var t = text.rectTransform;
        t.SetParent(holder, false);
        t.localPosition = spot.At;
        // text reads from behind its forward: facing into the hull, it reads from outside
        t.localRotation = Quaternion.LookRotation(-spot.Out, Vector3.up);
        t.sizeDelta = new Vector2(spot.Width, spot.Height);
        if (font) text.font = font;
        text.text = name;
        var material = Edged(text.font);
        if (material) text.fontSharedMaterial = material;
        text.color = Paint;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.NoWrap;
        text.richText = false;
        text.enableAutoSizing = true;
        text.fontSizeMin = 0.5f;
        text.fontSizeMax = spot.Height * 10f;
        text.renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }
}
