using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class Disparador : MonoBehaviour
{
    [Header("Referencias")]
    [FormerlySerializedAs("muzzlePosition")]
    [SerializeField] private Transform muzzlePoint;

    [Tooltip("Opcional: asigna un ParticleSystem propio para el fogonazo. Si se deja vacío, se genera uno automático en el MuzzlePoint.")]
    [SerializeField] private ParticleSystem muzzleFlashParticles;

    [Header("Configuración del Raycast")]
    [SerializeField] private float range = 100f;
    [SerializeField] private int pelletCount = 1;
    [SerializeField] private float spreadAngle = 3.5f;
    [SerializeField] private LayerMask hitLayers = ~0;
    [SerializeField] private float fireCooldown = 0.2f;

    [Header("Fogonazo automático")]
    [SerializeField] private Color flashColor = new Color(1f, 0.65f, 0.15f, 1f);
    [SerializeField] private float flashLightIntensity = 8f;
    [SerializeField] private float flashLightRange = 4f;
    [SerializeField] private float flashDuration = 0.06f;

    private float _nextFireTime;
    private Material _defaultFlashMaterial;
    private XRGrabInteractable _grabInteractable;

    private void OnEnable()
    {
        if (TryGetComponent(out _grabInteractable))
            _grabInteractable.activated.AddListener(OnActivated);
    }

    private void OnDisable()
    {
        if (_grabInteractable != null)
            _grabInteractable.activated.RemoveListener(OnActivated);
    }

    /// <summary>
    /// Suscribir al evento Activated del XRGrabInteractable pasando la propia escopeta.
    /// </summary>
    public void OnGrabbableActivated(XRGrabInteractable grabbed)
    {
        Transform origin = muzzlePoint;
        if (origin == null && grabbed != null)
        {
            Transform found = grabbed.transform.Find("MuzzlePoint");
            origin = found != null ? found : grabbed.transform;
        }

        Transform ignoredRoot = grabbed != null ? grabbed.transform : null;
        Fire(origin, ignoredRoot);
    }

    /// <summary>
    /// Sobrecarga alternativa para suscribir directamente a XRGrabInteractable.activated.
    /// </summary>
    public void OnActivated(ActivateEventArgs args)
    {
        var interactable = args.interactableObject as XRGrabInteractable;
        OnGrabbableActivated(interactable);
    }

    /// <summary>
    /// Ejecuta el disparo por raycast y muestra el fogonazo desde el MuzzlePoint.
    /// </summary>
    public void Fire(Transform origin = null, Transform ignoredRoot = null)
    {
        if (Time.time < _nextFireTime)
            return;

        _nextFireTime = Time.time + fireCooldown;

        Transform fireOrigin = origin != null ? origin : muzzlePoint;
        if (fireOrigin == null)
        {
            Debug.LogWarning("[Disparador] No se ha asignado MuzzlePoint.");
            return;
        }

        SpawnMuzzleFlash(fireOrigin);

        var hitTargets = new HashSet<IHittable>();
        int count = Mathf.Max(1, pelletCount);

        for (int i = 0; i < count; i++)
        {
            Vector3 direction = GetSpreadDirection(fireOrigin.forward, spreadAngle);

            if (Physics.Raycast(fireOrigin.position, direction, out RaycastHit hit, range, hitLayers, QueryTriggerInteraction.Collide))
            {
                if (ignoredRoot != null && hit.transform.IsChildOf(ignoredRoot))
                    continue;

                var hittable = hit.collider.GetComponentInParent<IHittable>();
                if (hittable != null && hitTargets.Add(hittable))
                {
                    hittable.OnHit();
                }
            }
        }
    }

    private Vector3 GetSpreadDirection(Vector3 forward, float angleDegrees)
    {
        if (angleDegrees <= 0f)
            return forward;

        Vector2 randomOffset = Random.insideUnitCircle * Mathf.Tan(angleDegrees * Mathf.Deg2Rad);
        Vector3 right = Vector3.Cross(forward, Vector3.up);
        if (right.sqrMagnitude < 0.001f)
            right = Vector3.Cross(forward, Vector3.right);
        right.Normalize();
        Vector3 up = Vector3.Cross(right, forward).normalized;

        return (forward + right * randomOffset.x + up * randomOffset.y).normalized;
    }

    private void SpawnMuzzleFlash(Transform origin)
    {
        if (muzzleFlashParticles != null)
        {
            muzzleFlashParticles.transform.SetPositionAndRotation(origin.position, origin.rotation);
            muzzleFlashParticles.Play(true);
            StartCoroutine(SpawnFlashLightCoroutine(origin));
            return;
        }

        // Fogonazo automático (luz + ráfaga de partículas) en el MuzzlePoint
        GameObject flashObj = new GameObject("MuzzleFlash_FX");
        flashObj.transform.SetPositionAndRotation(origin.position, origin.rotation);
        flashObj.transform.SetParent(origin, true);

        Light pointLight = flashObj.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = flashColor;
        pointLight.intensity = flashLightIntensity;
        pointLight.range = flashLightRange;

        ParticleSystem ps = flashObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.duration = 0.08f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 4.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.12f);
        main.startColor = flashColor;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 12) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 22f;
        shape.radius = 0.01f;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetDefaultFlashMaterial();

        ps.Play();
        StartCoroutine(FadeAndDestroyFlash(pointLight, flashObj, flashDuration));
    }

    private IEnumerator SpawnFlashLightCoroutine(Transform origin)
    {
        GameObject lightObj = new GameObject("MuzzleFlash_Light");
        lightObj.transform.SetPositionAndRotation(origin.position, origin.rotation);
        lightObj.transform.SetParent(origin, true);

        Light pointLight = lightObj.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = flashColor;
        pointLight.intensity = flashLightIntensity;
        pointLight.range = flashLightRange;

        yield return FadeAndDestroyFlash(pointLight, lightObj, flashDuration);
    }

    private IEnumerator FadeAndDestroyFlash(Light pointLight, GameObject targetObj, float duration)
    {
        float elapsed = 0f;
        float startIntensity = pointLight.intensity;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            if (pointLight != null)
                pointLight.intensity = Mathf.Lerp(startIntensity, 0f, elapsed / duration);
            yield return null;
        }

        if (pointLight != null)
            pointLight.enabled = false;

        Destroy(targetObj, 0.12f);
    }

    private Material GetDefaultFlashMaterial()
    {
        if (_defaultFlashMaterial != null)
            return _defaultFlashMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null)
            shader = Shader.Find("Particles/Standard Unlit");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        _defaultFlashMaterial = new Material(shader);
        _defaultFlashMaterial.SetColor("_BaseColor", flashColor);
        _defaultFlashMaterial.SetColor("_Color", flashColor);
        return _defaultFlashMaterial;
    }
}
