using System.Threading;

namespace AsyncToolkit.CancellationTokens
{
    public static class CancellationTokenExtensions
    {
        public static CancellationTokenSource CreateLinkedTokenSource(this CancellationToken token)
        {
            return CancellationTokenSource.CreateLinkedTokenSource(token);
        }

        public static CancellationTokenSource CreateLinkedTokenSource(this CancellationToken token, CancellationToken otherToken)
        {
            return CancellationTokenSource.CreateLinkedTokenSource(token, otherToken);
        }

        public static CancellationTokenRegistration CancelWhenTokenCancelled(this CancellationTokenSource cancellationTokenSource, CancellationToken token)
        {
            return token.Register(static state => ((CancellationTokenSource)state).Cancel(), cancellationTokenSource);
        }

        public static void CancelAndDispose(this CancellationTokenSource cancellationTokenSource)
        {
            if (cancellationTokenSource == null)
            {
                return;
            }

            if (!cancellationTokenSource.IsCancellationRequested)
            {
                cancellationTokenSource.Cancel();
            }

            cancellationTokenSource.Dispose();
        }
    }
}
