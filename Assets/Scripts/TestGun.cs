using UnityEngine;

public class TestGun : MonoBehaviour
{
    private float _cont = 0f;
    
    [SerializeField] private ColumnTargetSpawner columnTargetSpawner;
    [SerializeField] private AudioManager audioManager;

    private void Update()
    {
        _cont += Time.deltaTime;
        if (_cont > 0.1f)
        {
            Shoot();
            _cont = 0f;
        }
    }

    private void Shoot()
    {
        Ray ray = new Ray(gameObject.transform.position, gameObject.transform.forward);
        Debug.DrawRay(ray.origin, ray.direction * 100f, Color.red, 2f);
        if (Physics.Raycast(ray, out RaycastHit hit, 100, Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Collide))
        {

            Target  target = hit.collider.GetComponent<Target>();
            if (target)
            {
                target.Hit(hit.point);
            }

            if (hit.collider.CompareTag("Campana"))
            {
                if (audioManager != null)
                    audioManager.PlayCampana();

                columnTargetSpawner.InitGame(hit.collider.gameObject);
            }
        }
    }
}
