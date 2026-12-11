using System;
using UnityEngine;

public class Target : MonoBehaviour
{
    [Header("Target Settings")]
    [SerializeField] private int points = 10;
    [SerializeField] private float speed = 3f;
    [SerializeField] private float end = 18.3f;
    [SerializeField] private float returnDelay = 1f;
    [SerializeField] private bool moving = true;

    [Header("References")]
    [SerializeField] private ColumnTargetSpawner columnTargetSpawner;
    
    public event Action<int> OnTargetHitted; //Aqui el evento para conectar con el contador

    private Rigidbody[] pieces;
    private BoxCollider[] colliders;

    private Vector3[] initialPositions;
    private Quaternion[] initialRotations;

    private bool[] initialGravity;
    private bool[] initialKinematic;
    private bool[] initialTrigger;
    private bool[] initialColliderEnabled;

    private BoxCollider targetCollider;

    private bool wasHit;
    private bool isReturning;

    private void Awake()
    {
        pieces = GetComponentsInChildren<Rigidbody>(true);
        colliders = GetComponentsInChildren<BoxCollider>(true);

        targetCollider = GetComponent<BoxCollider>();

        initialPositions = new Vector3[pieces.Length];
        initialRotations = new Quaternion[pieces.Length];
        initialGravity = new bool[pieces.Length];
        initialKinematic = new bool[pieces.Length];

        initialTrigger = new bool[colliders.Length];
        initialColliderEnabled = new bool[colliders.Length];

        for (int i = 0; i < pieces.Length; i++)
        {
            Rigidbody rb = pieces[i];

            initialPositions[i] = rb.transform.localPosition;
            initialRotations[i] = rb.transform.localRotation;

            initialGravity[i] = rb.useGravity;
            initialKinematic[i] = rb.isKinematic;
        }

        for (int i = 0; i < colliders.Length; i++)
        {
            initialTrigger[i] = colliders[i].isTrigger;
            initialColliderEnabled[i] = colliders[i].enabled;
        }
    }

    private void OnEnable()
    {
        wasHit = false;
        isReturning = false;
    }

    private void Update()
    {
        if (!moving || wasHit) return;

        transform.position += Vector3.left * (speed * Time.deltaTime);

        if (transform.position.x < end) ReturnToPool();
    }

    public void Hit(Vector3 impactPoint)
    {
        if (wasHit || isReturning) return;
        
        OnTargetHitted?.Invoke(points);

        wasHit = true;

        if (targetCollider != null) targetCollider.enabled = false;

        foreach (BoxCollider bc in colliders)
        {
            if (bc == targetCollider) continue;

            bc.enabled = true;
            bc.isTrigger = false;
        }

        foreach (Rigidbody rb in pieces)
        {
            rb.isKinematic = false;
            rb.useGravity = true;

            rb.AddExplosionForce(
                3f,
                impactPoint,
                3f,
                1f,
                ForceMode.Impulse
            );
        }

        Invoke(nameof(ReturnToPool), returnDelay);
    }

    public void ReturnToPool()
    {
        if (isReturning) return;

        isReturning = true;

        CancelInvoke();

        ResetTarget();

        gameObject.SetActive(false);
    }

    public void ResetTarget()
    {
        foreach (Rigidbody rb in pieces)
        {
            rb.linearVelocity = Vector3.zero;
            rb.angularVelocity = Vector3.zero;
            rb.isKinematic = true;
        }
        
        foreach (BoxCollider bc in colliders)
            bc.enabled = false;
        
        for (int i = 0; i < pieces.Length; i++)
        {
            Rigidbody rb = pieces[i];

            rb.transform.localPosition = initialPositions[i];
            rb.transform.localRotation = initialRotations[i];

            rb.useGravity = initialGravity[i];
            rb.isKinematic = initialKinematic[i];
        }
        
        for (int i = 0; i < colliders.Length; i++)
        {
            colliders[i].isTrigger = initialTrigger[i];
            colliders[i].enabled = initialColliderEnabled[i];
        }

        Physics.SyncTransforms();
    }
}
