// Lets the status effect rules read a character's stat totals without knowing CharacterStats,
// so EditMode tests can pass in a fake.
public interface IStatTotals
{
    float GetTotalValue(StatType stat);
}
