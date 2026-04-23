using System.Collections;
using UnityEngine;
using TMPro;
using Components.AppManager;

public class TimerController : MonoBehaviour
{
    [SerializeField] private TextMeshProUGUI timerText;

    private int sec;
    private int min;
    private bool timerIsRunning;
    private readonly WaitForSeconds oneSec = new WaitForSeconds(1);

    public void StartTimer()
    {
        StopTimer();
        StartCoroutine(StartTimerRoutine(true));
    }

    private IEnumerator StartTimerRoutine(bool reset)
    {
        if (reset)
        {
            sec = 0;
            min = 0;
        }
        timerIsRunning = true;

        while (timerIsRunning)
        {
            yield return oneSec;

            if (AppManager.IsPaused)
                continue;

            sec++;
            if (sec >= 60)
            {
                sec = 0;
                min++;
            }

            timerText.text = $"{(min < 10 ? ($"0{min}") : min)}:{(sec < 10 ? ($"0{sec}") : sec)}";
        }
    }

    public void Unpause()
    {
        StartCoroutine(StartTimerRoutine(false));
	}

    public void StopTimer()
    {
        StopAllCoroutines();
        timerIsRunning = false;
    }

    public int GetCurrentTime => sec + min * 60;
}
