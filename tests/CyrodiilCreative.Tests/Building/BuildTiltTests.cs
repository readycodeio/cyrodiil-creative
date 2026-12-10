using System.Numerics;
using CyrodiilCreative.Common.Building;
using CyrodiilCreative.Common.Pieces;

namespace CyrodiilCreative.Tests.Building;

// The piece in hand tipped by where the builder looks (BuildTilt): which way its top goes for each view, that it is a
// turn of its own pitch or roll where it was one before, and that a step back undoes a step.
public sealed class BuildTiltTests
{
    private const float DegreesPerRadian = 180f / MathF.PI;

    private static readonly float[] Yaws = [0f, 30f, 90f, 135f, 215f, 345f, 33.3333f];

    private static readonly float[] Steps = [1f, 5f, 15f, 90f];

    // The level direction at an angle, as the game counts a yaw: 0 along x, growing to the right.
    private static Vector3 Level(float degrees) => new(MathF.Cos(degrees / DegreesPerRadian), MathF.Sin(degrees / DegreesPerRadian), 0f);

    // The view of a builder who sees the piece from its front: against its own x.
    private static Vector3 FromFront(float yaw) => -Level(yaw);

    private static Vector3 Top(Vector3 rotation) => PieceBox.AxesOf(rotation).Z;

    private static void AssertNear(Vector3 expected, Vector3 actual, float within = 1e-4f) =>
        Assert.True(Vector3.Distance(expected, actual) <= within, $"Expected {expected}, got {actual}.");

    // A direction turned round a line of length 1 by an angle, written out here so the check does not lean on the
    // code it checks.
    private static Vector3 TurnedRound(Vector3 direction, Vector3 line, float degrees)
    {
        float sine = MathF.Sin(degrees / DegreesPerRadian), cosine = MathF.Cos(degrees / DegreesPerRadian);
        return direction * cosine + Vector3.Cross(line, direction) * sine + line * (Vector3.Dot(line, direction) * (1f - cosine));
    }

    private static void AssertTurnedRound(Vector3 before, Vector3 line, float degrees, Vector3 after)
    {
        var was = PieceBox.AxesOf(before);
        var now = PieceBox.AxesOf(after);
        var context = $"{before} round {line} by {degrees} gave {after}";
        Assert.True(Vector3.Distance(TurnedRound(was.X, line, degrees), now.X) <= 1e-4f, context);
        Assert.True(Vector3.Distance(TurnedRound(was.Y, line, degrees), now.Y) <= 1e-4f, context);
        Assert.True(Vector3.Distance(TurnedRound(was.Z, line, degrees), now.Z) <= 1e-4f, context);
    }

    private static void AssertSound(Vector3 rotation)
    {
        foreach (var each in (float[])[rotation.X, rotation.Y, rotation.Z])
        {
            Assert.True(float.IsFinite(each), $"{rotation}");
            Assert.InRange(each, 0f, 359.9999f);
        }
    }

    [Fact]
    public void A_piece_not_tipped_and_seen_from_its_front_tips_by_a_turn_of_its_own_pitch_or_roll()
    {
        foreach (var yaw in Yaws)
        {
            var upright = new Vector3(0f, yaw, 0f);
            var view = FromFront(yaw);

            Assert.Equal(new Vector3(15f, yaw, 0f), BuildTilt.Forward(upright, yaw, view, 15f));
            Assert.Equal(new Vector3(345f, yaw, 0f), BuildTilt.Forward(upright, yaw, view, -15f));

            // Sideways it is its roll, the other way round from the rotators' own count: the viewer's right is the
            // piece's own left there
            Assert.Equal(new Vector3(0f, yaw, 345f), BuildTilt.Sideways(upright, yaw, view, 15f));
            Assert.Equal(new Vector3(0f, yaw, 5f), BuildTilt.Sideways(upright, yaw, view, -5f));

            // As before, a step goes to the next whole one: a piece at 7 degrees tips to 15 and back to 0
            Assert.Equal(new Vector3(15f, yaw, 0f), BuildTilt.Forward(new Vector3(7f, yaw, 0f), yaw, view, 15f));
            Assert.Equal(new Vector3(0f, yaw, 0f), BuildTilt.Forward(new Vector3(7f, yaw, 0f), yaw, view, -15f));

            // A piece that leans by no whole degree (copied from one on a slope) turns by the step, and back by it
            var onSlope = BuildTilt.Forward(new Vector3(12.345f, yaw, 0f), yaw, view, 15f);
            Assert.Equal(27.345f, onSlope.X, 3);
            Assert.Equal(12.345f, BuildTilt.Forward(onSlope, yaw, view, -15f).X, 3);
        }
    }

    // The signs, said as the builder sees them: forward, a step above zero (E) tips the top away from them; sideways,
    // it tips the top to their right, and a step below zero (Q) to their left.
    [Fact]
    public void Forward_tips_the_top_away_from_the_viewer_and_sideways_to_their_right_from_whichever_side_they_look()
    {
        foreach (var yaw in Yaws)
        {
            for (var quarter = 0; quarter < 4; quarter++)
            {
                var away = Level(yaw + quarter * 90f);
                var right = PreciseMove.RightOf(away);
                var upright = new Vector3(0f, yaw, 0f);

                var forward = Top(BuildTilt.Forward(upright, yaw, away, 15f));
                Assert.Equal(MathF.Sin(15f / DegreesPerRadian), Vector3.Dot(forward, away), 4);
                Assert.Equal(0f, Vector3.Dot(forward, right), 4);

                var back = Top(BuildTilt.Forward(upright, yaw, away, -15f));
                Assert.Equal(-MathF.Sin(15f / DegreesPerRadian), Vector3.Dot(back, away), 4);

                var sideways = Top(BuildTilt.Sideways(upright, yaw, away, 15f));
                Assert.Equal(MathF.Sin(15f / DegreesPerRadian), Vector3.Dot(sideways, right), 4);
                Assert.Equal(0f, Vector3.Dot(sideways, away), 4);

                var toLeft = Top(BuildTilt.Sideways(upright, yaw, away, -15f));
                Assert.Equal(-MathF.Sin(15f / DegreesPerRadian), Vector3.Dot(toLeft, right), 4);
            }
        }
    }

    // The wall of the recording: turned a quarter, "forward" tipped it to the builder's side. Seen from its side, it
    // now tips away from them, which is a turn of the other of its two numbers.
    [Fact]
    public void Seen_from_its_side_a_piece_tips_away_from_the_viewer_which_is_a_turn_of_its_other_number()
    {
        foreach (var yaw in Yaws)
        {
            var upright = new Vector3(0f, yaw, 0f);

            // The viewer looks the way the piece's own right points, and then the other way
            Assert.Equal(new Vector3(0f, yaw, 15f), BuildTilt.Forward(upright, yaw, Level(yaw + 90f), 15f));
            Assert.Equal(new Vector3(0f, yaw, 345f), BuildTilt.Forward(upright, yaw, Level(yaw - 90f), 15f));
            Assert.Equal(new Vector3(15f, yaw, 0f), BuildTilt.Sideways(upright, yaw, Level(yaw + 90f), 15f));
            Assert.Equal(new Vector3(345f, yaw, 0f), BuildTilt.Sideways(upright, yaw, Level(yaw - 90f), 15f));

            // From behind, both signs are the other way round from the front's
            Assert.Equal(new Vector3(345f, yaw, 0f), BuildTilt.Forward(upright, yaw, Level(yaw), 15f));
            Assert.Equal(new Vector3(0f, yaw, 15f), BuildTilt.Sideways(upright, yaw, Level(yaw), 15f));
        }
    }

    [Fact]
    public void A_view_some_degrees_off_and_one_that_looks_down_tip_the_piece_as_the_view_straight_at_it_does()
    {
        foreach (var yaw in Yaws)
        {
            foreach (var rotation in (Vector3[])[new(0f, yaw, 0f), new(30f, yaw, 0f), new(30f, yaw, 15f), new(90f, yaw, 0f)])
            {
                for (var quarter = 0; quarter < 4; quarter++)
                {
                    var straight = Level(yaw + quarter * 90f);
                    foreach (var off in (float[])[-40f, -7f, 3f, 40f])
                    {
                        // Looking down at it too, as a builder on foot does at a piece near their feet
                        var view = Vector3.Normalize(Level(yaw + quarter * 90f + off) + new Vector3(0f, 0f, -2f));

                        Assert.Equal(BuildTilt.Forward(rotation, yaw, straight, 15f), BuildTilt.Forward(rotation, yaw, view, 15f));
                        Assert.Equal(BuildTilt.Sideways(rotation, yaw, straight, -15f), BuildTilt.Sideways(rotation, yaw, view, -15f));
                    }
                }
            }
        }
    }

    [Fact]
    public void A_view_with_no_level_part_counts_as_seeing_the_piece_from_its_front()
    {
        var upright = new Vector3(0f, 30f, 0f);

        foreach (var view in (Vector3[])[Vector3.Zero, -Vector3.UnitZ, new(float.NaN, 0f, 0f)])
        {
            Assert.Equal(new Vector3(15f, 30f, 0f), BuildTilt.Forward(upright, 30f, view, 15f));
            Assert.Equal(new Vector3(0f, 30f, 345f), BuildTilt.Sideways(upright, 30f, view, 15f));
        }
    }

    // Whatever the piece's turn, a tilt is a turn of the whole piece in the world round a level line: the viewer's
    // right for forward, the way they look for sideways. The numbers it is said in are sound.
    [Fact]
    public void A_tilt_turns_the_piece_in_the_world_round_a_level_line_of_the_view_however_it_was_turned_before()
    {
        float[] angles = [0f, 15f, 90f, 105f, 180f, 270f, 345f];
        foreach (var yaw in Yaws)
        {
            foreach (var pitch in angles)
            {
                foreach (var roll in angles)
                {
                    var rotation = new Vector3(pitch, yaw, roll);
                    for (var quarter = 0; quarter < 4; quarter++)
                    {
                        var away = Level(yaw + quarter * 90f);
                        foreach (var step in (float[])[15f, -15f, -5f, 1f])
                        {
                            var forward = BuildTilt.Forward(rotation, yaw, away, step);
                            AssertSound(forward);
                            AssertTurnedRound(rotation, PreciseMove.RightOf(away), step, forward);

                            var sideways = BuildTilt.Sideways(rotation, yaw, away, step);
                            AssertSound(sideways);
                            AssertTurnedRound(rotation, away, -step, sideways);
                        }
                    }
                }
            }
        }
    }

    [Fact]
    public void Four_quarter_steps_bring_a_piece_back_to_where_it_began_from_whichever_side_it_is_seen()
    {
        foreach (var yaw in Yaws)
        {
            foreach (var start in (Vector3[])[new(0f, yaw, 0f), new(90f, yaw, 0f), new(0f, yaw, 90f), new(0f, yaw, 270f)])
            {
                for (var quarter = 0; quarter < 4; quarter++)
                {
                    var view = Level(yaw + quarter * 90f);
                    var forward = start;
                    var sideways = start;
                    for (var step = 0; step < 4; step++)
                    {
                        forward = BuildTilt.Forward(forward, yaw, view, 90f);
                        sideways = BuildTilt.Sideways(sideways, yaw, view, -90f);
                    }

                    Assert.Equal(start, forward);
                    Assert.Equal(start, sideways);
                }
            }

            // A piece tipped by another angle, turned over the line that is not its pitch's: its axes are turned
            // four times and read back, and nothing is left of the rounding
            var tipped = new Vector3(30f, yaw, 0f);
            var over = tipped;
            for (var step = 0; step < 4; step++)
                over = BuildTilt.Forward(over, yaw, Level(yaw + 90f), 90f);

            Assert.Equal(tipped, over);
        }
    }

    // A piece tipped and brought back by the same steps is exactly as it was: nothing is left in its pitch or roll that
    // would have the page call an upright piece tilted (BuildTool.IsTipped compares with zero).
    [Fact]
    public void Steps_forward_and_the_same_steps_back_leave_the_piece_exactly_as_it_was()
    {
        foreach (var yaw in Yaws)
        {
            foreach (var start in (Vector3[])[new(0f, yaw, 0f), new(30f, yaw, 0f), new(0f, yaw, 45f), new(90f, yaw, 0f), new(105f, yaw, 0f), new(270f, yaw, 15f)])
            {
                for (var quarter = 0; quarter < 4; quarter++)
                {
                    var view = Level(yaw + quarter * 90f);
                    foreach (var step in Steps)
                    {
                        // A step goes to the next whole one, so only a piece on whole steps comes back by them
                        if (start.X % step != 0f || start.Z % step != 0f)
                            continue;

                        var forward = start;
                        var sideways = start;
                        for (var count = 0; count < 7; count++)
                        {
                            forward = BuildTilt.Forward(forward, yaw, view, step);
                            sideways = BuildTilt.Sideways(sideways, yaw, view, step);
                        }

                        for (var count = 0; count < 7; count++)
                        {
                            forward = BuildTilt.Forward(forward, yaw, view, -step);
                            sideways = BuildTilt.Sideways(sideways, yaw, view, -step);
                        }

                        Assert.Equal(start, forward);
                        Assert.Equal(start, sideways);
                    }
                }
            }
        }
    }

    // Tipped round both level lines, the piece's own yaw is no longer the frame the builder turned it to: the tilts
    // still go by that frame (the heading), so each step back undoes its step.
    [Fact]
    public void A_piece_tipped_round_both_lines_comes_back_upright_by_the_steps_taken_back_in_turn()
    {
        foreach (var yaw in Yaws)
        {
            for (var quarter = 0; quarter < 4; quarter++)
            {
                var view = Level(yaw + quarter * 90f + 5f);
                var upright = new Vector3(0f, yaw, 0f);

                var tipped = BuildTilt.Forward(upright, yaw, view, 15f);
                tipped = BuildTilt.Forward(tipped, yaw, view, 15f);
                var both = BuildTilt.Sideways(tipped, yaw, view, 15f);
                both = BuildTilt.Sideways(both, yaw, view, 15f);
                both = BuildTilt.Forward(both, yaw, view, 5f);

                // Its own yaw moved off the frame meanwhile
                Assert.True(MathF.Abs(MathF.IEEERemainder(both.Y - yaw, 90f)) > 0.05f, $"{both}");

                var back = BuildTilt.Forward(both, yaw, view, -5f);
                back = BuildTilt.Sideways(back, yaw, view, -15f);
                back = BuildTilt.Sideways(back, yaw, view, -15f);
                Assert.Equal(tipped, back);

                back = BuildTilt.Forward(back, yaw, view, -15f);
                back = BuildTilt.Forward(back, yaw, view, -15f);
                Assert.Equal(upright, back);
            }
        }
    }

    // Many steps one after another, of both tilts and either way, and then the same steps back from the last to the
    // first: the piece is upright again, to the last digit, wherever the turns took it between, so the page does not
    // call it tilted. Steps of one size a run: a step goes to the next whole one of its size, so a coarse step after
    // fine ones is not undone by its like, as it never was.
    [Fact]
    public void Any_run_of_steps_taken_back_in_turn_ends_on_the_upright_piece_it_began_with()
    {
        var random = new Random(20261210);
        float[] sizes = [1f, 5f, 15f];
        for (var run = 0; run < 400; run++)
        {
            var yaw = Yaws[run % Yaws.Length];
            var view = Level(yaw + random.Next(4) * 90f + random.Next(-40, 41));
            var upright = new Vector3(0f, yaw, 0f);
            var steps = new List<float>();
            var forward = new List<bool>();
            var piece = upright;
            for (var count = random.Next(2, 30); count > 0; count--)
            {
                steps.Add(sizes[run % sizes.Length] * (random.Next(2) == 0 ? 1f : -1f));
                forward.Add(random.Next(2) == 0);
                piece = forward[^1] ? BuildTilt.Forward(piece, yaw, view, steps[^1]) : BuildTilt.Sideways(piece, yaw, view, steps[^1]);
                AssertSound(piece);
            }

            for (var index = steps.Count - 1; index >= 0; index--)
                piece = forward[index] ? BuildTilt.Forward(piece, yaw, view, -steps[index]) : BuildTilt.Sideways(piece, yaw, view, -steps[index]);

            Assert.True(upright == piece, $"Run {run}: {piece} after {steps.Count} steps of {sizes[run % sizes.Length]} and back.");
        }
    }

    // Fine steps round both lines and back in another order than they were taken do not end where they began: the
    // piece is left turned round the upright line by under two hundredths of a degree, and leaning by a few ten
    // thousandths. That lean is no tilt anyone gave it or sees: it reads as upright.
    [Fact]
    public void A_piece_left_leaning_by_next_to_nothing_reads_as_upright()
    {
        var view = FromFront(30f);
        var piece = BuildTilt.Forward(new Vector3(0f, 30f, 0f), 30f, view, 1f);
        piece = BuildTilt.Sideways(piece, 30f, view, 1f);
        piece = BuildTilt.Forward(piece, 30f, view, -1f);
        piece = BuildTilt.Sideways(piece, 30f, view, -1f);

        Assert.Equal(0f, piece.X);
        Assert.Equal(0f, piece.Z);
        Assert.InRange(MathF.Abs(piece.Y - 30f), 0.01f, 0.02f);
    }

    // Tipped over forward by a half turn and then sideways by a half turn, a piece stands upright again, turned half
    // round. The rotators can say that as a pitch and a roll of a half turn each: it is said as the upright piece it
    // is.
    [Fact]
    public void A_piece_turned_over_twice_is_upright_and_reads_so()
    {
        foreach (var yaw in Yaws)
        {
            var view = FromFront(yaw);
            var piece = new Vector3(0f, yaw, 0f);
            for (var step = 0; step < 12; step++)
                piece = BuildTilt.Forward(piece, yaw, view, 15f);

            Assert.Equal(new Vector3(180f, yaw, 0f), piece);

            for (var step = 0; step < 12; step++)
                piece = BuildTilt.Sideways(piece, yaw, view, 15f);

            Assert.Equal(new Vector3(0f, BuildGrid.WrapDegrees(yaw + 180f), 0f), piece);
        }
    }

    // A wall tipped a quarter forward lies on its back with its own x straight up. A turn of its own roll would spin
    // it on the ground there. Tipped sideways it leans to the side the viewer sees.
    [Fact]
    public void A_piece_tipped_a_quarter_forward_tips_sideways_the_way_the_viewer_sees_it()
    {
        var lying = BuildTilt.Forward(Vector3.Zero, 0f, FromFront(0f), 90f);
        Assert.Equal(new Vector3(90f, 0f, 0f), lying);
        AssertNear(Vector3.UnitZ, PieceBox.AxesOf(lying).X);

        // The viewer looks along -x: their right is -y
        var leaning = BuildTilt.Sideways(lying, 0f, FromFront(0f), 15f);
        AssertSound(leaning);
        AssertNear(new Vector3(0f, -MathF.Sin(15f / DegreesPerRadian), MathF.Cos(15f / DegreesPerRadian)), PieceBox.AxesOf(leaning).X);
        AssertNear(-Vector3.UnitX, Top(leaning));

        // A viewer at its side, who looks along +y, sees the same key lean it to their own right: -x
        var fromSide = BuildTilt.Sideways(lying, 0f, Level(90f), 15f);
        AssertNear(new Vector3(-MathF.Sin(15f / DegreesPerRadian), 0f, MathF.Cos(15f / DegreesPerRadian)), PieceBox.AxesOf(fromSide).X);

        Assert.Equal(lying, BuildTilt.Sideways(leaning, 0f, FromFront(0f), -15f));
        Assert.Equal(lying, BuildTilt.Sideways(fromSide, 0f, Level(90f), -15f));
    }

    // On its end a piece has no yaw of its own: it is said with the frame's, in sound numbers, whichever way it came
    // there.
    [Theory]
    [InlineData(90f)]
    [InlineData(-90f)]
    public void On_its_end_a_piece_keeps_sound_numbers_and_the_frames_yaw(float quarter)
    {
        foreach (var yaw in Yaws)
        {
            var view = FromFront(yaw);
            var onEnd = BuildTilt.Forward(new Vector3(0f, yaw, 0f), yaw, view, quarter);
            Assert.Equal(new Vector3(BuildGrid.WrapDegrees(quarter), yaw, 0f), onEnd);

            // Left and come back to by a way that is no turn of its pitch alone, it is the same three numbers
            var round = BuildTilt.Sideways(onEnd, yaw, view, 30f);
            round = BuildTilt.Forward(round, yaw, view, 15f);
            round = BuildTilt.Forward(round, yaw, view, -15f);
            round = BuildTilt.Sideways(round, yaw, view, -30f);
            Assert.Equal(onEnd, round);

            foreach (var step in (float[])[1f, -1f, 5f, -15f, 90f])
            {
                for (var side = 0; side < 4; side++)
                {
                    var from = Level(yaw + side * 90f);
                    var forward = BuildTilt.Forward(onEnd, yaw, from, step);
                    var sideways = BuildTilt.Sideways(onEnd, yaw, from, step);
                    AssertSound(forward);
                    AssertSound(sideways);
                    AssertTurnedRound(onEnd, PreciseMove.RightOf(from), step, forward);
                    AssertTurnedRound(onEnd, from, -step, sideways);
                    Assert.Equal(onEnd, BuildTilt.Forward(forward, yaw, from, -step));
                    Assert.Equal(onEnd, BuildTilt.Sideways(sideways, yaw, from, -step));
                }
            }
        }
    }

    // A piece with its back to a wall shows turned by the wall's facing on top of the hand's own turn, and the tool
    // turns the view back by as much before it tilts the hand's (BuildTool.TiltView). The piece as it shows then tips
    // by the same rule: away from the viewer, and to their right.
    [Fact]
    public void A_piece_shown_turned_by_a_walls_facing_tips_by_the_view_as_it_shows()
    {
        foreach (var facing in (float[])[0f, 37f, 90f, 200f, 315f])
        {
            foreach (var yaw in Yaws)
            {
                for (var quarter = 0; quarter < 4; quarter++)
                {
                    // The viewer looks straight at one of the four sides of the piece as it shows
                    var away = Level(yaw + facing + quarter * 90f);
                    var view = PreciseMove.TurnRound(away, Vector3.Zero, -facing);
                    var hand = new Vector3(0f, yaw, 0f);

                    var forward = BuildTilt.Forward(hand, yaw, view, 15f);
                    var shown = Top(forward with { Y = forward.Y + facing });
                    Assert.Equal(MathF.Sin(15f / DegreesPerRadian), Vector3.Dot(shown, away), 4);

                    var sideways = BuildTilt.Sideways(hand, yaw, view, 15f);
                    shown = Top(sideways with { Y = sideways.Y + facing });
                    Assert.Equal(MathF.Sin(15f / DegreesPerRadian), Vector3.Dot(shown, PreciseMove.RightOf(away)), 4);
                }
            }
        }
    }

    [Fact]
    public void A_turn_round_the_upright_line_takes_the_yaw_on_by_as_much_as_the_heading()
    {
        // Upright or tipped round one line, the yaw is the heading and stays it
        Assert.Equal(new Vector3(30f, 45f, 0f), BuildTilt.TurnUpright(new Vector3(30f, 30f, 0f), 30f, 45f));
        Assert.Equal(new Vector3(0f, 0f, 15f), BuildTilt.TurnUpright(new Vector3(0f, 345f, 15f), 345f, 0f));
        Assert.Equal(new Vector3(0f, 33.3333f, 0f), BuildTilt.TurnUpright(new Vector3(0f, 12.1f, 0f), 12.1f, 33.3333f));

        // Tipped round both, the two differ: the piece turns where it stands, by the heading's step
        var view = FromFront(0f);
        var both = BuildTilt.Sideways(BuildTilt.Forward(Vector3.Zero, 0f, view, 30f), 0f, view, 15f);
        var turned = BuildTilt.TurnUpright(both, 0f, 15f);
        Assert.Equal(both.X, turned.X);
        Assert.Equal(both.Z, turned.Z);
        Assert.Equal(BuildGrid.WrapDegrees(both.Y + 15f), turned.Y, 3);
        Assert.Equal(5f, BuildTilt.TurnUpright(new Vector3(20f, 350f, 10f), 355f, 10f).Y, 3);

        // And the tilts go by the heading it has now: the steps back still undo it
        var back = BuildTilt.Sideways(turned, 15f, FromFront(15f), -15f);
        Assert.Equal(new Vector3(30f, 15f, 0f), back);
    }
}
