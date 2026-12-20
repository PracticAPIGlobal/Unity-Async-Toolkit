#if ASYNCTOOLKIT_DOTWEEN
using System.Threading;
using AsyncToolkit.Awaitables;
using DG.Tweening;
using UnityEngine;

namespace AsyncToolkit.Examples.Integrations
{
    public static class DOTweenAwaitableExtensions
    {
        public static async Awaitable WithCancellationSafe(this Tween tween, CancellationToken cancellationToken)
        {
            using (cancellationToken.Register(static state => KillTween((Tween)state), tween))
            {
                await AwaitableUtils.WaitUntil(() => !tween.active || tween.IsComplete(), cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
        }

        private static void KillTween(Tween tween)
        {
            if (tween != null && tween.IsActive())
            {
                tween.Kill();
            }
        }
    }
}
#endif
