using System.Numerics;

namespace CyrodiilCreative.Common.Pieces;

// A mesh's bounding box around its origin, in centimetres, and the box it fills once the piece is turned.
public readonly record struct PieceBox(Vector3 Min, Vector3 Max)
{
    private const float DegreesPerRadian = 180f / MathF.PI;

    private const int Corners = 8;

    public Vector3 Size => Max - Min;

    public Vector3 Center => (Min + Max) / 2f;

    // The box of the same mesh at another size.
    public PieceBox Scaled(float scale) => new(Min * scale, Max * scale);

    // The upright box this one fills once turned by the rotation (pitch, yaw and roll in degrees), as the game's
    // rotators turn a mesh: its lowest point is then Min.Z, which is what stands on the ground.
    public PieceBox Turned(Vector3 rotation)
    {
        if (rotation == Vector3.Zero)
            return this;

        var (x, y, z) = AxesOf(rotation);
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        for (var corner = 0; corner < Corners; corner++)
        {
            var turned = x * ((corner & 1) == 0 ? Min.X : Max.X) + y * ((corner & 2) == 0 ? Min.Y : Max.Y) + z * ((corner & 4) == 0 ? Min.Z : Max.Z);
            min = Vector3.Min(min, turned);
            max = Vector3.Max(max, turned);
        }

        return new PieceBox(min, max);
    }

    // How far along a line the line comes into this box, turned by the rotation: the line starts at the origin, which
    // is measured from the piece's own, and goes along the direction, of length 1. Null when it passes the box by or
    // the box lies behind its start. 0 for a line that starts inside.
    public float? FindEntry(Vector3 origin, Vector3 direction, Vector3 rotation)
    {
        var (x, y, z) = AxesOf(rotation);
        var from = new Vector3(Vector3.Dot(origin, x), Vector3.Dot(origin, y), Vector3.Dot(origin, z));
        var along = new Vector3(Vector3.Dot(direction, x), Vector3.Dot(direction, y), Vector3.Dot(direction, z));
        var entry = 0f;
        var exit = float.MaxValue;
        for (var axis = 0; axis < 3; axis++)
        {
            if (MathF.Abs(along[axis]) < float.Epsilon)
            {
                if (from[axis] < Min[axis] || from[axis] > Max[axis])
                    return null;

                continue;
            }

            var near = (Min[axis] - from[axis]) / along[axis];
            var far = (Max[axis] - from[axis]) / along[axis];
            entry = MathF.Max(entry, MathF.Min(near, far));
            exit = MathF.Min(exit, MathF.Max(near, far));
            if (entry > exit)
                return null;
        }

        return entry;
    }

    // The three axes of a mesh turned by the rotation, as the game's rotators turn one.
    private static (Vector3 X, Vector3 Y, Vector3 Z) AxesOf(Vector3 rotation)
    {
        float sp = MathF.Sin(rotation.X / DegreesPerRadian), cp = MathF.Cos(rotation.X / DegreesPerRadian);
        float sy = MathF.Sin(rotation.Y / DegreesPerRadian), cy = MathF.Cos(rotation.Y / DegreesPerRadian);
        float sr = MathF.Sin(rotation.Z / DegreesPerRadian), cr = MathF.Cos(rotation.Z / DegreesPerRadian);
        return (new Vector3(cp * cy, cp * sy, sp),
            new Vector3(sr * sp * cy - cr * sy, sr * sp * sy + cr * cy, -sr * cp),
            new Vector3(-(cr * sp * cy + sr * sy), cy * sr - cr * sp * sy, cr * cp));
    }
}
