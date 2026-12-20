using UnityEngine;

namespace AsyncToolkit.CancellationTokens
{
    public class ApplicationCancellationTokenProvider : CancellationTokenProvider, IApplicationCancellationTokenProvider
    {
        public ApplicationCancellationTokenProvider() : base(Application.exitCancellationToken)
        {
        }
    }
}
