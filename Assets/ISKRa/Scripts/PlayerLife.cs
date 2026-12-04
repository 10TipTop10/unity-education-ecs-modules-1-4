using System.Collections;
using UnityEngine;

public class PlayerLife : MonoBehaviour
{
    [SerializeField] private Durability _durability;
    [SerializeField] private Rigidbody _rigidbody;
    [SerializeField] private Collider _bodyCollider;
    [SerializeField] private Transform _playerRespawnPoint;
    [SerializeField] private GameObject _visualPlayer;
    [SerializeField] private GameObject _wreckPrefab;
    [SerializeField] private Animator _hatchAnimator;
    [SerializeField] private Transform _activeAim;
    [SerializeField] private Transform _activeModel;
    [SerializeField] private CoreEscape _coreEscape;
    [SerializeField] private Behaviour[] _gameplayComponents;
    [SerializeField] private float _respawnDelay = 3f;
    [SerializeField] private float _assemblyDuration = .8f;
    [SerializeField] private float _hatchOpenDuration = .4f;

    private bool _isDestroyed;
    public bool IsDestroyed => _isDestroyed;

    private void OnEnable()
    {
        _durability.Depleted += OnDepleted;  
    }

    private void OnDepleted()
    {
        if (_isDestroyed) return;
        StartCoroutine(RecoveryCoroutine());
    }

    private void OnDisable()
    {
        _durability.Depleted -= OnDepleted;
    }

    private IEnumerator RecoveryCoroutine()
    {
        _isDestroyed = true;
        float recoveryTime = Time.time + _respawnDelay;
        Vector3 wreckVelocity = _rigidbody.linearVelocity;
        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;
        _rigidbody.isKinematic = true;
        _bodyCollider.enabled = false;
        SetGameplayEnabled(false);

        if (_hatchAnimator != null)
        {
            _hatchAnimator.SetTrigger("Open");
            yield return new WaitForSeconds(_hatchOpenDuration);
        }

        Transform source = _activeModel != null ? _activeModel : _visualPlayer.transform;
        GameObject wreck = Instantiate(_wreckPrefab != null ? _wreckPrefab : _visualPlayer,
            source.position, source.rotation);
        wreck.transform.localScale = source.lossyScale;
        wreck.name = "ISKRa_Wreck";
        Transform wreckAim = wreck.transform.Find("Body_Suspension/UpperBody_Aim");
        if (wreckAim != null && _activeAim != null)
            wreckAim.rotation = _activeAim.rotation;
        foreach (Behaviour component in wreck.GetComponentsInChildren<Behaviour>(true))
            component.enabled = false;
        foreach (Collider part in wreck.GetComponentsInChildren<Collider>(true))
            part.enabled = false;
        AddWreckPhysics(wreck, wreckVelocity);
        TurnOffWreckLights(wreck);

        _visualPlayer.SetActive(false);
        yield return _coreEscape.EjectAndFly(_playerRespawnPoint);

        while (Time.time < recoveryTime)
            yield return null;

        _rigidbody.position = _playerRespawnPoint.position;
        _rigidbody.rotation = _playerRespawnPoint.rotation;
        _rigidbody.linearVelocity = Vector3.zero;
        _rigidbody.angularVelocity = Vector3.zero;

        Transform visual = _visualPlayer.transform;
        Vector3 restPosition = visual.localPosition;
        visual.localPosition = restPosition + Vector3.down * .7f;
        _visualPlayer.SetActive(true);
        if (_hatchAnimator != null)
        {
            _hatchAnimator.Play("HatchClosed", 0, 0f);
            _hatchAnimator.Update(0f);
        }

        float elapsed = 0f;
        while (elapsed < _assemblyDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / _assemblyDuration));
            visual.localPosition = Vector3.Lerp(restPosition + Vector3.down * .7f,
                restPosition, progress);
            yield return null;
        }
        visual.localPosition = restPosition;
        yield return _coreEscape.Dock();

        _durability.RestoreFull();
        SetGameplayEnabled(true);
        _bodyCollider.enabled = true;
        _rigidbody.isKinematic = false;

        _isDestroyed = false;
    }

    private void SetGameplayEnabled(bool enabled)
    {
        foreach (Behaviour component in _gameplayComponents)
        {
            if(component!= null)
            {
                component.enabled = enabled;
            }
        }
    }

    private static void AddWreckPhysics(GameObject wreck, Vector3 velocity)
    {
        Bounds bounds = new Bounds();
        bool hasBounds = false;
        foreach (Renderer renderer in wreck.GetComponentsInChildren<Renderer>(true))
        {
            if (!renderer.enabled) continue;
            Bounds meshBounds = renderer.localBounds;
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 corner = meshBounds.center + Vector3.Scale(meshBounds.extents,
                    new Vector3(x, y, z));
                Vector3 point = wreck.transform.InverseTransformPoint(
                    renderer.transform.TransformPoint(corner));
                if (!hasBounds)
                {
                    bounds = new Bounds(point, Vector3.zero);
                    hasBounds = true;
                }
                else bounds.Encapsulate(point);
            }
        }

        BoxCollider body = wreck.AddComponent<BoxCollider>();
        body.center = hasBounds ? bounds.center : Vector3.up * .5f;
        body.size = hasBounds ? bounds.size : Vector3.one;

        Rigidbody wreckBody = wreck.AddComponent<Rigidbody>();
        wreckBody.mass = 8f;
        wreckBody.linearVelocity = velocity;
    }

    private void TurnOffWreckLights(GameObject wreck)
    {
        foreach (Light light in wreck.GetComponentsInChildren<Light>(true))
            light.enabled = false;

        MaterialPropertyBlock properties = new MaterialPropertyBlock();
        foreach (Renderer renderer in wreck.GetComponentsInChildren<Renderer>(true))
        {
            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null || !material.IsKeywordEnabled("_EMISSION"))
                    continue;

                renderer.GetPropertyBlock(properties, i);
                properties.SetColor("_EmissionColor", Color.black);
                renderer.SetPropertyBlock(properties, i);
                properties.Clear();
            }
        }
    }
}
