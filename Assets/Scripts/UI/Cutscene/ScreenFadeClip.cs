using System;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[Serializable]
public class ScreenFadeBehaviour : PlayableBehaviour
{
    [Range(0f, 1f)]
    public float startAlpha = 0f;

    [Range(0f, 1f)]
    public float endAlpha = 1f;

    public AnimationCurve curve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    public float Evaluate(float normalizedTime)
    {
        normalizedTime = Mathf.Clamp01(normalizedTime);

        float curveValue = curve.Evaluate(normalizedTime);

        return Mathf.Lerp(startAlpha, endAlpha, curveValue);
    }
}

[Serializable]
public class ScreenFadeClip : PlayableAsset, ITimelineClipAsset
{
    public ScreenFadeBehaviour template = new ScreenFadeBehaviour();

    public ClipCaps clipCaps => ClipCaps.Blending;

    public override Playable CreatePlayable(PlayableGraph graph, GameObject owner)
    {
        return ScriptPlayable<ScreenFadeBehaviour>.Create(graph, template);
    }
}