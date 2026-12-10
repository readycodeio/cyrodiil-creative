using System.Numerics;

namespace CyrodiilCreative.Common.Building;

// The piece in hand tipped by where the builder looks: forward is away from them and sideways is across their view,
// whatever way the piece was turned before. A tilt turns the piece in the world round a level line: the viewer's right
// to tip it forward, the way they look to tip it sideways. The view is first brought to the nearest of the four level
// ways of the piece's frame (its heading and each quarter turn from it, Away), so a builder who stands a little off a
// wall's front still tips it round its own edge and never askew.
//
// The heading is the yaw the builder gave the piece round the upright line. The hand keeps it beside the rotation
// (BuildTool), since the rotation's own yaw stops being it once the piece is tipped round both level lines (a
// rotator's yaw is where the mesh's own x points along the ground): a frame read from that yaw would shift with every
// such tilt, and the key that takes a step back would no longer undo it.
//
// The result is the pitch, yaw and roll the piece keeps (PieceSpot.Rotation), as the game's rotators read them, each
// from 0 up to 360. Where a tilt is a turn of the piece's own pitch or roll alone, and that number is a whole degree,
// it steps as a turn of it always has (BuildGrid.TurnBy: to the next whole step, with nothing lost to rounding). So a
// piece tipped round one line from upright has the whole numbers it had before tilts went by the view, and comes back
// exactly. Otherwise the piece's axes are turned and read back as a rotation (Read), and what the rounding of that
// leaves is taken out where it would show (Tidy).
public static class BuildTilt
{
    private const float DegreesPerRadian = 180f / MathF.PI;

    // A number this near a whole degree is one, and a rotation read back this near a tidy one is that one (Tidy): a
    // turn there and back leaves some hundred thousandths of a degree of rounding.
    public const float OnStepDegrees = 0.001f;

    // A piece this near upright is upright (Tidy): its pitch and its roll both this near zero. A piece back upright
    // has to read as upright (BuildTool.IsTipped compares with zero, and so does the outline round the piece in
    // hand), also after many steps round both lines, whose rounding adds up to more than a single step's. No step is
    // this small, and a hundredth of a degree is not seen.
    public const float UprightDegrees = 0.01f;

    // A tilt's line this near one of the piece's own level lines is that line: the sine of the angle between them,
    // which is OnStepDegrees.
    private const float OnLine = OnStepDegrees / DegreesPerRadian;

    // Of the two ways to say one turn, the other one is taken only when its yaw is nearer by more than this: at a
    // quarter turn from both, the rounding does not pick.
    private const float NearerByDegrees = 1f;

    // A view this short along the ground looks straight down, or is none.
    private const float NoViewSquared = 1e-8f;

    // The piece tipped forward by the degrees: above zero its top goes away from the viewer, below zero toward them.
    public static Vector3 Forward(Vector3 rotation, float heading, Vector3 view, float degrees) =>
        Turn(rotation, heading, PreciseMove.RightOf(Away(view, heading)), degrees);

    // The piece tipped sideways by the degrees: above zero its top goes to the viewer's right, below zero to their
    // left, from whichever side they look. E, the right one of the two keys, is the step above zero.
    public static Vector3 Sideways(Vector3 rotation, float heading, Vector3 view, float degrees) =>
        Turn(rotation, heading, Away(view, heading), -degrees);

    // The level direction away from the viewer, of the four the frame turned by the heading has (PreciseMove.Forward).
    // A view with no level part (straight down, or none yet) counts as seeing the piece from its front: the view is
    // against the frame's own x, and a tilt of an upright piece is then a turn of its own pitch or roll.
    public static Vector3 Away(Vector3 view, float heading) =>
        view.X * view.X + view.Y * view.Y > NoViewSquared
            ? PreciseMove.Forward(view, heading)
            : -PreciseMove.TurnRound(Vector3.UnitX, Vector3.Zero, heading);

    // The rotation of a piece turned round the upright line, where it stands, so that its heading goes from one value
    // to another: its yaw goes on by as much. It is the heading that steps (BuildGrid.TurnBy), so the frame the tilts
    // go by lands on whole steps as a piece's yaw always has, also for a piece tipped round both lines, whose yaw is
    // another number.
    public static Vector3 TurnUpright(Vector3 rotation, float heading, float turned) =>
        rotation with { Y = rotation.Y == heading ? turned : BuildGrid.WrapDegrees(rotation.Y + (turned - heading)) };

    // The rotation turned in the world round a level line of length 1 by the degrees: above zero, straight up goes
    // toward the direction a quarter turn anticlockwise from the line, seen from above (for the line (0, 1, 0), toward
    // (1, 0, 0)).
    private static Vector3 Turn(Vector3 rotation, float heading, Vector3 line, float degrees)
    {
        if (degrees == 0f)
            return rotation;

        var ahead = PreciseMove.TurnRound(Vector3.UnitX, Vector3.Zero, rotation.Y);
        float along = Vector3.Dot(line, ahead), across = Vector3.Dot(line, PreciseMove.RightOf(ahead));

        // Round the level line across the piece's own yaw: its pitch alone, whatever its roll.
        if (MathF.Abs(along) < OnLine && IsWhole(rotation.X))
            return Tidy(Settle(rotation with { X = BuildGrid.TurnBy(rotation.X, across > 0f ? -degrees : degrees) }, heading), heading);

        // Round the line its own x lies along while that is level: its roll alone. Pitched over by a half turn, its x
        // points the other way, and so does its roll.
        if (MathF.Abs(across) < OnLine && IsWhole(rotation.Z) && MathF.Abs(MathF.IEEERemainder(rotation.X, 180f)) < OnStepDegrees)
        {
            var isOver = MathF.Abs(MathF.IEEERemainder(rotation.X, 360f)) > 90f;
            return Tidy(rotation with { Z = BuildGrid.TurnBy(rotation.Z, (along > 0f) != isOver ? -degrees : degrees) }, heading);
        }

        var read = Read(rotation, heading, line, degrees);

        // The rotators have two ways to say one turn: (pitch, yaw, roll), and the pitch counted from behind with the
        // yaw and the roll a half turn on. The one whose yaw is nearer the yaw the piece had is kept, so a step and
        // the step back end on the numbers they began with. On its end the piece has the frame's yaw (Read).
        if (!IsOnEnd(read.X) && MathF.Abs(MathF.IEEERemainder(read.Y - rotation.Y, 360f)) > 90f + NearerByDegrees)
            read = new Vector3(180f - read.X, read.Y + 180f, read.Z + 180f);

        return Tidy(read, heading);
    }

    // A piece pitched onto its end (its own x straight up or down) has no yaw of its own, only its yaw and roll
    // together: it is said with the frame's yaw, so the same turn is the same three numbers however it was reached.
    private static Vector3 Settle(Vector3 rotation, float heading) =>
        IsOnEnd(rotation.X) ? Read(rotation, heading, Vector3.UnitX, 0f) : rotation;

    private static bool IsOnEnd(float pitch) => MathF.Abs(MathF.IEEERemainder(pitch - 90f, 180f)) < OnStepDegrees;

    private static bool IsWhole(float degrees) => MathF.Abs(degrees - MathF.Round(degrees)) < OnStepDegrees;

    // The rotation of the piece once its three axes are turned round a level line by the degrees: the axes as the
    // game's rotators turn a mesh (PieceBox.AxesOf), and the rotation as they read one from a mesh's axes, the pitch
    // between -90 and 90, the yaw and the roll between -180 and 180. A mesh whose own x points straight up or down
    // has no yaw to read: it gets the frame's, and its roll says the rest.
    //
    // Counted in doubles, not with PieceBox's floats, so that a step adds no rounding of its own to that of the three
    // numbers it is kept in.
    private static Vector3 Read(Vector3 rotation, float heading, Vector3 line, float degrees)
    {
        const double perRadian = 180d / Math.PI;
        double sp = Math.Sin(rotation.X / perRadian), cp = Math.Cos(rotation.X / perRadian);
        double sy = Math.Sin(rotation.Y / perRadian), cy = Math.Cos(rotation.Y / perRadian);
        double sr = Math.Sin(rotation.Z / perRadian), cr = Math.Cos(rotation.Z / perRadian);

        var length = Math.Sqrt((double)line.X * line.X + (double)line.Y * line.Y);
        var round = new Turning(line.X / length, line.Y / length, Math.Sin(degrees / perRadian), Math.Cos(degrees / perRadian));
        var x = round.Turn(new Axis(cp * cy, cp * sy, sp));
        var y = round.Turn(new Axis(sr * sp * cy - cr * sy, sr * sp * sy + cr * cy, -sr * cp));
        var z = round.Turn(new Axis(-(cr * sp * cy + sr * sy), cy * sr - cr * sp * sy, cr * cp));

        var flat = Math.Sqrt(x.X * x.X + x.Y * x.Y);
        var pitch = Math.Atan2(x.Z, flat);
        var yaw = flat < OnStepDegrees / perRadian ? heading / perRadian : Math.Atan2(x.Y, x.X);
        double levelX = -Math.Sin(yaw), levelY = Math.Cos(yaw);
        var roll = Math.Atan2(z.X * levelX + z.Y * levelY, y.X * levelX + y.Y * levelY);
        return new Vector3((float)(pitch * perRadian), (float)(yaw * perRadian), (float)(roll * perRadian));
    }

    // A rotation after a tilt, each number from 0 up to 360, with what the rounding left taken out where it would
    // show.
    //
    // One within a rounding of a tidy one (a whole degree of pitch and of roll, and the yaw a whole quarter turn from
    // the frame's) is that one: the steps reach such turns from an upright piece round one line, and a step and the
    // step back end on them. All three numbers have to be that near, so a piece tipped round both lines, whose numbers
    // are any, is not moved because one of them passes a whole degree.
    //
    // And one whose pitch and roll are both next to nothing (UprightDegrees) is upright. So is one whose pitch and
    // roll are both next to a half turn, which is the other way to say an upright piece turned half round: said so, an
    // upright piece would read as tipped.
    private static Vector3 Tidy(Vector3 rotation, float heading)
    {
        if (MathF.Abs(MathF.IEEERemainder(rotation.X - 180f, 360f)) < UprightDegrees && MathF.Abs(MathF.IEEERemainder(rotation.Z - 180f, 360f)) < UprightDegrees)
            rotation = new Vector3(180f - rotation.X, rotation.Y + 180f, rotation.Z + 180f);

        float pitch = MathF.Round(rotation.X), roll = MathF.Round(rotation.Z);
        var yaw = heading + 90f * MathF.Round((rotation.Y - heading) / 90f);
        var off = MathF.Abs(rotation.Y - yaw);
        if (MathF.Abs(rotation.X - pitch) < OnStepDegrees && MathF.Abs(rotation.Z - roll) < OnStepDegrees && off < OnStepDegrees)
            return new Vector3(Wrap(pitch), Wrap(yaw), Wrap(roll));

        return MathF.Abs(MathF.IEEERemainder(rotation.X, 360f)) < UprightDegrees && MathF.Abs(MathF.IEEERemainder(rotation.Z, 360f)) < UprightDegrees
            ? new Vector3(0f, Wrap(off < UprightDegrees ? yaw : rotation.Y), 0f)
            : new Vector3(Wrap(rotation.X), Wrap(rotation.Y), Wrap(rotation.Z));
    }

    // From 0 up to 360, and a zero that is not the negative one a rounding leaves.
    private static float Wrap(float degrees)
    {
        var wrapped = BuildGrid.WrapDegrees(degrees);
        return wrapped == 0f || wrapped >= 360f ? 0f : wrapped;
    }

    // One of a mesh's three axes, of length 1.
    private readonly record struct Axis(double X, double Y, double Z);

    // A turn round the level line (X, Y, 0) of length 1, by the angle of this sine and cosine.
    private readonly record struct Turning(double X, double Y, double Sine, double Cosine)
    {
        public Axis Turn(Axis axis)
        {
            var along = (X * axis.X + Y * axis.Y) * (1d - Cosine);
            return new Axis(
                axis.X * Cosine + Y * axis.Z * Sine + X * along,
                axis.Y * Cosine - X * axis.Z * Sine + Y * along,
                axis.Z * Cosine + (X * axis.Y - Y * axis.X) * Sine);
        }
    }
}
