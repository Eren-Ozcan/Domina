using Godot;

namespace Domina.Game;

/// <summary>
/// The night both the yard and the title are drawn on, for a window of any shape.
/// </summary>
/// <remarks>
/// <para>
/// The set was drawn on a sheet 1920 wide and 1080 deep. A wider window showed the end of that sheet as a
/// hard black edge down the right, and a taller one showed a band of nothing along the foot. The things
/// standing on the set keep the places they were drawn at, on a <b>stage</b> that stays in the middle of the
/// window; only what has no end of its own — the sky, the wall, the ground, the town's roofs — goes on
/// past it (<see cref="SceneryYard"/>), and what is nearest the eye stands in the corners of the window.
/// </para>
/// </remarks>
public static class NightStage
{
    /// <summary>How wide the set was drawn.</summary>
    public const float Width = 1920f;

    /// <summary>The part of the page the set stands on: its own width, or the window's when that is less.</summary>
    public static Control On(Control page)
    {
        ArgumentNullException.ThrowIfNull(page);

        Control stage = new() { MouseFilter = Control.MouseFilterEnum.Ignore };
        page.AddChild(stage);

        void Fit()
        {
            stage.Position = new Vector2(Margin(page), 0);
            stage.Size = new Vector2(Mathf.Min(page.Size.X, Width), page.Size.Y);
        }

        page.Resized += Fit;
        Fit();
        return stage;
    }

    /// <summary>How much window there is on each side of the stage.</summary>
    public static float Margin(Control page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return Mathf.Max(0, Mathf.Floor((page.Size.X - Width) / 2));
    }

    /// <summary>Stands one printed block on the stage, with nothing to press.</summary>
    public static void Stand(Control stage, SceneryBlock block, Vector2 at = default)
    {
        ArgumentNullException.ThrowIfNull(stage);
        stage.AddChild(new SceneryPiece { Block = block, Position = at });
    }

    /// <summary>
    /// Stands a block at a foot corner of the window itself, whatever its shape: what is nearest the eye frames
    /// the window and not the set.
    /// </summary>
    /// <param name="inset">How far from the corner the block's own origin is.</param>
    public static void Corner(Control page, SceneryBlock block, bool right, Vector2 inset = default)
    {
        ArgumentNullException.ThrowIfNull(page);
        SceneryPiece piece = new() { Block = block };
        page.AddChild(piece);

        void Fit() => piece.Position = new Vector2(right ? page.Size.X : 0, page.Size.Y) + inset;

        page.Resized += Fit;
        Fit();
    }

    /// <summary>A small window onto a set, for a sheet. It fills the room it is given and cuts off what does not fit.</summary>
    /// <param name="least">The least room it is given.</param>
    /// <param name="part">What of the set has to be seen, in the set's own points.</param>
    /// <param name="set">What stands on the set, from the back to the front. The print is kept under the last of them.</param>
    public static Control Print(Vector2 least, Rect2 part, params (SceneryBlock Block, Vector2 At)[] set)
    {
        ArgumentNullException.ThrowIfNull(set);
        Control window = new()
        {
            CustomMinimumSize = least,
            ClipContents = true,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };

        // A window of another shape shows more than the part, so more than the part is kept. It is cut anew round the
        // middle of the part because the engine leaves out a block whose own origin lies above the screen, however
        // much of it would be seen: the hut stood on bare paper.
        Vector2 middle = part.GetCenter();
        Rect2 frame = new(part.Size * -1.1f, part.Size * 2.2f);
        SceneryPiece stage = new()
        {
            Block = SceneryBlock.Once(
                (part, set.Length, set[^1].Block),
                () => set.Aggregate(new SceneryBlock(), (print, one) => print.LayInside(one.Block, one.At - middle, frame))),
        };
        window.AddChild(stage);

        void Fit()
        {
            if (window.Size.X <= 0 || window.Size.Y <= 0)
            {
                return;
            }

            float near = Math.Max(window.Size.X / part.Size.X, window.Size.Y / part.Size.Y);
            stage.Scale = new Vector2(near, near);
            stage.Position = window.Size / 2;
        }

        window.Resized += Fit;
        Fit();
        return window;
    }
}
