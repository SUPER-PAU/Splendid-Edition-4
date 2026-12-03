using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;

[TrackClipType(typeof(ScreenFadeClip))]
[TrackBindingType(typeof(ScreenFadeController))]
[TrackColor(0f, 0f, 0f)]
public class ScreenFadeTrack : TrackAsset
{
    public override Playable CreateTrackMixer(
        PlayableGraph graph,
        GameObject go,
        int inputCount)
    {
        return ScriptPlayable<ScreenFadeMixerBehaviour>.Create(
            graph,
            inputCount
        );
    }
}

public class ScreenFadeMixerBehaviour : PlayableBehaviour
{
    public override void ProcessFrame(
        Playable playable,
        FrameData info,
        object playerData)
    {
        ScreenFadeController controller = playerData as ScreenFadeController;

        if (controller == null)
            return;

        float alpha = 0f;
        float totalWeight = 0f;

        for (int i = 0; i < playable.GetInputCount(); i++)
        {
            float weight = playable.GetInputWeight(i);

            if (weight <= 0f)
                continue;

            ScriptPlayable<ScreenFadeBehaviour> inputPlayable =
                (ScriptPlayable<ScreenFadeBehaviour>)playable.GetInput(i);

            ScreenFadeBehaviour behaviour = inputPlayable.GetBehaviour();

            double duration = inputPlayable.GetDuration();

            float normalizedTime = duration > 0
                ? (float)(inputPlayable.GetTime() / duration)
                : 1f;

            alpha += behaviour.Evaluate(normalizedTime) * weight;
            totalWeight += weight;
        }

        if (totalWeight > 1f)
            alpha /= totalWeight;

        controller.SetAlpha(alpha);
    }
}