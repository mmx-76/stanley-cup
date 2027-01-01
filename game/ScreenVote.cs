using Godot;
using StanleyCup.Core;

namespace StanleyCup;

/// Stage voting: everyone picks at the same time, then one of the votes is drawn. Two votes for a stage make it twice as likely.
public sealed partial class Screens
{
    const int VoteTime = 15 * 60, Choices = 6, Any = Choices - 1, DrawTime = 110, ShowTime = 55;
    sealed class Ballot { public int At; public bool In, Moved; }
    readonly Dictionary<int, Ballot> ballots = [];       // by place
    readonly List<int> tickets = [];
    int voteLeft, drawAt, wonTicket, wonStage;     // drawAt is 0 until the draw starts
    public int VotesIn => ballots.Values.Count(b => b.In);
    public bool Drawing => drawAt > 0;
    public (int left, int ticket, int stage) VoteNow => (voteLeft, tickets.Count > 0 ? tickets[wonTicket] : -1, wonStage);
    List<int> Voters => Enumerable.Range(0, 4).Where(i => Slots[i].On && Slots[i].Cpu == 0).ToList();

    void OpenVote()
    {
        ballots.Clear(); tickets.Clear(); drawAt = 0; voteLeft = VoteTime; wonTicket = 0;
        foreach (int i in Voters) ballots[i] = new() { At = Math.Min(i, 2) };
        if (ballots.Count == 0) ballots[0] = new();      // only computer players: whoever is there chooses for them
    }

    /// Whose vote a press belongs to. The mouse and Enter speak for the first person who hasn't voted.
    int Voter(int device)
    {
        if (Voters.Count == 0) return 0;
        int i = SlotOf(device); if (i >= 0) return i;
        return device < 0 ? ballots.Keys.Order().Where(k => !ballots[k].In).DefaultIfEmpty(-1).First() : -1;
    }

    void PressVote(NavEvent e)
    {
        if (drawAt > 0) return;
        int me = Voter(e.Device); if (me < 0 || !ballots.TryGetValue(me, out var b)) { if (e.Kind == Nav.Back) Back(); return; }
        if (b.In) { if (e.Kind == Nav.Back) { b.In = false; Game.Sfx.Play("land", -8); } return; }
        b.Moved = true;
        switch (e.Kind)
        {
            case Nav.Left: b.At = (b.At + Choices - 1) % Choices; break;
            case Nav.Right: b.At = (b.At + 1) % Choices; break;
            case Nav.Up: case Nav.Down: b.At = b.At >= 3 ? b.At - 3 : Math.Min(Choices - 1, b.At + 3); break;
            case Nav.Ok: case Nav.Start: Vote(b); break;
            case Nav.Back: Back(); break;
        }
    }

    void Vote(Ballot b) { Ok(); b.In = true; if (ballots.Values.All(x => x.In)) voteLeft = Math.Min(voteLeft, ballots.Count > 1 ? 30 : 1); }

    void TickVote()
    {
        if (drawAt == 0)
        {
            if (--voteLeft > 0) { if (voteLeft <= 300 && voteLeft % 60 == 0 && !ballots.Values.All(b => b.In)) Game.Sfx.Play("count", -8, 0); return; }
            // Out of time: whatever somebody had moved to counts as their vote
            tickets.AddRange(ballots.OrderBy(b => b.Key).Where(b => b.Value.In || b.Value.Moved).Select(b => b.Value.At)); if (tickets.Count == 0) tickets.Add(Any);
            wonTicket = Random.Shared.Next(tickets.Count); wonStage = tickets[wonTicket] == Any ? Random.Shared.Next(Main.Arenas) : tickets[wonTicket];
            if (ballots.Count == 1) { Launch(Main.StageIds[wonStage]); return; }
            drawAt = tickets.Distinct().Count() == 1 ? DrawTime : 1; if (drawAt == DrawTime) Game.Sfx.Play("dazzle", -4, 0);
            return;
        }
        int before = Lit(); drawAt++;
        if (drawAt < DrawTime && Lit() != before) Game.Sfx.Play("tick", -4, 0);
        if (drawAt == DrawTime) Game.Sfx.Play("dazzle", -4, 0);
        if (drawAt >= DrawTime + ShowTime) Launch(Main.StageIds[wonStage]);
    }

    /// Which vote is lit up while the draw runs: quick at first, slowing until it stops on the winner.
    int Lit()
    {
        if (drawAt >= DrawTime) return wonTicket;
        float t = drawAt / (float)DrawTime; int hops = (14 / tickets.Count + 1) * tickets.Count + wonTicket;
        return (int)(hops * (1 - (1 - t) * (1 - t)) + 0.02f) % tickets.Count;
    }

    static Rect2 VoteRect(int i) => i < 3 ? new(70 + i * 495, 180, 470, 290) : new(70 + (i - 3) * 495, 520, 470, 290);

    void DrawVote()
    {
        bool solo = ballots.Count == 1; Heading(solo ? "Choose a stage" : drawAt >= DrawTime ? Game.Data.Stages[Main.StageIds[wonStage]].Name : drawAt > 0 ? "Drawing a vote..." : "Vote for a stage");
        var colours = Voters.Count == 0 ? null : Game.SideColours(Slots); Color Of(int slot) => colours == null ? new("e0602f") : Panel(slot);
        int lit = drawAt > 0 ? tickets[Lit()] : -1; bool done = drawAt >= DrawTime;
        for (int i = 0; i < Choices; i++)
        {
            int k = i; var r = VoteRect(i); bool on = lit == i || done && wonStage == i;
            if (done && on) r = r.Grow(8 * Pop((drawAt - DrawTime) / 14f));
            var here = ballots.Where(b => b.Value.At == k).OrderBy(b => b.Key).ToList();
            // Everyone's frame sits inside the last, so none hides another
            if (drawAt == 0) for (int n = 0; n < here.Count; n++) { var f = r.Grow(6 + (here.Count - 1 - n) * 7); DrawRect(f, Of(here[n].Key) with { A = here[n].Value.In ? 1 : 0.55f + 0.3f * MathF.Sin(clock * 0.12f) }); }
            Plate(r, on ? new Color("ffb820") : Card, on ? 8 : 0);
            var pic = new Rect2(r.Position + new Vector2(10, 10), new(r.Size.X - 20, r.Size.Y - 65));
            if (i < Any && Pics.Stage(Main.StageIds[i], Slots.Count(s => s.On)) is { } t) DrawTextureRectRegion(t, pic, new(0, 20, 640, 320));
            else { DrawRect(pic, new("2a2340")); Text(Bold, pic.Position + new Vector2(0, 155), i == Any ? "?" : "", 120, Gold, HorizontalAlignment.Center, pic.Size.X); }
            if (drawAt > 0 && !on) DrawRect(pic, new(0.05f, 0.03f, 0.1f, 0.55f));
            Text(Bold, new(r.Position.X, r.End.Y - 20), i == Any ? "Random" : Game.Data.Stages[Main.StageIds[i]].Name, 26, on ? new("2a1710") : Colors.White, HorizontalAlignment.Center, r.Size.X, on ? 0 : 8);
            // A tag for every vote, and a hollow one for somebody still looking
            float x = pic.Position.X + 8;
            if (!solo) foreach (var (slot, b) in here)
            {
                string name = Slots[slot].Name != "" ? Slots[slot].Name : $"P{slot + 1}"; float w = Bold.GetStringSize(name, HorizontalAlignment.Left, -1, 20).X + 24; var tag = new Rect2(x, pic.End.Y - 40, w, 32);
                DrawRect(tag.Grow(2), b.In ? Colors.White : Of(slot)); DrawRect(tag, b.In ? Of(slot) : new Color(0.09f, 0.06f, 0.12f)); Text(Bold, new(x, tag.Position.Y + 23), name, 20, Colors.White, HorizontalAlignment.Center, w, 5); x += w + 10;
            }
            if (drawAt == 0) hot.Add((r, () => { int me = Voter(-1); if (me >= 0) { ballots[me].At = k; Vote(ballots[me]); } }));
            if (drawAt == 0 && Over(r) && Voter(-1) is >= 0 and var m) { ballots[m].At = i; ballots[m].Moved = true; }
        }
        if (drawAt == 0 && !solo)
        {
            int s = (voteLeft + 59) / 60; bool all = ballots.Values.All(b => b.In);
            Text(Bold, new(74, 118), all ? "All in!" : $"{s}", all ? 40 : 64, s <= 5 && !all ? new("ff5a4d") : Gold, HorizontalAlignment.Left, 400, 10);
        }
        Foot(solo ? "Attack or A to pick, special or B to go back.   Three or four fighters get larger versions."
            : drawAt > 0 ? "Every vote has the same chance, so more votes for a stage make it more likely."
            : "Attack or A to vote, special or B to change your mind.   One vote is drawn, so more votes mean a better chance.");
    }
}
