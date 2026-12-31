using System.Numerics;

namespace StanleyCup.Core;

/// One prompt of the tutorial. Keys lists what to press: a direction or a button, with "+" for together and ">" for one after the other.
public sealed record LessonStep(string Id, string Title, string[] Keys, string Note);

/// The tutorial: every move of one fighter, one at a time, and then a training bot to knock off the stage. The next prompt only comes once the move has come out.
public sealed class Lesson
{
    public const int Pause = 50, StartDamage = 50;
    public readonly List<LessonStep> Steps = [];
    public int At { get; private set; }
    /// Counts down after a move is done, before the next prompt.
    public int Praise { get; private set; }
    /// What came out instead of the move asked for.
    public string Instead { get; private set; } = "";
    public bool Done { get; private set; }
    public LessonStep Now => Steps[At];
    public bool Finale => Now.Id == "finale";
    readonly FighterDef def;
    int insteadLeft, calm, lost, jumped; bool set; string last = "";

    static readonly (string id, string keys, string note)[] Moves =
    [
        ("jab1", "attack", ""), ("dash_attack", "forward > attack", "While you are running"),
        ("tilt_side", "gentle + forward + attack", "A gentle push, then attack"), ("tilt_up", "up > attack", "Hold up first, then attack"), ("tilt_down", "down > attack", "Hold down first, then attack"),
        ("smash_side", "forward + attack", "Both at the same moment. Hold attack to charge"), ("smash_up", "up + attack", "Both at the same moment"), ("smash_down", "down + attack", "Both at the same moment"),
        ("air_neutral", "jump > attack", "In the air, with no direction"), ("air_forward", "jump > forward + attack", "In the air, the way you are facing"), ("air_back", "jump > back + attack", "In the air, away from where you are facing"),
        ("air_up", "jump > up + attack", "In the air"), ("air_down", "jump > down + attack", "In the air"),
        ("special_neutral", "special", "With no direction"), ("special_side", "forward + special", ""), ("special_up", "up + special", "This is how you get back to the stage"), ("special_down", "down + special", ""),
        ("grab", "grab", "Stand next to the bot"), ("pummel", "grab > attack", "While you are holding the bot"), ("throw_forward", "grab > forward", "While you are holding the bot"), ("throw_back", "grab > back", "While you are holding the bot"),
        ("throw_up", "grab > up", "While you are holding the bot"), ("throw_down", "grab > down", "While you are holding the bot"),
        ("ledge_attack", "attack", "While you hang from the ledge"), ("getup_attack", "attack", "While you are lying down"),
    ];

    public Lesson(FighterDef d)
    {
        def = d;
        Steps.Add(new("run", "Run", ["forward"], "Hold either way")); Steps.Add(new("jump", "Double jump", ["jump", ">", "jump"], "Jump again while you are in the air")); Steps.Add(new("shield", "Shield", ["shield"], "Hold it to block"));
        foreach (var (id, keys, note) in Moves)
        {
            if (!d.Moves.TryGetValue(id, out var m)) continue;
            string say = id == "jab1" && m.Next != null ? "Keep tapping for the whole combo" : m.Charge is { Zones.Count: > 0 } ? "Hold it, then let go in the green" : note;
            Steps.Add(new(id, m.Name, keys.Split(' '), say));
        }
        Steps.Add(new("finale", "Knock the bot off the stage!", [], "It won't move or fight back"));
    }

    /// The bot stands still. It only gets up when it has been knocked down, and lets go of a ledge.
    public InputFrame Bot(Fighter bot) => bot.State == State.Down && bot.Frame > 24 ? new() { Y = 1 } : bot.State == State.Ledge ? new() { Y = -1 } : default;

    float Gap => Now.Id switch { "dash_attack" => 4.5f, "grab" or "pummel" => 1.0f, _ when Now.Id.StartsWith("throw_") => 1.0f, _ => 1.5f };

    void PlaceBot(World w, Fighter me, Fighter bot)
    {
        int side = me.Facing; float x = me.Pos.X + side * Gap; if (x > w.Stage.Right - 1 || x < w.Stage.Left + 1) { side = -side; x = me.Pos.X + side * Gap; }
        bot.Place(new(Finale ? 0 : x, w.Stage.Top), -side); bot.Set(State.Idle); bot.Damage = Finale ? StartDamage : 0; calm = 0;
    }

    /// Puts both of them where the prompt needs them.
    void SetUp(World w, Fighter me, Fighter bot)
    {
        lost = 0;
        if (Now.Id == "ledge_attack") { me.Place(new(w.Stage.Right + 0.6f, w.Stage.Top + 0.2f), -1); me.Set(State.Air); bot.Place(new(w.Stage.Right - 1.6f, w.Stage.Top), 1); bot.Set(State.Idle); bot.Damage = 0; return; }
        if (Finale || MathF.Abs(me.Pos.X) > w.Stage.Right - 1.5f) me.Place(new(Finale ? -4 : MathF.Sign(me.Pos.X) * (w.Stage.Right - 3), w.Stage.Top), me.Pos.X > 0 && !Finale ? -1 : 1);
        PlaceBot(w, me, bot); me.Place(me.Pos, bot.Pos.X >= me.Pos.X ? 1 : -1); me.Set(State.Idle);
        if (Now.Id == "getup_attack") me.Set(State.Down);
    }

    bool Did(World w, Fighter me)
    {
        switch (Now.Id)
        {
            case "run": return me.State == State.Run && me.Frame > 12;
            case "jump": if (me.Grounded) jumped = 0; foreach (var e in w.Events) if (e.Fighter == me.Id && e.Type == Ev.DoubleJump) jumped++; return jumped > 0;
            case "shield": return me.State == State.Shield && me.Frame > 15;
            case "grab": return me.State == State.Holding;
            case "finale": return w.Events.Any(e => e.Type == Ev.Ko && e.Fighter != me.Id);
        }
        string want = Now.Id; if (want == "jab1") while (def.Moves[want].Next is { } n && def.Moves.ContainsKey(n)) want = n;
        return me.Move is { } m && m.Id == want && me.MoveFrame > m.Startup;
    }

    /// Straight to one prompt, for the self-test.
    public void Jump(int to) { At = to; Praise = 0; set = false; last = Instead = ""; }

    /// Call after every step of the fight.
    public void Step(World w)
    {
        if (Done) return;
        var me = w.Fighters[0]; var bot = w.Fighters[1]; bool free = me.Actionable && me.Grounded && me.Hitstop == 0;
        if (insteadLeft > 0 && --insteadLeft == 0) Instead = "";
        if (Praise > 0)
        {
            if (Praise > 1) Praise--;                      // then wait until the move is over
            else if (Finale) { Praise = 0; Done = true; }
            else if (free && !(me.In.Attack || me.In.Special || me.In.Grab)) { Praise = 0; At++; set = false; last = ""; jumped = 0; Instead = ""; }
            return;
        }
        if (!set) { if (free) { SetUp(w, me, bot); set = true; } return; }
        if (Did(w, me)) { Praise = Finale ? 80 : Pause; Instead = ""; return; }

        // Another move came out
        string now = me.Move?.Id ?? "";
        if (now != last && now != "" && !Finale && !Expected(now)) { Instead = def.Moves[now].Name; insteadLeft = 110; }
        last = now;

        // Anything knocked out of place goes back
        if (Finale) return;
        bool ledge = Now.Id == "ledge_attack", down = Now.Id == "getup_attack";
        if (ledge || down) { lost = me.State == (ledge ? State.Ledge : State.Down) || !free ? 0 : lost + 1; if (lost > 40) SetUp(w, me, bot); return; }
        bool rest = bot.Grounded && bot.Actionable && bot.Hitstop == 0 && bot.GrabbedBy == null; calm = rest ? calm + 1 : 0;
        if (calm > 45 && free && MathF.Abs(bot.Pos.X - me.Pos.X) > (Gap > 3 ? 9 : 4.5f)) PlaceBot(w, me, bot);
        if (calm > 45) bot.Damage = 0;
    }

    /// Moves that are part of getting to the one asked for.
    bool Expected(string id) => id == Now.Id || Now.Id == "jab1" && id.StartsWith("jab") || id == "grab" && (Now.Id == "pummel" || Now.Id.StartsWith("throw_")) || !def.Moves.ContainsKey(id);
}
