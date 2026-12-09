using OblivionMP.SDK.Common.Props;

namespace CyrodiilCreative.Common.Islands;

// A ground an island's slab can be laid with: the game's own textures of a ground of Cyrodiil's (its colour, and its
// normal and roughness packed in one), the physical material the game's footsteps and impacts read of it, and how wide
// one repeat of the textures is on the ground, in centimetres.
public sealed record IslandGround(string Key, string Colour, string Packed, string PhysicalMaterial, float TileCentimetres);

// The grounds the island's owner picks from, by key. A key is kept with every island that holds it: never change what
// one means. The empty key is the plain slab islands stood on before grounds were. Each is laid on the slab through the
// one parent material of the game's that tiles a texture by where it stands in the world (Parent), with the ground's
// textures in place of its own: the game's own layer presets put these textures in those parameters
// (MLI_Anvil_Sandy_ground, MLI_Skingrad_Mossy_Grass_B), and its landscapes pair each with its physical material.
public static class IslandGrounds
{
    public const string Plain = "";

    // The ground a new island is made with, so that one starts on grass. An island made before keeps the ground it has,
    // the plain slab too.
    public const string NewIsland = "grass";

    // M_Layered_Base with its one layer projected by world position (UseWorldAlign), whose two textures a ground's take
    // the place of.
    public const string Parent = "/Game/Art/Environment/Architecture/anvil/Lighthouse/MIC_anvil_white_wood.MIC_anvil_white_wood";

    // The parent's parameters of its layer 0: the colour, the normal and roughness, and the size of one repeat.
    private const string ColourParameter = "BaseColor Map";
    private const string PackedParameter = "NNRE Map";
    private const string TileParameter = "WA_Tiling";
    private const int Layer = 0;

    private const string Textures = "/Game/Art/Environment/TilableTextures/LandscapePackedTextures/";
    private const string Landscape = "/Game/Art/landscape/";

    // A first guess, from the game's own world-aligned instances (100 to 1000): to be tuned by eye in the game.
    private const float Tile = 250f;

    public static readonly IReadOnlyList<IslandGround> All =
    [
        Of("grass", "T_WildMossyGrass", "Grass"),
        Of("lawn", "T_UncutGrass", "Grass"),
        Of("forest", "T_ForestFloor3", "Ground"),
        Of("drygrass", "T_GrassySoil2", "DryGrass"),
        Of("snow", "T_ChunkySnow", "Snow", packed: "_NNRD"),
        Of("sand", "T_DrySandyGround", "Sand"),
        Of("dirt", "T_SoilGround", "Dirt"),
        Of("mud", "T_DampSoil1", "Mud"),
        new("cobble", Texture("T_Stone_CobbleStone_03_D"), Texture("T_Stone_CobbleStone_03_NNRAO"), "/Game/Materials/PM_Stone.PM_Stone", Tile),
        Of("ash", "T_CoalAsh_rmqltsp", "BurntSoil"),
        Of("lavarock", "T_LavaStoneRipple_tdfkdajr", "BurntGround"),
        Of("scorched", "T_CoalDebris_vbmfeaiew", "BurntGround"),
    ];

    private static readonly Dictionary<string, IslandGround> ByKey = All.ToDictionary(ground => ground.Key);

    // A ground's key, or the plain slab's.
    public static bool IsKnown(string? key) => key == Plain || (key is not null && ByKey.ContainsKey(key));

    // The ground of a key, false for the plain slab and for a key this build does not know.
    public static bool TryFind(string? key, out IslandGround ground) => ByKey.TryGetValue(key ?? Plain, out ground!);

    // The slab laid with a ground: the parent drawn with the ground's textures, a repeat as wide as the ground's, and
    // walked on as the ground.
    public static PropSurface SurfaceOf(IslandGround ground) => new()
    {
        Material = Parent,
        Textures = [new SurfaceTexture(ColourParameter, Layer, ground.Colour), new SurfaceTexture(PackedParameter, Layer, ground.Packed)],
        Scalars = [new SurfaceScalar(TileParameter, Layer, ground.TileCentimetres)],
        PhysicalMaterial = ground.PhysicalMaterial,
    };

    private static IslandGround Of(string key, string texture, string physical, string packed = "_NNRAO") =>
        new(key, Texture($"{texture}_D"), Texture($"{texture}{packed}"), $"{Landscape}PM_Landscape_{physical}.PM_Landscape_{physical}", Tile);

    private static string Texture(string name) => $"{Textures}{name}.{name}";
}
