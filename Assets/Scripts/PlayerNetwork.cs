using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerNetwork : NetworkBehaviour
{
    [SerializeField] private Transform spawnedObjectPrefab;

    private Transform spawnedObjectTransform;

    private NetworkVariable<MyCustomData> randomData = new NetworkVariable<MyCustomData>
        (new MyCustomData()
        {
            intData = 56,
            boolData = true,
            message = "Hello"
        },
        NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public struct MyCustomData : INetworkSerializable
    {
        public int intData;
        public bool boolData;
        public FixedString128Bytes message;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref intData);
            serializer.SerializeValue(ref boolData);
            serializer.SerializeValue(ref message);
        }
    }

    public override void OnNetworkSpawn()
    {
        randomData.OnValueChanged += (previousValue, newValue) =>
        {
            Debug.Log($"OwnerClientId:{OwnerClientId}; intData: {newValue.intData}; boolData: {newValue.boolData}; message:{newValue.message}");
        };
    }

    private void Update()
    {
        if (!IsOwner) return;

        if (Keyboard.current.tKey.wasPressedThisFrame)
        {
            spawnedObjectTransform = Instantiate(spawnedObjectPrefab);
            spawnedObjectTransform.GetComponent<NetworkObject>().Spawn(true);

            TestServerRpc(new ServerRpcParams());
            TestClientRpc(new ClientRpcParams { Send = new ClientRpcSendParams { TargetClientIds = new List<ulong> { 1 } } });

            randomData.Value = new MyCustomData()
            {
                intData = Random.Range(0, 100),
                boolData = System.Convert.ToBoolean(Random.Range(0, 2)),
                message = "Hello"
            };
        }

        if (Keyboard.current.yKey.wasPressedThisFrame)
        {
            spawnedObjectTransform.GetComponent<NetworkObject>().Despawn(true);
        }

        Vector3 moveDir = Vector3.zero;

        if (Keyboard.current.wKey.isPressed) moveDir.z = +1;
        if (Keyboard.current.sKey.isPressed) moveDir.z = -1;
        if (Keyboard.current.aKey.isPressed) moveDir.x = -1;
        if (Keyboard.current.dKey.isPressed) moveDir.x = +1;

        float moveSpeed = 3f;
        transform.position += moveSpeed * Time.deltaTime * moveDir;
    }

    [ServerRpc]
    private void TestServerRpc(ServerRpcParams serverRpcParams)
    {
        Debug.Log($"TestServerRpc {OwnerClientId}; {serverRpcParams.Receive.SenderClientId}");
    }

    [ClientRpc]
    private void TestClientRpc(ClientRpcParams clientRpcParams)
    {
        Debug.Log($"TestClientRpc");
    }
}
