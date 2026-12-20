using AsyncToolkit.CancellationTokens;

namespace AsyncToolkit.Examples
{
    public class SceneCancellationTokenProvider : CancellationTokenProvider, ISceneCancellationTokenProvider
    {
        public SceneCancellationTokenProvider(IApplicationCancellationTokenProvider applicationCancellationTokenProvider) : base(applicationCancellationTokenProvider.Token)
        {
        }
    }
}
