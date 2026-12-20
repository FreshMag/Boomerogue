using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    internal enum MonsterKind { Moldling, Fly, Spitter, Beetle, MoldKing }

    /// <summary>What every monster has in common: health, movement, being hit, frozen, set on fire and defeated.</summary>
    internal abstract class Monster : MonoBehaviour, ITarget
    {
        private const float AppearTime = 0.9f, TokenChance = 0.04f;
        private const int BurnDamage = 8;

        protected Room Room;
        protected Model Model;
        protected float Age, Height;
        protected Vector2 Heading = Vector2.down;
        protected float Speed = 6f, Weight = 1f;
        protected int Coins = 1, Strength = 20;
        protected bool Flies;
        protected Color Color = new Color32(0x7F, 0xD8, 0x6B, 0xFF);
        private Vector2 push;
        private float frozen, thawed, stunned, flash, burning, burnTick, scale = -1f;
        private SpriteRenderer healthBack, healthFill;
        private Player burner;
        private bool dead;

        public int Health { get; private set; }
        public int MaxHealth { get; private set; }
        public float Radius { get; protected set; } = 1f;
        public Vector2 Position { get; protected set; }
        public bool IsHittable => !dead && Age > AppearTime * 0.6f;
        protected bool IsStunned => stunned > 0f;
        private bool IsDangerous => Age > AppearTime && frozen <= 0f && stunned <= 0f && Height < 1.6f;

        public static Monster Spawn(MonsterKind kind, Room room, Vector2 position)
        {
            bool king = kind == MonsterKind.MoldKing;
            var model = Model.Create(kind.ToString().ToLowerInvariant(), position, room.Holder, king ? 1.25f : 1.15f, king ? 5.5f : 2.8f);
            Monster monster;
            switch (kind)
            {
                case MonsterKind.Fly: monster = model.gameObject.AddComponent<Fly>(); break;
                case MonsterKind.Spitter: monster = model.gameObject.AddComponent<Spitter>(); break;
                case MonsterKind.Beetle: monster = model.gameObject.AddComponent<Beetle>(); break;
                case MonsterKind.MoldKing: monster = model.gameObject.AddComponent<MoldKing>(); break;
                default: monster = model.gameObject.AddComponent<Moldling>(); break;
            }
            monster.Room = room;
            monster.Model = model;
            monster.Position = position;
            monster.Setup();
            monster.Health = monster.MaxHealth;
            monster.Speed *= room.Run.MonsterSpeed;
            monster.Scale(0f);
            monster.Puff(PFXType.CloudPuff);
            BoomerogueMod.Sound("combat/spawnin_whoosh", position);
            // The camera keeps monsters in view as if they were players.
            Game.View.AddCameraTarget(monster.transform, 1f, 0.6f);
            return monster;
        }

        /// <summary>Sets the values that depend on the kind; called once.</summary>
        protected abstract void Setup();
        /// <summary>Decides what to do; not called while frozen, stunned or appearing.</summary>
        protected abstract void Think(float dt);
        /// <summary>Moves the parts of the model; not called while frozen.</summary>
        protected abstract void Animate(float dt);
        /// <summary>A chance to block a blow, e.g. with a shell.</summary>
        protected virtual bool Blocks(Blow blow) => false;
        protected virtual void OnDefeated() { }

        /// <summary>In hits from a boomerang without upgrades.</summary>
        protected void SetHealth(float hits) => MaxHealth = Mathf.Max(1, Mathf.RoundToInt(hits * Hero.BaseDamage));
        protected void Puff(PFXType effect) => Game.Particles.PlayPFX(effect, new Vector3(Position.x, Position.y, -1f), Color);

        private void Update()
        {
            if (dead || !Game.IsPlaying) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Age += dt;
            frozen -= dt; thawed -= dt; stunned -= dt; flash -= dt;
            Scale(Pop(Age / AppearTime));
            if (Age > AppearTime)
            {
                Elements(dt);
                if (dead) return;
                if (push.sqrMagnitude > 0.01f)
                {
                    Step(push * dt, careful: false);
                    push = Vector2.MoveTowards(push, Vector2.zero, 60f * dt);
                }
                if (frozen <= 0f && stunned <= 0f) Think(dt);
                if (!Flies && Height < 0.1f && Game.Levels.IsPointOnHazard(Position))
                {
                    Fall(dt);
                    if (dead) return;
                }
                TouchPlayers();
            }
            transform.position = Position;
            Model.Face(Heading);
            Model.Body.localPosition = new Vector3(0, Height, 0);
            if (frozen <= 0f) Animate(dt);
            Model.Tint(flash > 0f ? Color.white * 3f : frozen > 0f ? new Color(0.55f, 0.85f, 1.5f) : burning > 0f ? new Color(1.5f, 0.75f, 0.5f) : Color.white);
            ShowHealth();
        }

        /// <summary>Grows a little beyond its size, then settles.</summary>
        private static float Pop(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            return t * t * (2.7f * t + 1.7f) + 1f;
        }

        private void Scale(float value)
        {
            if (value == scale) return;
            scale = value;
            transform.localScale = Vector3.one * Mathf.Max(0.001f, value);
        }

        /// <summary>Fire and ice left on the ground by the players' boomerangs.</summary>
        private void Elements(float dt)
        {
            if (!Flies)
            {
                var cells = Game.Get<CellManager>();
                if (cells.IsPositionTouchingCellType(Position, CellManager.CellType.Fire, out var owner)) Burn(owner as Player);
                if (thawed <= 0f && cells.IsPositionTouchingCellType(Position, CellManager.CellType.Ice)) Freeze();
            }
            if (burning <= 0f) return;
            burning -= dt;
            burnTick -= dt;
            if (burnTick > 0f) return;
            burnTick = 0.8f;
            Puff(PFXType.FireBurst);
            Damage(BurnDamage, burner);
        }

        private void Burn(Player by)
        {
            if (burning <= 0f) burnTick = 0.5f;
            burning = 2f;
            burner = by;
        }

        private void Freeze(float seconds = 2.5f)
        {
            bool king = this is MoldKing;
            frozen = king ? seconds / 3f : seconds;
            thawed = king ? 6f : seconds + 2f;
            BoomerogueMod.Sound("powerups/ice_freeze", Position);
        }

        protected void Stun(float seconds) => stunned = Mathf.Max(stunned, seconds);

        public void Hit(Blow blow)
        {
            if (dead) return;
            if (Blocks(blow))
            {
                BoomerogueMod.Sound(blow.Kind == BlowKind.Disc ? "combat/block_disc" : "combat/block_melee", Position);
                Puff(PFXType.HitByObstacle);
                if (blow.Disc != null) blow.Disc.Bounce(blow.Disc.velocity, -blow.Direction, false);
                else if (blow.By != null) blow.By.StartPushback(-blow.Direction * 0.8f, 0.12f);
                return;
            }
            push = blow.Direction * ((blow.Kind == BlowKind.Punch ? 26f : blow.Kind == BlowKind.Explosion || blow.Kind == BlowKind.Spell ? 22f : 14f) / Weight);
            if (blow.Kind == BlowKind.Punch)
            {
                Stun(1f / Weight);
                BoomerogueMod.Sound("combat/disarm_hit", Position);
                return;
            }
            if (blow.Fire) Burn(blow.By);
            if (blow.Ice && blow.Kind == BlowKind.Spell) Freeze(4f);
            else if (blow.Ice && thawed <= 0f) Freeze();
            Damage(blow.Damage, blow.By);
            if (blow.By != null && Room.Run.HeroOf(blow.By).Has(TalentKind.Ricochet)) Ricochet.Spread(Room, this, blow.Damage, blow.By);
        }

        public void Damage(int amount, Player by)
        {
            Health -= amount;
            flash = 0.09f;
            Puff(PFXType.Splatter);
            if (Health > 0) { BoomerogueMod.Sound("death/squished_small", Position); return; }
            BoomerogueMod.Sound("death/squished", Position);
            Defeat(by);
        }

        protected virtual void Fall(float dt)
        {
            BoomerogueMod.Sound("death/outofbounds", Position);
            Defeat(null);
        }

        public void Defeat(Player by)
        {
            if (dead) return;
            dead = true;
            Game.View.RemoveCameraTarget(transform, 1f);
            Puff(PFXType.CloudPuff);
            Room.Run.CountKill(by);
            OnDefeated();
            Room.DropCoins(Position, Room.Kind == RoomKind.Danger ? Coins * 2 : Coins);
            if (this is MoldKing) Room.DropTokens(Position, 3);
            else if (by != null && Random.value < TokenChance) Room.DropTokens(Position, 1);
            Room.Monsters.Remove(this);
            Destroy(gameObject);
        }

        private void TouchPlayers()
        {
            if (!IsDangerous) return;
            foreach (var player in Game.Players)
            {
                if (player == null || !player.IsAlive()) continue;
                var way = (Vector2)player.transform.position - Position;
                if (way.magnitude < Radius + 0.7f) Combat.Hurt(player, Strength, way.normalized);
            }
        }

        /// <summary>Walks: slides along walls and, if careful, stops at the edge of holes.</summary>
        protected void Step(Vector2 move, bool careful = true)
        {
            if (Flies) { Position = Room.KeepInside(Position + move); return; }
            if (careful && Room.Grid.IsOpen(Position) && !Room.Grid.IsOpen(Position + move))
            {
                if (Room.Grid.IsOpen(Position + new Vector2(move.x, 0))) move.y = 0;
                else if (Room.Grid.IsOpen(Position + new Vector2(0, move.y))) move.x = 0;
                else return;
            }
            float radius = Mathf.Min(Radius, Grid.BodyRadius) * 0.9f;
            for (int i = 0; i < 2 && move.sqrMagnitude > 1e-6f; i++)
            {
                var wall = Physics2D.CircleCast(Position, radius, move.normalized, move.magnitude + 0.02f, 1 << Layer.Obstacle);
                if (!wall) { Position += move; return; }
                // Already inside (a wall moved over it): gets out instead of staying stuck.
                if (wall.distance <= 0f) { Position += (Position - (Vector2)wall.collider.bounds.center).normalized * 0.05f; return; }
                Position += move.normalized * Mathf.Max(0f, wall.distance - 0.02f);
                move -= wall.normal * Vector2.Dot(move, wall.normal);
            }
        }

        /// <summary>The way to the nearest player, keeping a little distance from the other monsters.</summary>
        protected Vector2 WayToPlayers()
        {
            var target = Room.NearestPlayer(Position);
            if (target == null) return Vector2.zero;
            Vector2 at = target.transform.position;
            var way = Room.Grid.IsStraight(Position, at, Grid.BodyRadius * 0.8f) ? (at - Position).normalized : Room.Grid.Toward(Position);
            foreach (var other in Room.Monsters)
            {
                if (other == this) continue;
                var apart = Position - other.Position;
                float space = Radius + other.Radius + 0.5f;
                if (apart.magnitude < space) way += apart.normalized * (1f - apart.magnitude / space) * 1.2f;
            }
            return Vector2.ClampMagnitude(way, 1f);
        }

        protected void LookToward(Vector2 direction, float dt, float quickness = 9f)
        {
            if (direction.sqrMagnitude > 0.001f) Heading = ((Vector2)Vector3.Slerp(Heading, direction.normalized, quickness * dt)).normalized;
        }

        private void ShowHealth()
        {
            if (Health >= MaxHealth || this is MoldKing) return;
            if (healthBack == null)
            {
                var square = BoomerogueMod.Instance.Art.Square;
                healthBack = Art.Flat(square, transform, new Color(0.15f, 0.1f, 0.2f, 0.9f), 1f, 3.6f, 5);
                healthFill = Art.Flat(square, transform, new Color32(0xFF, 0x5A, 0x6E, 0xFF), 1f, 3.65f, 6);
                healthBack.transform.localScale = new Vector3(2.2f, 0.4f, 1f);
            }
            float part = (float)Health / MaxHealth;
            healthFill.transform.localScale = new Vector3(2f * part, 0.22f, 1f);
            healthFill.transform.localPosition = new Vector3(-1f + part, 0, -3.65f);
        }
    }

    /// <summary>A ball of mold that hops toward the nearest player.</summary>
    internal sealed class Moldling : Monster
    {
        private float hop;

        protected override void Setup()
        {
            SetHealth(0.5f + 0.17f * Room.Run.Threat);
            Speed = 7.5f;
            hop = Random.value;
        }

        protected override void Think(float dt)
        {
            hop += dt * 1.9f;
            float phase = hop % 1f;
            var way = WayToPlayers();
            LookToward(way, dt);
            // It only moves while in the air.
            Height = phase > 0.3f ? Mathf.Sin((phase - 0.3f) / 0.7f * Mathf.PI) * 1.1f : 0f;
            if (phase > 0.3f) Step(way * Speed * 1.35f * dt);
        }

        protected override void Animate(float dt)
        {
            float squash = Height > 0.01f ? 1f + Height * 0.12f : 1f - 0.18f * Mathf.Sin(Mathf.Clamp01(hop % 1f / 0.3f) * Mathf.PI);
            Model.Body.localScale = new Vector3(2f - squash, squash, 2f - squash);
            Model.Pose("footL", new Vector3(0, -Height * 0.15f, 0), new Vector3(Height * 25f, 0, 0));
            Model.Pose("footR", new Vector3(0, -Height * 0.15f, 0), new Vector3(Height * 25f, 0, 0));
        }
    }

    /// <summary>A fruit fly: circles around the players, over walls and holes, then dives at one of them.</summary>
    internal sealed class Fly : Monster
    {
        private enum State { Circle, Aim, Dive }
        private State state;
        private float timer, side, flap;

        protected override void Setup()
        {
            SetHealth(0.55f + 0.08f * Room.Run.Threat);
            Flies = true;
            Radius = 0.9f;
            Speed = 10f;
            Height = 1.4f;
            Color = new Color32(0xF2, 0x5F, 0x5C, 0xFF);
            side = Random.value < 0.5f ? -1f : 1f;
            timer = Random.Range(1.5f, 3f);
        }

        protected override void Think(float dt)
        {
            var target = Room.NearestPlayer(Position);
            if (target == null) { state = State.Circle; return; }
            var way = (Vector2)target.transform.position - Position;
            timer -= dt;
            switch (state)
            {
                case State.Circle:
                    Height = Mathf.MoveTowards(Height, 1.4f, 3f * dt);
                    // Gets to about nine units away, then goes around.
                    var around = new Vector2(-way.y, way.x).normalized * side;
                    var move = around * 0.7f + way.normalized * Mathf.Clamp((way.magnitude - 9f) / 3f, -1f, 1f);
                    Step(Vector2.ClampMagnitude(move, 1f) * Speed * dt);
                    LookToward(way, dt);
                    if (timer <= 0f && way.magnitude < 13f) { state = State.Aim; timer = 0.65f; }
                    break;
                case State.Aim:
                    LookToward(way, dt, 14f);
                    Step(-Heading * 1.5f * dt);
                    Height = Mathf.MoveTowards(Height, 1.9f, 2f * dt);
                    if (timer > 0f) break;
                    state = State.Dive;
                    timer = 0.75f;
                    BoomerogueMod.Sound("combat/dash", Position);
                    break;
                case State.Dive:
                    Height = Mathf.MoveTowards(Height, 0.2f, 8f * dt);
                    Step(Heading * Speed * 2.3f * dt);
                    if (timer <= 0f) { state = State.Circle; timer = Random.Range(1.8f, 3.2f); side = -side; }
                    break;
            }
        }

        protected override void Animate(float dt)
        {
            flap += dt * 46f;
            float angle = Mathf.Sin(flap) * 38f;
            Model.Pose("wingL", Vector3.zero, new Vector3(0, 0, angle));
            Model.Pose("wingR", Vector3.zero, new Vector3(0, 0, -angle));
            Model.Body.localRotation = Quaternion.Euler(state == State.Dive ? 28f : state == State.Aim ? -18f : 4f * Mathf.Sin(Age * 3f), 0, 0);
        }
    }

    /// <summary>A mushroom that stays where it grew and spits spores.</summary>
    internal sealed class Spitter : Monster
    {
        private float timer, recoil;

        protected override void Setup()
        {
            SetHealth(1.5f + 0.17f * Room.Run.Threat);
            Coins = 2;
            Weight = 3f;
            Radius = 1.1f;
            Color = new Color32(0xE8, 0x4B, 0x4F, 0xFF);
            timer = Random.Range(1f, 2.2f);
        }

        protected override void Think(float dt)
        {
            recoil = Mathf.MoveTowards(recoil, 0f, 3f * dt);
            var target = Room.NearestPlayer(Position);
            if (target == null) return;
            var way = (Vector2)target.transform.position - Position;
            LookToward(way, dt, 5f);
            timer -= dt;
            if (timer > 0f || way.magnitude > 26f) return;
            timer = Random.Range(2f, 2.7f) / Room.Run.MonsterSpeed;
            recoil = 1f;
            int count = Room.Run.Threat >= 10 ? 5 : Room.Run.Threat >= 6 ? 3 : 1;
            for (int i = 0; i < count; i++) Spore.Shoot(Room, Position + Heading * 1.3f, Turned(Heading, (i - (count - 1) / 2f) * 22f));
            BoomerogueMod.Sound("combat/hop", Position);
        }

        internal static Vector2 Turned(Vector2 v, float degrees) => Quaternion.Euler(0, 0, degrees) * v;

        protected override void Animate(float dt)
        {
            // Swells up before spitting, so that players can see it coming.
            float swell = Mathf.Clamp01(1f - timer / 0.55f) * 0.16f, width = 1f + swell + recoil * 0.12f;
            Model.Body.localScale = new Vector3(width, 1f + 0.03f * Mathf.Sin(Age * 4f) - recoil * 0.22f + swell * 0.5f, width);
            Model.Pose("cap", new Vector3(0, swell * 1.5f, 0), new Vector3(-recoil * 20f, 0, 0));
            Model.Pose("eyes", new Vector3(0, swell * 1.5f, 0), new Vector3(-recoil * 20f, 0, 0));
        }
    }

    /// <summary>An armored beetle: boomerangs bounce off its horned front, and it charges in a straight line.</summary>
    internal sealed class Beetle : Monster
    {
        private enum State { Walk, Aim, Charge }
        private State state;
        private float timer, steps;

        protected override void Setup()
        {
            SetHealth(1.2f + 0.15f * Room.Run.Threat);
            Coins = 3;
            Strength = 30;
            Weight = 2f;
            Radius = 1.3f;
            Speed = 5f;
            Color = new Color32(0xF2, 0x8C, 0x28, 0xFF);
            timer = 1.5f;
        }

        protected override bool Blocks(Blow blow) =>
            (blow.Kind == BlowKind.Disc || blow.Kind == BlowKind.Melee) && !IsStunned && Vector2.Dot(blow.Direction, Heading) < -0.4f;

        protected override void Think(float dt)
        {
            timer -= dt;
            var target = Room.NearestPlayer(Position);
            switch (state)
            {
                case State.Walk:
                    var way = WayToPlayers();
                    LookToward(way, dt, 3.5f);
                    Step(way * Speed * dt);
                    if (target == null || timer > 0f) break;
                    Vector2 at = target.transform.position;
                    if ((at - Position).magnitude < 15f && Room.Grid.IsStraight(Position, at, 0.8f)) { state = State.Aim; timer = 0.8f; }
                    break;
                case State.Aim:
                    if (target != null && timer > 0.25f) LookToward((Vector2)target.transform.position - Position, dt, 7f);
                    if (timer > 0f) break;
                    state = State.Charge;
                    timer = 1.5f;
                    BoomerogueMod.Sound("environment/bull_snort", Position);
                    break;
                case State.Charge:
                    var move = Heading * 21f * dt;
                    bool wall = Physics2D.CircleCast(Position, Grid.BodyRadius, Heading, move.magnitude + 0.3f, 1 << Layer.Obstacle);
                    if (!wall && timer > 0f && Room.Grid.IsOpen(Position + Heading)) { Step(move); break; }
                    state = State.Walk;
                    timer = 2.4f;
                    if (!wall) break;
                    // Dizzy after hitting a wall: now it can be hit from any side.
                    Stun(1.5f);
                    Game.View.Shake(0.25f, 0.25f);
                    Puff(PFXType.HitByObstacle);
                    BoomerogueMod.Sound("combat/faceplant", Position);
                    break;
            }
        }

        protected override void Animate(float dt)
        {
            steps += dt * (IsStunned ? 0f : state == State.Charge ? 40f : state == State.Aim ? 26f : 13f);
            float swing = Mathf.Sin(steps) * 14f;
            Model.Pose("legsA", Vector3.zero, new Vector3(0, swing, 0));
            Model.Pose("legsB", Vector3.zero, new Vector3(0, -swing, 0));
            Model.Pose("shell", new Vector3(0, state == State.Aim ? 0.08f + 0.05f * Mathf.Sin(Age * 50f) : 0f, 0));
            Model.Body.localRotation = IsStunned ? Quaternion.Euler(0, 0, 8f * Mathf.Sin(Age * 12f))
                : Quaternion.Euler(state == State.Aim ? -8f : state == State.Charge ? 6f : 0f, 0, 0);
        }
    }

    /// <summary>The Mold King: walks, jumps on players, shoots spores all around and calls moldlings.</summary>
    internal sealed class MoldKing : Monster
    {
        private enum State { Walk, Crouch, Jump, Land, Spit, Call }
        private const float SlamRadius = 4.2f, JumpTime = 1f;
        private const int SlamDamage = 40;
        private State state;
        private float timer = 2f, walk;
        private int attack;
        private Vector2 from, to;
        private SpriteRenderer mark;

        protected override void Setup()
        {
            int players = Room.Run.PlayerCount;
            SetHealth((8 + 6 * players) * (1f + Room.Run.Threat * 0.06f));
            Strength = 30;
            Coins = 15 + 5 * players;
            Weight = 8f;
            Radius = 2.2f;
            Speed = 4.2f;
            Color = new Color32(0x8E, 0x5B, 0xD6, 0xFF);
        }

        /// <summary>Too big for holes and pools: it climbs back, or the fight would be over at once.</summary>
        protected override void Fall(float dt) => Position = Vector2.MoveTowards(Position, Room.Grid.Nearest(Position), 12f * dt);

        private void Go(State next, float seconds) { state = next; timer = seconds; }
        private void Walk() => Go(State.Walk, Random.Range(1.4f, 2.2f));

        protected override void Think(float dt)
        {
            timer -= dt;
            var target = Room.NearestPlayer(Position);
            switch (state)
            {
                case State.Walk:
                    walk += dt * 7f;
                    var way = WayToPlayers();
                    LookToward(way, dt, 4f);
                    Step(way * Speed * dt);
                    if (timer > 0f || target == null) break;
                    attack = (attack + Random.Range(1, 3)) % 3;
                    if (attack == 0) Go(State.Crouch, 0.5f);
                    else Go(attack == 1 ? State.Spit : State.Call, 0.8f);
                    break;
                case State.Crouch:
                    if (target != null) LookToward((Vector2)target.transform.position - Position, dt);
                    if (timer > 0f) break;
                    from = Position;
                    to = target != null ? Room.Grid.Nearest(target.transform.position, 2) : Position;
                    // Shows where it's going to land.
                    mark = Art.Flat(BoomerogueMod.Instance.Art.Ring, Room.Holder, new Color32(0xFF, 0x4D, 0x5E, 0xFF), SlamRadius * 2f, 0.06f, 1);
                    mark.transform.position = new Vector3(to.x, to.y, -0.06f);
                    BoomerogueMod.Sound("combat/hop", Position);
                    Go(State.Jump, JumpTime);
                    break;
                case State.Jump:
                    float t = 1f - Mathf.Clamp01(timer / JumpTime);
                    Position = Vector2.Lerp(from, to, t);
                    Height = Mathf.Sin(t * Mathf.PI) * 6f;
                    if (timer > 0f) break;
                    Height = 0f;
                    Slam();
                    Go(State.Land, 0.6f);
                    break;
                case State.Land:
                    if (timer <= 0f) Walk();
                    break;
                case State.Spit:
                    if (timer > 0f) break;
                    int count = 10 + Mathf.Min(6, Room.Run.Threat / 4);
                    float start = Random.value * 360f;
                    for (int i = 0; i < count; i++)
                    {
                        var direction = Spitter.Turned(Vector2.up, start + 360f * i / count);
                        Spore.Shoot(Room, Position + direction * 2.3f, direction, 0.8f);
                    }
                    BoomerogueMod.Sound("powerups/multidisc_burst", Position);
                    Walk();
                    break;
                case State.Call:
                    if (timer > 0f) break;
                    int calls = Mathf.Min(3, 4 + Room.Run.PlayerCount - Room.Monsters.Count);
                    for (int i = 0; i < calls; i++) Room.SpawnNear(MonsterKind.Moldling, Position);
                    Walk();
                    break;
            }
        }

        private void Slam()
        {
            if (mark != null) Destroy(mark.gameObject);
            Game.View.Shake(0.6f, 0.4f);
            Puff(PFXType.GroundSlam);
            BoomerogueMod.Sound("combat/dash_slam", Position);
            foreach (var player in Game.Players)
            {
                if (player == null) continue;
                var way = (Vector2)player.transform.position - Position;
                if (way.magnitude < SlamRadius) Combat.Hurt(player, SlamDamage, way.normalized, squash: way.magnitude < 2f);
            }
        }

        protected override void OnDefeated()
        {
            if (mark != null) Destroy(mark.gameObject);
            Game.View.Shake(0.8f, 0.6f);
            // Once the players have every talent, more tokens.
            if (!Finds.Talent(Room, Position)) Room.DropTokens(Position, 3);
            // Its court goes with it.
            Room.DefeatAll();
        }

        protected override void Animate(float dt)
        {
            float swing = state == State.Walk ? Mathf.Sin(walk) : 0f, squash = 1f, arms = 0f;
            switch (state)
            {
                case State.Crouch: squash = 1f - 0.25f * (1f - timer / 0.5f); break;
                case State.Jump: squash = 1.1f; arms = 60f; break;
                case State.Land: squash = 1f - 0.3f * Mathf.Clamp01(timer / 0.6f); break;
                case State.Spit: squash = 1f + 0.06f * Mathf.Sin(Age * 45f); arms = Mathf.Clamp01(1f - timer / 0.6f) * 70f; break;
                case State.Call: arms = Mathf.Clamp01(1f - timer / 0.6f) * 70f; break;
            }
            Model.Body.localScale = new Vector3(2f - squash, squash, 2f - squash);
            Model.Body.localRotation = Quaternion.Euler(0, 0, swing * 5f);
            Model.Pose("armL", Vector3.zero, new Vector3(0, 0, arms + swing * 14f));
            Model.Pose("armR", Vector3.zero, new Vector3(0, 0, -arms + swing * 14f));
            Model.Pose("footL", new Vector3(0, Mathf.Max(0f, swing) * 0.3f, 0));
            Model.Pose("footR", new Vector3(0, Mathf.Max(0f, -swing) * 0.3f, 0));
            Model.Pose("crown", new Vector3(0, Height * 0.06f, 0), new Vector3(0, 0, swing * 4f));
        }
    }

    /// <summary>A spore in flight. It bursts against walls, and can be hit to get rid of it.</summary>
    internal sealed class Spore : MonoBehaviour, ITarget
    {
        private const int Damage = 15;
        private Room room;
        private Model model;
        private Vector2 velocity;
        private float life = 5f, turn;
        private bool burst;

        public Vector2 Position { get; private set; }
        public float Radius => 0.5f;
        public bool IsHittable => !burst;

        public static void Shoot(Room room, Vector2 from, Vector2 direction, float speed = 1f)
        {
            var model = Model.Create("spore", from, room.Holder, 1.1f, 1.3f);
            var spore = model.gameObject.AddComponent<Spore>();
            spore.room = room;
            spore.model = model;
            spore.Position = from;
            spore.velocity = direction * 10.5f * speed * Mathf.Min(1.25f, room.Run.MonsterSpeed);
            model.Body.localPosition = new Vector3(0, 1.1f, 0);
            room.Spores.Add(spore);
        }

        private void Update()
        {
            if (burst || !Game.IsPlaying) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            life -= dt;
            var move = velocity * dt;
            if (life <= 0f || Physics2D.CircleCast(Position, 0.35f, move.normalized, move.magnitude, 1 << Layer.Obstacle)) { Burst(); return; }
            Position += move;
            transform.position = Position;
            turn += dt * 240f;
            model.Body.localRotation = Quaternion.Euler(turn, turn * 0.6f, 0);
            foreach (var player in Game.Players)
                if (player != null && ((Vector2)player.transform.position - Position).magnitude < 1.25f && Combat.Hurt(player, Damage, velocity.normalized)) { Burst(); return; }
        }

        public void Hit(Blow blow) => Burst();

        public void Burst()
        {
            if (burst) return;
            burst = true;
            Game.Particles.PlayPFX(PFXType.CloudPuffMini, new Vector3(Position.x, Position.y, -1f), new Color32(0xF2, 0x9A, 0xD8, 0xFF));
            room.Spores.Remove(this);
            Destroy(gameObject);
        }
    }
}
