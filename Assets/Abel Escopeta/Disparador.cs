using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

public class Disparador : MonoBehaviour
{
    [Header("Referencias")]
    [FormerlySerializedAs("muzzlePosition")]
    [SerializeField] private Transform muzzlePoint;
    [Tooltip("Opcional: si se deja vacío, se busca automáticamente en la escena al disparar a la Campana.")]
    [SerializeField] private ColumnTargetSpawner columnTargetSpawner;

    [Header("Disparo")]
    [SerializeField] private float range = 100f;
    [SerializeField] private float fireCooldown = 0.2f;
    [SerializeField] private LayerMask hitLayers = ~0;

    
    [SerializeField] private AudioSource shotSFX;
    [SerializeField] private AudioSource pickSFX;
    [SerializeField] private AudioManager audioManager;


    [Header("Dibujar Raycast (Debug)")]
    [SerializeField] private bool drawRaycast = true;
    [SerializeField] private Color rayColor = Color.red;
    [SerializeField] private float rayDuration = 0.25f;
    [SerializeField] private float rayWidth = 0.015f;

    [Header("Fogonazo")]
    [SerializeField] private Color flashColor = new Color(1f, 0.65f, 0.15f, 1f);
    [SerializeField] private float flashParticleSize = 0.28f;
    [SerializeField] private float flashLightIntensity = 12f;
    [SerializeField] private float flashLightRange = 6f;
    [SerializeField] private float flashDuration = 0.08f;

    [Header("Escala al agarrar")]
    [SerializeField] private bool scaleOnGrab = true;
    [SerializeField] private float grabbedScaleMultiplier = 0.6f;
    
    
    // Se lanza cada vez que el disparo golpea un collider (para conectar Target, Campana, etc.).
    public event Action<RaycastHit> OnShotHit;

    private float _nextFireTime;
    private Material _flashMaterial;
    private Material _rayMaterial;
    private XRGrabInteractable _grabInteractable;
    private Vector3 _originalScale;
    private bool _isGrabbed;

    private void Awake()
    {
        _originalScale = transform.localScale;
    }

    private void OnEnable()
    {
        if (TryGetComponent(out _grabInteractable))
        {
            _grabInteractable.activated.AddListener(OnActivated);
            _grabInteractable.selectEntered.AddListener(OnSelectEntered);
            _grabInteractable.selectExited.AddListener(OnSelectExited);
        }
    }

    private void OnDisable()
    {
        if (_grabInteractable != null)
        {
            _grabInteractable.activated.RemoveListener(OnActivated);
            _grabInteractable.selectEntered.RemoveListener(OnSelectEntered);
            _grabInteractable.selectExited.RemoveListener(OnSelectExited);
        }
    }

    // Escalar la escopeta al cogerla
    private void OnSelectEntered(SelectEnterEventArgs args)
    {
        _isGrabbed = true;
        if (scaleOnGrab)
        {
            transform.localScale = _originalScale * grabbedScaleMultiplier;
        }
        
        PickSfx();
    }

    // Devolver la escopeta a su tamaño original al soltarla
    private void OnSelectExited(SelectExitEventArgs args)
    {
        _isGrabbed = false;
        if (scaleOnGrab)
        {
            transform.localScale = _originalScale;
        }
    }

    // Escalar la escopeta al cogerla en la mano (para que no sea gigante)
    private void LateUpdate()
    {
        if (!scaleOnGrab || _grabInteractable == null)
            return;

        Vector3 targetScale = _isGrabbed ? _originalScale * grabbedScaleMultiplier : _originalScale;
        if (transform.localScale != targetScale)
            transform.localScale = targetScale;
    }

    // Agarrar la escopeta y "activar" el disparo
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

    public void OnActivated(ActivateEventArgs args)
    {
        OnGrabbableActivated(args.interactableObject as XRGrabInteractable);
    }

    // Disparar la escopeta
    public void Fire(Transform origin = null, Transform ignoredRoot = null)
    {
        if (Time.time < _nextFireTime)
            return;

        _nextFireTime = Time.time + fireCooldown;

        Transform fireOrigin = origin != null ? origin : muzzlePoint;
        if (fireOrigin == null)
        {
            Debug.LogWarning("[Disparador] Falta asignar MuzzlePoint.");
            return;
        }

        Vector3 start = fireOrigin.position;
        Vector3 direction = fireOrigin.forward;
        Vector3 end = start + direction * range;

        SpawnMuzzleFlash(fireOrigin);
        ShotSfx();

        if (Physics.Raycast(start, direction, out RaycastHit hit, range, hitLayers, QueryTriggerInteraction.Collide))
        {
            bool hitSelf = ignoredRoot != null && hit.transform.IsChildOf(ignoredRoot);
            if (!hitSelf)
            {
                end = hit.point;

                if (hit.collider.GetComponentInParent<IHittable>() is IHittable hittable)
                    hittable.OnHit();

                Target target = hit.collider.GetComponentInParent<Target>();
                if (target != null)
                    target.Hit(hit.point);

                if (hit.collider.CompareTag("Campana"))
                {
                    if (columnTargetSpawner == null)
                        columnTargetSpawner = FindFirstObjectByType<ColumnTargetSpawner>();

                    if (audioManager != null)
                        audioManager.PlayCampana();

                    if (columnTargetSpawner != null)
                        columnTargetSpawner.InitGame(hit.collider.gameObject);
                }

                OnShotHit?.Invoke(hit);
            }
        }

        if (drawRaycast)
            DrawShotRay(start, end);
    }

    // Dibujar el raycast (para verlo dentro del juego)
    private void DrawShotRay(Vector3 start, Vector3 end)
    {
        Debug.DrawLine(start, end, rayColor, rayDuration);

        GameObject lineObj = new GameObject("ShotRay_Debug");
        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.SetPosition(0, start);
        lr.SetPosition(1, end);
        lr.startWidth = rayWidth;
        lr.endWidth = rayWidth;
        lr.useWorldSpace = true;
        lr.material = GetRayMaterial();
        lr.startColor = rayColor;
        lr.endColor = rayColor;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;

        Destroy(lineObj, rayDuration);
    }

    // Efectos del fogonazo - Spawn
    private void SpawnMuzzleFlash(Transform origin)
    {
        GameObject flashObj = new GameObject("MuzzleFlash_FX");
        flashObj.transform.SetPositionAndRotation(origin.position, origin.rotation);

        Light pointLight = flashObj.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = flashColor;
        pointLight.intensity = flashLightIntensity;
        pointLight.range = flashLightRange;

        ParticleSystem ps = flashObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.playOnAwake = false;
        main.duration = 0.12f;
        main.loop = false;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(2.5f, 6f);
        main.startSize = new ParticleSystem.MinMaxCurve(flashParticleSize * 0.65f, flashParticleSize * 1.25f);
        main.startColor = flashColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 20) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Cone;
        shape.angle = 25f;
        shape.radius = 0.03f;

        var renderer = ps.GetComponent<ParticleSystemRenderer>();
        renderer.material = GetFlashMaterial();

        ps.Play();
        StartCoroutine(FadeAndDestroyFlash(pointLight, flashObj, flashDuration));
    }

    // Efectos del fogonazo - Destroy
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

        Destroy(targetObj, 0.18f);
    }

    // Material para los efectos visuales de fogonazo
    private Material GetFlashMaterial()
    {
        if (_flashMaterial != null)
            return _flashMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit")
            ?? Shader.Find("Particles/Standard Unlit")
            ?? Shader.Find("Sprites/Default");

        _flashMaterial = new Material(shader);
        _flashMaterial.SetColor("_BaseColor", flashColor);
        _flashMaterial.SetColor("_Color", flashColor);
        return _flashMaterial;
    }

    // Material para el raycast (para verlo dentro del juego)
    private Material GetRayMaterial()
    {
        if (_rayMaterial != null)
            return _rayMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Unlit")
            ?? Shader.Find("Sprites/Default");

        _rayMaterial = new Material(shader);
        _rayMaterial.SetColor("_BaseColor", rayColor);
        _rayMaterial.SetColor("_Color", rayColor);
        return _rayMaterial;
    }

    // Funciones para reproducir el sonido de disparo y el sonido de agarre.
    private void ShotSfx()
    {
        shotSFX.Play(0);
    }

    private void PickSfx()
    {
        pickSFX.Play(0);
    }
}
