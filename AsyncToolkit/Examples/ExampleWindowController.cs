using System.Threading;
using AsyncToolkit.Awaitables;
using AsyncToolkit.CancellationTokens;
using UnityEngine;

namespace AsyncToolkit.Examples
{
    public class ExampleWindowController
    {
        private readonly ExampleWindowView _view;
        private readonly IWindowCancellationTokenProvider _windowCancellationTokenProvider;

        public CancellationToken WhileOpenCancellationToken => _windowCancellationTokenProvider.Token;

        public ExampleWindowController(ExampleWindowView view, ISceneCancellationTokenProvider sceneCancellationTokenProvider)
        {
            _view = view;
            _windowCancellationTokenProvider = new WindowCancellationTokenProvider(sceneCancellationTokenProvider);
            _view.SetOnCloseButtonClicked(Close);
        }

        public void Open()
        {
            _view.Show();
            _windowCancellationTokenProvider.CancelAndRegenerate();
            var cancellationToken = WhileOpenCancellationToken;
            AnimateIdleAsync(cancellationToken).Forget();
            CountdownAsync(cancellationToken).Forget();
        }

        public void Close()
        {
            _windowCancellationTokenProvider.Cancel();
            _view.Hide();
        }

        public void Destroy()
        {
            _windowCancellationTokenProvider.Dispose();
        }

        private async Awaitable AnimateIdleAsync(CancellationToken cancellationToken)
        {
            while (true)
            {
                await _view.PulseAsync(cancellationToken);
                await Awaitable.WaitForSecondsAsync(0.5f, cancellationToken);
            }
        }

        private async Awaitable CountdownAsync(CancellationToken cancellationToken)
        {
            for (var secondsLeft = 10; secondsLeft > 0; secondsLeft--)
            {
                _view.SetCountdownText(secondsLeft);
                await Awaitable.WaitForSecondsAsync(1f, cancellationToken);
            }

            cancellationToken.ThrowIfCancellationRequested();
            Close();
        }
    }
}
