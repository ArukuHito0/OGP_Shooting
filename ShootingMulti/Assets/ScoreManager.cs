using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class ScoreManager : MonoBehaviour
{
    public static ScoreManager Instance { get; private set; }

    [SerializeField] private int score;
    public int CurrentScore => score;
    [SerializeField] public TextMeshProUGUI scoreText;

    private void OnEnable()
    {
        Instance = this;

        scoreText.text = $"Score : {this.score}";
    }

    private void OnDisable()
    {
        Instance = null;
    }

    public void AddScore(int score)
    {
        PlayerInfo info = PlayerInfo.GetInstance();

        this.score += score;
        scoreText.text = $"Score : {this.score}";
    }

    public void RemoveScore(int score)
    {
        PlayerInfo info = PlayerInfo.GetInstance();

        this.score = Mathf.Max(0, this.score - score);
        scoreText.text = $"Score : {this.score}";
    }
}