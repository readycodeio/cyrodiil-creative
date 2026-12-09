using CyrodiilCreative.Common.Islands;

namespace CyrodiilCreative.Server.Islands;

// Why a player was sent home, and by whom: the owner's nickname, told once their game is home (Visitor.SentHome).
internal readonly record struct Dismissal(string Owner, HomeReason Reason);
