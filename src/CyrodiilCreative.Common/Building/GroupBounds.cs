using System.Numerics;

namespace CyrodiilCreative.Common.Building;

// The box round the pieces of a group (GroupStamp.Measure): its bottom centre, the middle of the box seen from above at
// its lowest point, and its size in centimetres.
public readonly record struct GroupBounds(Vector3 Bottom, Vector3 Size);
