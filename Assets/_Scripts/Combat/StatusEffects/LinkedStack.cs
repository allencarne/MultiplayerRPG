// Stacks held by one source (a passive grant, a champion roll) for as long as it wants.
// No timer: the source sets them back to 0.
public readonly struct LinkedStack
{
    public readonly int LinkKey;
    public readonly int Stacks;

    public LinkedStack(int linkKey, int stacks)
    {
        LinkKey = linkKey;
        Stacks = stacks;
    }
}
