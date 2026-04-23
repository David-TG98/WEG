using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using FMSolution.FMWebSocket;
using UnityEngine.Events;

namespace FMSolution.FMWebSocket
{
    public class FMWebSocketView_debug : MonoBehaviour
    {
        [Header("[ Press Keyboard \"R\" to debug ownership ]")]
        [SerializeField] private FMWebSocketView networkView;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                if (networkView.IsOwner)
                {
                    networkView.RPC_SEND(this, () => RPC_DebugTimestamp(Time.realtimeSinceStartup), FMWebSocketSendType.All);
                }
            }
        }
        
        public void RPC_DebugTimestamp(float inputTimestamp)
        {
            Debug.Log($@"FMWebSocketView_debug -> isOwner ? {(networkView.IsOwner ? "(True)" : "(False)")} | view id: {networkView.GetViewID()} -> timestamp: {inputTimestamp}");
        }
    }
}