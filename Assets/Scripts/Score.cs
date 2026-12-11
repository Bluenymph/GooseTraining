using UnityEngine;
using TMPro;

public class Score : MonoBehaviour
{
    [SerializeField] private int score;
    [SerializeField] private TMP_Text scoreText;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        UpdateUI();
    }

    public void AddPoints(int points)
    {

    }

    public void UpdateUI()
    {
        scoreText.text = score.ToString();
    }
}
