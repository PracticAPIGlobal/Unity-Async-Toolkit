using System;
using System.Threading;

namespace AsyncToolkit.CancellationTokens
{
    public class CancellationTokenProvider : ICancellationTokenProvider
    {
        private static readonly CancellationToken DisposedToken = new(true);

        private readonly CancellationToken _parentToken;
        private CancellationTokenSource _cancellationTokenSource;
        private bool _isDisposed;

        public CancellationToken Token => _cancellationTokenSource?.Token ?? DisposedToken;
        public bool IsCancelled => _cancellationTokenSource == null || _cancellationTokenSource.IsCancellationRequested;

        public CancellationTokenProvider(CancellationToken parentToken)
        {
            _parentToken = parentToken;
            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(parentToken);
        }

        public void Cancel()
        {
            if (_cancellationTokenSource == null || _cancellationTokenSource.IsCancellationRequested)
            {
                return;
            }

            _cancellationTokenSource.Cancel();
        }

        public void CancelAndRegenerate()
        {
            CancelAndDisposeSource();

            if (_isDisposed || _parentToken.IsCancellationRequested)
            {
                return;
            }

            _cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(_parentToken);
        }

        public CancellationTokenSource CreateLinkedTokenSource()
        {
            return CancellationTokenSource.CreateLinkedTokenSource(Token);
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            CancelAndDisposeSource();
            GC.SuppressFinalize(this);
        }

        private void CancelAndDisposeSource()
        {
            var cancellationTokenSource = _cancellationTokenSource;

            if (cancellationTokenSource == null)
            {
                return;
            }

            _cancellationTokenSource = null;

            if (!cancellationTokenSource.IsCancellationRequested)
            {
                cancellationTokenSource.Cancel();
            }

            cancellationTokenSource.Dispose();
        }
    }
}
