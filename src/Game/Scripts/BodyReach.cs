using Domina.Presentation;
using Godot;

namespace Domina.Game;

/// <summary>Reads off a figure the ground its drawings cover as it is posed now, arms and weapon with them.</summary>
/// <remarks>
/// <para>
/// It goes by what hangs on the bones and not by the bones: what a man holds, wears or has lost is in it without
/// being told, and a limb that came off is out of it.
/// </para>
/// <para>
/// Going over the whole figure is dear, so it is done once and again only when something was hung on him or came off
/// (<see cref="WarriorRig.Dressing"/>). In between a drawing lies still on the joint it hangs from, and all that is
/// read is how each joint is turned and whether it is shown.
/// </para>
/// </remarks>
internal sealed class BodyReach(WarriorRig figure)
{
    /// <summary>Drawings smaller than this, in points across, are details on a larger one.</summary>
    private const float Detail = 14f;

    /// <summary>One joint, after the one it hangs from, with the boxes of what is drawn on it in its own points.</summary>
    private readonly record struct Joint(Node2D Node, int Under, Rect2[] Boxes);

    private readonly List<Joint> _joints = [];

    private readonly List<BodyPiece> _pieces = [];

    /// <summary>Where each joint is in this reading, and whether anything on it is seen.</summary>
    private Transform2D[] _spaces = [];
    private bool[] _seen = [];

    private int _dressing = -1;

    /// <summary>The pieces of the figure, in the space it stands in. The next reading writes over them.</summary>
    public IReadOnlyList<BodyPiece> Read()
    {
        if (_dressing != figure.Dressing)
        {
            _dressing = figure.Dressing;
            _joints.Clear();
            Survey(figure, -1);
            (_spaces, _seen) = (new Transform2D[_joints.Count], new bool[_joints.Count]);
        }

        _pieces.Clear();
        for (int i = 0; i < _joints.Count; i++)
        {
            Joint joint = _joints[i];
            _seen[i] = (joint.Under < 0 || _seen[joint.Under]) && joint.Node.Visible;
            if (!_seen[i])
            {
                continue;
            }

            Transform2D space = joint.Node.Transform;
            _spaces[i] = joint.Under < 0 ? space : _spaces[joint.Under] * space;
            foreach (Rect2 box in joint.Boxes)
            {
                Add(_spaces[i], box);
            }
        }

        return _pieces;
    }

    private void Add(in Transform2D space, in Rect2 box)
    {
        float wide = box.Size.X * space.X.Length();
        float high = box.Size.Y * space.Y.Length();
        bool tall = high >= wide;
        Vector2 middle = space * box.GetCenter();
        Vector2 half = tall ? space.Y * (box.Size.Y / 2) : space.X * (box.Size.X / 2);
        _pieces.Add(new BodyPiece(
            new ScenePoint(middle.X - half.X, middle.Y - half.Y),
            new ScenePoint(middle.X + half.X, middle.Y + half.Y),
            tall ? wide : high));
    }

    /// <summary>Finds the joints of a figure and what is drawn on each.</summary>
    /// <remarks>A plain node is taken for a joint, which may turn; a drawing is fixed to the node it is hung on.</remarks>
    private void Survey(Node2D joint, int under)
    {
        int here = _joints.Count;
        List<Rect2> boxes = [];
        List<Node2D> joints = [];
        _joints.Add(default);
        Collect(joint, Transform2D.Identity, boxes, joints);
        _joints[here] = new Joint(joint, under, Outermost(boxes));
        foreach (Node2D next in joints)
        {
            Survey(next, here);
        }
    }

    private static void Collect(Node2D node, Transform2D space, List<Rect2> boxes, List<Node2D> joints)
    {
        foreach (Node child in node.GetChildren())
        {
            if (child is Sprite2D or Polygon2D or Line2D)
            {
                Node2D drawn = (Node2D)child;
                if (!drawn.Visible)
                {
                    continue;
                }

                Transform2D its = space * drawn.Transform;
                Rect2 box = its * BoxOf(drawn);
                if (Mathf.Max(box.Size.X, box.Size.Y) >= Detail)
                {
                    boxes.Add(box);
                }

                Collect(drawn, its, boxes, joints);
            }
            else if (child is Node2D joint)
            {
                joints.Add(joint);
            }
        }
    }

    /// <summary>Leaves out every box that lies in another one: the edge on a blade, the robe under a cuirass.</summary>
    private static Rect2[] Outermost(List<Rect2> boxes)
    {
        List<Rect2> outer = [];
        foreach (Rect2 box in boxes.OrderByDescending(one => one.Area))
        {
            if (!outer.Exists(one => one.Grow(2).Encloses(box)))
            {
                outer.Add(box);
            }
        }

        return [.. outer];
    }

    private static Rect2 BoxOf(Node2D drawn) => drawn switch
    {
        Sprite2D sprite => sprite.GetRect(),
        Polygon2D shape => Round(shape.Polygon, 0),
        Line2D line => Round(line.Points, line.Width / 2),
        _ => default,
    };

    private static Rect2 Round(Vector2[] points, float room)
    {
        if (points.Length == 0)
        {
            return default;
        }

        Rect2 box = new(points[0], Vector2.Zero);
        foreach (Vector2 point in points)
        {
            box = box.Expand(point);
        }

        return box.Grow(room);
    }
}
