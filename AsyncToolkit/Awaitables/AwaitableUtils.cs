using System;
using System.Threading;
using UnityEngine;

namespace AsyncToolkit.Awaitables
{
    public static class AwaitableUtils
    {
        public static Awaitable CompletedTask
        {
            get
            {
                var completionSource = new AwaitableCompletionSource();
                completionSource.SetResult();
                return completionSource.Awaitable;
            }
        }

        public static Awaitable<T> FromResult<T>(T result)
        {
            var completionSource = new AwaitableCompletionSource<T>();
            completionSource.SetResult(result);
            return completionSource.Awaitable;
        }

        public static async Awaitable WaitUntil(Func<bool> condition, CancellationToken cancellationToken)
        {
            while (!condition())
            {
                await Awaitable.NextFrameAsync(cancellationToken);
            }
        }

        public static async Awaitable WaitWhile(Func<bool> condition, CancellationToken cancellationToken)
        {
            while (condition())
            {
                await Awaitable.NextFrameAsync(cancellationToken);
            }
        }

        public static async Awaitable WaitForSecondsRealtime(float durationInSeconds, CancellationToken cancellationToken)
        {
            var endTimeInSeconds = Time.realtimeSinceStartup + durationInSeconds;

            while (Time.realtimeSinceStartup < endTimeInSeconds)
            {
                await Awaitable.NextFrameAsync(cancellationToken);
            }
        }

        public static async Awaitable WaitForFrames(int framesAmount, CancellationToken cancellationToken)
        {
            for (int i = 0; i < framesAmount; i++)
            {
                await Awaitable.NextFrameAsync(cancellationToken);
            }
        }
    }
}
