/// <summary>A player online, as the server sees them when picking who gets a message.</summary>
public readonly struct ChatRecipient
{
    public ChatRecipient(ulong clientId, string name, string area)
    {
        ClientId = clientId;
        Name = name ?? string.Empty;
        Area = area ?? string.Empty;
    }

    public ulong ClientId { get; }
    public string Name { get; }

    /// <summary>The named area they stand in, as the minimap shows it. Empty where there's no map.</summary>
    public string Area { get; }
}
