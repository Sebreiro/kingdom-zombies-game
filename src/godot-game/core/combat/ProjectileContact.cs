namespace KingdomZombies.Core.Combat;

internal sealed record ProjectileContact
{
    internal ProjectileContact(ProjectileArrow arrow, string targetId, ProjectileKind kind, decimal at)
    {
        Arrow = arrow;
        TargetId = targetId;
        Kind = kind;
        At = at;
    }

    internal ProjectileArrow Arrow { get; }
    internal string TargetId { get; }
    internal ProjectileKind Kind { get; }
    internal decimal At { get; }
}
