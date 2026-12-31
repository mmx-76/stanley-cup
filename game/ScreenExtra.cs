namespace StanleyCup;

/// Hooks for saved players, records and tournaments.
public sealed partial class Screens
{
    IEnumerable<Item> ExtraMain() => [];
    bool PressExtra(NavEvent e) => false;
    void DrawExtra() { }
    bool InTournament => false;
    bool LeaveTournamentMatch() => false;
    void AfterResults() => LeaveMatch();
    void Record(Core.Match m) { }
    void Launch(string stage) => Game.StartMatch(stage);
    void NextName(Slot s) { }
    void DrawName(int i, Godot.Rect2 r) { }
}
