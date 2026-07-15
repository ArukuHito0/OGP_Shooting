using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TimeManager : MonoBehaviour
{
    public static TimeManager Instance {  get; private set; }

    private float timer = 0;
    public float Timer => timer;

    private bool isTimerStart = false;

    private void OnEnable()
    {
        Instance = this;
    }

    private void OnDisable()
    {
        Instance = null;
    }

    private void Update()
    {
        if (!isTimerStart) return;

        timer += Time.deltaTime;
    }

    public void TimerStart()
    {
        isTimerStart = true;
    }

    public void TimerStop()
    {
        isTimerStart = false;
    }
}
