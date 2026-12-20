using AsyncToolkit.CancellationTokens;

namespace AsyncToolkit.Examples
{
    public class WindowCancellationTokenProvider : CancellationTokenProvider, IWindowCancellationTokenProvider
    {
        public WindowCancellationTokenProvider(ISceneCancellationTokenProvider sceneCancellationTokenProvider) : base(sceneCancellationTokenProvider.Token)
        {
        }
    }
}
