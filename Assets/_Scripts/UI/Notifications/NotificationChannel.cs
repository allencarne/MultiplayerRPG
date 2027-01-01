using UnityEngine;

/// <summary>
/// One kind of notification, such as unspent attribute points, gear upgrades, mail or friend
/// requests: how its badge and callout read, and how it clears.
/// </summary>
/// <remarks>
/// To add one: make an asset, put a NotificationBadge on the menu button it belongs to, and have the
/// system that knows the count call NotificationCenter.SetCount.
/// </remarks>
[CreateAssetMenu(fileName = "SO_Notification_", menuName = "Scriptable Objects/UI/Notification Channel")]
public class NotificationChannel : ScriptableObject
{
    [Tooltip("The callout's sentence for one. Put {0} where the count goes.")]
    [SerializeField] private string singularMessage = "{0} new thing";
    [Tooltip("The sentence for more than one. Empty uses the one above.")]
    [SerializeField] private string pluralMessage = "{0} new things";

    [Tooltip("Show the count on the badge. Off shows \"!\" instead.")]
    [SerializeField] private bool showsCount = true;
    [Tooltip("On: opening the panel acknowledges it, like mail. Off: the badge stays until nothing is left, like unspent points.")]
    [SerializeField] private bool clearsWhenViewed;
    [Tooltip("Slide out a callout when something new arrives. Off: only the badge shows.")]
    [SerializeField] private bool announces = true;
    [Tooltip("While the badge shows, pulse it again this often, in seconds, as a reminder. 0 never reminds.")]
    [SerializeField, Min(0f)] private float reminderSeconds;

    [Tooltip("Optional. Played when something new is announced.")]
    [SerializeField] private AudioClip sound;

    public bool ShowsCount => showsCount;
    public bool ClearsWhenViewed => clearsWhenViewed;
    public bool Announces => announces;
    public float ReminderSeconds => reminderSeconds;
    public AudioClip Sound => sound;
    public string SingularMessage => singularMessage;
    public string PluralMessage => pluralMessage;
}
