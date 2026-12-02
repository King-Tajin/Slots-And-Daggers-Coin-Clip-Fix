using System.Collections.Generic;
using BepInEx.Configuration;
using BepInEx.Logging;
using UnityEngine;
using UnityEngine.Rendering;

namespace CoinClipFix
{
    internal class CoinFader : MonoBehaviour
    {
        private const float RefreshInterval = 2f;
        private const float MaxUiSize = 15f;
        private const float MinUiAlpha = 0.05f;
        private const int SampleGrid = 8;

        private static readonly string[] IgnoredRoots = { "TABLE ENVIRONMENT", "COIN PAD", "VISUALS", "ENCOUNTER SCENE" };
        private static readonly string[] TexturePreference = { "_BaseMap", "_MainTex" };
        private static readonly string[] ColorPreference = { "_BaseColor", "_Color" };
        private static readonly int OpacityId = Shader.PropertyToID("_Opacity");

        private static CoinFader instance;
        private static ManualLogSource log;
        private static ConfigEntry<bool> enabledEntry;
        private static ConfigEntry<float> lightOverlap;
        private static ConfigEntry<float> fullOverlap;
        private static ConfigEntry<float> fadeSpeed;
        private static ConfigEntry<bool> ditherShadows;

        private readonly List<CoinState> coins = new List<CoinState>();
        private readonly List<Renderer> uiRenderers = new List<Renderer>();
        private readonly List<UiRect> activeUi = new List<UiRect>();
        private readonly List<Candidate> candidates = new List<Candidate>();
        private readonly Dictionary<Material, Material> fadeMaterials = new Dictionary<Material, Material>();

        private float nextRefresh;

        internal static void Initialize(ManualLogSource logger, ConfigEntry<bool> enabled, ConfigEntry<float> light, ConfigEntry<float> full, ConfigEntry<float> speed, ConfigEntry<bool> shadows)
        {
            log = logger;
            enabledEntry = enabled;
            lightOverlap = light;
            fullOverlap = full;
            fadeSpeed = speed;
            ditherShadows = shadows;
        }

        internal static void Register(Coin coin)
        {
            if (instance == null)
            {
                GameObject root = new GameObject("CoinClipFixFader");
                instance = root.AddComponent<CoinFader>();
            }

            instance.Add(coin);
        }

        private static Texture FindTexture(Material source)
        {
            foreach (string name in TexturePreference)
            {
                if (source.HasProperty(name) && source.GetTexture(name) != null)
                {
                    return source.GetTexture(name);
                }
            }

            foreach (string name in source.GetTexturePropertyNames())
            {
                Texture texture = source.GetTexture(name);
                if (texture != null && !name.ToLowerInvariant().Contains("normal"))
                {
                    return texture;
                }
            }

            return null;
        }

        private static Color FindColor(Material source)
        {
            foreach (string name in ColorPreference)
            {
                if (source.HasProperty(name))
                {
                    Color color = source.GetColor(name);
                    return new Color(color.r, color.g, color.b, 1f);
                }
            }

            return Color.white;
        }

        private static bool IsUi(Renderer candidate)
        {
            if (!(candidate is SpriteRenderer || candidate is MeshRenderer))
            {
                return false;
            }

            for (Transform current = candidate.transform; current != null; current = current.parent)
            {
                string currentName = current.name.Trim();
                foreach (string ignored in IgnoredRoots)
                {
                    if (currentName == ignored)
                    {
                        return false;
                    }
                }
            }

            return candidate.GetComponentInParent<Coin>() == null;
        }

        private void Add(Coin coin)
        {
            foreach (CoinState existing in coins)
            {
                if (existing.Coin == coin)
                {
                    return;
                }
            }

            MeshRenderer[] renderers = coin.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
            {
                return;
            }

            CoinState state = new CoinState
            {
                Coin = coin,
                Renderers = renderers,
                Originals = new Material[renderers.Length][],
                OriginalShadows = new ShadowCastingMode[renderers.Length]
            };

            for (int i = 0; i < renderers.Length; i++)
            {
                state.Originals[i] = renderers[i].sharedMaterials;
                state.OriginalShadows[i] = renderers[i].shadowCastingMode;

                foreach (Material original in state.Originals[i])
                {
                    GetFadeMaterial(original);
                }
            }

            coins.Add(state);
        }

        private void LateUpdate()
        {
            if (coins.Count == 0)
            {
                return;
            }

            bool active = enabledEntry.Value;

            if (active)
            {
                if (Time.unscaledTime >= nextRefresh)
                {
                    nextRefresh = Time.unscaledTime + RefreshInterval;
                    RefreshUi();
                }

                CollectActiveUi();
            }

            float step = fadeSpeed.Value * Time.unscaledDeltaTime;
            for (int i = coins.Count - 1; i >= 0; i--)
            {
                CoinState state = coins[i];
                if (state.Coin == null)
                {
                    coins.RemoveAt(i);
                    continue;
                }

                float target = 1f;
                if (active && TryGetOverlap(state, out float overlap))
                {
                    target = Mathf.Lerp(lightOverlap.Value, fullOverlap.Value, overlap);
                }

                state.Alpha = Mathf.MoveTowards(state.Alpha, target, step);
                Apply(state);
            }
        }

        private void RefreshUi()
        {
            uiRenderers.Clear();

            foreach (Renderer candidate in FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (IsUi(candidate))
                {
                    uiRenderers.Add(candidate);
                }
            }
        }

        private void CollectActiveUi()
        {
            activeUi.Clear();

            foreach (Renderer uiRenderer in uiRenderers)
            {
                if (uiRenderer == null || !uiRenderer.enabled || !uiRenderer.gameObject.activeInHierarchy)
                {
                    continue;
                }

                UiRect rect = new UiRect { Weight = 1f, Transform = uiRenderer.transform };

                SpriteRenderer spriteRenderer = uiRenderer as SpriteRenderer;
                if (spriteRenderer != null)
                {
                    rect.Weight = Mathf.Clamp01(spriteRenderer.color.a);
                    rect.FlipX = spriteRenderer.flipX;
                    rect.FlipY = spriteRenderer.flipY;

                    if (spriteRenderer.sprite != null && spriteRenderer.drawMode == SpriteDrawMode.Simple)
                    {
                        rect.Sprite = spriteRenderer.sprite;
                        rect.WorldToLocal = rect.Transform.worldToLocalMatrix;
                        rect.PlaneZ = rect.Transform.position.z;
                    }
                }

                if (rect.Weight < MinUiAlpha)
                {
                    continue;
                }

                rect.Bounds = uiRenderer.bounds;
                if (Mathf.Max(rect.Bounds.size.x, rect.Bounds.size.y) > MaxUiSize)
                {
                    continue;
                }

                activeUi.Add(rect);
            }
        }

        private bool TryGetOverlap(CoinState state, out float overlap)
        {
            overlap = 0f;

            foreach (MeshRenderer coinRenderer in state.Renderers)
            {
                if (coinRenderer == null)
                {
                    continue;
                }

                Bounds coinBounds = coinRenderer.bounds;
                candidates.Clear();

                foreach (UiRect rect in activeUi)
                {
                    if (!coinBounds.Intersects(rect.Bounds))
                    {
                        continue;
                    }

                    candidates.Add(new Candidate
                    {
                        Rect = rect,
                        Mask = rect.Sprite != null ? AlphaMask.Get(rect.Sprite, log) : null
                    });
                }

                if (candidates.Count == 0)
                {
                    continue;
                }

                float covered = 0f;
                int samples = 0;

                for (int column = 0; column < SampleGrid; column++)
                {
                    for (int row = 0; row < SampleGrid; row++)
                    {
                        float u = (column + 0.5f) / SampleGrid * 2f - 1f;
                        float v = (row + 0.5f) / SampleGrid * 2f - 1f;

                        if (u * u + v * v > 1f)
                        {
                            continue;
                        }

                        samples++;

                        Vector2 point = new Vector2(coinBounds.center.x + u * coinBounds.extents.x, coinBounds.center.y + v * coinBounds.extents.y);
                        float best = 0f;

                        foreach (Candidate candidate in candidates)
                        {
                            best = Mathf.Max(best, SampleCoverage(candidate, point));
                        }

                        covered += best;
                    }
                }

                if (samples > 0)
                {
                    overlap = Mathf.Max(overlap, covered / samples);
                }
            }

            return overlap > 0f;
        }

        private static float SampleCoverage(Candidate candidate, Vector2 point)
        {
            UiRect rect = candidate.Rect;

            if (candidate.Mask == null)
            {
                bool inside = point.x >= rect.Bounds.min.x && point.x <= rect.Bounds.max.x && point.y >= rect.Bounds.min.y && point.y <= rect.Bounds.max.y;
                return inside ? rect.Weight : 0f;
            }

            Vector3 local = rect.WorldToLocal.MultiplyPoint3x4(new Vector3(point.x, point.y, rect.PlaneZ));

            if (rect.FlipX)
            {
                local.x = -local.x;
            }

            if (rect.FlipY)
            {
                local.y = -local.y;
            }

            return candidate.Mask.Sample(new Vector2(local.x, local.y)) * rect.Weight;
        }

        private void Apply(CoinState state)
        {
            if (state.Alpha >= 0.999f)
            {
                if (state.Faded)
                {
                    Restore(state);
                }

                return;
            }

            if (state.Unavailable)
            {
                return;
            }

            if (!state.Faded && !Engage(state))
            {
                state.Unavailable = true;
                return;
            }

            for (int i = 0; i < state.Renderers.Length; i++)
            {
                MeshRenderer coinRenderer = state.Renderers[i];
                if (coinRenderer == null)
                {
                    continue;
                }

                coinRenderer.GetPropertyBlock(state.Block);
                state.Block.SetFloat(OpacityId, state.Alpha);
                coinRenderer.SetPropertyBlock(state.Block);
                coinRenderer.shadowCastingMode = ditherShadows.Value ? state.OriginalShadows[i] : ShadowCastingMode.Off;
            }
        }

        private bool Engage(CoinState state)
        {
            bool swappedAny = false;

            for (int i = 0; i < state.Renderers.Length; i++)
            {
                if (state.Renderers[i] == null)
                {
                    continue;
                }

                Material[] originals = state.Originals[i];
                Material[] swapped = new Material[originals.Length];

                for (int j = 0; j < originals.Length; j++)
                {
                    Material fade = GetFadeMaterial(originals[j]);
                    swapped[j] = fade != null ? fade : originals[j];
                    swappedAny |= fade != null;
                }

                state.Renderers[i].sharedMaterials = swapped;
            }

            state.Faded = swappedAny;
            return swappedAny;
        }

        private void Restore(CoinState state)
        {
            for (int i = 0; i < state.Renderers.Length; i++)
            {
                if (state.Renderers[i] == null)
                {
                    continue;
                }

                state.Renderers[i].sharedMaterials = state.Originals[i];
                state.Renderers[i].SetPropertyBlock(null);
                state.Renderers[i].shadowCastingMode = state.OriginalShadows[i];
            }

            state.Faded = false;
        }

        private Material GetFadeMaterial(Material source)
        {
            if (source == null)
            {
                return null;
            }

            if (fadeMaterials.TryGetValue(source, out Material existing))
            {
                return existing;
            }

            Shader shader = DitherShader.Get(log);
            if (shader == null)
            {
                fadeMaterials[source] = null;
                return null;
            }

            Material fade = new Material(shader);
            fade.name = source.name + " Dither";
            fade.SetTexture("_BaseMap", FindTexture(source));
            fade.SetColor("_BaseColor", FindColor(source));
            fadeMaterials[source] = fade;

            log.LogInfo("Created dither material for coin material \"" + source.name + "\".");
            return fade;
        }

        private struct UiRect
        {
            internal Bounds Bounds;
            internal float Weight;
            internal Transform Transform;
            internal Sprite Sprite;
            internal Matrix4x4 WorldToLocal;
            internal float PlaneZ;
            internal bool FlipX;
            internal bool FlipY;
        }

        private struct Candidate
        {
            internal UiRect Rect;
            internal AlphaMask Mask;
        }

        private class CoinState
        {
            internal Coin Coin;
            internal MeshRenderer[] Renderers;
            internal Material[][] Originals;
            internal ShadowCastingMode[] OriginalShadows;
            internal MaterialPropertyBlock Block = new MaterialPropertyBlock();
            internal float Alpha = 1f;
            internal bool Faded;
            internal bool Unavailable;
        }
    }
}
