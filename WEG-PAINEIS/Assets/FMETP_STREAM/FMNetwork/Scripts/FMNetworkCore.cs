using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Threading;
using UnityEngine;

namespace FMSolution.FMNetwork
{
    public enum FMProtocol { UDP, TCP }
    public enum FMNetworkType { Server, Client, DataStream }
    public enum FMSendType
    {
        All = (byte)0,
        Server = (byte)1,
        Others = (byte)2,
        TargetIP = (byte)3
    }
    public enum FMNetworkSignal
    {
        none = (byte)0,
        handshake = (byte)93,
        close = (byte)94,
        serverDown = (byte)95
    }
    public enum FMAckSignal { none, ackRespone, ackReceived }
    public enum FMPacketDataType { rawByte = (byte)0, stringData = (byte)1, networkTransform = (byte)2, networkFunction = (byte)11 }

    public enum FMDataStreamType { Receiver, Sender }
    public enum FMUDPTransferType { Unicast, MultipleUnicast, Multicast, Broadcast }
    public enum FMUDPListenerType { Synchronous, Asynchronous }
    public enum FMTCPSocketType { TCPServer, TCPClient }
    public struct FMPacket
    {
        public byte[] SendByte;
        public string SkipIP;
        public FMSendType SendType;
        public string TargetIP;

        public bool Reliable;
        public UInt16 syncID;
    }

    public enum FMNetworkTransformSyncType
    {
        None = 0,
        All = 255,
        PositionOnly = 1,
        RotationOnly = 2,
        ScaleOnly = 3,
        PositionAndRotation = 4,
        PositionAndScale = 5,
        RotationAndScale = 6,
    }
    public struct FMNetworkTransformSyncData
    {
        public int viewID;
        public bool isOwner;
        public FMNetworkTransformSyncType syncType;
        public Vector3 position;
        public Quaternion rotation;
        public Vector3 localScale;
    }

    public static class FMNetworkCore
    {
        public static int SendBufferThresholdMin = 1024 * 8;
        public static int SendBufferThresholdMax = 1024 * 128;

        public static void EnqueuePacaket(byte[] inputSendByte, string inputTargetIP, FMSendType inputSendtype, bool inputReliable, ref ConcurrentQueue<FMPacket> _referenceQueue)
        {
            FMPacket _packet = new FMPacket();
            _packet.SendByte = inputSendByte;
            _packet.TargetIP = inputTargetIP;
            _packet.SendType = inputSendtype;
            _packet.Reliable = inputReliable;
            _referenceQueue.Enqueue(_packet);
        }

        public static int EnvironmentTickCountDelta(int currentMS, int lastMS)
        {
            if (currentMS < 0 && lastMS > 0) return Mathf.Abs(currentMS - int.MinValue) + (int.MaxValue - lastMS);
            return currentMS - lastMS;
        }

        public static byte[] CombineByteArrays(byte[] array1, byte[] array2)
        {
            byte[] result = new byte[array1.Length + array2.Length];
            Buffer.BlockCopy(array1, 0, result, 0, array1.Length);
            Buffer.BlockCopy(array2, 0, result, array1.Length, array2.Length);
            return result;
        }

        public class FMNetworkUDPSender : IDisposable
        {
            ~FMNetworkUDPSender() { Dispose(); }
            public virtual void Dispose() { }
            public virtual void Release() { }
            public virtual void Close() { Dispose(); }
            public virtual bool Open(string serverIP, int port) { return false; }
            public virtual void Send(byte[] inputRawData) { }
            public Action<byte[]> Callback;
            public bool Ready = false;
            public UInt16 Label = 1001;

            //public int Width = 0;
            //public int Height = 0;
            //public int Framerate = 0;
            //public int Bitrate = 0;


            //internal long _Encoding = 0;
            //internal bool Encoding
            //{
            //    get { return Interlocked.Read(ref _Encoding) == 1; }
            //    set { Interlocked.Exchange(ref _Encoding, Convert.ToInt64(value)); }
            //}

            //internal ConcurrentQueue<byte[]> AppendQueueInputYUV = new ConcurrentQueue<byte[]>();
            //internal ConcurrentQueue<byte[]> AppendQueueOutputVP8 = new ConcurrentQueue<byte[]>();
            ////internal bool Encoding = false;
            //internal int GetYUVCount() { return AppendQueueInputYUV.Count; }
            //internal byte[] GetTheLatestYUV()
            //{
            //    byte[] _result = null;
            //    while (AppendQueueInputYUV.TryDequeue(out byte[] _buffer)) _result = _buffer;
            //    return _result;
            //}
        }
    }


}
