namespace CyrodiilCreative.Client.Building;

// What a turn of the piece in hand turns it about.
internal enum BuildAxis
{
    // About the upright axis: the way a wall faces.
    Yaw = 0,

    // Tipped forward or back, as the builder sees it: away from them or toward them (BuildTilt.Forward). The page
    // knows the axes by these names, which are the rotators': for a piece seen from its front and not tipped yet, it
    // is its pitch that turns.
    Pitch = 1,

    // Tipped to a side, as the builder sees it: to their left or their right (BuildTilt.Sideways).
    Roll = 2,
}
