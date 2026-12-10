using System.Numerics;
using OblivionMp.ChatMod;
using OblivionMp.ChatMod.Common;
using OblivionMP.SDK;
using OblivionMP.SDK.Common.Archetypes;
using OblivionMP.SDK.Common.Sounds;
using OblivionMpCSharpMod.Input;
using OblivionMpCSharpMod.Values;
using ReadyM.SDK.Archetypes.Core;
using ReadyM.SDK.Client.Entities;

namespace CyrodiilCreative.Tests.Fakes;

// A game at its main menu, for the client's services that need one to be made: no character (so no pawn, and nothing
// the tools do in the world goes ahead), no key down, the chat closed, and its sounds kept, not played.
internal sealed class NoPlayers : IPlayers
{
    public Player? LocalPlayer => null;

    public MainCharacter? LocalMainCharacter => null;

    public ScopedQuery<MainCharacter> AreaPlayers => default!;
}

internal sealed class IdleInput : IInput
{
    // The keys a test holds down: none, until it adds one.
    public HashSet<Key> Down { get; } = [];

    public Vector2 MoveAxis => Vector2.Zero;

    public IDisposable RegisterKeyBind(Key key, Action action, KeySource source = KeySource.Polled) => new Unbound();

    public IDisposable RegisterKeyBind(ModifierKeys modifiers, Key key, Action action, KeySource source = KeySource.Polled) => new Unbound();

    public bool CanApplyInput() => true;

    public bool IsKeyDown(Key key) => Down.Contains(key);

    public bool IsKeyDown(ModifierKeys modifiers) => false;

    private sealed class Unbound : IDisposable
    {
        public void Dispose()
        {
        }
    }
}

// The game's sounds: each event posted, with where, and nothing that plays.
internal sealed class HeardSounds : ISounds
{
    public List<Sound> Played { get; } = [];

    public SoundHandle PlayAt(string eventPath, Vector3 position)
    {
        Played.Add(new Sound(eventPath, position));
        return SoundHandle.None;
    }

    public void Stop(SoundHandle sound, float fadeSeconds)
    {
    }

    public SoundFileHandle PlayFile(string file, SoundSettings settings) => SoundFileHandle.None;

    public void SetVolume(SoundFileHandle sound, float volume)
    {
    }

    public void SetPitch(SoundFileHandle sound, float pitch)
    {
    }

    public void MoveTo(SoundFileHandle sound, Vector3 position)
    {
    }

    public void Stop(SoundFileHandle sound, float fadeSeconds)
    {
    }

    // An event posted, and where.
    public readonly record struct Sound(string Event, Vector3 At);
}

internal sealed class ClosedChat : IChat
{
    public bool IsOpen => false;

    public event Action<ChatLine>? LineReceived
    {
        add { }
        remove { }
    }

    public void Send(string text)
    {
    }

    public void ShowLocal(string text, ChatLineKind kind = ChatLineKind.System)
    {
    }

    public void ShowLocal(string text, Color color)
    {
    }

    public void Open()
    {
    }

    public void Close()
    {
    }
}
