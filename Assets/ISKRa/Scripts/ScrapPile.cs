using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

public sealed class ScrapPile : MonoBehaviour
{
    private const float ScatterRadius = 1.45f;
    private const float FlightDuration = 0.55f;
    private const float FlightHeight = 0.75f;
    private const float PickupDistance = 1.2f;
    private const float HiddenDepth = -0.8f;

    private static readonly List<ScrapPile> Piles = new();
    private static PlayerIdentity _player;
    private static PlayerLife _playerLife;
    private static Material _metalMaterial;

    private readonly Transform[] _tiers = new Transform[4];
    private ScrapStorage _storage;
    private int _amount;
    private bool _landed;
    private bool _consumed;
    private float _visualSize = 1f;
    private float _growthPulse;

    public int Amount => _amount;

    private float Radius => _amount >= 70 ? 0.58f :
        _amount >= 35 ? 0.52f : _amount >= 15 ? 0.44f : 0.36f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSession()
    {
        Piles.Clear();
        _player = null;
        _playerLife = null;
        _metalMaterial = null;
    }

    public static void Drop(ScrapStorage storage, Vector3 source, int amount)
    {
        if (storage == null || amount <= 0) return;

        Vector3 landing = FindLandingPoint(source);
        GameObject drop = new GameObject("Scrap Pile");
        drop.transform.position = source + Vector3.up * 0.35f;
        ScrapPile pile = drop.AddComponent<ScrapPile>();
        pile._storage = storage;
        pile._amount = amount;
        pile.CreateVisual();
        pile.StartCoroutine(pile.FlyTo(landing));
    }

    private static Vector3 FindLandingPoint(Vector3 source)
    {
        bool sourceIsOnNavMesh = NavMesh.SamplePosition(source, out NavMeshHit origin, 2f, NavMesh.AllAreas);
        for (int attempt = 0; attempt < 8; attempt++)
        {
            Vector2 offset = Random.insideUnitCircle * ScatterRadius;
            Vector3 candidate = source + new Vector3(offset.x, 0f, offset.y);
            if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, 0.65f, NavMesh.AllAreas) &&
                (!sourceIsOnNavMesh || !NavMesh.Raycast(origin.position, hit.position, out _, NavMesh.AllAreas)))
                return hit.position + Vector3.up * 0.03f;
        }

        if (sourceIsOnNavMesh) return origin.position + Vector3.up * 0.03f;

        return source;
    }

    private IEnumerator FlyTo(Vector3 landing)
    {
        Vector3 start = transform.position;
        float elapsed = 0f;
        while (elapsed < FlightDuration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / FlightDuration);
            transform.position = Vector3.Lerp(start, landing, t) +
                Vector3.up * (4f * FlightHeight * t * (1f - t));
            yield return null;
        }

        transform.position = landing;
        _landed = true;
        Piles.Add(this);
        MergeOverlaps();
    }

    private void Update()
    {
        if (_consumed) return;
        UpdateVisual();
        _visualSize = Mathf.MoveTowards(_visualSize, GetVisualSize(), Time.deltaTime * 0.7f);
        _growthPulse = Mathf.MoveTowards(_growthPulse, 0f, Time.deltaTime * 1.5f);
        foreach (Transform tier in _tiers)
            if (tier != null) tier.localScale = Vector3.one * (_visualSize + _growthPulse);
        if (!_landed) return;

        if (_player == null)
        {
            _player = FindFirstObjectByType<PlayerIdentity>();
            _playerLife = _player != null ? _player.GetComponent<PlayerLife>() : null;
        }
        if (_player == null || (_playerLife != null && _playerLife.IsDestroyed)) return;

        Vector3 offset = _player.transform.position - transform.position;
        if (Mathf.Abs(offset.y) > 1.5f) return;
        offset.y = 0f;
        float reach = PickupDistance + Radius * 0.35f;
        if (offset.sqrMagnitude > reach * reach) return;

        _storage.AddScrap(_amount);
        _consumed = true;
        Piles.Remove(this);
        StartCoroutine(CollectVisual());
    }

    private IEnumerator CollectVisual()
    {
        Vector3 startScale = transform.localScale;
        Vector3 startPosition = transform.position;
        float elapsed = 0f;
        while (elapsed < 0.18f)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / 0.18f);
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            transform.position = startPosition + Vector3.up * (t * 0.25f);
            yield return null;
        }
        Destroy(gameObject);
    }

    private void MergeOverlaps()
    {
        if (_consumed || !_landed) return;

        for (int i = 0; i < Piles.Count; i++)
        {
            ScrapPile other = Piles[i];
            if (other == this || other == null || other._consumed || !other._landed ||
                other._storage != _storage) continue;

            Vector3 offset = other.transform.position - transform.position;
            if (Mathf.Abs(offset.y) > 0.5f) continue;
            offset.y = 0f;
            float contact = Radius + other.Radius;
            if (offset.sqrMagnitude > contact * contact) continue;

            if (other._amount >= _amount)
            {
                MergeInto(other);
                other.MergeOverlaps();
                return;
            }

            other.MergeInto(this);
            i = -1;
        }
    }

    private float GetVisualSize() => 0.85f + Mathf.Min(_amount, 100) * 0.003f;

    private void MergeInto(ScrapPile target)
    {
        _consumed = true;
        Piles.Remove(this);
        target._amount += _amount;
        target._growthPulse = Mathf.Min(target._growthPulse + 0.12f, 0.22f);
        StartCoroutine(MoveInto(target));
    }

    private IEnumerator MoveInto(ScrapPile target)
    {
        Vector3 start = transform.position;
        Vector3 startScale = transform.localScale;
        float elapsed = 0f;
        const float duration = 0.3f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            Vector3 destination = target != null ? target.transform.position : start;
            transform.position = Vector3.Lerp(start, destination, t) + Vector3.up * (0.18f * Mathf.Sin(t * Mathf.PI));
            transform.localScale = Vector3.Lerp(startScale, Vector3.zero, t);
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnDestroy() => Piles.Remove(this);

    private void CreateVisual()
    {
        if (_metalMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            _metalMaterial = new Material(shader) { name = "Scrap Metal (Runtime)" };
            _metalMaterial.SetFloat("_Metallic", 0.65f);
            _metalMaterial.SetFloat("_Smoothness", 0.25f);
        }

        Color[] colors =
        {
            new Color(0.31f, 0.37f, 0.39f),
            new Color(0.56f, 0.35f, 0.22f),
            new Color(0.47f, 0.51f, 0.50f),
            new Color(0.66f, 0.46f, 0.27f)
        };

        for (int tier = 0; tier < _tiers.Length; tier++)
        {
            GameObject tierObject = new GameObject($"Layer {tier + 1}");
            tierObject.transform.SetParent(transform, false);
            _tiers[tier] = tierObject.transform;
            for (int piece = 0; piece < 3; piece++)
            {
                GameObject fragment = GameObject.CreatePrimitive(PrimitiveType.Cube);
                fragment.name = "Metal Fragment";
                fragment.transform.SetParent(tierObject.transform, false);

                float angle = (piece + tier * 0.43f) * Mathf.PI * 2f / 3f + Random.Range(-0.3f, 0.3f);
                float distance = (tier == 0 ? 0.19f : 0.12f + tier * 0.055f) * Random.Range(0.7f, 1.3f);
                fragment.transform.localPosition = new Vector3(
                    Mathf.Cos(angle) * distance, 0.12f + tier * 0.13f + Random.Range(-0.035f, 0.035f),
                    Mathf.Sin(angle) * distance);
                fragment.transform.localRotation = Quaternion.Euler(
                    Random.Range(-12f, 12f), Random.Range(0f, 360f), Random.Range(-18f, 18f));
                fragment.transform.localScale = new Vector3(
                    (0.33f + tier * 0.055f) * Random.Range(0.8f, 1.2f),
                    0.18f * Random.Range(0.75f, 1.25f),
                    (0.20f + piece * 0.035f) * Random.Range(0.8f, 1.2f));

                Collider collider = fragment.GetComponent<Collider>();
                collider.enabled = false;
                Renderer renderer = fragment.GetComponent<Renderer>();
                renderer.sharedMaterial = _metalMaterial;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                MaterialPropertyBlock block = new MaterialPropertyBlock();
                Color color = colors[Random.Range(0, colors.Length)];
                block.SetColor("_BaseColor", color);
                block.SetColor("_Color", color);
                renderer.SetPropertyBlock(block);
            }

            tierObject.transform.localPosition = Vector3.up * HiddenDepth;
            tierObject.SetActive(tier == 0);
        }

        UpdateVisual();
    }

    private void UpdateVisual()
    {
        int visible = _amount >= 70 ? 4 : _amount >= 35 ? 3 : _amount >= 15 ? 2 : 1;
        for (int i = 0; i < _tiers.Length; i++)
        {
            if (_tiers[i] == null) continue;
            bool shouldShow = i < visible;
            if (shouldShow && !_tiers[i].gameObject.activeSelf)
                _tiers[i].gameObject.SetActive(true);
            if (!_tiers[i].gameObject.activeSelf) continue;
            float target = shouldShow ? 0f : HiddenDepth;
            Vector3 position = _tiers[i].localPosition;
            position.y = Mathf.MoveTowards(position.y, target, Time.deltaTime * 1.3f);
            _tiers[i].localPosition = position;
            if (!shouldShow && position.y <= HiddenDepth)
                _tiers[i].gameObject.SetActive(false);
        }
    }
}
