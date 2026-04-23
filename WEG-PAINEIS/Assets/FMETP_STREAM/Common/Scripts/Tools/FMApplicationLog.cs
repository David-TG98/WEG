using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FMSolution
{
    public class FMApplicationLog : MonoBehaviour
    {
        [SerializeField] private Text text_log;
        [SerializeField] private TextMeshProUGUI text_log_tm;
        [SerializeField] private bool ignoreWarning = true;
        [SerializeField] private bool quitByEscapeKey = true;

        private uint qsize = 15;  // number of messages to keep
        private Queue queuedLogs = new Queue();

        private void Start()
        {
            Debug.Log("Started up logging.");
        }

        private void OnEnable()
        {
            Application.logMessageReceived += HandleLog;
        }

        private void OnDisable()
        {
            Application.logMessageReceived -= HandleLog;
        }

        private void HandleLog(string logString, string stackTrace, LogType type)
        {
            if (ignoreWarning && type == LogType.Warning) return;
            queuedLogs.Enqueue("[" + type + "] : " + logString);
            if (type == LogType.Exception) queuedLogs.Enqueue(stackTrace);
            while (queuedLogs.Count > qsize) queuedLogs.Dequeue();
        }


        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && quitByEscapeKey) Application.Quit(); 
            if (text_log != null) text_log.text = ("\n" + string.Join("\n", queuedLogs.ToArray()));
            if (text_log_tm != null) text_log_tm.text = ("\n" + string.Join("\n", queuedLogs.ToArray()));
        }

        //private void OnGUI()
        //{
        //    GUILayout.BeginArea(new Rect(Screen.width - 400, 0, 400, Screen.height));
        //    GUILayout.Label("\n" + string.Join("\n", queuedLogs.ToArray()));
        //    GUILayout.EndArea();
        //}
    }
}