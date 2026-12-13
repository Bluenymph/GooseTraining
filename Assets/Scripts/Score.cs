using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class Score : MonoBehaviour
{
    private int score;
    private int _score;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private AudioManager audioManager;

    private HashSet<Target> targets = new HashSet<Target>();

    void Start()
    {
        ResetScore();
    }

    void Update()
    {
        
    }

    public void AddPoints(int points)
    {
        Debug.Log(points);
        score += points;

        if (points > 0)
        {
            audioManager.PlayPuntos();
        }
        else if (points < 0)
        {
            audioManager.PlayFallo();
        }

        UpdateUI();
    }

    public void UpdateUI()
    {
        scoreText.text = score.ToString();
    }

    public void ResetScore()
    {
        score = 0;
        UpdateUI();
    }

    public void RegisterTarget(Target target)
    {
        target.OnTargetHitted += AddPoints;
    }

    private void OnDestroy()
    {
        foreach (Target target in targets)
        {
            target.OnTargetHitted -= AddPoints;
        }
    }
}
