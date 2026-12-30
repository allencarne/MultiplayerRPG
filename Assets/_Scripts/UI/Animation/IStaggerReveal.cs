/// <summary>
/// A child of a UIStaggerChildren that animates its own entrance instead of being scaled whole.
/// </summary>
public interface IStaggerReveal
{
    /// <param name="progress">0 to 1, evenly over the child's entrance. Good for fades.</param>
    /// <param name="motion">The stagger curve's value, which overshoots 1 a little before settling. Good for pops.</param>
    void SetReveal(float progress, float motion);
}
