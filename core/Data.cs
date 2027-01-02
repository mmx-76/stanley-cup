using System.Text.Json;
using System.Text.Json.Serialization;

namespace StanleyCup.Core;

// Everything in this file mirrors the JSON files in /data. Distances are metres, speeds are
// metres per second, times are frames (60 per second) and angles are degrees.

public sealed class HitDef
{
    /// First and last active frame of this hitbox, counted from the end of startup (0 = first active frame).
    public int From { get; set; } = 0;
    public int To { get; set; } = 99;
    /// Capsule from (X,Y) to (X2,Y2), relative to the fighter's feet. +X is the way they face.
    public float X { get; set; }
    public float Y { get; set; }
    public float? X2 { get; set; }
    public float? Y2 { get; set; }
    public float R { get; set; } = 0.4f;
    public float Damage { get; set; }
    /// 0 = straight forward, 90 = up, 180 = behind, 270 = down.
    public float Angle { get; set; } = 45;
    public float Base { get; set; }
    public float Growth { get; set; }
    /// Hitboxes sharing a group hit each rival only once between them.
    public int Group { get; set; }
    /// True: launches away from the attacker, whichever side the rival is on.
    public bool Away { get; set; }
    /// "", "stun", "trip", "grab" (starts a hold) or "wind" (moves the rival without hurting; base is the speed). Any fighter's move may use these.
    public string Effect { get; set; } = "";
    public int EffectFrames { get; set; }
    /// Goes through shields, like a grab.
    public bool Unblockable { get; set; }
}

public sealed class ChargeDef
{
    public int HoldFrame { get; set; } = 8;
    public int MaxFrames { get; set; } = 60;
    /// Damage and knockback multipliers at full charge.
    public float Damage { get; set; } = 1.375f;
    public float Knockback { get; set; } = 1.15f;
    /// Instead of simply growing, the charge runs through these colours in turn, and what counts is which one it is let go in.
    public List<ZoneDef> Zones { get; set; } = [];
    public ZoneDef? ZoneAt(int frames) => Zones.Count == 0 ? null : Zones.Find(z => frames < z.Until) ?? Zones[^1];
}

/// One colour of a timed charge.
public sealed class ZoneDef
{
    public string Name { get; set; } = "";
    public string Colour { get; set; } = "ffffff";
    /// The first frame of holding that belongs to the next colour.
    public int Until { get; set; }
    public float Damage { get; set; } = 1;
    public float Knockback { get; set; } = 1;
    /// Scales the hit area and its reach.
    public float Size { get; set; } = 1;
    /// The one to aim for.
    public bool Best { get; set; }
}

public sealed class MotionDef
{
    public int From { get; set; }
    public int To { get; set; }
    public float? Vx { get; set; }
    public float? Vy { get; set; }
}

public sealed class TetherDef
{
    public float Range { get; set; }
    public float PullSpeed { get; set; }
}

/// A burst of movement in a direction picked with the stick.
public sealed class AimDef
{
    public int From { get; set; }
    public int To { get; set; }
    public float Speed { get; set; }
    /// Most the path can lean from straight up, in degrees.
    public float Tilt { get; set; } = 35;
    /// Any direction at all, up if the stick is centred.
    public bool Full { get; set; }
    /// Left and right only, forward if the stick is centred.
    public bool Level { get; set; }
}

/// An area that sends projectiles back or stops them.
public sealed class GuardDef
{
    public int From { get; set; }
    public int To { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public float? X2 { get; set; }
    public float? Y2 { get; set; }
    public float R { get; set; } = 0.6f;
    public bool Reflect { get; set; }
    /// How many projectiles one use can stop. 0 is no limit.
    public int Count { get; set; }
}

public sealed class SwooshDef
{
    public float X { get; set; }
    public float Y { get; set; }
    public float R { get; set; }
    public float FromAngle { get; set; }
    public float ToAngle { get; set; }
}

public sealed class MoveDef
{
    public string Name { get; set; } = "";
    public int Startup { get; set; }
    public int Active { get; set; }
    public int Recovery { get; set; }
    public int LandLag { get; set; } = 8;
    /// Until its last active frame, falls through floating platforms, and keeps striking after reaching the ground.
    public bool Through { get; set; }
    /// Pressing attack again from this frame starts the next move of a jab combo.
    public string? Next { get; set; }
    public int NextFrom { get; set; }
    public ChargeDef? Charge { get; set; }
    public List<HitDef> Hits { get; set; } = [];
    public List<MotionDef> Motion { get; set; } = [];
    /// Name of the projectile or trap created on the first active frame.
    public string? Spawn { get; set; }
    public TetherDef? Tether { get; set; }
    public AimDef? Aim { get; set; }
    public GuardDef? Guard { get; set; }
    /// Landing during this move switches to another one (a shockwave after a dive).
    public string? OnLand { get; set; }
    /// Jump ends the move in a leap from this frame on.
    public int JumpFrom { get; set; }
    /// The fighter vanishes during the safe frames.
    public bool Hidden { get; set; }
    /// Fighter can't act again until landing (recovery moves).
    public bool Helpless { get; set; }
    /// How fast the fighter falls after a recovery move, against the usual. Below 1 is a glide, and attacking on the way down lets go of it.
    public float Glide { get; set; } = 1;
    public bool OncePerAir { get; set; }
    /// Frames of the move during which nothing can hit the fighter.
    public int SafeFrom { get; set; }
    public int SafeTo { get; set; }
    /// Where a throw carries the rival by the time it lets go.
    public float? HoldX { get; set; }
    public float? HoldY { get; set; }
    /// Invincible frames counted from the start of the move.
    public int Invincible { get; set; }
    public List<SwooshDef> Swooshes { get; set; } = [];
    [JsonIgnore] public string Id { get; set; } = "";
    [JsonIgnore] public int Total => Startup + Active + Recovery;
}

public sealed class ProjectileDef
{
    public string Model { get; set; } = "";
    public float X { get; set; }
    public float Y { get; set; }
    public float Speed { get; set; }
    /// Upward speed when it appears.
    public float Vy { get; set; }
    public bool Gravity { get; set; }
    /// Share of normal gravity.
    public float Heaviness { get; set; } = 1;
    /// Times it bounces off the floor before settling, and how fast it leaves the floor.
    public int Bounces { get; set; }
    public float BounceSpeed { get; set; } = 7;
    /// Turns back towards its owner after this many frames, and can hit again on the way.
    public int ReturnAfter { get; set; }
    /// Side to side wobble: height in metres and frames per wobble.
    public float Wave { get; set; }
    public int WavePeriod { get; set; } = 40;
    /// Starts to fall after this many frames.
    public int DropAfter { get; set; }
    /// Upward acceleration, for things that curve.
    public float Curve { get; set; }
    /// Bends up or down towards the nearest opponent in front, by at most this many metres per second.
    public float Seek { get; set; }
    /// How many appear at once, and the angle between them.
    public int Count { get; set; } = 1;
    public float Fan { get; set; }
    /// Holding up or down while it is fired tilts it by as much as this many degrees.
    public float Aim { get; set; }
    /// Makes the floor slippery instead of hitting.
    public bool Slip { get; set; }
    public int Life { get; set; } = 60;
    public int ArmDelay { get; set; }
    /// How many one fighter may have out at once. Making another removes the oldest.
    public int Limit { get; set; } = 1;
    public bool VanishOnHit { get; set; }
    public HitDef Hit { get; set; } = new();
    [JsonIgnore] public string Id { get; set; } = "";
}

public sealed class FighterDef
{
    public string Name { get; set; } = "";
    public string Class { get; set; } = "";
    public float Weight { get; set; } = 100;
    public float Speed { get; set; } = 100;
    public float Damage { get; set; } = 100;
    /// Timings that differ by fighter, by rule name. Anything left out uses rules.json.
    public Dictionary<string, float> Timing { get; set; } = [];
    /// Top fall speed and full hop height, as a percentage of the feel preset.
    public float FallSpeed { get; set; } = 100;
    public float Jump { get; set; } = 100;
    public float Height { get; set; } = 2f;
    public float Width { get; set; } = 0.42f;
    /// The skeleton in every pose, from data/bodies.
    [JsonIgnore] public BodyDef? Body;
    /// How thick the parts of the body are, where height and width are not enough to go by.
    public PartsDef Parts { get; set; } = new();
    /// How this fighter dodges along the ground.
    public RollDef Roll { get; set; } = new();
    public Dictionary<string, MoveDef> Moves { get; set; } = [];
    public Dictionary<string, ProjectileDef> Projectiles { get; set; } = [];
}

/// Everyone's roll goes as far, lasts as long and is safe for as long as the rules say. This is only what it looks like and when it is fastest.
public sealed class RollDef
{
    /// "" is a plain somersault; otherwise "commando", "jet" or "slide".
    public string Style { get; set; } = "";
    /// The pace over the roll, at evenly spaced moments. Only the proportions count. Empty is steady.
    public List<float> Pace { get; set; } = [];
    /// The share of the whole distance covered on this frame.
    public float Share(int frame, int frames)
    {
        if (Pace.Count < 2) return 1f / frames;
        float At(int f) { float x = (f - 0.5f) / frames * (Pace.Count - 1); int i = Math.Clamp((int)x, 0, Pace.Count - 2); return Pace[i] + (Pace[i + 1] - Pace[i]) * (x - i); }
        // Frame 1 is the frame the roll is asked for, and nobody moves on it
        float sum = 0; for (int f = 2; f <= frames; f++) sum += At(f); return At(frame) / sum * (frames - 1) / frames;
    }
}

public sealed class FeelDef
{
    public string Name { get; set; } = "Balanced";
    public float Gravity { get; set; } = 38;
    public float FallSpeed { get; set; } = 10.2f;
    public float FullHop { get; set; } = 3.4f;
    public float ShortHop { get; set; } = 1.5f;
    public float AirControl { get; set; } = 1;
    public float Hitstun { get; set; } = 1;
    public float Knockback { get; set; } = 1;
    public FeelDef Clone() => (FeelDef)MemberwiseClone();
}

public sealed class RulesDef
{
    // Ground movement for a fighter with speed 100
    public float WalkSpeed { get; set; }
    public float DashSpeed { get; set; }
    public float RunSpeed { get; set; }
    public int DashFrames { get; set; }
    public float GroundAccel { get; set; }
    public float GroundFriction { get; set; }
    // Air movement
    public float AirSpeed { get; set; }
    public float AirAccel { get; set; }
    public float AirFriction { get; set; }
    public float JumpCarry { get; set; }
    public float OffstageFall { get; set; } = 1;
    public float FastFall { get; set; }
    /// Frames after pressing down on the way up before the rise is cut short, and how much of the speed is kept each frame then.
    public int FallWait { get; set; } = 4;
    public float FallBrake { get; set; } = 0.7f;
    public float DoubleJump { get; set; }
    // Timing
    public int JumpSquat { get; set; }
    public int ShortHopWindow { get; set; }
    public int LandFrames { get; set; }
    public int BufferFrames { get; set; }
    public int CoyoteFrames { get; set; }
    public int SmashWindow { get; set; }
    public int LateDirection { get; set; }
    // Hits
    public float LaunchDecay { get; set; }
    public float HitstopBase { get; set; }
    public float HitstopPerDamage { get; set; }
    public int HitstopMin { get; set; }
    public int HitstopMax { get; set; }
    public float HitstunBase { get; set; }
    public float HitstunPerSpeed { get; set; }
    public float TumbleSpeed { get; set; }
    public float SteerDegrees { get; set; }
    public float[] StaleSteps { get; set; } = [];
    public int EffectImmunity { get; set; }
    public int SpotDodgeSafe { get; set; }
    public int RollSafe { get; set; }
    public int AirDodgeSafe { get; set; }
    // Floor
    public int TechWindow { get; set; }
    public int TechLockout { get; set; }
    public int TechFrames { get; set; }
    public int TechInvincible { get; set; }
    public int RollFrames { get; set; }
    public float RollDistance { get; set; }
    public int DownMin { get; set; }
    public int DownMax { get; set; }
    public int GetupFrames { get; set; }
    public int GetupInvincible { get; set; }
    // Shield
    public int ShieldFrames { get; set; }
    public float ShieldRegen { get; set; }
    public float ShieldDamage { get; set; }
    public float ShieldStunBase { get; set; }
    public float ShieldStunPerDamage { get; set; }
    /// The share of that from aerials and from smashes.
    public float ShieldStunAir { get; set; } = 1;
    public float ShieldStunSmash { get; set; } = 1;
    public int ShieldDrop { get; set; }
    public int ShieldBreakStun { get; set; }
    public int MashFrames { get; set; }
    // Dodges
    public int DodgeStart { get; set; }
    public int SpotDodgeFrames { get; set; }
    public int DodgeRollFrames { get; set; }
    public float DodgeRollDistance { get; set; }
    public int AirDodgeFrames { get; set; }
    public int AirDodgeLand { get; set; }
    public float DodgeStaleSafe { get; set; }
    public int DodgeStaleLag { get; set; }
    public int DodgeStaleMax { get; set; }
    public int DodgeForget { get; set; }
    // Grabs
    public float HoldBase { get; set; }
    public float HoldPerDamage { get; set; }
    public float HoldMax { get; set; }
    public int GrabImmunity { get; set; }
    // Ledges
    public float LedgeReach { get; set; }
    public float LedgeSafe { get; set; }
    public float LedgeSafeHurt { get; set; }
    public int LedgeMax { get; set; }
    public int LedgeClimbFrames { get; set; }
    public int LedgeClimbSafe { get; set; }
    public int LedgeRollFrames { get; set; }
    public int LedgeRollSafe { get; set; }
    public float SlipGrip { get; set; }
    // KOs
    /// Items: frames between drops, most at once, and how long one waits.
    public int ItemEveryMin { get; set; } = 420;
    public int ItemEveryMax { get; set; } = 840;
    public int ItemMost { get; set; } = 3;
    public int ItemLife { get; set; } = 900;
    public int RespawnDelay { get; set; }
    public int RespawnHover { get; set; }
    public int RespawnInvincible { get; set; }

    // The only rules a fighter may vary.
    static readonly string[] PerFighter = [nameof(HitstopPerDamage), nameof(HitstopMax), nameof(SpotDodgeSafe), nameof(RollSafe), nameof(AirDodgeSafe)];

    public RulesDef With(FighterDef f)
    {
        if (f.Timing.Count == 0) return this;
        var r = (RulesDef)MemberwiseClone();
        foreach (var (key, v) in f.Timing)
        {
            string name = PerFighter.FirstOrDefault(p => p.Equals(key, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidDataException($"{f.Name}: '{key}' is not a timing that varies by fighter");
            var prop = typeof(RulesDef).GetProperty(name)!;
            prop.SetValue(r, prop.PropertyType == typeof(int) ? (object)(int)v : v);
        }
        return r;
    }
}

public sealed class PlatformDef
{
    public float Left { get; set; }
    public float Right { get; set; }
    public float Y { get; set; }
    /// Swings this far either side of its place and back in Period frames. With Loop it travels one way and wraps round.
    public float SwingX { get; set; }
    public float SwingY { get; set; }
    public int Period { get; set; }
    public float Phase { get; set; }
    public bool Loop { get; set; }
    public string Model { get; set; } = "";
    /// Only there when the practice panel switches it on. All others are always there.
    public bool Optional { get; set; }
}

/// A platform's place this frame.
public sealed class Platform(PlatformDef def)
{
    public readonly PlatformDef Def = def;
    public float Left = def.Left, Right = def.Right, Y = def.Y;
    public System.Numerics.Vector2 Move;

    public void Step(int tick)
    {
        if (Def.Period <= 0) return;
        float t = (float)tick / Def.Period + Def.Phase, dx, dy;
        if (Def.Loop) { float u = (t - MathF.Floor(t)) * 2 - 1; dx = u * Def.SwingX; dy = u * Def.SwingY; }
        else { float s = MathF.Sin(t * MathF.Tau); dx = s * Def.SwingX; dy = s * Def.SwingY; }
        float l = Def.Left + dx, y = Def.Y + dy;
        Move = new(l - Left, y - Y);
        if (Move.Length() > 2) Move = default;   // wrapped round: leave riders behind
        Left = l; Right = Def.Right + dx; Y = y;
    }
}

public sealed class StageDef
{
    public string Name { get; set; } = "";
    public float Left { get; set; }
    public float Right { get; set; }
    public float Top { get; set; }
    public float Bottom { get; set; }
    public List<PlatformDef> Platforms { get; set; } = [];
    public float BlastLeft { get; set; }
    public float BlastRight { get; set; }
    public float BlastTop { get; set; }
    public float BlastBottom { get; set; }
    public float[] Spawns { get; set; } = [];
    public float RespawnHeight { get; set; } = 5;
    public HazardDef? Hazard { get; set; }

    /// Starting places, spread evenly for however many are fighting.
    public float SpawnFor(int i, int count) => count <= 2 ? Spawns[i % Spawns.Length] : (Left + 2) + (Right - Left - 4) * i / (count - 1);
}

public sealed class GameData
{
    public RulesDef Rules = new();
    public Dictionary<string, FighterDef> Fighters = [];
    public Dictionary<string, FeelDef> Feels = [];
    public Dictionary<string, StageDef> Stages = [];
    /// The bigger version of a stage when three or four are fighting, if it has one: data/stages/<stage>_big.json.
    public StageDef StageFor(string id, int fighters) => fighters > 2 && Stages.TryGetValue(id + "_big", out var big) ? big : Stages[id];
    public Dictionary<string, ItemDef> Items = [];

    public static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true,
        WriteIndented = true,
        // A misspelt field name is reported instead of being ignored.
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    static readonly JsonSerializerOptions Older = new(Json) { UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip };
    /// A file the game wrote itself, perhaps an older version that knew settings this one has dropped: those are passed over and the rest is kept.
    public static T ReadSaved<T>(string path)
    {
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Older)!; }
        catch (JsonException e) { throw new InvalidDataException($"{Path.GetFileName(path)}: {e.Message}", e); }
    }

    public static T Read<T>(string path)
    {
        try { return JsonSerializer.Deserialize<T>(File.ReadAllText(path), Json)!; }
        catch (JsonException e) { throw new InvalidDataException($"{Path.GetFileName(path)}: {e.Message}", e); }
    }

    public static GameData Load(string dir)
    {
        var d = new GameData { Rules = Read<RulesDef>(Path.Combine(dir, "rules.json")) };
        foreach (var f in Directory.GetFiles(Path.Combine(dir, "fighters"), "*.json"))
        {
            var def = Read<FighterDef>(f);
            foreach (var (id, m) in def.Moves) m.Id = id;
            var size = def.Parts; if (size.Body <= 0) size.Body = def.Width * 0.72f; if (size.Head <= 0) size.Head = def.Height * 0.125f; if (size.Arm <= 0) size.Arm = def.Height * 0.055f; if (size.Leg <= 0) size.Leg = def.Height * 0.07f;
            string bones = Path.Combine(dir, "bodies", Path.GetFileName(f)); if (File.Exists(bones)) def.Body = Read<BodyDef>(bones);
            foreach (var (id, p) in def.Projectiles) p.Id = id;
            foreach (var m in def.Moves.Values)
            {
                if (m.Next != null && !def.Moves.ContainsKey(m.Next)) throw new InvalidDataException($"{def.Name}: {m.Id} leads to unknown move '{m.Next}'");
                if (m.OnLand != null && !def.Moves.ContainsKey(m.OnLand)) throw new InvalidDataException($"{def.Name}: {m.Id} lands into unknown move '{m.OnLand}'");
                if (m.Spawn != null && !def.Projectiles.ContainsKey(m.Spawn)) throw new InvalidDataException($"{def.Name}: {m.Id} creates unknown projectile '{m.Spawn}'");
            }
            d.Rules.With(def);   // reports a bad timing name now, not mid-fight
            d.Fighters[Path.GetFileNameWithoutExtension(f)] = def;
        }
        foreach (var f in Directory.GetFiles(Path.Combine(dir, "feel"), "*.json"))
            d.Feels[Path.GetFileNameWithoutExtension(f)] = Read<FeelDef>(f);
        foreach (var f in Directory.GetFiles(Path.Combine(dir, "stages"), "*.json"))
            d.Stages[Path.GetFileNameWithoutExtension(f)] = Read<StageDef>(f);
        d.Items = Read<Dictionary<string, ItemDef>>(Path.Combine(dir, "items.json"));
        return d;
    }
}
