using System;
using System.Threading;

namespace AsyncToolkit.CancellationTokens
{
    public interface ICancellationTokenProvider : IDisposable
    {
        CancellationToken Token { get; }
        bool IsCancelled { get; }
        void Cancel();
        void CancelAndRegenerate();
        CancellationTokenSource CreateLinkedTokenSource();
    }
}
