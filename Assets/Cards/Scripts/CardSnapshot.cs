using System;
using Unity.Netcode;
using Unity.Collections;

[Serializable]
public struct CardSnapshot : INetworkSerializable
{
    public FixedString128Bytes cardName;
    public FixedString128Bytes instanceId;
    public bool isInfected;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref cardName);
        serializer.SerializeValue(ref instanceId);
        serializer.SerializeValue(ref isInfected);
    }
}
