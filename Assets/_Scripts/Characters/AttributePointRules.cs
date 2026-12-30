/// <summary>
/// The server's checks for spending attribute points. Plain C# so the rules can be unit tested
/// without a network.
/// </summary>
public class AttributePointRules
{
    /// <param name="reason">Why the spend was refused, for the log. Null when allowed.</param>
    public bool CanSpend(StatDefinition definition, int points, int availablePoints, out string reason)
    {
        reason = null;
        if (definition == null) reason = "the stat catalog has no definition for it";
        else if (!definition.CanSpendPoints) reason = "it can't take attribute points";
        else if (points <= 0) reason = $"{points} isn't a positive number of points";
        else if (points > availablePoints) reason = $"asked for {points} points but only has {availablePoints}";
        return reason == null;
    }

    public float GetIncrease(StatDefinition definition, int points) => definition.AmountPerPoint * points;
}
