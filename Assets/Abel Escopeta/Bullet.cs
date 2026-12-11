using UnityEngine;

public class Bullet : MonoBehaviour
{
    [SerializeField] Vector3 dir;
    [SerializeField] float speed = 10f;

    public void SetDir(Vector3 d) => dir = d;

    void Update() => transform.position += dir * speed * Time.deltaTime;
}
