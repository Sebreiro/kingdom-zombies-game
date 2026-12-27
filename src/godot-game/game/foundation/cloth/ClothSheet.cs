using System;
using System.Collections.Immutable;
using System.Numerics;

namespace KingdomZombies.Foundation.Cloth;

/// <summary>
/// One cloth in motion. The method is the one of Jonathan Davey's Godot-2D-Cloth-and-Verlet-Physics-Simulator (MIT
/// license, https://github.com/coffe789/Godot-2D-Cloth-and-Verlet-Physics-Simulator), written anew: a point keeps its
/// last place instead of a velocity, and threads that are too long pull their points together a few times in every
/// step. New here are the wind, the threads that break, the scraps that fly away, and whoever brushes against it.
/// It is a picture only: no rule of the game reads it.
/// </summary>
internal sealed class ClothSheet
{
    internal ClothSheet(ClothShape shape, ClothSettings settings)
    {
        Shape = shape;
        _settings = settings;
        _links = shape.Links();
        _threads = new Thread[_links.Length];
        _at = [.. shape.Points];
        _last = [.. shape.Points];
        _cells = [.. shape.Cells];
        _held = new bool[_at.Length];
        _loose = new float[_at.Length];
        foreach (int pin in shape.Pins)
        {
            _held[pin] = true;
        }

        Settle();
    }

    internal ClothShape Shape { get; }

    /// <summary>Gets the places of the points now, in units from the origin of the cloth.</summary>
    internal ReadOnlySpan<Vector2> Points => _at;

    /// <summary>Gets a number that changes whenever a cell comes or goes.</summary>
    internal int Version { get; private set; }

    /// <summary>Gets how many cells of the cut are gone.</summary>
    internal int Torn { get; private set; }

    /// <summary>Gets whether a cell still has cloth.</summary>
    internal bool Shows(int cell)
    {
        return _cells[cell];
    }

    /// <summary>Gets how much of a point is still to see: 1, and less for a scrap that is about to be gone.</summary>
    internal float Presence(int point)
    {
        return Math.Clamp(value: (_settings.LooseSeconds - _loose[point]) / FadeSeconds, min: 0, max: 1);
    }

    /// <summary>Puts a held point at a place.</summary>
    internal void Pin(int point, Vector2 at)
    {
        (_at[point], _last[point]) = (at, at);
    }

    /// <summary>
    /// Moves the origin of the cloth in its own directions. What is not held stays behind in the world, so a cloak
    /// trails after its wearer.
    /// </summary>
    internal void Carry(Vector2 by)
    {
        for (int point = 0; point < _at.Length; point++)
        {
            if (!_held[point])
            {
                _at[point] -= by;
                _last[point] -= by;
            }
        }
    }

    /// <summary>
    /// Hangs the cloth at rest below its held points, or lays it down in the pose of who wears it, without motion. Its
    /// holes stay.
    /// </summary>
    internal void Hang(Matrix3x2? pose = null)
    {
        Vector2 shift = Vector2.Zero;
        foreach (int pin in Shape.Pins)
        {
            shift += (_at[pin] - Shape.Points[pin]) / Shape.Pins.Length;
        }

        Matrix3x2 place = pose ?? Matrix3x2.CreateTranslation(position: shift);
        for (int point = 0; point < _at.Length; point++)
        {
            if (!_held[point])
            {
                _at[point] = Vector2.Transform(position: Shape.Points[point], matrix: place);
                _last[point] = _at[point];
            }
        }
    }

    /// <summary>
    /// Goes on in place of another cloth with as many points: it hangs or lies as the other one does, moves like it and
    /// has its holes. Every row has its own width at once, so a narrower cloth does not fold. It keeps the last point
    /// that still hangs on the cloth; a scrap stays where it is.
    /// </summary>
    internal void Replace(ClothSheet other)
    {
        int end = 0;
        for (int point = _at.Length - 1; point >= 0; point--)
        {
            bool hangs = other._loose[point] == 0;
            end = point % Shape.Columns == Shape.Columns - 1 || (hangs && other._loose[end] > 0) ? point : end;
            float width = Vector2.Distance(value1: other.Shape.Points[point], value2: other.Shape.Points[end]);
            float share = point == end || !hangs ? 1
                    : Vector2.Distance(value1: Shape.Points[point], value2: Shape.Points[end]) / width;
            _at[point] = Vector2.Lerp(value1: other._at[end], value2: other._at[point], amount: share);
            _last[point] = Vector2.Lerp(value1: other._last[end], value2: other._last[point], amount: share);
        }

        _seconds = other._seconds;
        other._loose.CopyTo(array: _loose, index: 0);
        other._threads.CopyTo(array: _threads, index: 0);
        other._cells.CopyTo(array: _cells, index: 0);
        Settle();
    }

    /// <summary>Closes every hole; the cloth goes on moving.</summary>
    internal void Mend()
    {
        if (Torn == 0)
        {
            return;
        }

        Shape.Cells.CopyTo(destination: _cells);
        Array.Clear(array: _threads);
        for (int point = 0; point < _at.Length; point++)
        {
            if (_loose[point] > 0)
            {
                _at[point] = Shape.Points[point] - Shape.Points[Shape.Pins[0]] + _at[Shape.Pins[0]];
                _last[point] = _at[point];
                _loose[point] = 0;
            }
        }

        Settle();
    }

    /// <summary>Moves the cloth on by one short step.</summary>
    internal void Step(ClothStep step)
    {
        if (step.Seconds <= 0)
        {
            return;
        }

        Fly(step: step);
        for (int round = 0; round < _settings.Rounds; round++)
        {
            Pull();
        }

        Bound(step: step);
        _seconds = step.Seconds;
        if (Strain() | Age(seconds: step.Seconds))
        {
            Settle();
        }
    }

    /// <summary>Gets the cell with cloth over a place, or none.</summary>
    internal int? Find(Vector2 at)
    {
        for (int cell = 0; cell < _cells.Length; cell++)
        {
            if (!_cells[cell])
            {
                continue;
            }

            (int first, int second, int third, int fourth) = Shape.Corners(cell: cell);
            if (ClothTriangle.Holds(at: at, first: _at[first], second: _at[second], third: _at[third])
                    || ClothTriangle.Holds(at: at, first: _at[first], second: _at[third], third: _at[fourth]))
            {
                return cell;
            }
        }

        return null;
    }

    /// <summary>
    /// Tears a hole round a place where something goes through the cloth, takes the cloth beside it along, and leaves
    /// weak threads round the hole. Gets whether there was cloth.
    /// </summary>
    internal bool Pierce(Vector2 at, float radius, Vector2 velocity)
    {
        if (Find(at: at) is not { } struck)
        {
            return false;
        }

        _cells[struck] = false;
        for (int cell = 0; cell < _cells.Length; cell++)
        {
            (int first, _, int third, _) = Shape.Corners(cell: cell);
            _cells[cell] &= Vector2.Distance(value1: (_at[first] + _at[third]) / 2, value2: at) > radius;
        }

        float reach = radius * WeakReach;
        for (int link = 0; link < _links.Length; link++)
        {
            if (_threads[link] is Thread.Sound
                    && Vector2.Distance(value1: _at[_links[link].From], value2: at) < reach)
            {
                _threads[link] = Thread.Weak;
            }
        }

        for (int point = 0; point < _at.Length; point++)
        {
            float near = 1 - (Vector2.Distance(value1: _at[point], value2: at) / (reach * 2));
            if (near > 0 && !_held[point])
            {
                _last[point] -= velocity * (near * _seconds);
            }
        }

        Settle();
        return true;
    }

    /// <summary>Takes cells out of the cloth.</summary>
    internal void Lose(ImmutableArray<int> cells)
    {
        bool lost = false;
        foreach (int cell in cells)
        {
            lost |= _cells[cell];
            _cells[cell] = false;
        }

        if (lost)
        {
            Settle();
        }
    }

    /// <summary>A scrap fades away in this time at the end of its life.</summary>
    private const float FadeSeconds = 1;

    /// <summary>The fastest a point can move, in units per second.</summary>
    private const float Fastest = 25;

    /// <summary>How much harder a cloth beats for each unit per second it is pulled along.</summary>
    private const float RushBeat = 0.55f;

    /// <summary>How much of its speed along the ground a point keeps in a step.</summary>
    private const float Slide = 0.7f;

    /// <summary>How far the threads round a hole are weak, in radii of the hole.</summary>
    private const float WeakReach = 2;

    private readonly ClothSettings _settings;
    private readonly ImmutableArray<ClothLink> _links;
    private readonly Thread[] _threads;
    private readonly Vector2[] _at;
    private readonly Vector2[] _last;
    private readonly bool[] _cells;
    private readonly bool[] _held;

    /// <summary>For how long each point has not hung on a held point any more; 0 for one that does.</summary>
    private readonly float[] _loose;

    /// <summary>The length of the last step, which turns the last place of a point into its speed.</summary>
    private float _seconds = 1 / 120f;

    /// <summary>
    /// Moves every free point on with its speed, the air, whoever brushes against it, and its weight.
    /// </summary>
    private void Fly(ClothStep step)
    {
        float taken = 1 - MathF.Exp(x: -_settings.Drag * step.Seconds);
        float flutter = _settings.Flutter * (1 + (step.Rush * RushBeat));
        for (int point = 0; point < _at.Length; point++)
        {
            if (_held[point])
            {
                continue;
            }

            Vector2 at = _at[point];
            Vector2 velocity = (at - _last[point]) / _seconds;
            Vector2 wind = ClothWind.At(place: step.Origin + new Vector2(x: at.X * step.Facing, y: at.Y),
                    seconds: step.Time, flutter: flutter);
            velocity += (new Vector2(x: wind.X * step.Facing, y: wind.Y) - velocity) * taken;
            foreach (ClothBody body in step.Bodies)
            {
                float near = 1 - (Vector2.Distance(value1: at, value2: body.At) / body.Radius);
                if (near > 0)
                {
                    velocity = Vector2.Lerp(value1: velocity, value2: body.Velocity,
                            amount: MathF.Min(x: 1, y: near * 1.5f));
                }
            }

            velocity.Y += _settings.Gravity * step.Seconds;
            float speed = velocity.Length();
            _last[point] = at;
            _at[point] = at + (velocity * (step.Seconds * (speed > Fastest ? Fastest / speed : 1)));
        }
    }

    /// <summary>
    /// Lets every thread pull its two points together once. A held point does not move; the other one then goes the
    /// whole way.
    /// </summary>
    private void Pull()
    {
        for (int index = 0; index < _links.Length; index++)
        {
            if (_threads[index] is Thread.Broken)
            {
                continue;
            }

            ClothLink link = _links[index];
            (bool from, bool to) = (_held[link.From], _held[link.To]);
            Vector2 between = _at[link.From] - _at[link.To];
            float length = between.Length();
            if ((from && to) || length < 1e-6f)
            {
                continue;
            }

            float ratio = (link.Rest - length) / length;
            Vector2 move = between * (ratio > 0 ? ratio * _settings.Crush : ratio);
            if (!from)
            {
                _at[link.From] += to ? move : move / 2;
            }

            if (!to)
            {
                _at[link.To] -= from ? move : move / 2;
            }
        }
    }

    private void Bound(ClothStep step)
    {
        for (int point = 0; point < _at.Length; point++)
        {
            if (_held[point])
            {
                continue;
            }

            Vector2 at = _at[point];
            float front = _at[point % Shape.Columns].X + step.Front;
            if (at.X > front)
            {
                at.X = front;
                _last[point].X = at.X;
            }

            if (at.Y > step.Floor)
            {
                at.Y = step.Floor;
                _last[point] = new Vector2(x: at.X - ((at.X - _last[point].X) * Slide), y: at.Y);
            }

            _at[point] = at;
        }
    }

    /// <summary>Breaks the threads that are stretched too far, and gets whether there were some.</summary>
    private bool Strain()
    {
        bool broken = false;
        for (int index = 0; index < _links.Length; index++)
        {
            ClothLink link = _links[index];
            float most = _threads[index] switch
            {
                Thread.Sound => _settings.Break,
                Thread.Weak => _settings.WeakBreak,
                _ => float.PositiveInfinity,
            };
            if (Vector2.Distance(value1: _at[link.From], value2: _at[link.To]) > link.Rest * most)
            {
                _threads[index] = Thread.Broken;
                broken = true;
            }
        }

        return broken;
    }

    /// <summary>Lets the scraps grow older, and gets whether the time of one is over.</summary>
    private bool Age(float seconds)
    {
        bool over = false;
        for (int point = 0; point < _loose.Length; point++)
        {
            if (_loose[point] > 0)
            {
                bool before = _loose[point] < _settings.LooseSeconds;
                _loose[point] += seconds;
                over |= before && _loose[point] >= _settings.LooseSeconds;
            }
        }

        return over;
    }

    /// <summary>
    /// Brings cells and threads together after a change: a cell without one of its threads is gone, a thread without a
    /// cell is broken, and what does not hang on a held point any more is a scrap.
    /// </summary>
    private void Settle()
    {
        for (int index = 0; index < _links.Length; index++)
        {
            if (_threads[index] is Thread.Broken)
            {
                Drop(cell: _links[index].Cell);
                Drop(cell: _links[index].Other);
            }
        }

        for (int cell = 0; cell < _cells.Length; cell++)
        {
            _cells[cell] &= _loose[Shape.Corners(cell: cell).UpperLeft] < _settings.LooseSeconds;
        }

        for (int index = 0; index < _links.Length; index++)
        {
            ClothLink link = _links[index];
            if (!(link.Cell >= 0 && _cells[link.Cell]) && !(link.Other >= 0 && _cells[link.Other]))
            {
                _threads[index] = Thread.Broken;
            }
        }

        Loosen();
        Torn = 0;
        for (int cell = 0; cell < _cells.Length; cell++)
        {
            Torn += Shape.Cells[cell] && !_cells[cell] ? 1 : 0;
        }

        Version++;
    }

    private void Drop(int cell)
    {
        if (cell >= 0)
        {
            _cells[cell] = false;
        }
    }

    /// <summary>
    /// Finds the points that still hang on a held one over whole threads; the others are loose from now.
    /// </summary>
    private void Loosen()
    {
        bool[] hangs = [.. _held];
        bool more = true;
        while (more)
        {
            more = false;
            for (int index = 0; index < _links.Length; index++)
            {
                ClothLink link = _links[index];
                if (_threads[index] is not Thread.Broken && hangs[link.From] != hangs[link.To])
                {
                    (hangs[link.From], hangs[link.To]) = (true, true);
                    more = true;
                }
            }
        }

        for (int point = 0; point < _loose.Length; point++)
        {
            _loose[point] = hangs[point] ? 0 : MathF.Max(x: _loose[point], y: 1e-4f);
        }
    }

    private enum Thread : byte
    {
        Sound,
        Weak,
        Broken,
    }
}
