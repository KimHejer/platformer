using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Platformer.Game.Combat.Projectiles;

/// <summary>Simulates the hunter's shell and deterministic pellet spread.</summary>
public sealed class HunterShot
{
    private const float Speed = 1950f;
    private const float SplitTime = 0.085f;
    private const float Lifetime = 1.5f;
    private const float DefaultHalfAngle = MathHelper.Pi / 12f;
    private const int LowerPelletIntervals = 12;
    private const int PelletRadius = 7;
    private readonly Vector2 _muzzle;
    private readonly Vector2 _direction;
    private readonly Vector2[] _pelletVelocities;
    private readonly bool[] _spentPellets;
    private float _age;

    /// <summary>Initializes a new <see cref="HunterShot"/> instance.</summary>
    public HunterShot(Vector2 muzzle, Vector2 direction, Vector2? topPelletTarget = null)
    {
        _muzzle = muzzle;
        _direction = direction;
        float upperAngle = DefaultHalfAngle;
        if (topPelletTarget is { } target)
        {
            Vector2 offset = target - AlongPath(SplitTime);
            float forward = Vector2.Dot(direction, offset);
            float across = direction.X * offset.Y - direction.Y * offset.X;
            if (forward > 0f && across > 0f)
                upperAngle = MathF.Atan2(across, forward);
        }

        _pelletVelocities = CreatePelletVelocities(direction, upperAngle);
        _spentPellets = new bool[_pelletVelocities.Length];
    }

    /// <summary>Gets whether the object is currently active.</summary>
    public bool IsActive { get; private set; } = true;

    /// <summary>Advances the shell or pellets and reports any lethal contacts.</summary>
    public (bool Player, bool Bear) Update(float seconds, Rectangle player, Rectangle? bear)
    {
        float previous = _age;
        _age = Math.Min(_age + seconds, Lifetime);
        bool hitPlayer = false;
        bool hitBear = false;

        if (previous < SplitTime)
        {
            (hitPlayer, hitBear) = Trace(
                AlongPath(previous), AlongPath(Math.Min(_age, SplitTime)), 6, player, bear);

            if (hitPlayer || hitBear || _age < SplitTime)
            {
                IsActive = !hitPlayer && !hitBear;
                return (hitPlayer, hitBear);
            }
        }

        float start = Math.Max(previous, SplitTime);
        for (int pellet = 0; pellet < _pelletVelocities.Length; pellet++)
        {
            if (_spentPellets[pellet])
                continue;

            var hit = Trace(PelletPosition(pellet, start), PelletPosition(pellet, _age), PelletRadius,
                player, hitBear ? null : bear);
            hitPlayer |= hit.Player;
            hitBear |= hit.Bear;
            _spentPellets[pellet] = hit.Player || hit.Bear;
        }

        IsActive = _age < Lifetime && Array.Exists(_spentPellets, spent => !spent);
        return (hitPlayer, hitBear);
    }

    /// <summary>Draws the object using the supplied sprite batch.</summary>
    public void Draw(SpriteBatch batch, Texture2D pixel, Texture2D circle)
    {
        if (_age < SplitTime)
        {
            Vector2 center = AlongPath(_age);
            float angle = MathF.Atan2(_direction.Y, _direction.X);
            batch.Draw(pixel, center, null, Color.OrangeRed, angle, new Vector2(0.5f),
                new Vector2(24f, 10f), SpriteEffects.None, 0f);
            batch.Draw(pixel, center - _direction * 9f, null, Color.Goldenrod, angle, new Vector2(0.5f),
                new Vector2(6f, 10f), SpriteEffects.None, 0f);
            return;
        }

        for (int pellet = 0; pellet < _pelletVelocities.Length; pellet++)
        {
            if (_spentPellets[pellet])
                continue;

            Vector2 center = PelletPosition(pellet, _age);
            var bounds = new Rectangle((int)(center.X - PelletRadius), (int)(center.Y - PelletRadius),
                PelletRadius * 2, PelletRadius * 2);
            batch.Draw(circle, bounds, Color.OrangeRed);
            bounds.Inflate(-3, -3);
            batch.Draw(circle, bounds, Color.PaleGoldenrod);
        }
    }

    private Vector2 AlongPath(float time) => _muzzle + _direction * (Speed * time);

    private Vector2 PelletPosition(int pellet, float time) =>
        AlongPath(SplitTime) + _pelletVelocities[pellet] * (time - SplitTime);

    private static Vector2[] CreatePelletVelocities(Vector2 direction, float upperAngle)
    {
        float aimAngle = MathF.Atan2(direction.Y, direction.X);
        int upperIntervals = (int)MathF.Ceiling(upperAngle / (DefaultHalfAngle / LowerPelletIntervals));
        var velocities = new Vector2[LowerPelletIntervals + upperIntervals + 1];
        for (int i = 0; i < velocities.Length; i++)
        {
            int interval = i - LowerPelletIntervals;
            float offset = interval <= 0
                ? DefaultHalfAngle * interval / LowerPelletIntervals
                : upperAngle * interval / upperIntervals;
            float angle = aimAngle + offset;
            velocities[i] = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * Speed;
        }

        return velocities;
    }

    private static (bool Player, bool Bear) Trace(Vector2 from, Vector2 to, int radius, Rectangle player, Rectangle? bear)
    {
        Vector2 displacement = to - from;
        float length = displacement.Length();
        Ray ray = new(new Vector3(from, 0f), new Vector3(length > 0f ? displacement / length : Vector2.UnitX, 0f));
        float? playerDistance = HitDistance(ray, length, radius, player);
        float? bearDistance = bear is { } bounds ? HitDistance(ray, length, radius, bounds) : null;

        if (playerDistance is float hitPlayer && (bearDistance is null || hitPlayer <= bearDistance.Value))
            return (true, false);

        return (false, bearDistance.HasValue);
    }

    private static float? HitDistance(Ray ray, float length, int radius, Rectangle target)
    {
        target.Inflate(radius, radius);
        BoundingBox box = new(new Vector3(target.Left, target.Top, -1f),
            new Vector3(target.Right, target.Bottom, 1f));
        float? distance = ray.Intersects(box);
        return distance <= length ? distance : null;
    }
}
