using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class Shield : NetworkBehaviour, IDamagable
{
    Renderer _renderer;
    [SerializeField] AnimationCurve _DisplacementCurve;
    [SerializeField] float _DisplacementMagnitude;
    [SerializeField] float _LerpSpeed;
    [SerializeField] float _DisolveSpeed;
    
    [SerializeField] float _baseHealth = 80f;
    
    NetworkVariable<float> _health = new NetworkVariable<float>(0);
    NetworkVariable<bool>  _activated = new NetworkVariable<bool>(false);
    [SerializeField] SphereCollider _collider;
    
    [SerializeField] AudioSource _audioSource;
    [SerializeField] AudioClip _shieldEnabledSFX;
    [SerializeField] AudioClip _shieldDisabledSFX;
    
    
    Coroutine _disolveCoroutine;
    
    void Start()
    {
        _renderer = GetComponent<Renderer>();
        _collider = GetComponent<SphereCollider>();
        _collider.enabled = false;
    }

    [Rpc(SendTo.Everyone)]
    public void SetSizeRpc(float scaleX, float scaleY)
    {
        transform.localPosition = Vector3.zero + new Vector3(0, 0.6f * scaleY, 0);
        transform.localScale *= scaleX;
    }
    
    public void HitShield(Vector3 hitPos)
    {
        _renderer.material.SetVector("_HitPos", hitPos);
        StopAllCoroutines();
        StartCoroutine(Coroutine_HitDisplacement());
    }
    
    [Rpc(SendTo.Everyone)]
    public void EnableShieldRpc()
    {
        if (_activated.Value) return;
        if (IsServer)
        {
            _activated.Value = true;
            _health.Value = _baseHealth;
        }
        if (_disolveCoroutine != null)
        {
            StopCoroutine(_disolveCoroutine);
        }
        _disolveCoroutine = StartCoroutine(Coroutine_DisolveShield(0f));
        _collider.enabled = true;
        _audioSource.PlayOneShot(_shieldEnabledSFX);
    }

    [Rpc(SendTo.Everyone)]
    public void DisableShieldRpc()
    {
        if (!_activated.Value) return;
        if  (IsServer)
            _activated.Value = false;
        if (_disolveCoroutine != null)
        {
            StopCoroutine(_disolveCoroutine);
        }
        _disolveCoroutine = StartCoroutine(Coroutine_DisolveShield(1f));
        _collider.enabled = false;
        _audioSource.PlayOneShot(_shieldDisabledSFX);
    }
    
    IEnumerator Coroutine_HitDisplacement()
    {
        float lerp = 0;
        while (lerp < 1)
        {
            _renderer.material.SetFloat("_DisplacementStrength", _DisplacementCurve.Evaluate(lerp) * _DisplacementMagnitude);
            lerp += Time.deltaTime*_LerpSpeed;
            yield return null;
        }
    }

    IEnumerator Coroutine_DisolveShield(float target)
    {
        float start = _renderer.material.GetFloat("_Disolve");
        float lerp = 0;
        while (lerp < 1)
        {
            _renderer.material.SetFloat("_Disolve", Mathf.Lerp(start,target,lerp));
            lerp += Time.deltaTime * _DisolveSpeed;
            yield return null;
        }
    }


    public bool TakeDamage(float damage, bool armorBreak = false)
    {
        if (!_activated.Value) return false;
        _health.Value -= damage;
        if (_health.Value <= 0)
        {
            DisableShieldRpc();
            return false;
        }
        return false;
    }

    public bool IsAlive()
    {
        return _activated.Value;
    }

    public GameObject GetGameObject()
    {
        return this.gameObject;
    }

    public ulong GetNetworkId()
    {
        return GetComponent<NetworkObject>().NetworkObjectId;
    }
}
