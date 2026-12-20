using System.Threading;
using AsyncToolkit.Awaitables;
using UnityEngine;

namespace AsyncToolkit.Examples.Integrations
{
    public static class AnimationAwaitableExtensions
    {
        public static async Awaitable PlayAsync(this Animation animation, string clipName, CancellationToken cancellationToken)
        {
            if (animation == null)
            {
                Debug.LogError($"Animation for clip {clipName} is null");
                return;
            }

            var clip = animation.GetClip(clipName);

            if (clip == null)
            {
                Debug.LogError($"Clip {clipName} is null (is it set to Legacy?)");
                return;
            }

            animation.Play(clipName);

            var clipSpeed = animation[clipName].speed;
            var waitForClipDuration = Awaitable.WaitForSecondsAsync(clip.length / clipSpeed, cancellationToken);
            var waitForClipChanged = AwaitableUtils.WaitUntil(() => GetPlayingClipName(animation) != clipName, cancellationToken);

            await new[] { waitForClipDuration, waitForClipChanged }.WhenAny(cancellationToken);
        }

        private static string GetPlayingClipName(Animation animation)
        {
            if (animation == null)
            {
                return default;
            }

            foreach (AnimationState state in animation)
            {
                if (animation.IsPlaying(state.name))
                {
                    return state.name;
                }
            }

            return default;
        }
    }
}
