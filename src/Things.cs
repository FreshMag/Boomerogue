using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>A coin or a token: hops out of something, then flies to the first player who gets close.</summary>
    internal sealed class Coin : MonoBehaviour
    {
        private Room room;
        private Model model;
        private Vector2 position, velocity;
        private float age, height, rise, pull;
        private bool wanted, isToken;

        public static Coin Place(Room room, Vector2 at, bool isToken = false)
        {
            var model = Model.Create(isToken ? "token" : "coin", at, room.Holder, isToken ? 1.35f : 0.95f, isToken ? 1.7f : 1.2f);
            var coin = model.gameObject.AddComponent<Coin>();
            coin.room = room;
            coin.model = model;
            coin.position = at;
            coin.isToken = isToken;
            coin.age = 1f + Random.value;
            return coin;
        }

        public static Coin Throw(Room room, Vector2 from, bool isToken = false)
        {
            var coin = Place(room, from, isToken);
            coin.age = 0f;
            coin.velocity = Random.insideUnitCircle.normalized * Random.Range(2f, 6f);
            coin.height = 0.8f;
            coin.rise = Random.Range(8f, 12f);
            return coin;
        }

        /// <summary>From now on it goes to a player from anywhere on the map.</summary>
        public void Collect() => wanted = true;

        private void Update()
        {
            if (!Game.IsPlaying) return;
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            age += dt;
            rise -= 32f * dt;
            height += rise * dt;
            if (height < 0f) { height = 0f; rise = rise < -4f ? -rise * 0.45f : 0f; velocity *= 0.6f; }
            var target = age > 0.55f ? room.NearestPlayer(position) : null;
            var way = target != null ? (Vector2)target.transform.position - position : Vector2.zero;
            if (target != null && (pull > 0f || wanted || way.magnitude < 4.2f))
            {
                pull += dt * 45f;
                velocity = way.normalized * Mathf.Min(34f, 5f + pull);
                if (way.magnitude < 1f + velocity.magnitude * dt)
                {
                    if (isToken) room.Run.EarnToken();
                    else room.Run.Earn(room.Run.HeroOf(target).CoinsFor(1));
                    room.Forget(this);
                    BoomerogueMod.Sound(isToken ? "ui/unlock_item" : "ui/add_point");
                    Game.Particles.PlayPFX(PFXType.SparkleBurst, new Vector3(position.x, position.y, -1.5f), isToken ? Colors.Token : Colors.Gold);
                    Destroy(gameObject);
                    return;
                }
            }
            else velocity = Vector2.MoveTowards(velocity, Vector2.zero, 6f * dt);
            position += velocity * dt;
            transform.position = position;
            model.Turn(age * 200f);
            model.Body.localPosition = new Vector3(0, height + 0.35f + 0.12f * Mathf.Sin(age * 4f), 0);
        }
    }

    /// <summary>A crate or a cookie jar: in the way until somebody smashes it, with coins inside.</summary>
    internal sealed class Breakable : MonoBehaviour, ITarget
    {
        private Room room;
        private bool isCrate, broken;

        public Vector2 Position { get; private set; }
        public float Radius => 1f;
        public bool IsHittable => !broken;

        public static Breakable Place(Room room, Vector2 at, bool isCrate)
        {
            var model = Model.Create(isCrate ? "crate" : "jar", at, room.Holder, 1.1f, 2.4f);
            model.Turn(180f + (isCrate ? Random.Range(-12f, 12f) : Random.Range(-25f, 25f)));
            model.gameObject.layer = Layer.Obstacle;
            model.gameObject.AddComponent<CircleCollider2D>().radius = 0.95f;
            var thing = model.gameObject.AddComponent<Breakable>();
            thing.room = room;
            thing.isCrate = isCrate;
            thing.Position = at;
            return thing;
        }

        public void Hit(Blow blow)
        {
            if (broken) return;
            broken = true;
            room.Forget(this);
            room.DropCoins(Position, isCrate ? Random.Range(1, 4) : Random.Range(2, 5));
            for (int i = 0; i < 6; i++) Piece.Throw(isCrate ? "plank" : "glass", Position, room.Holder, blow.Direction);
            Game.Particles.PlayPFX(PFXType.CloudPuffMini, new Vector3(Position.x, Position.y, -1f));
            BoomerogueMod.Sound(isCrate ? "combat/drill_impact" : "death/shatter", Position);
            Destroy(gameObject);
        }
    }

    /// <summary>A piece of something broken: flies off, bounces and shrinks away.</summary>
    internal sealed class Piece : MonoBehaviour
    {
        private Model model;
        private Vector3 velocity, spin, turn;
        private float height = 0.8f, age;

        public static void Throw(string name, Vector2 from, Transform parent, Vector2 direction)
        {
            var model = Model.Create(name, from, parent, Random.Range(0.9f, 1.5f));
            var piece = model.gameObject.AddComponent<Piece>();
            piece.model = model;
            piece.velocity = direction * 4f + Random.insideUnitCircle * 6f;
            piece.velocity.z = Random.Range(5f, 11f);
            piece.spin = Random.insideUnitSphere * 700f;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            age += dt;
            if (age > 1.3f) { Destroy(gameObject); return; }
            velocity.z -= 30f * dt;
            height += velocity.z * dt;
            if (height < 0f) { height = 0f; velocity = new Vector3(velocity.x * 0.5f, velocity.y * 0.5f, -velocity.z * 0.4f); spin *= 0.5f; }
            transform.position += new Vector3(velocity.x, velocity.y, 0f) * dt;
            turn += spin * dt;
            model.Body.localPosition = new Vector3(0, height + 0.1f, 0);
            model.Body.localRotation = Quaternion.Euler(turn);
            model.Body.localScale = Vector3.one * Mathf.Clamp01((1.3f - age) / 0.4f);
        }
    }

    /// <summary>A circle on the ground that fills up while players stand in it.</summary>
    internal sealed class Pad
    {
        private readonly float radius, seconds;
        private readonly SpriteRenderer ring, fill;
        private readonly Color color;
        private float charge, shake;
        private bool spent;

        public Vector2 Position { get; }
        /// <summary>The player who has been in it the longest, if there's somebody.</summary>
        public Player Buyer { get; private set; }

        public Pad(Transform parent, Vector2 position, float radius, float seconds, Color color)
        {
            Position = position;
            this.radius = radius;
            this.seconds = seconds;
            this.color = color;
            var art = BoomerogueMod.Instance.Art;
            ring = Art.Flat(art.Ring, parent, color, radius * 2f, 0.05f, 1);
            fill = Art.Flat(art.Dot, parent, new Color(color.r, color.g, color.b, 0.55f), 0f, 0.05f);
            ring.transform.position = new Vector3(position.x, position.y, -0.06f);
            fill.transform.position = new Vector3(position.x, position.y, -0.05f);
        }

        /// <summary>Counts those inside. With <paramref name="together"/>, the more there are, the faster it fills. True once full.</summary>
        public bool Update(float dt, bool together)
        {
            int inside = 0, alive = 0;
            bool stays = false;
            Player first = null;
            foreach (var player in Game.Players)
            {
                if (player == null || !player.IsAlive()) continue;
                alive++;
                if (((Vector2)player.transform.position - Position).magnitude > radius) continue;
                inside++;
                if (first == null) first = player;
                if (player == Buyer) stays = true;
            }
            if (!stays) { Buyer = first; if (!together) charge = 0f; }
            if (inside == 0) spent = false;
            float speed = inside == 0 ? -2.5f : together ? (float)inside / alive : 1f;
            charge = Mathf.Clamp01(charge + (spent ? 0f : speed * dt / seconds));
            shake = Mathf.Max(0f, shake - dt);
            ring.transform.position = new Vector3(Position.x + Mathf.Sin(shake * 60f) * shake * 0.8f, Position.y, -0.06f);
            ring.color = shake > 0f ? new Color32(0xFF, 0x4D, 0x5E, 0xFF) : color;
            fill.transform.localScale = Vector3.one * radius * 2f * Mathf.Sqrt(charge);
            return charge >= 1f && !spent;
        }

        /// <summary>Empties it; nobody can use it again until everyone has left.</summary>
        public void Reset(bool refused = false)
        {
            charge = 0f;
            spent = true;
            if (refused) shake = 0.5f;
        }

        public void Hide()
        {
            ring.enabled = fill.enabled = false;
        }
    }

    /// <summary>A way out: a sign on the edge of the map that shows what's in the next room.</summary>
    internal sealed class Exit
    {
        private readonly Pad pad;
        private readonly Model sign;
        private float age;

        public Vector2 Direction { get; }
        public RoomKind Leads { get; }

        public Exit(Room room, Vector2 at, Vector2 direction, RoomKind leads, bool withSign = true)
        {
            Direction = direction;
            Leads = leads;
            pad = new Pad(room.Holder, at, 2.6f, 1.4f, Colors.Of(leads));
            if (withSign)
            {
                var beside = new Vector2(direction.y, -direction.x);
                sign = Model.Create("sign", room.Grid.Nearest(at + beside * 3.2f), room.Holder, 1.25f, 1.6f);
                sign.Face(direction);
            }
            BoomerogueMod.Instance.Mode.Hud.Tag(at, 3.4f, Text.Get("exit." + (withSign ? leads.ToString().ToLowerInvariant() : "start")), withSign ? Colors.IconOf(leads) : null, Colors.Of(leads), sticky: true);
            Game.Particles.PlayPFX(PFXType.SparkleBurst, new Vector3(at.x, at.y, -1f), Colors.Of(leads));
        }

        public bool Update(float dt)
        {
            age += dt;
            if (sign != null) sign.Body.localScale = Vector3.one * Mathf.Min(1f, age * 3f);
            return pad.Update(dt, together: true);
        }
    }

    internal static class Colors
    {
        public static readonly Color32 Gold = new Color32(0xFF, 0xC8, 0x2E, 0xFF), Red = new Color32(0xFF, 0x4D, 0x5E, 0xFF),
            Token = new Color32(0xB9, 0x8C, 0xF5, 0xFF), Shield = new Color32(0x7F, 0xD4, 0xFF, 0xFF);

        public static Color Of(RoomKind kind)
        {
            switch (kind)
            {
                case RoomKind.Danger: return Red;
                case RoomKind.Boss: return new Color32(0xA2, 0x6B, 0xF2, 0xFF);
                case RoomKind.Treasure: return Gold;
                case RoomKind.Merchant: return new Color32(0x4F, 0xC3, 0xF7, 0xFF);
                default: return new Color32(0x8B, 0xE3, 0x78, 0xFF);
            }
        }

        public static Sprite IconOf(RoomKind kind) => BoomerogueMod.Instance.Art.Icon(
            kind == RoomKind.Boss ? "moldking" : kind == RoomKind.Merchant ? "merchant" : kind == RoomKind.Treasure ? "jar" : kind == RoomKind.Danger ? "beetle" : "moldling");
    }

    internal static class Text
    {
        public static string Get(string key) => BoomerogueMod.Instance.Lang[key];
        public static string Get(string key, params object[] values) => string.Format(Get(key), values);
    }
}
