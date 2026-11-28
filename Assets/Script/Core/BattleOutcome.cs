namespace Game.Core
{
/// <summary>
/// Structured battle result. Progress and presentation logic must branch on
/// this value instead of parsing localized display text.
/// </summary>
public enum BattleOutcome
{
    None = 0,
    PlayerVictory = 1,
    EnemyVictory = 2,
    Draw = 3
}
}
