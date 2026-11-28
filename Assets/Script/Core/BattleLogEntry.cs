namespace Game.Core
{
/// <summary>
/// One structured rule-layer event. Battles append these to BattleState.log so
/// a finished game can be inspected or replayed without parsing console text.
/// AI simulations disable logging to keep search allocation-free here.
/// </summary>
public class BattleLogEntry
{
    public int round;
    public string type;
    public string message;

    public override string ToString()
    {
        return $"[R{round}] {type}: {message}";
    }
}
}
