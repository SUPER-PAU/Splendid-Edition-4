using System.Collections;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

public class PlayerNameplate : NetworkBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Transform followTarget;
    [SerializeField] private Vector3 offset = new Vector3(0, 2f, 0);

    public Camera cam;
    private NetworkPlayerObj networkData;

    private void Awake()
    {
        networkData = GetComponentInParent<NetworkPlayerObj>();
    }

    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            gameObject.SetActive(false);
            return;
        }

        StartCoroutine(AssignCam());
        nameText.text = networkData.LinkedPlayerManager.PlayerName.Value.ToString();

        networkData.LinkedPlayerManager.PlayerName.OnValueChanged += OnNameChanged;
    }

    private IEnumerator AssignCam()
    {
        yield return new WaitForSeconds(2f);
        cam = Camera.main;
    }

    public override void OnDestroy()
    {
        if (networkData != null)
            networkData.LinkedPlayerManager.PlayerName.OnValueChanged -= OnNameChanged;
        base.OnDestroy();
    }

    private void LateUpdate()
    {
        if (cam == null) return;

        transform.position = followTarget.position + offset;
        transform.forward = cam.transform.forward;
    }

    private void OnNameChanged(FixedString32Bytes oldName, FixedString32Bytes newName)
    {
        nameText.text = newName.ToString();
    }
}