using System.Numerics;

namespace CyrodiilCreative.Common.Pieces;

// A mesh's bounding box around its origin, in centimetres, and the box it fills once the piece is turned.
public readonly record struct PieceBox(Vector3 Min, Vector3 Max)
{
    private const float DegreesPerRadian = 180f / MathF.PI;

    public Vector3 Size => Max - Min;

    public Vector3 Center => (Min + Max) / 2f;

    // The upright box this one fills once turned by the rotation (pitch, yaw and roll in degrees), as the game's
    // rotators turn a mesh: its lowest point is then Min.Z, which is what stands on the ground.
    public PieceBox Turned(Vector3 rotation)
    {
        if (rotation == Vector3.Zero)
            return this;

        float sp = MathF.Sin(rotation.X / DegreesPerRadian), cp = MathF.Cos(rotation.X / DegreesPerRadian);
        float sy = MathF.Sin(rotation.Y / DegreesPerRadian), cy = MathF.Cos(rotation.Y / DegreesPerRadian);
        float sr = MathF.Sin(rotation.Z / DegreesPerRadian), cr = MathF.Cos(rotation.Z / DegreesPerRadian);
        var x = new Vector3(cp * cy, cp * sy, sp);
        var y = new Vector3(sr * sp * cy - cr * sy, sr * sp * sy + cr * cy, -sr * cp);
        var z = new Vector3(-(cr * sp * cy + sr * sy), cy * sr - cr * sp * sy, cr * cp);
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        foreach (var cornerX in new[] { Min.X, Max.X })
        {
            foreach (var cornerY in new[] { Min.Y, Max.Y })
            {
                foreach (var cornerZ in new[] { Min.Z, Max.Z })
                {
                    var turned = x * cornerX + y * cornerY + z * cornerZ;
                    min = Vector3.Min(min, turned);
                    max = Vector3.Max(max, turned);
                }
            }
        }

        return new PieceBox(min, max);
    }
}
