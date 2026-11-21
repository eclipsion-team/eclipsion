using System.Linq;
using System.Numerics;
using Content.Shared._Crescent.Factions;
using Content.Shared._Crescent.Warfront;
using Content.Client._Crescent.FactionOps;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Input;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._Crescent.Warfront;

public sealed class WarfrontMapControl : Control
{
    private static readonly Color Background = Color.FromHex("#0d1016");
    private static readonly Color GridColor = Color.FromHex("#1a2030");
    private static readonly Color LinkColor = Color.FromHex("#4f5566");
    private static readonly Color FrontColor = Color.FromHex("#b0563f");
    private static readonly Color LaneColor = Color.FromHex("#3a3f4c");
    private static readonly Color Neutral = Color.FromHex("#8a8f9c");
    private static readonly Color LockedColor = Color.FromHex("#d9c05a");
    private static readonly Color LabelColor = Color.FromHex("#dddde3");
    private static readonly Color TagColor = Color.FromHex("#9a9fab");
    private static readonly Color RegionColor = Color.FromHex("#7a8399");
    private static readonly Color FogColor = Color.FromHex("#1c1f26");
    private static readonly Color FogEdge = Color.FromHex("#565b68");
    private static readonly Color PendingColor = Color.OrangeRed;
    private static readonly Color AgentColor = Color.SkyBlue;
    private static readonly Color CaravanColor = Color.FromHex("#e3b448");
    private static readonly Color ShipColor = Color.FromHex("#8fb4e0");
    private static readonly Color LegendBack = Color.FromHex("#15171c").WithAlpha(0.92f);
    private static readonly Color LegendEdge = Color.FromHex("#4d4d55");

    private bool _legendOpen;
    private UIBox2 _legendBox;

    private const float Margin = 60f;
    // the map is a lot wider than it is tall, let it stretch up to this much instead of leaving empty space
    private const float MaxStretch = 1.5f;
    private const float MaxZoom = 4f;
    private const float DragDistance = 5f;

    private readonly IPrototypeManager _proto;
    private readonly IGameTiming _timing;
    private readonly Font _font;
    private readonly Font _small;
    private readonly Font _bold;

    private WarfrontState? _state;
    private TimeSpan _stateAt;

    private float _zoom = 1f;
    private Vector2 _pan;
    private bool _mouseDown;
    private bool _dragging;
    private Vector2 _downPos;
    private Vector2 _lastPos;
    private Vector2? _hover;

    public string? Selected;

    public event Action<string>? OnSelected;

    public WarfrontMapControl()
    {
        _proto = IoCManager.Resolve<IPrototypeManager>();
        _timing = IoCManager.Resolve<IGameTiming>();
        RectClipContent = true;
        MouseFilter = MouseFilterMode.Stop;

        var cache = IoCManager.Resolve<IResourceCache>();
        _font = new VectorFont(cache.GetResource<FontResource>("/Fonts/NotoSans/NotoSans-Regular.ttf"), 10);
        _small = new VectorFont(cache.GetResource<FontResource>("/Fonts/NotoSans/NotoSans-Regular.ttf"), 8);
        _bold = new VectorFont(cache.GetResource<FontResource>("/Fonts/NotoSans/NotoSans-Bold.ttf"), 11);
    }

    public void SetState(WarfrontState state)
    {
        _state = state;
        _stateAt = _timing.RealTime;
    }

    private bool TryGetTransform(out Vector2 min, out Vector2 scale, out Vector2 offset, out float maxY)
    {
        min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        scale = Vector2.One;
        offset = default;
        maxY = 0f;

        var any = false;
        foreach (var sector in _proto.EnumeratePrototypes<WarSectorPrototype>())
        {
            min = Vector2.Min(min, sector.Position);
            max = Vector2.Max(max, sector.Position);
            any = true;
        }

        if (!any || PixelSize.X <= 2 * Margin || PixelSize.Y <= 2 * Margin)
            return false;

        var size = Vector2.Max(max - min, new Vector2(0.01f));
        var available = new Vector2(PixelSize.X - 2 * Margin, PixelSize.Y - 2 * Margin);
        var x = available.X / size.X;
        var y = available.Y / size.Y;
        scale = new Vector2(MathF.Min(x, y * MaxStretch), MathF.Min(y, x * MaxStretch)) * _zoom;

        // can scroll until the edge of the map reaches the edge of the view, not further
        var half = size * scale * (1f - 1f / _zoom) / 2f;
        _pan = Vector2.Clamp(_pan, -half, half);

        offset = new Vector2(Margin, Margin) + (available - size * scale) / 2f + _pan;
        maxY = max.Y;
        return true;
    }

    private static Vector2 ToScreen(Vector2 world, Vector2 min, float maxY, Vector2 scale, Vector2 offset)
    {
        return offset + new Vector2((world.X - min.X) * scale.X, (maxY - world.Y) * scale.Y);
    }

    private static Vector2 ToWorld(Vector2 screen, Vector2 min, float maxY, Vector2 scale, Vector2 offset)
    {
        var rel = (screen - offset) / scale;
        return new Vector2(rel.X + min.X, maxY - rel.Y);
    }

    private float NodeRadius(WarSectorPrototype sector)
    {
        return (sector.Capital ? 15f : 11f) * UIScale;
    }

    private Color OwnerColor(string? owner)
    {
        if (owner == null || _state == null)
            return Neutral;

        return _state.Colors.TryGetValue(owner, out var color) ? color : Neutral;
    }

    private WarSectorInfo? Info(string id)
    {
        return _state?.Sectors.FirstOrDefault(s => s.Id == id);
    }

    // the owner if we know it, null for militia and the fog alike
    private string? KnownOwner(WarSectorPrototype sector)
    {
        if (WarMath.IsHeadquarters(sector))
            return sector.Owner;

        var info = Info(sector.ID);
        return info is { OwnerKnown: true } ? info.Owner : null;
    }

    private void DrawDashed(DrawingHandleScreen handle, Vector2 from, Vector2 to, Color color, float dash = 8f)
    {
        var length = (to - from).Length();
        if (length < 1f)
            return;

        var dir = (to - from) / length;
        dash *= UIScale;
        for (var d = 0f; d < length; d += dash * 2f)
        {
            handle.DrawLine(from + dir * d, from + dir * MathF.Min(length, d + dash), color);
        }
    }

    private void DrawThick(DrawingHandleScreen handle, Vector2 from, Vector2 to, Color color, int width)
    {
        var length = (to - from).Length();
        if (length < 0.5f)
            return;

        var normal = new Vector2(-(to - from).Y, (to - from).X) / length;
        for (var i = 0; i < width; i++)
        {
            var shift = normal * (i - (width - 1) / 2f);
            handle.DrawLine(from + shift, to + shift, color);
        }
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        handle.DrawRect(new UIBox2(Vector2.Zero, PixelSize), Background);

        if (_state == null || !TryGetTransform(out var min, out var scale, out var offset, out var maxY))
            return;

        var sectors = _proto.EnumeratePrototypes<WarSectorPrototype>().ToList();
        var points = sectors.ToDictionary(s => s.ID, s => ToScreen(s.Position, min, maxY, scale, offset));

        DrawGrid(handle, min, maxY, scale, offset);
        DrawTerritory(handle, sectors, points, scale);
        DrawLinks(handle, sectors, points);
        DrawMoves(handle, points);
        DrawJourneys(handle, points);

        // everything a label must not sit on top of
        var taken = new List<UIBox2>();

        foreach (var sector in sectors)
        {
            DrawNode(handle, sector, points[sector.ID]);

            var radius = NodeRadius(sector) + 4f * UIScale;
            var center = points[sector.ID];
            taken.Add(new UIBox2(center - new Vector2(radius), center + new Vector2(radius)));
            taken.Add(new UIBox2(center.X - radius, center.Y - radius - 10f * UIScale, center.X + radius, center.Y - radius));
            // the ship count sits up and right of it
            if (Info(sector.ID) is { ShipCount: > 0 })
                taken.Add(new UIBox2(center.X + radius * 0.5f, center.Y - radius * 1.5f, center.X + radius * 2.2f, center.Y - radius * 0.3f));
        }

        taken.Add(_legendBox);

        // every name picks its spot first, capitals first, then the region titles fit in around them
        var names = sectors.OrderByDescending(s => s.Capital).ThenByDescending(s => s.Locked)
            .Select(s => PlanName(handle, s, points[s.ID], taken))
            .ToList();

        DrawRegions(handle, sectors, min, maxY, scale, offset, taken);

        // names last so no circle ends up on top of one
        foreach (var name in names)
        {
            DrawName(handle, name);
        }
        DrawLegend(handle);
        DrawHover(handle, points);
    }

    // faint lines so the dark doesn't look like an empty window
    private void DrawGrid(DrawingHandleScreen handle, Vector2 min, float maxY, Vector2 scale, Vector2 offset)
    {
        var step = 2f;
        var topLeft = ToWorld(Vector2.Zero, min, maxY, scale, offset);
        var bottomRight = ToWorld(PixelSize, min, maxY, scale, offset);

        for (var x = MathF.Floor(topLeft.X / step) * step; x <= bottomRight.X; x += step)
        {
            var sx = ToScreen(new Vector2(x, 0f), min, maxY, scale, offset).X;
            handle.DrawLine(new Vector2(sx, 0f), new Vector2(sx, PixelSize.Y), GridColor);
        }

        for (var y = MathF.Floor(bottomRight.Y / step) * step; y <= topLeft.Y; y += step)
        {
            var sy = ToScreen(new Vector2(0f, y), min, maxY, scale, offset).Y;
            handle.DrawLine(new Vector2(0f, sy), new Vector2(PixelSize.X, sy), GridColor);
        }
    }

    // a soft glow of the owner's colour under every sector, so held ground reads as one patch
    private void DrawTerritory(DrawingHandleScreen handle, List<WarSectorPrototype> sectors, Dictionary<string, Vector2> points,
        Vector2 scale)
    {
        var reach = MathF.Min(scale.X, scale.Y) * 1.1f;
        foreach (var sector in sectors)
        {
            if (WarMath.IsHub(sector) || KnownOwner(sector) is not { } owner)
                continue;

            var color = OwnerColor(owner);
            for (var i = 0; i < 8; i++)
            {
                handle.DrawCircle(points[sector.ID], reach * (1f - i * 0.1f), color.WithAlpha(0.018f));
            }
        }
    }

    private void DrawLinks(DrawingHandleScreen handle, List<WarSectorPrototype> sectors, Dictionary<string, Vector2> points)
    {
        foreach (var sector in sectors)
        {
            foreach (var link in sector.Links)
            {
                if (!_proto.TryIndex(link, out var other))
                    continue;

                var from = points[sector.ID];
                var to = points[other.ID];

                // the corporate lanes in the colour of whoever runs them
                if (WarMath.IsHeadquarters(sector) || WarMath.IsHeadquarters(other))
                {
                    var hq = WarMath.IsHeadquarters(sector) ? sector : other;
                    DrawDashed(handle, from, to, OwnerColor(hq.Owner).WithAlpha(0.45f));
                    continue;
                }

                if (sector.Remote > 0 || other.Remote > 0)
                {
                    DrawDashed(handle, from, to, LaneColor);
                    continue;
                }

                var a = KnownOwner(sector);
                var b = KnownOwner(other);
                var locked = sector.Locked || other.Locked;

                if (!locked && a != null && a == b)
                    DrawThick(handle, from, to, OwnerColor(a).WithAlpha(0.55f), 2);
                else if (!locked && a != null && b != null && a != b)
                    DrawThick(handle, from, to, FrontColor.WithAlpha(0.8f), 2);
                else
                    handle.DrawLine(from, to, LinkColor);
            }
        }
    }

    private void DrawNode(DrawingHandleScreen handle, WarSectorPrototype sector, Vector2 center)
    {
        var info = Info(sector.ID);
        var radius = NodeRadius(sector);
        var fogged = info != null && !info.OwnerKnown;
        var color = WarMath.IsHub(sector) ? LockedColor : fogged ? FogColor : OwnerColor(KnownOwner(sector));

        if (!fogged)
            handle.DrawCircle(center, radius + 3f * UIScale, color.WithAlpha(0.18f));

        handle.DrawCircle(center, radius, Background);
        handle.DrawCircle(center, radius, color.WithAlpha(fogged ? 0.8f : 0.55f));
        handle.DrawCircle(center, radius, fogged ? FogEdge : color, false);

        if (sector.Capital)
            handle.DrawCircle(center, radius + 4f * UIScale, color, false);

        if (_state == null)
            return;

        if (_state.Infiltrating.Contains(sector.ID))
            handle.DrawCircle(center, radius + 10f * UIScale, AgentColor, false);

        if (_state.Pending.Contains(sector.ID))
            handle.DrawCircle(center, radius + 7f * UIScale, PendingColor, false);

        if (sector.ID == Selected)
        {
            handle.DrawCircle(center, radius + 2f * UIScale, Color.White, false);
            handle.DrawCircle(center, radius + 2.5f * UIScale, Color.White, false);
        }

        // our agent network lives here
        if (info is { Cell: true })
            Diamond(handle, center + new Vector2(radius * 0.8f, radius * 0.8f), 5f * UIScale, AgentColor);

        // a little hull and how many ships are in orbit, top right of the node
        if (info is { ShipCount: > 0 })
        {
            var at = center + new Vector2(radius * 0.9f, -radius * 0.9f);
            var size = 5f * UIScale;
            handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, new[]
            {
                at + new Vector2(size * 1.4f, 0f), at + new Vector2(-size, -size * 0.8f), at + new Vector2(-size, size * 0.8f),
            }, ShipColor);
            DrawOutlined(handle, _small, at + new Vector2(size * 1.6f, -size), info.ShipCount.ToString(), ShipColor);
        }

        // one notch for every battle it can still lose
        if (!sector.Locked && info != null && info.Intel >= WarMath.IntelWorks)
        {
            var notch = 4f * UIScale;
            var gap = 2f * UIScale;
            var max = WarMath.MaxHold(sector);
            var left = center.X - (max * (notch + gap) - gap) / 2f;
            for (var i = 0; i < max; i++)
            {
                var corner = new Vector2(left + i * (notch + gap), center.Y - radius - notch - 4f * UIScale);
                handle.DrawRect(new UIBox2(corner, corner + new Vector2(notch)), color, i < info.Hold);
            }
        }

        // how many units stand there, ? when nobody of ours has counted them
        if (!sector.Locked && info != null)
        {
            var count = info.UnitCount >= 0 ? info.UnitCount.ToString() : "?";
            var size = handle.GetDimensions(_bold, count, UIScale);
            handle.DrawString(_bold, center - size / 2f, count, UIScale, fogged ? FogEdge : Color.White);
        }
    }

    private void Diamond(DrawingHandleScreen handle, Vector2 at, float size, Color color)
    {
        var shape = new[]
        {
            at + new Vector2(0f, -size), at + new Vector2(size, 0f), at + new Vector2(0f, size),
            at + new Vector2(0f, -size), at + new Vector2(0f, size), at + new Vector2(-size, 0f),
        };
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, shape, color);
    }

    private static float Overlap(UIBox2 a, UIBox2 b)
    {
        var w = MathF.Min(a.Right, b.Right) - MathF.Max(a.Left, b.Left);
        var h = MathF.Min(a.Bottom, b.Bottom) - MathF.Max(a.Top, b.Top);
        return w > 0 && h > 0 ? w * h : 0f;
    }

    private static readonly Vector2[] Outline =
    {
        new(-1f, 0f), new(1f, 0f), new(0f, -1f), new(0f, 1f),
        new(-1f, -1f), new(1f, 1f), new(-1f, 1f), new(1f, -1f),
    };

    // a dark rim round the letters instead of a box, lines and glow still show between the words
    private void DrawOutlined(DrawingHandleScreen handle, Font font, Vector2 at, string text, Color color)
    {
        var rim = MathF.Max(1f, UIScale);
        foreach (var shift in Outline)
        {
            handle.DrawString(font, at + shift * rim, text, UIScale, Background);
        }

        handle.DrawString(font, at, text, UIScale, color);
    }

    private sealed class NameLabel
    {
        public UIBox2 Box;
        public string Name = string.Empty;
        public string? Tag;
        public Color Color;
        public Vector2 NameSize;
        public Vector2 TagSize;

        // -1 text hangs off the left edge, 0 centred, 1 off the right edge
        public int Align;
    }

    private float Crowding(UIBox2 box, List<UIBox2> taken)
    {
        var pad = 1f * UIScale;
        var grown = new UIBox2(box.TopLeft - new Vector2(pad), box.BottomRight + new Vector2(pad));
        var score = taken.Sum(other => Overlap(grown, other));

        if (box.Left < 0 || box.Top < 0 || box.Right > PixelSize.X || box.Bottom > PixelSize.Y)
            score += box.Width * box.Height * 0.5f;

        return score;
    }

    // a name only ever sits right against its own node: under it, beside it or over it.
    // when all four are crowded it takes the least crowded one, it never wanders off towards another sector
    private NameLabel PlanName(DrawingHandleScreen handle, WarSectorPrototype sector, Vector2 center, List<UIBox2> taken)
    {
        var info = Info(sector.ID);
        var fogged = info != null && !info.OwnerKnown;
        var owner = KnownOwner(sector);
        var label = new NameLabel
        {
            Name = Loc.GetString(sector.Name),
            Color = WarMath.IsHub(sector) ? LockedColor
                : fogged ? FogEdge
                : owner != null ? Color.InterpolateBetween(OwnerColor(owner), Color.White, 0.35f)
                : LabelColor,
        };

        // what kind of place it is stays hidden in the fog too
        if (sector.Kind != WarSectorKind.Plain && !fogged)
            label.Tag = Loc.GetString($"warfront-kind-tag-{sector.Kind.ToString().ToLowerInvariant()}");

        label.NameSize = handle.GetDimensions(_font, label.Name, UIScale);
        label.TagSize = label.Tag == null ? Vector2.Zero : handle.GetDimensions(_small, label.Tag, UIScale);
        var size = new Vector2(MathF.Max(label.NameSize.X, label.TagSize.X), label.NameSize.Y + label.TagSize.Y);

        var r = NodeRadius(sector);
        var gap = 3f * UIScale;
        var notches = 10f * UIScale;
        var spots = new (Vector2 Corner, int Align)[]
        {
            (new Vector2(center.X - size.X / 2f, center.Y + r + gap), 0),
            (new Vector2(center.X + r + gap * 2, center.Y - label.NameSize.Y / 2f), -1),
            (new Vector2(center.X - r - gap * 2 - size.X, center.Y - label.NameSize.Y / 2f), 1),
            (new Vector2(center.X - size.X / 2f, center.Y - r - notches - gap - size.Y), 0),
        };

        var bestScore = float.MaxValue;
        for (var i = 0; i < spots.Length; i++)
        {
            var box = new UIBox2(spots[i].Corner, spots[i].Corner + size);
            // under the node reads best, the others have to be clearly less crowded to win
            var score = Crowding(box, taken) * (1f + i * 0.35f);
            if (score >= bestScore)
                continue;

            bestScore = score;
            label.Box = box;
            label.Align = spots[i].Align;
            if (score <= 0f)
                break;
        }

        taken.Add(label.Box);
        return label;
    }

    private void DrawName(DrawingHandleScreen handle, NameLabel label)
    {
        float X(float width)
        {
            return label.Align switch
            {
                -1 => label.Box.Left,
                1 => label.Box.Right - width,
                _ => label.Box.Center.X - width / 2f,
            };
        }

        DrawOutlined(handle, _font, new Vector2(X(label.NameSize.X), label.Box.Top), label.Name, label.Color);
        if (label.Tag != null)
            DrawOutlined(handle, _small, new Vector2(X(label.TagSize.X), label.Box.Top + label.NameSize.Y), label.Tag, TagColor);
    }

    // faint titles in the gaps. one that finds no free spot near its place is left out, zoom in to see it
    private void DrawRegions(DrawingHandleScreen handle, List<WarSectorPrototype> sectors, Vector2 min, float maxY,
        Vector2 scale, Vector2 offset, List<UIBox2> taken)
    {
        foreach (var region in _proto.EnumeratePrototypes<WarRegionPrototype>())
        {
            var spot = region.Label;
            if (spot == null)
            {
                var members = sectors.Where(s => s.Region?.Id == region.ID).ToList();
                if (members.Count == 0)
                    continue;

                var middle = Vector2.Zero;
                foreach (var member in members)
                {
                    middle += member.Position;
                }

                spot = middle / members.Count;
            }

            var title = Loc.GetString(region.Name).ToUpperInvariant();
            var size = handle.GetDimensions(_small, title, UIScale);
            var at = ToScreen(spot.Value, min, maxY, scale, offset) - size / 2f;
            var step = 8f * UIScale;
            var tries = new[]
            {
                at, at + new Vector2(0f, step), at + new Vector2(0f, -step),
                at + new Vector2(step * 2, 0f), at + new Vector2(-step * 2, 0f),
            };

            foreach (var corner in tries)
            {
                var box = new UIBox2(corner, corner + size);
                if (Crowding(box, taken) > 0f)
                    continue;

                taken.Add(box);
                DrawOutlined(handle, _small, corner, title, RegionColor.WithAlpha(0.8f));
                break;
            }
        }
    }

    // who attacked where lately
    private void DrawMoves(DrawingHandleScreen handle, Dictionary<string, Vector2> points)
    {
        if (_state == null)
            return;

        foreach (var battle in _state.Battles)
        {
            if (battle.Turn < _state.Turn - 1 ||
                !points.TryGetValue(battle.From, out var from) ||
                !points.TryGetValue(battle.Sector, out var to) ||
                !_proto.TryIndex<WarSectorPrototype>(battle.From, out var fromProto) ||
                !_proto.TryIndex<WarSectorPrototype>(battle.Sector, out var toProto))
            {
                continue;
            }

            DrawArrow(handle, from, to, NodeRadius(fromProto), NodeRadius(toProto), OwnerColor(battle.Attacker),
                battle.Captured ? 3 : 1, false);
        }
    }

    // the lanes something walks along, shortest way and never through a headquarters
    private List<string> Route(string from, string to)
    {
        var back = new Dictionary<string, string>();
        var queue = new Queue<string>();
        queue.Enqueue(from);
        back[from] = from;

        while (queue.TryDequeue(out var next))
        {
            if (next == to)
                break;

            if (!_proto.TryIndex<WarSectorPrototype>(next, out var proto))
                continue;

            if (next != from && WarMath.IsHeadquarters(proto))
                continue;

            foreach (var link in Links(proto))
            {
                if (back.ContainsKey(link))
                    continue;

                back[link] = next;
                queue.Enqueue(link);
            }
        }

        if (!back.ContainsKey(to))
            return new List<string> { from, to };

        var path = new List<string> { to };
        while (path[^1] != from)
        {
            path.Add(back[path[^1]]);
        }

        path.Reverse();
        return path;
    }

    private IEnumerable<string> Links(WarSectorPrototype sector)
    {
        foreach (var link in sector.Links)
        {
            yield return link.Id;
        }

        foreach (var other in _proto.EnumeratePrototypes<WarSectorPrototype>())
        {
            if (other.ID != sector.ID && other.Links.Any(link => link.Id == sector.ID))
                yield return other.ID;
        }
    }

    // where on the path that share of the way is, and how many corners are behind it
    private static Vector2 Along(List<Vector2> path, float fraction, out Vector2 dir)
    {
        return Along(path, fraction, out dir, out _);
    }

    private static Vector2 Along(List<Vector2> path, float fraction, out Vector2 dir, out int passed)
    {
        dir = Vector2.UnitX;
        passed = 1;
        var total = 0f;
        for (var i = 1; i < path.Count; i++)
        {
            total += (path[i] - path[i - 1]).Length();
        }

        var want = total * Math.Clamp(fraction, 0f, 1f);
        for (var i = 1; i < path.Count; i++)
        {
            var leg = (path[i] - path[i - 1]).Length();
            if (leg <= 0.01f)
                continue;

            dir = (path[i] - path[i - 1]) / leg;
            passed = i;
            if (want <= leg)
                return path[i - 1] + dir * want;

            want -= leg;
        }

        passed = path.Count;
        return path[^1];
    }

    private Color MoveColor(WarMoveInfo move)
    {
        return move.Kind switch
        {
            WarMoveKind.Offensive => PendingColor,
            WarMoveKind.Agents => AgentColor,
            WarMoveKind.Caravan => CaravanColor,
            WarMoveKind.Warship => ShipColor,
            _ => OwnerColor(_state?.Faction),
        };
    }

    private int SecondsLeft(WarMoveInfo move)
    {
        return Math.Max(0, move.SecondsLeft - (int) (_timing.RealTime - _stateAt).TotalSeconds);
    }

    private Vector2 MovePosition(WarMoveInfo move, List<Vector2> path, out Vector2 dir, out int passed)
    {
        if (move.Mustering || move.Total <= 0)
            return Along(path, 0f, out dir, out passed);

        var left = move.SecondsLeft - (float) (_timing.RealTime - _stateAt).TotalSeconds;
        return Along(path, 1f - left / move.Total, out dir, out passed);
    }

    // our armies, agents, convoys and caravans creeping along the lanes
    private void DrawJourneys(DrawingHandleScreen handle, Dictionary<string, Vector2> points)
    {
        if (_state == null)
            return;

        var pulse = 0.5f + 0.5f * MathF.Sin((float) _timing.RealTime.TotalSeconds * 4f);
        foreach (var move in _state.Moves)
        {
            var path = Route(move.From, move.To).Where(points.ContainsKey).Select(id => points[id]).ToList();
            if (path.Count < 2)
                continue;

            var color = MoveColor(move);
            for (var i = 1; i < path.Count; i++)
            {
                DrawDashed(handle, path[i - 1], path[i], color.WithAlpha(0.35f), 5f);
            }

            var at = MovePosition(move, path, out var dir, out var passed);

            // the stretch already behind them
            var walked = path.Take(Math.Min(passed, path.Count)).ToList();
            walked.Add(at);
            for (var i = 1; i < walked.Count; i++)
            {
                DrawThick(handle, walked[i - 1], walked[i], color.WithAlpha(0.8f), 2);
            }

            if (move.Mustering)
                handle.DrawCircle(at, (9f + 4f * pulse) * UIScale, color.WithAlpha(0.6f), false);
            else
            {
                // the token itself crawls at the real pace, these run ahead to show where it is headed
                var ahead = new List<Vector2> { at };
                ahead.AddRange(path.Skip(Math.Min(passed, path.Count)));
                DrawFlow(handle, ahead, color);
            }

            DrawToken(handle, move.Kind, at, dir, color);
        }
    }

    private void DrawFlow(DrawingHandleScreen handle, List<Vector2> path, Color color)
    {
        var total = 0f;
        for (var i = 1; i < path.Count; i++)
        {
            total += (path[i] - path[i - 1]).Length();
        }

        var spacing = 28f * UIScale;
        if (total < spacing)
            return;

        var offset = (float) _timing.RealTime.TotalSeconds * 40f * UIScale % spacing;
        for (var d = offset; d < total; d += spacing)
        {
            var at = Along(path, d / total, out _);
            // fade in off the token and out into the sector they are going to
            var alpha = Math.Clamp(MathF.Min(d, total - d) / spacing, 0f, 1f) * 0.9f;
            handle.DrawCircle(at, 2.5f * UIScale, Background.WithAlpha(alpha));
            handle.DrawCircle(at, 1.8f * UIScale, color.WithAlpha(alpha));
        }
    }

    private void DrawToken(DrawingHandleScreen handle, WarMoveKind kind, Vector2 at, Vector2 dir, Color color)
    {
        var size = 6f * UIScale;
        var outline = Background;
        switch (kind)
        {
            case WarMoveKind.Offensive:
                var normal = new Vector2(-dir.Y, dir.X);
                var tip = at + dir * size * 1.4f;
                var back = at - dir * size;
                handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, new[]
                {
                    tip + dir * 1.5f * UIScale, back + normal * (size + 1.5f * UIScale), back - normal * (size + 1.5f * UIScale),
                }, outline);
                handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, new[] { tip, back + normal * size, back - normal * size }, color);
                break;
            case WarMoveKind.Agents:
                handle.DrawCircle(at, size, outline);
                handle.DrawCircle(at, size - 1f * UIScale, color, false);
                handle.DrawCircle(at, size * 0.4f, color);
                break;
            case WarMoveKind.Warship:
                var side = new Vector2(-dir.Y, dir.X);
                handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, new[]
                {
                    at + dir * size * 1.8f, at - dir * size + side * size, at - dir * size - side * size,
                }, outline);
                handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, new[]
                {
                    at + dir * size * 1.4f, at - dir * size * 0.8f + side * size * 0.7f, at - dir * size * 0.8f - side * size * 0.7f,
                }, color);
                break;
            case WarMoveKind.Caravan:
                Diamond(handle, at, size + 1.5f * UIScale, outline);
                Diamond(handle, at, size, color);
                break;
            default:
                handle.DrawRect(new UIBox2(at - new Vector2(size + 1.5f * UIScale), at + new Vector2(size + 1.5f * UIScale)), outline);
                handle.DrawRect(new UIBox2(at - new Vector2(size * 0.8f), at + new Vector2(size * 0.8f)), color);
                break;
        }
    }

    // the name and time left of whatever is under the cursor
    private void DrawHover(DrawingHandleScreen handle, Dictionary<string, Vector2> points)
    {
        if (_state == null || _hover is not { } mouse || _dragging)
            return;

        foreach (var move in _state.Moves)
        {
            var path = Route(move.From, move.To).Where(points.ContainsKey).Select(id => points[id]).ToList();
            if (path.Count < 2)
                continue;

            var at = MovePosition(move, path, out _, out _);
            if ((at - mouse).Length() > 10f * UIScale)
                continue;

            var time = CountdownLabel.Format(SecondsLeft(move));
            var text = Loc.GetString(move.Mustering ? "warfront-move-mustering" : "warfront-move-underway",
                ("name", move.Name), ("time", time));
            var size = handle.GetDimensions(_font, text, UIScale);
            var pad = new Vector2(5f, 3f) * UIScale;
            var corner = mouse + new Vector2(12f, 12f) * UIScale;
            corner.X = MathF.Min(corner.X, PixelSize.X - size.X - pad.X * 2);
            corner.Y = MathF.Min(corner.Y, PixelSize.Y - size.Y - pad.Y * 2);

            var box = new UIBox2(corner, corner + size + pad * 2);
            handle.DrawRect(box, LegendBack);
            handle.DrawRect(box, MoveColor(move), false);
            handle.DrawString(_font, corner + pad, text, UIScale, LabelColor);
            return;
        }
    }

    private void DrawArrow(DrawingHandleScreen handle, Vector2 from, Vector2 to, float fromRadius, float toRadius,
        Color color, int width, bool dashed)
    {
        var length = (to - from).Length();
        if (length < fromRadius + toRadius + 4f)
            return;

        var dir = (to - from) / length;
        var normal = new Vector2(-dir.Y, dir.X);
        var start = from + dir * fromRadius;
        var end = to - dir * (toRadius + 3f * UIScale);
        var head = 9f * UIScale;
        var shaft = end - dir * head;

        for (var i = 0; i < width; i++)
        {
            var shift = normal * (i - (width - 1) / 2f);
            if (dashed)
                DrawDashed(handle, start + shift, shaft + shift, color);
            else
                handle.DrawLine(start + shift, shaft + shift, color);
        }

        // a plain array, the client sandbox refuses stackalloc
        var tip = new[]
        {
            end,
            shaft + normal * head * 0.55f,
            shaft - normal * head * 0.55f,
        };
        handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, tip, color);
    }

    // what all the colours, numbers, squares and rings mean. click it to fold it away
    private void DrawLegend(DrawingHandleScreen handle)
    {
        if (_state == null)
            return;

        var pad = 6f * UIScale;
        var line = 16f * UIScale;
        var corner = new Vector2(8f, 8f) * UIScale;

        if (!_legendOpen)
        {
            var label = Loc.GetString("warfront-legend-show");
            var size = handle.GetDimensions(_font, label, UIScale);
            _legendBox = new UIBox2(corner, corner + size + new Vector2(pad * 2, pad));
            handle.DrawRect(_legendBox, LegendBack);
            handle.DrawRect(_legendBox, LegendEdge, false);
            handle.DrawString(_font, corner + new Vector2(pad, pad / 2f), label, UIScale, LabelColor);
            return;
        }

        var rows = new List<(Action<Vector2> Icon, string Text)>();
        foreach (var faction in _state.Colors.Keys.OrderBy(f => f))
        {
            var color = OwnerColor(faction);
            rows.Add((at => Swatch(handle, at, color), FactionDisplay.Abbreviation(faction)));
        }

        rows.Add((at => Swatch(handle, at, Neutral), Loc.GetString("warfront-militia")));
        rows.Add((at => Swatch(handle, at, LockedColor), Loc.GetString("warfront-legend-crescent")));
        rows.Add((at =>
        {
            handle.DrawCircle(at, 6f * UIScale, FogColor);
            handle.DrawCircle(at, 6f * UIScale, FogEdge, false);
        }, Loc.GetString("warfront-legend-fog")));
        rows.Add((at =>
        {
            var size = handle.GetDimensions(_bold, "3", UIScale);
            handle.DrawString(_bold, at - size / 2f, "3", UIScale, Color.White);
        }, Loc.GetString("warfront-legend-units")));
        rows.Add((at =>
        {
            var notch = 4f * UIScale;
            for (var i = 0; i < 3; i++)
            {
                var spot = at + new Vector2((i - 1) * (notch + 2f * UIScale) - notch / 2f, -notch / 2f);
                handle.DrawRect(new UIBox2(spot, spot + new Vector2(notch)), LabelColor, i < 2);
            }
        }, Loc.GetString("warfront-legend-hold")));
        rows.Add((at => DrawThick(handle, at - new Vector2(9f, 0f) * UIScale, at + new Vector2(9f, 0f) * UIScale, FrontColor, 2),
            Loc.GetString("warfront-legend-front")));
        rows.Add((at => DrawArrow(handle, at - new Vector2(9f, 0f) * UIScale, at + new Vector2(9f, 0f) * UIScale, 0f, 0f, LabelColor, 2, false),
            Loc.GetString("warfront-legend-attack")));
        rows.Add((at => DrawToken(handle, WarMoveKind.Offensive, at, Vector2.UnitX, PendingColor), Loc.GetString("warfront-legend-march")));
        rows.Add((at => DrawToken(handle, WarMoveKind.Agents, at, Vector2.UnitX, AgentColor), Loc.GetString("warfront-legend-agents")));
        rows.Add((at => DrawToken(handle, WarMoveKind.Support, at, Vector2.UnitX, OwnerColor(_state.Faction)), Loc.GetString("warfront-legend-support")));
        rows.Add((at => DrawToken(handle, WarMoveKind.Caravan, at, Vector2.UnitX, CaravanColor), Loc.GetString("warfront-legend-caravan")));
        rows.Add((at => DrawToken(handle, WarMoveKind.Warship, at, Vector2.UnitX, ShipColor), Loc.GetString("warfront-legend-warship")));
        rows.Add((at => Diamond(handle, at, 5f * UIScale, AgentColor), Loc.GetString("warfront-legend-network")));
        rows.Add((at => handle.DrawPrimitives(DrawPrimitiveTopology.TriangleList, new[]
        {
            at + new Vector2(7f, 0f) * UIScale, at + new Vector2(-5f, -4f) * UIScale, at + new Vector2(-5f, 4f) * UIScale,
        }, ShipColor), Loc.GetString("warfront-legend-ships")));

        var title = Loc.GetString("warfront-legend-title");
        var width = handle.GetDimensions(_font, title, UIScale).X;
        foreach (var (_, text) in rows)
        {
            width = MathF.Max(width, handle.GetDimensions(_small, text, UIScale).X + 26f * UIScale);
        }

        var height = line * (rows.Count + 1) + pad;
        _legendBox = new UIBox2(corner, corner + new Vector2(width + pad * 2, height));
        handle.DrawRect(_legendBox, LegendBack);
        handle.DrawRect(_legendBox, LegendEdge, false);
        handle.DrawString(_font, corner + new Vector2(pad, pad / 2f), title, UIScale, LabelColor);

        for (var i = 0; i < rows.Count; i++)
        {
            var y = corner.Y + pad / 2f + line * (i + 1);
            rows[i].Icon(new Vector2(corner.X + pad + 9f * UIScale, y + line / 2f));
            handle.DrawString(_small, new Vector2(corner.X + pad + 24f * UIScale, y + 2f * UIScale), rows[i].Text, UIScale, TagColor);
        }
    }

    private void Swatch(DrawingHandleScreen handle, Vector2 at, Color color)
    {
        handle.DrawCircle(at, 6f * UIScale, color.WithAlpha(0.55f));
        handle.DrawCircle(at, 6f * UIScale, color, false);
    }

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);

        if (args.Delta.Y == 0 || !TryGetTransform(out var min, out var scale, out var offset, out var maxY))
            return;

        // keep whatever is under the cursor under the cursor
        var world = ToWorld(args.RelativePixelPosition, min, maxY, scale, offset);
        _zoom = Math.Clamp(_zoom * (args.Delta.Y > 0 ? 1.25f : 0.8f), 1f, MaxZoom);

        if (_zoom <= 1f)
            _pan = Vector2.Zero;
        else if (TryGetTransform(out min, out scale, out offset, out maxY))
            _pan += args.RelativePixelPosition - ToScreen(world, min, maxY, scale, offset);

        args.Handle();
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (args.Function == EngineKeyFunctions.UIRightClick)
        {
            _zoom = 1f;
            _pan = Vector2.Zero;
            args.Handle();
            return;
        }

        if (args.Function != EngineKeyFunctions.UIClick)
            return;

        _mouseDown = true;
        _dragging = false;
        _downPos = args.RelativePixelPosition;
        _lastPos = args.RelativePixelPosition;
        args.Handle();
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);

        _hover = args.RelativePixelPosition;
        if (!_mouseDown)
            return;

        if (!_dragging && (args.RelativePixelPosition - _downPos).Length() > DragDistance * UIScale)
            _dragging = true;

        if (_dragging)
            _pan += args.RelativePixelPosition - _lastPos;

        _lastPos = args.RelativePixelPosition;
    }

    protected override void MouseExited()
    {
        base.MouseExited();
        _hover = null;
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);

        if (args.Function != EngineKeyFunctions.UIClick || !_mouseDown)
            return;

        _mouseDown = false;
        if (_dragging)
        {
            _dragging = false;
            return;
        }

        if (_legendBox.Contains(args.RelativePixelPosition))
        {
            _legendOpen = !_legendOpen;
            args.Handle();
            return;
        }

        if (!TryGetTransform(out var min, out var scale, out var offset, out var maxY))
            return;

        foreach (var sector in _proto.EnumeratePrototypes<WarSectorPrototype>())
        {
            var center = ToScreen(sector.Position, min, maxY, scale, offset);
            if ((args.RelativePixelPosition - center).Length() > NodeRadius(sector) + 6f * UIScale)
                continue;

            Selected = sector.ID;
            OnSelected?.Invoke(sector.ID);
            args.Handle();
            return;
        }
    }
}
