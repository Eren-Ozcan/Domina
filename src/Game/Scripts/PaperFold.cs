using Godot;

namespace Domina.Game;

/// <summary>
/// The foot of a list that goes on: the paper is wiped over the last of it, so that a row cut in two reads as a page
/// that can be turned and not as a mistake.
/// </summary>
/// <remarks>It is there only while there is more below, it is no part of what the list lays out, and it gives way to the
/// thing the hand is on.</remarks>
public sealed partial class PaperFold : Node2D
{
    private const float High = 34;

    private readonly ScrollContainer _over;
    private readonly Color _paper;

    private PaperFold(ScrollContainer over, Color paper) => (_over, _paper) = (over, paper);

    /// <summary>Lays one over the foot of a list.</summary>
    /// <param name="list">The list. Its content has to be in it already.</param>
    /// <param name="paper">The paper it lies on.</param>
    public static void On(ScrollContainer list, Color paper)
    {
        ArgumentNullException.ThrowIfNull(list);
        PaperFold fold = new(list, paper);
        list.AddChild(fold);
        list.Resized += fold.QueueRedraw;
        list.GetVScrollBar().Changed += fold.QueueRedraw;
        list.GetVScrollBar().ValueChanged += _ => fold.QueueRedraw();
    }

    public override void _EnterTree() => GetViewport().GuiFocusChanged += OnFocus;

    public override void _ExitTree() => GetViewport().GuiFocusChanged -= OnFocus;

    private void OnFocus(Control owner) => QueueRedraw();

    public override void _Draw()
    {
        VScrollBar bar = _over.GetVScrollBar();
        if (bar.Value + bar.Page >= bar.MaxValue - 4)
        {
            return;
        }

        // Never over the thing the hand is on.
        Vector2 room = _over.Size;
        if (GetViewport().GuiGetFocusOwner() is Control held && _over.IsAncestorOf(held)
            && held.GetGlobalRect().End.Y > _over.GetGlobalRect().End.Y - High)
        {
            return;
        }

        float wide = room.X - (bar.Visible ? bar.Size.X + 3 : 0);
        const int Steps = 6;
        for (int i = 0; i < Steps; i++)
        {
            // Laid over one another, each a little lower: wiped in steps, as every graded colour here is.
            float top = room.Y - (High * (1 - (i / (float)Steps)));
            DrawRect(new Rect2(0, top, wide, room.Y - top), new Color(_paper, 0.42f));
        }

        DrawRect(new Rect2(0, room.Y - 4, wide, 4), _paper);
    }
}
