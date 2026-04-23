using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using UnityEngine.UI;

namespace FMSolution.FMDesktop
{
    public class FMDesktopManager : MonoBehaviour
    {
        public static FMDesktopManager instance;
        private void Awake()
        {
            if (instance != null)
            {
                if (instance != this) Destroy(this);
            }
            instance = this;
        }

        [SerializeField] private int monitorCount = -1;
        public int GetMonitorCount()
        {
            if (monitorCount < 0) monitorCount = FMDesktopCore.GetMonitorCount();
            return monitorCount;
        }

        public FMDesktop[] FMDesktops;

        [SerializeField] private bool initialised = false;
        public bool IsReady() { return initialised; }


        private void Update()
        {
            if (!initialised || stoppedOrCancelled()) return;
        }

        public FMDesktop GetDesktop(int displayIndex)
        {
            if (!initialised || stoppedOrCancelled()) return null;
            return FMDesktops[displayIndex];
        }

        private void OnEnable() { StartAll(100); }
        private void OnDisable() { StopAll(); }
        private void OnDestroy() { StopAll(); }
        private void OnApplicationQuit() { StopAll(); }
        private bool stop = false;
        private CancellationTokenSource cancellationTokenSource_global;
        private bool stoppedOrCancelled() { return stop || cancellationTokenSource_global.IsCancellationRequested; }
        private void StopAllAsync()
        {
            if (cancellationTokenSource_global != null)
            {
                if (!cancellationTokenSource_global.IsCancellationRequested) cancellationTokenSource_global.Cancel();
            }
        }

        private async void CheckerAsync()
        {
            while (!stoppedOrCancelled())
            {
                bool _foundUpdates = false;

                if (!stoppedOrCancelled())
                {
                    for (int i = 0; i < monitorCount; i++)
                    {
                        if (FMDesktops[i].UpdateNextFrame) FMDesktops[i].RequestUpdate(true);//local debug
                        if (await FMDesktops[i].UpdateFrameTask()) _foundUpdates = true; ;
                    }
                }

                await FMCoreTools.AsyncTask.Delay(1);
                //if (_foundUpdates) await FMCoreTools.AsyncTask.Yield();
            }
        }

        private async void StartAll(int delayMS)
        {
            await FMCoreTools.AsyncTask.Delay(delayMS);
            stop = false;
            cancellationTokenSource_global = new CancellationTokenSource();

            monitorCount = FMDesktopCore.GetMonitorCount();
            FMDesktops = new FMDesktop[monitorCount];
            for (int i = 0; i < FMDesktops.Length; i++)
            {
                FMDesktops[i] = new FMDesktop(i, false, false);
            }

            CheckerAsync();
            initialised = true;
        }

        private void StopAll()
        {
            stop = true;
            StopAllAsync();
            initialised = false;

            for (int i = 0; i < FMDesktops.Length; i++) { FMDesktops[i].Close(); }
            FMDesktops = new FMDesktop[0];

            GC.Collect();
        }

    }
}
