namespace CyrodiilCreative.Common.Building;

// The hold that takes pieces away: the remove button held on the piece at the aim for Seconds takes it away, and for as
// long as the button stays down each next piece the aim comes onto goes after a hold of its own. A press alone takes
// nothing away, so a slip of the hand costs no piece, and a ring round the aim says how far along each hold is.
//
// The tool says what the aim is on every frame (Advance), and when the button went down and came up. Times are seconds
// of one clock.
public struct RemoveHold
{
    // How long the button is held on a piece before the piece is taken away: long enough that a click takes nothing.
    public const float Seconds = 0.5f;

    private float _since;

    // The button is down.
    public bool IsOn { get; private set; }

    // The piece the button is held on now, by id, null with the aim on none.
    public long? Target { get; private set; }

    // How many holds on a piece began since the game started: the page draws its ring anew for each.
    public int Begun { get; private set; }

    public void Begin()
    {
        IsOn = true;
        Target = null;
    }

    public void End()
    {
        IsOn = false;
        Target = null;
    }

    // A frame with the button down and the aim on this piece, null for none. The piece to take away now, when the hold
    // on it is through: the next hold begins with the next frame, on whatever the aim is on then.
    public long? Advance(float now, long? aimed)
    {
        if (!IsOn)
            return null;

        if (aimed != Target)
        {
            Target = aimed;
            _since = now;
            if (aimed is not null)
                Begun++;

            return null;
        }

        if (Target is not { } held || now - _since < Seconds)
            return null;

        Target = null;
        return held;
    }

    // The piece held on has the server's id from now: a hold begun on a piece just placed goes on.
    public void Rename(long was, long now)
    {
        if (Target == was)
            Target = now;
    }
}
