using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

[System.Serializable]
public class SpawnProbabilities
{
    [Range(0, 100)] public int normal;
    [Range(0, 100)] public int mediana;
    [Range(0, 100)] public int pequena;
    [Range(0, 100)] public int bufon;
}

public class ColumnTargetSpawner : MonoBehaviour
{
    [SerializeField] private Vector3[] spawns = new Vector3[3];
    [SerializeField] private GameObject diana1;
    [SerializeField] private GameObject diana2;
    [SerializeField] private GameObject diana3;
    [SerializeField] private GameObject bufon;
    [SerializeField] private SpawnProbabilities[] probabilities = new SpawnProbabilities[4];
    [SerializeField] private float spawnInterval = 1f;
    
    private GameObject _campanaReference;

    private const float MAX_TIME = 60f;
    private float _contTimer = 0f;
    
    private Dictionary<GameObject, List<GameObject>> _pools = new Dictionary<GameObject, List<GameObject>>();

    private Coroutine _spawnCoroutine;
    private int _currentQuarter = 0;
    private bool _playing = false;
    private List<GameObject> _pool = new List<GameObject>();
    private float _nextQuarterTime;

    [SerializeField] private Score scoreManager;
    [SerializeField] private AudioManager audioManager;

    private void Start()
    {
        if (!diana1 || !diana2 || !diana3 || !bufon) return;

        InitializePool(diana1,10);
        InitializePool(diana2,10);
        InitializePool(diana3,10);
        InitializePool(bufon,10);
        _nextQuarterTime = MAX_TIME / 4f;
        
    }

    public void InitGame(GameObject campana)
    {
        StartSpawning();
        scoreManager.ResetScore();
        _campanaReference = campana;
        _campanaReference.GetComponent<BoxCollider>().enabled = false;
        _playing = true;
        _contTimer = 0f;
        _currentQuarter = 0;

        audioManager.StartMusic();
    }

    private void Update()
    {
        _contTimer += Time.deltaTime;
        if (_contTimer >= _nextQuarterTime)
        {
            _nextQuarterTime += MAX_TIME / 4f;
            if(_currentQuarter+1 < 4)_currentQuarter++;
        }
        if (_contTimer >= MAX_TIME && _playing)
        {
            _playing = false;
            StopSpawning();
            _campanaReference.GetComponent<BoxCollider>().enabled = true;
        }
    }

    private GameObject GetRandomTarget(int quarter)
    {
        SpawnProbabilities p = probabilities[quarter];

        int total = p.normal + p.mediana + p.pequena + p.bufon;
        int random = Random.Range(0, total);

        if (random < p.normal) return diana1;
        random -= p.normal;

        if (random < p.mediana) return diana2;
        random -= p.mediana;

        if (random < p.pequena) return diana3;
        random -= p.pequena;

        return bufon;
    }
    
    private void SpawnTarget()
    {
        GameObject prefab = GetRandomTarget(_currentQuarter);
        GameObject target = GetFromPool(prefab);

        if (!target) return;

        Vector3 spawnPosition = spawns[Random.Range(0, spawns.Length)];

        target.transform.position = spawnPosition;
        target.SetActive(true);
    }
    
    private IEnumerator SpawnLoop()
    {
        while (true)
        {
            SpawnTarget();

            yield return new WaitForSeconds(spawnInterval);
        }
    }
    
    public void StartSpawning()
    {
        if (_spawnCoroutine != null) return;

        _spawnCoroutine = StartCoroutine(SpawnLoop());
    }

    public void StopSpawning()
    {
        if (_spawnCoroutine == null) return;

        StopCoroutine(_spawnCoroutine);
        _spawnCoroutine = null;
    }
    
    private void InitializePool(GameObject prefab, int amount)
    {
        List<GameObject> pool = new List<GameObject>();

        for (int i = 0; i < amount; i++)
        {
            GameObject obj = Instantiate(prefab, transform);
            obj.SetActive(false);

            Target target = obj.GetComponent<Target>();
            scoreManager.RegisterTarget(target);

            pool.Add(obj);
        }

        _pools.Add(prefab, pool);
    }
    
    private GameObject GetFromPool(GameObject prefab)
    {
        if (!_pools.ContainsKey(prefab)) return null;

        foreach (GameObject obj in _pools[prefab])
        {
            if (!obj.activeInHierarchy)
                return obj;
        }

        return null;
    }
}
