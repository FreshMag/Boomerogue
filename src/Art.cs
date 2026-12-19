using System.Collections.Generic;
using System.IO;
using System.Linq;
using Smile.API;
using UnityEngine;

namespace Boomerogue
{
    /// <summary>Models, icons and simple shapes, loaded once.</summary>
    internal sealed class Art
    {
        private readonly BoomerogueMod mod;
        private readonly Dictionary<string, Dictionary<string, float[]>> rig;
        private readonly Dictionary<string, Mesh> meshes = new Dictionary<string, Mesh>();
        private readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        private Material material;

        public readonly Sprite Dot, Ring, Shadow, Square;

        public Art(BoomerogueMod mod)
        {
            this.mod = mod;
            rig = mod.Assets.LoadJson<Dictionary<string, Dictionary<string, float[]>>>("rig.json");
            Dot = Shape(d => Mathf.Clamp01((1f - d) * 40f));
            Ring = Shape(d => Mathf.Clamp01((1f - d) * 40f) * Mathf.Clamp01((d - 0.86f) * 40f));
            Shadow = Shape(d => Mathf.Clamp01((1f - d) * 3f));
            Square = mod.Assets.Own(Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f));
        }

        /// <summary>The same toon material the game uses for hats, shared by everything in the mod.</summary>
        public Material Material
        {
            get
            {
                if (material == null)
                {
                    var sample = mod.Models.Create(Mesh("coin", "body"), mod.Assets.LoadTexture("palette.png"));
                    material = sample.GetComponent<MeshRenderer>().sharedMaterial;
                    Object.Destroy(sample);
                }
                return material;
            }
        }

        public IEnumerable<KeyValuePair<string, Vector3>> Parts(string model) =>
            rig[model].Select(p => new KeyValuePair<string, Vector3>(p.Key, new Vector3(p.Value[0], p.Value[1], p.Value[2])));

        public Mesh Mesh(string model, string part)
        {
            string name = model + "_" + part;
            if (!meshes.TryGetValue(name, out var mesh)) meshes[name] = mesh = mod.Assets.LoadMesh(Path.Combine("models", name + ".obj"));
            return mesh;
        }

        public Sprite Icon(string name)
        {
            if (!icons.TryGetValue(name, out var icon)) icons[name] = icon = mod.Assets.LoadSprite(Path.Combine("icons", name + ".png"));
            return icon;
        }

        /// <summary>White circle of diameter 1; <paramref name="alpha"/> gets the distance from the middle (1 = edge).</summary>
        private Sprite Shape(System.Func<float, float> alpha)
        {
            const int size = 128;
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = new Vector2(x + 0.5f - size / 2f, y + 0.5f - size / 2f).magnitude / (size / 2f - 1f);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(255f * alpha(d)));
                }
            var texture = mod.Assets.Own(new Texture2D(size, size, TextureFormat.RGBA32, true));
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return mod.Assets.Own(Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size));
        }

        /// <summary>Flat picture on the ground.</summary>
        public static SpriteRenderer Flat(Sprite sprite, Transform parent, Color color, float diameter, float height = 0.05f, int order = 0)
        {
            var go = new GameObject(sprite.name + " flat");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0, 0, -height);
            go.transform.localScale = Vector3.one * diameter;
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = sprite;
            r.color = color;
            r.sortingOrder = order;
            return r;
        }
    }

    /// <summary>
    /// A model made of parts that can move on their own. The object's position is a point on the field (X/Y plane);
    /// the parts hang from a child turned so that the model's "up" faces the camera side (negative Z).
    /// </summary>
    internal sealed class Model : MonoBehaviour
    {
        private static readonly int colorId = Shader.PropertyToID("_Color");

        private readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>();
        private readonly Dictionary<string, Vector3> rest = new Dictionary<string, Vector3>();
        private readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        private MaterialPropertyBlock block;
        private Transform turn;
        private Color tint = Color.white;

        /// <summary>Child to raise, squash or tilt; Y is up.</summary>
        public Transform Body { get; private set; }
        public SpriteRenderer Shadow { get; private set; }

        public static Model Create(string name, Vector2 position, Transform parent, float scale = 1f, float shadow = 0f)
        {
            var art = BoomerogueMod.Instance.Art;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var model = go.AddComponent<Model>();
            model.turn = new GameObject("Turn").transform;
            model.turn.SetParent(go.transform, false);
            var upright = new GameObject("Upright").transform;
            upright.SetParent(model.turn, false);
            upright.localRotation = Quaternion.Euler(-90, 0, 0);
            upright.localScale = Vector3.one * scale;
            model.Body = new GameObject("Body").transform;
            model.Body.SetParent(upright, false);
            foreach (var part in art.Parts(name))
            {
                var p = new GameObject(part.Key, typeof(MeshFilter), typeof(MeshRenderer));
                p.transform.SetParent(model.Body, false);
                p.transform.localPosition = part.Value;
                p.GetComponent<MeshFilter>().sharedMesh = art.Mesh(name, part.Key);
                var r = p.GetComponent<MeshRenderer>();
                r.sharedMaterial = art.Material;
                model.renderers.Add(r);
                model.parts[part.Key] = p.transform;
                model.rest[part.Key] = part.Value;
            }
            if (shadow > 0f) model.Shadow = Art.Flat(art.Shadow, go.transform, new Color(0.1f, 0.05f, 0.2f, 0.45f), shadow, 0.04f);
            model.Face(Vector2.down);
            return model;
        }

        public Transform this[string part] => parts[part];

        /// <summary>Moves and turns a part around its joint, starting from its resting place.</summary>
        public void Pose(string part, Vector3 offset, Vector3 angles = default)
        {
            parts[part].localPosition = rest[part] + offset;
            parts[part].localRotation = Quaternion.Euler(angles);
        }

        public void Face(Vector2 direction) => Turn(Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg - 90f);
        public void Turn(float degrees) => turn.localRotation = Quaternion.Euler(0, 0, degrees);

        /// <summary>Multiplies the colors; values above 1 give a white flash.</summary>
        public void Tint(Color color)
        {
            if (color == tint) return;
            tint = color;
            if (block == null) block = new MaterialPropertyBlock();
            block.SetColor(colorId, color);
            foreach (var r in renderers) r.SetPropertyBlock(color == Color.white ? null : block);
        }
    }
}
