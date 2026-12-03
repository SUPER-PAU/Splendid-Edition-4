using System.Collections;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Experimental.GlobalIllumination;
using UnityEngine.SceneManagement;

public class CharacterSkinManager : MonoBehaviour
{
    [SerializeField] private SkinnedMeshRenderer bodyRenderer;
    private MaterialPropertyBlock mpb;
    
    public bool usingAnimation = false;
    public bool switchOnStart = false;

    public void Awake()
    {
        mpb = new MaterialPropertyBlock();
    }

    public void OnEnable()
    {
        if (mpb == null)
            mpb = new MaterialPropertyBlock();
        
        if (CurrentLocationManager.Instance != null && !switchOnStart)
            return;
        
        StartCoroutine(WaitForPlayerManger());
    }
    
    IEnumerator WaitForPlayerManger()
    {
        while (PlayerManager.Local == null)
            yield return new WaitForSeconds(0.1f);
        
        if (SceneManager.GetActiveScene().name == "WorkShop")
            yield return new WaitForSeconds(0.1f);
        
        SetSkin(PlayerManager.Local.skinId.Value);
        SetEmission(PlayerManager.Local.playerColor.Value, 1f);
    }

    public void Init(PlayerManager playerManager)
    {
        SetSkin(playerManager.skinId.Value);
        SetEmission(playerManager.playerColor.Value, 1f);
    }
    
    public void SetSkin(int index)
    {
        if (index < 0 || index >= SkinsDatabase.Instance.skins.Count)
            return;

        CharacterSkin skin = SkinsDatabase.Instance.skins[index];

        bodyRenderer.sharedMesh = usingAnimation ? skin.animationMesh : skin.mesh;
        Debug.Log("Set material: " + skin.materials[0]);
        Debug.Log("Prev mat: " + bodyRenderer.materials[0]);
        
        Material[] mats = bodyRenderer.materials;
        mats[0] = skin.materials[0];
        bodyRenderer.materials = mats;
    }

    public CharacterSkin GetSkin(int index)
    {
        return SkinsDatabase.Instance.skins[index];
    }
    
    public void SetEmission(Color emissionColor, float intensity = 1.0f)
    {
        bodyRenderer.GetPropertyBlock(mpb, 1);
        mpb.SetColor("_EmissionColor", emissionColor * intensity);
        bodyRenderer.SetPropertyBlock(mpb, 1);
    }

    public void SetColor(Color baseColor)
    {
        bodyRenderer.GetPropertyBlock(mpb, 0);
        mpb.SetColor("_Color", baseColor);
        bodyRenderer.SetPropertyBlock(mpb, 0);
    }
}

