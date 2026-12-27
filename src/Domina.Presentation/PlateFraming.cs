namespace Domina.Presentation;

/// <summary>Where on a full-length plate the man stands, and how large, so that what he carries is on it with him.</summary>
/// <remarks>
/// <para>
/// He stands a little to the left of the middle with his weapon on the right. A haft or a long blade is held upright and
/// needs no more; a sword is carried low with its point out ahead, and on a plate as narrow as the roster's the point was
/// past the edge. There he is moved over by as much as it takes, and no further.
/// </para>
/// <para>
/// A man with one arm holds his sword straight out in the other, half as far again. To get that on the plate he would
/// have to be drawn a quarter smaller than the men beside him, so there the edge goes on cutting it off, on purpose.
/// </para>
/// </remarks>
public static class PlateFraming
{
    /// <summary>His own place, as a share of the plate's width.</summary>
    public const float OwnPlace = 0.42f;

    /// <summary>The paper left beside the point, and behind his back.</summary>
    public const float Edge = 4f;

    /// <summary>The most he may be shrunk for it: less than anybody sees from one man to the next.</summary>
    private const float LeastShare = 0.9f;

    /// <summary>How far his back stands out behind his feet, on a man of the plain build.</summary>
    private const float Back = 36f;

    /// <summary>His place across the plate and his size on it.</summary>
    /// <param name="wide">The plate's width.</param>
    /// <param name="scale">The size the plate's height gives him.</param>
    /// <param name="ahead">How far the point is ahead of his feet (<see cref="Ahead"/>).</param>
    /// <param name="girth">How broad he is against the plain build.</param>
    public static (float X, float Scale) Place(float wide, float scale, float ahead, float girth)
    {
        float own = wide * OwnPlace;
        float fits = MathF.Min(scale, (wide - (2 * Edge)) / (ahead + (Back * girth)));
        return own + (ahead * scale) <= wide - Edge || fits < scale * LeastShare
            ? (own, scale)
            : (MathF.Min(own, wide - Edge - (ahead * fits)), fits);
    }

    /// <summary>How far ahead of his feet the point of what he carries is, at his own full size.</summary>
    /// <param name="pose">How he stands.</param>
    /// <param name="weapon">What is in his hand.</param>
    /// <param name="stature">His height against the locked proportions.</param>
    /// <param name="offHand">Is it in the far hand, the near arm being gone?</param>
    public static float Ahead(in RigPose pose, ItemArtKind weapon, float stature, bool offHand)
    {
        // The last corner of each drawing, from the hand: ahead of the bone, and down it.
        (float broad, float down) = weapon switch
        {
            ItemArtKind.Katana => (13.4f, 77.5f),
            ItemArtKind.Tanto or ItemArtKind.PoisonedTanto => (7f, 45.5f),
            ItemArtKind.Jitte or ItemArtKind.Sai => (8f, 74f),
            ItemArtKind.Nodachi => (10f, 125f),
            ItemArtKind.Yari => (10f, 116f),
            ItemArtKind.Tetsubo => (10f, 109f),
            _ => (6f, 0f),
        };

        // The rig's own bones: 74 to the shoulder, 48 to the elbow, 46 to the wrist and 12 into the hand.
        RigPose arms = offHand ? pose.OffHanded() : pose;
        float upper = arms.Torso + (offHand ? arms.FarShoulder : arms.NearShoulder);
        float fore = upper + (offHand ? arms.FarElbow : arms.NearElbow);
        float held = fore + arms.Weapon;
        return stature * ((74 * MathF.Sin(arms.Torso)) - (48 * MathF.Sin(upper)) - (58 * MathF.Sin(fore))
            + (broad * MathF.Cos(held)) - (down * MathF.Sin(held)));
    }
}
