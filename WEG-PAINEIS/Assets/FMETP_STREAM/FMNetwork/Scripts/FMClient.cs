using UnityEngine;
using System.Net.Sockets;
using System.Net;
using System;
using System.Text;
using System.Threading;
using System.Collections.Concurrent;
using System.Threading.Tasks;

namespace FMSolution.FMNetwork
{
    public class FMClient
    {
        public class FMClientComponent : MonoBehaviour
        {
            private int udpSendBufferSize = 1024 * 65; //max 65535
            private int udpReceiveBufferSize = 1024 * 512; //max 2147483647

            [HideInInspector] public FMNetworkManager Manager;

            [HideInInspector] public int ServerListenPort = 3333;
            [HideInInspector] public int ClientListenPort = 3334;

            public bool SupportMulticast = false;
            public string MulticastAddress = "239.255.255.255";

            [HideInInspector] public string ServerIP = "0,0,0,0";
            [HideInInspector] public string ClientIP = "0,0,0,0";

            public bool IsConnected = false;
            private long _foundServer = 0;
            private bool FoundServer
            {
                get { return Interlocked.Read(ref _foundServer) == 1; }
                set { Interlocked.Exchange(ref _foundServer, Convert.ToInt64(value)); }
            }

            public bool AutoNetworkDiscovery = true;
            public bool ForceBroadcast = false;

            private long _currentSeenTimeMS = 0;
            public int CurrentSeenTimeMS
            {
                get { return Convert.ToInt32(Interlocked.Read(ref _currentSeenTimeMS)); }
                set { Interlocked.Exchange(ref _currentSeenTimeMS, (long)value); }
            }
            private long _lastReceivedTimeMS = 0;
            public int LastReceivedTimeMS
            {
                get { return Convert.ToInt32(Interlocked.Read(ref _lastReceivedTimeMS)); }
                set { Interlocked.Exchange(ref _lastReceivedTimeMS, (long)value); }
            }
            private long _lastSentTimeMS = 0;
            public int LastSentTimeMS
            {
                get { return (int)Interlocked.Read(ref _lastSentTimeMS); }
                set { Interlocked.Exchange(ref _lastSentTimeMS, (long)value); }
            }

            [Header("[Experimental] for supported devices only")]
            public FMUDPListenerType UDPListenerType = FMUDPListenerType.Asynchronous;
            [Header("[Experimental] suggested for mobile")]
            public bool UseMainThreadSender = false;
            private ConcurrentQueue<FMPacket> _appendQueueSendPacket = new ConcurrentQueue<FMPacket>();
            private ConcurrentQueue<FMPacket> _appendQueueReceivedPacket = new ConcurrentQueue<FMPacket>();
            private ConcurrentQueue<byte[]> _appendQueueAck = new ConcurrentQueue<byte[]>();
            private ConcurrentQueue<FMPacket> _appendQueueRetryPacket = new ConcurrentQueue<FMPacket>();
            private ConcurrentQueue<FMPacket> _appendQueueMissingPacket = new ConcurrentQueue<FMPacket>();

            private int _getSyncID = 0;
            private uint syncIDMax = UInt16.MaxValue - 1024;
            public UInt16 getSyncID
            {
                get
                {
                    _getSyncID = Interlocked.Increment(ref _getSyncID);
                    if (_getSyncID >= syncIDMax) _getSyncID = Interlocked.Exchange(ref _getSyncID, 1);
                    return (UInt16)_getSyncID;
                }
            }

            private void EnqueueReceivedPacket(byte[] _receivedData)
            {
                FMPacket _packet = new FMPacket();
                _packet.SendByte = _receivedData;
                _appendQueueReceivedPacket.Enqueue(_packet);
            }

            public void Action_AddPacket(byte[] _byteData, FMSendType _type, FMPacketDataType _dataType, bool _reliable)
            {
                byte[] _sendByte = FMNetworkCore.CombineByteArrays(new byte[] { (byte)_dataType, (byte)_type, (byte)0, (byte)0 }, _byteData);
                FMNetworkCore.EnqueuePacaket(_sendByte, null, _type, _reliable, ref _appendQueueSendPacket);
            }
            public void Action_AddPacket(string _stringData, FMSendType _type, FMPacketDataType _dataType, bool _reliable)
            {
                byte[] _sendByte = FMNetworkCore.CombineByteArrays(new byte[] { (byte)_dataType, (byte)_type, (byte)0, (byte)0 }, Encoding.ASCII.GetBytes(_stringData));
                FMNetworkCore.EnqueuePacaket(_sendByte, null, _type, _reliable, ref _appendQueueSendPacket);
            }

            public void Action_AddPacket(byte[] _byteData, string _targetIP, FMPacketDataType _dataType, bool _reliable)
            {
                byte[] _ip = IPAddress.Parse(_targetIP).GetAddressBytes();
                byte[] _sendByte = FMNetworkCore.CombineByteArrays(new byte[] { (byte)_dataType, (byte)FMSendType.TargetIP, 0, 0, _ip[0], _ip[1], _ip[2], _ip[3] }, _byteData);
                FMNetworkCore.EnqueuePacaket(_sendByte, _targetIP, FMSendType.TargetIP, _reliable, ref _appendQueueSendPacket);
            }
            public void Action_AddPacket(string _stringData, string _targetIP, FMPacketDataType _dataType, bool _reliable)
            {
                byte[] _ip = IPAddress.Parse(_targetIP).GetAddressBytes();
                byte[] _sendByte = FMNetworkCore.CombineByteArrays(new byte[] { (byte)_dataType, (byte)FMSendType.TargetIP, 0, 0, _ip[0], _ip[1], _ip[2], _ip[3] }, Encoding.ASCII.GetBytes(_stringData));
                FMNetworkCore.EnqueuePacaket(_sendByte, _targetIP, FMSendType.TargetIP, _reliable, ref _appendQueueSendPacket);
            }

            private long _stop = 0;
            private bool stop
            {
                get { return Interlocked.Read(ref _stop) == 1; }
                set { Interlocked.Exchange(ref _stop, Convert.ToInt64(value)); }
            }
            private long _destroy = 0;
            private bool destroy
            {
                get { return Interlocked.Read(ref _destroy) == 1; }
                set { Interlocked.Exchange(ref _destroy, Convert.ToInt64(value)); }
            }

            private void Start() { StartAll(); }
            public void Action_StartClient() { NetworkClientStartAsync(); }

            private UdpClient clientSender;
            private UdpClient clientListener;
            private IPEndPoint serverEp;

            private void InitializeClientListener()
            {
                clientListener = new UdpClient(ClientListenPort);
                clientListener.Client.SendBufferSize = udpSendBufferSize;
                clientListener.Client.ReceiveBufferSize = udpReceiveBufferSize;
                clientListener.Client.ReceiveTimeout = 2000;
                //clientListener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);

                if (SupportMulticast)
                {
                    //enable multicast option
                    clientListener.MulticastLoopback = true;
                    clientListener.JoinMulticastGroup(IPAddress.Parse(MulticastAddress));
                }

                serverEp = new IPEndPoint(IPAddress.Any, ClientListenPort);
            }

            private void UdpClientReceiver(byte[] inputReceivedData, IPEndPoint inputServerEndPoint)
            {
                //=======================Decode Data=======================
                LastReceivedTimeMS = Environment.TickCount;
                int _receivedDataLength = inputReceivedData.Length;
                if (!FoundServer)
                {
                    //looking for server and handshake
                    if (AutoNetworkDiscovery)
                    {
                        if (_receivedDataLength == 1)
                        {
                            //Received Auto Network Discovery signal from Server
                            if (inputReceivedData[0] == 93)
                            {
                                ServerIP = inputServerEndPoint.Address.ToString();
                                FoundServer = true;

                                //handshaking signal
                                SendHandShaking(new IPEndPoint(IPAddress.Parse(ServerIP), ServerListenPort));
                                EnqueueReceivedPacket(inputReceivedData);
                            }
                        }
                    }
                    else
                    {
                        //Any response from server will be consider as handshake
                        if (ServerIP == inputServerEndPoint.Address.ToString())
                        {
                            FoundServer = true;

                            //handshaking signal
                            SendHandShaking(new IPEndPoint(IPAddress.Parse(ServerIP), ServerListenPort));
                            EnqueueReceivedPacket(inputReceivedData);
                        }
                    }
                }
                else
                {
                    if (_receivedDataLength == 1)
                    {
                        //Received Close() command from Server
                        if (inputReceivedData[0] == 94)
                        {
                            destroy = true;
                            stop = true;
                        }
                        else if (inputReceivedData[0] == 95)
                        {
                            //Down server...
                            FoundServer = false;
                        }
                    }
                }

                UInt16 _verifiedAckID = 0;
                if (_receivedDataLength > 4)
                {
                    EnqueueReceivedPacket(inputReceivedData);

                    //ack send queue
                    if (inputReceivedData[2] != 0 && inputReceivedData[3] != 0)
                    {
                        _appendQueueAck.Enqueue(new byte[] { inputReceivedData[2], inputReceivedData[3] });
                    }
                }
                else if (_receivedDataLength <= 2)
                {
                    //ack received
                    if (_appendQueueRetryPacket.Count > 0)
                    {
                        if (_receivedDataLength == 2) _verifiedAckID = BitConverter.ToUInt16(inputReceivedData, 0);

                        bool _completed = false;
                        if (_verifiedAckID == 0)
                        {
                            //Debug.LogError("confirmed AckID");
                            _completed = true;
                        }
                        while (!_completed)
                        {
                            if (_appendQueueRetryPacket.Count <= 0)
                            {
                                //complete when there is no retry packet to check
                                _completed = true;
                            }
                            else
                            {
                                if (_appendQueueRetryPacket.TryDequeue(out FMPacket retryPacket))
                                {
                                    if (retryPacket.syncID == _verifiedAckID)
                                    {
                                        //found matching packet, confirmed
                                        _completed = true;
                                    }
                                    else
                                    {
                                        _appendQueueMissingPacket.Enqueue(retryPacket);
                                    }
                                }
                            }

                        }
                    }
                }
                //=======================Decode Data=======================
            }

            private async void ClientReceiverAsync()
            {
                FMUDPListenerType _udpListenerType = UDPListenerType;
                await Task.Run(async () =>
                {
                    while (!stoppedOrCancelled())
                    {
                        try
                        {
                            if (clientListener == null) InitializeClientListener();
                            if (_udpListenerType == FMUDPListenerType.Synchronous)
                            {
                                await FMCoreTools.AsyncTask.Delay(1);
                                while (!stoppedOrCancelled() && clientListener.Client.Poll(100, SelectMode.SelectRead))
                                {
                                    while (!stoppedOrCancelled() && clientListener.Client.Available > 0)
                                    {
                                        byte[] _receivedData = clientListener.Receive(ref serverEp);
                                        if (!stoppedOrCancelled()) UdpClientReceiver(_receivedData, serverEp);
                                    }
                                }
                            }
                            else if (_udpListenerType == FMUDPListenerType.Asynchronous)
                            {
                                UdpReceiveResult _result = await clientListener.ReceiveAsync();
                                if (!stoppedOrCancelled()) UdpClientReceiver(_result.Buffer, _result.RemoteEndPoint);
                            }
                        }
                        catch
                        {
                            if (clientListener != null) clientListener.Close(); clientListener = null;
                        }
                    }
                });
            }

            private int connectionThreshold = 10000;//10sec
            private async void NetworkClientStartAsync()
            {
                CurrentSeenTimeMS = Environment.TickCount;
                LastSentTimeMS = LastReceivedTimeMS = CurrentSeenTimeMS > 0 ? (CurrentSeenTimeMS - connectionThreshold) : (int.MaxValue - connectionThreshold);

                stop = false;
                await FMCoreTools.AsyncTask.Yield();

                if (cancellationTokenSource_global.IsCancellationRequested) return;
                ClientReceiverAsync();

                //try sending handshaking to reach server as fast as possible, after client listener initialised
                SendHandShaking(new IPEndPoint(IPAddress.Parse(Manager.ReadBroadcastAddress), ServerListenPort));

                ClientSenderAsync();

                //processing
                while (!stoppedOrCancelled())
                {
                    CurrentSeenTimeMS = Environment.TickCount;

                    #region Check Connection Status
                    bool _connected = false;
                    if (FoundServer) _connected = FMNetworkCore.EnvironmentTickCountDelta(CurrentSeenTimeMS, LastReceivedTimeMS) < connectionThreshold;
                    if (IsConnected != _connected)
                    {
                        if (_connected)
                        {
                            Manager.OnFoundServer(ServerIP);
                        }
                        else
                        {
                            Manager.OnLostServer(ServerIP);

                            _appendQueueSendPacket = new ConcurrentQueue<FMPacket>();
                            _appendQueueReceivedPacket = new ConcurrentQueue<FMPacket>();

                            _appendQueueAck = new ConcurrentQueue<byte[]>();
                            _appendQueueRetryPacket = new ConcurrentQueue<FMPacket>();
                            _appendQueueMissingPacket = new ConcurrentQueue<FMPacket>();
                        }
                        IsConnected = _connected;
                    }
                    #endregion

                    while (_appendQueueReceivedPacket.Count > 0)
                    {
                        ReceivedCount = _appendQueueReceivedPacket.Count;
                        if (_appendQueueReceivedPacket.TryDequeue(out FMPacket _packet))
                        {
                            if (Manager != null)
                            {
                                byte[] _receivedData = _packet.SendByte;
                                if (_receivedData.Length > 4)
                                {
                                    byte[] _meta = new byte[] { _receivedData[0], _receivedData[1] };
                                    byte[] _data = new byte[_receivedData.Length - 4];
                                    Buffer.BlockCopy(_receivedData, 4, _data, 0, _data.Length);

                                    //process received data>> byte data: 0, string msg: 1, network object data: 2
                                    switch (_meta[0])
                                    {
                                        case 0: Manager.OnReceivedByteDataEvent.Invoke(_data); break;
                                        case 1: Manager.OnReceivedStringDataEvent.Invoke(Encoding.ASCII.GetString(_data)); break;
                                        case 2: Manager.OnReceivedNetworkTransform(_data); break;
                                        case 11:
                                            try
                                            {
                                                FMNetworkFunction _fmfunction = JsonUtility.FromJson<FMNetworkFunction>(Encoding.ASCII.GetString(_data));
                                                if (_fmfunction != null) Manager.OnReceivedNetworkFunction(_fmfunction);
                                            }
                                            catch { }
                                            break;
                                    }
                                }
                                Manager.GetRawReceivedData.Invoke(_receivedData);
                            }
                        }
                    }
                    await FMCoreTools.AsyncTask.Delay(1);
                    await FMCoreTools.AsyncTask.Yield();
                }

                while (!destroy && !cancellationTokenSource_global.IsCancellationRequested)
                {
                    await FMCoreTools.AsyncTask.Delay(1);
                    await FMCoreTools.AsyncTask.Yield();
                }
                if (destroy)
                {
                    StopAll();
                    await FMCoreTools.AsyncTask.Yield();
                    Manager.Action_Close();
                }
            }

            private async void ClientSenderAsync()
            {
                if (UseMainThreadSender)
                {
                    while (!stoppedOrCancelled())
                    {
                        await FMCoreTools.AsyncTask.Delay(1);
                        await FMCoreTools.AsyncTask.Yield();
                        Sender();
                    }
                }
                else
                {
                    await Task.Run(async () =>
                    {
                        try
                        {
                            while (!stoppedOrCancelled())
                            {
                                Sender();
                                await FMCoreTools.AsyncTask.Delay(1);
                            }
                        }
                        catch { }
                    });
                }
            }

            public int ReceivedCount = 0;
            private void SendHandShaking(IPEndPoint ipEndPoint)
            {
                if (clientSender == null) InitializeClientSender();
                try { clientSender.Send(new byte[] { (byte)FMNetworkSignal.handshake }, 1, ipEndPoint); }
                catch { if (clientSender != null) clientSender.Close(); clientSender = null; }
            }

            private void InitializeClientSender()
            {
                clientSender = new UdpClient();
                clientSender.Client.SendBufferSize = udpSendBufferSize;
                clientSender.Client.ReceiveBufferSize = udpReceiveBufferSize;
                clientSender.Client.SendTimeout = 500;
                clientSender.EnableBroadcast = true;
            }
            private void Sender()
            {
                try
                {
                    if (clientSender == null) InitializeClientSender();
                    if (FoundServer == false && AutoNetworkDiscovery)
                    {
                        if (FMNetworkCore.EnvironmentTickCountDelta(CurrentSeenTimeMS, LastSentTimeMS) > 2000)
                        {
                            //broadcast
                            SendHandShaking(new IPEndPoint(IPAddress.Parse(Manager.ReadBroadcastAddress), ServerListenPort));
                            LastSentTimeMS = Environment.TickCount;
                        }
                    }
                    else
                    {
                        //send to server ip only
                        if (_appendQueueSendPacket.Count > 0 || _appendQueueAck.Count > 0 || _appendQueueMissingPacket.Count > 0)
                        {
                            bool _sent = false;

                            //send queuedAck
                            int _ackCount = 0;
                            while (_appendQueueAck.Count > 0 && _ackCount < 100)
                            {
                                _ackCount++;
                                if (_appendQueueAck.TryDequeue(out byte[] _ackBytes))
                                {
                                    if (SendPacket(_ackBytes)) _sent = true;
                                }
                            }

                            //limit 30 packet sent in each frame, solved overhead issue on receiver
                            int _sendCount = 0;
                            while (_appendQueueSendPacket.Count > 0 && _sendCount < 100)
                            {
                                _sendCount++;
                                if (_appendQueueSendPacket.TryDequeue(out FMPacket _packet))
                                {
                                    if (SendPacket(_packet)) _sent = true;
                                }
                            }

                            int _missingCount = 0;
                            while (_appendQueueMissingPacket.Count > 0 && _missingCount < 100)
                            {
                                _missingCount++;
                                if (_appendQueueMissingPacket.TryDequeue(out FMPacket _missingPacket))
                                {
                                    _missingPacket.Reliable = true;
                                    SendPacket(_missingPacket);
                                }
                            }
                            //sendBufferThreshold = _missingCount > 0 ? FMNetworkCore.SendBufferThresholdMin : FMNetworkCore.SendBufferThresholdMax;

                            if (_sent) LastSentTimeMS = Environment.TickCount;
                        }
                        else
                        {
                            if (FMNetworkCore.EnvironmentTickCountDelta(CurrentSeenTimeMS, LastSentTimeMS) > 2000)
                            {
                                //check connection: minimum 2000ms
                                SendHandShaking(new IPEndPoint(ForceBroadcast ? IPAddress.Parse(Manager.ReadBroadcastAddress) : IPAddress.Parse(ServerIP), ServerListenPort));
                                LastSentTimeMS = Environment.TickCount;
                            }
                        }
                    }
                }
                catch
                {
                    //DebugLog("client sender timeout: " + socketException.ToString());
                    if (clientSender != null) clientSender.Close(); clientSender = null;
                }
            }

            //private int sendBufferSize = 0;
            //private int sendBufferThreshold = 1024 * 128;

            private bool SendPacket(byte[] _bytes)
            {
                bool _sent = false;
                try
                {
                    clientSender.Send(_bytes, _bytes.Length, new IPEndPoint(ForceBroadcast ? IPAddress.Parse(Manager.ReadBroadcastAddress) : IPAddress.Parse(ServerIP), ServerListenPort));
                    _sent = true;
                }
                catch
                {
                    if (clientSender != null) clientSender.Close(); clientSender = null;
                }
                return _sent;
            }
            private bool SendPacket(FMPacket _packet)
            {
                bool _sent = false;
                //sendBufferSize += _packet.SendByte.Length;
                //if (sendBufferSize > sendBufferThreshold)
                //{
                //    sendBufferSize = 0;
                //    GC.Collect();
                //    //System.Threading.Thread.Sleep(1);
                //}

                if (_packet.Reliable)
                {
                    _packet.syncID = getSyncID;
                    Buffer.BlockCopy(BitConverter.GetBytes(_packet.syncID), 0, _packet.SendByte, 2, 2);
                }

                if (!ForceBroadcast)
                {
                    //default mode, non-broadcasting
                    clientSender.Send(_packet.SendByte, _packet.SendByte.Length, new IPEndPoint(IPAddress.Parse(ServerIP), ServerListenPort));
                    _sent = true;
                }
                else
                {
                    //broadcasting mode for multiple servers..etc
                    if (_packet.SendType == FMSendType.TargetIP)
                    {
                        //ignore broadcast, if you have a target IP
                        clientSender.Send(_packet.SendByte, _packet.SendByte.Length, new IPEndPoint(IPAddress.Parse(_packet.TargetIP), ServerListenPort));
                        if (_packet.TargetIP == ServerIP) _sent = true;
                    }
                    else
                    {
                        _packet.SendType = FMSendType.Server;
                        _packet.SendByte[1] = 1;//when broadcast mode enabled, force the send type to server(SendByte[1] = 1), then it won't send twice to others

                        clientSender.Send(_packet.SendByte, _packet.SendByte.Length, new IPEndPoint(IPAddress.Parse(Manager.ReadBroadcastAddress), ServerListenPort));
                        _sent = true;
                    }

                    if (FMNetworkCore.EnvironmentTickCountDelta(CurrentSeenTimeMS, LastSentTimeMS) > 2000)
                    {
                        //check connection: minimum 2000ms
                        SendHandShaking(new IPEndPoint(IPAddress.Parse(Manager.ReadBroadcastAddress), ServerListenPort));
                        _sent = true;
                    }
                }

                //buffer retry... check ack later
                if (_packet.Reliable) _appendQueueRetryPacket.Enqueue(_packet);

                return _sent;
            }

            public bool ShowLog { get { return Manager.ShowLog; } }
            public void DebugLog(string _value) { if (ShowLog) Debug.Log(_value); }

            private CancellationTokenSource cancellationTokenSource_global;
            private bool stoppedOrCancelled() { return stop || cancellationTokenSource_global.IsCancellationRequested; }
            private void StopAllAsync() { if (cancellationTokenSource_global != null) cancellationTokenSource_global.Cancel(); }

            private void OnApplicationQuit() { StopAll(); }
            private void OnDisable() { StopAll(); }
            private void OnDestroy() { StopAll(); }
            private void OnEnable() { StartAll(100); }

#if !UNITY_EDITOR && (UNITY_IOS || UNITY_ANDROID || WINDOWS_UWP)
            private bool isPaused = false;
            private bool isPaused_old = false;
            private long _needResetFromPaused = 0;
            private bool needResetFromPaused
            {
                get { return Interlocked.Read(ref _needResetFromPaused) == 1; }
                set { Interlocked.Exchange(ref _needResetFromPaused, Convert.ToInt64(value)); }
            }
            //try fixing Android/Mobile connection issue after a pause...
            //some devices will trigger OnApplicationPause only, when some devices will trigger both...etc
            private void ResetFromPause()
            {
                if (!needResetFromPaused) return;
                needResetFromPaused = false;

                StopAll();
                StartAll(100);
            }
            private void OnApplicationPause(bool pause)
            {
                if (!initialised) return; //ignore it if not initialised yet

                isPaused_old = isPaused;
                isPaused = pause;
                if (isPaused && !isPaused_old) needResetFromPaused = true;
                if (!isPaused && isPaused_old) ResetFromPause();
            }
            private void OnApplicationFocus(bool focus)
            {
                if (!initialised) return; //ignore it if not initialised yet

                isPaused_old = isPaused;
                isPaused = !focus;
                if (isPaused && !isPaused_old) needResetFromPaused = true;
                if (!isPaused && isPaused_old) ResetFromPause();
            }
#endif

            private long _initialised = 0;
            private bool initialised
            {
                get { return Interlocked.Read(ref _initialised) == 1; }
                set { Interlocked.Exchange(ref _initialised, Convert.ToInt64(value)); }
            }

            private async void StartAllDelayAsync(int inputDelayMS = 20)
            {
                await FMCoreTools.AsyncTask.Delay(inputDelayMS);
                if (!cancellationTokenSource_global.IsCancellationRequested) StartAll();
            }

            private void StartAll(int inputDelayMS = 0)
            {
                cancellationTokenSource_global = new CancellationTokenSource();

                if (inputDelayMS > 0f)
                {
                    StartAllDelayAsync(inputDelayMS);
                    return;
                }

                if (initialised) return;
                initialised = true;

                stop = false;
                destroy = false;
                Action_StartClient();
            }

            private void StopAll()
            {
                initialised = false;
                if (stop)
                {
                    StopAllAsync();
                    return;
                }

                //try sending disconnect signal 94 as possible, before destroy
                if (IsConnected && FoundServer)
                {
                    //send status "closed" in background before end...
                    SendClientClosedAsync(ServerIP, ServerListenPort);

                    if (clientSender != null)
                    {
                        try { clientSender.Close(); }
                        catch (Exception e) { DebugLog(e.Message); }
                        clientSender = null;
                    }

                    Manager.OnLostServer(ServerIP);
                }

                if (clientListener != null)
                {
                    try
                    {
                        if (SupportMulticast) clientListener.DropMulticastGroup(IPAddress.Parse(MulticastAddress));
                        clientListener.Close();
                    }
                    catch (Exception e) { DebugLog(e.Message); }
                    clientListener = null;
                }

                stop = true;
                IsConnected = false;
                FoundServer = false;
                StopAllAsync();

                _appendQueueSendPacket = new ConcurrentQueue<FMPacket>();
                _appendQueueReceivedPacket = new ConcurrentQueue<FMPacket>();
            }

            private async void SendClientClosedAsync(string IP, int Port)
            {
                await FMCoreTools.AsyncTask.Yield();
                UdpClient _clientClose = new UdpClient();
                try
                {
                    _clientClose.Client.SendBufferSize = udpSendBufferSize;
                    _clientClose.Client.ReceiveBufferSize = udpReceiveBufferSize;
                    _clientClose.Client.SendTimeout = 500;
                    _clientClose.EnableBroadcast = true;

                    byte[] _byte = new byte[] { (byte)FMNetworkSignal.close };
                    await _clientClose.SendAsync(_byte, _byte.Length, new IPEndPoint(IPAddress.Parse(IP), Port));
                }
                catch { }
            }
        }
    }
}