/// <summary>Adds up how much of an area the player has finished: statues, chests, quests and so on.</summary>
public class MapCompletion
{
    public int Done { get; private set; }
    public int Total { get; private set; }

    /// <summary>0 to 1. An area with nothing to do counts as finished.</summary>
    public float Fraction => Total > 0 ? (float)Done / Total : 1f;

    /// <summary>Rounded down, so 100% only shows when everything is done.</summary>
    public int Percent => Total > 0 ? Done * 100 / Total : 100;

    public void Clear()
    {
        Done = 0;
        Total = 0;
    }

    public void Add(int done, int total)
    {
        if (total <= 0) return;
        Done += done < 0 ? 0 : done > total ? total : done;
        Total += total;
    }
}
