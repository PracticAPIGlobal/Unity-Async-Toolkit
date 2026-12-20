using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;

namespace AsyncToolkit.Awaitables
{
    public static class AwaitableExtensions
    {
        public static void Forget(this Awaitable awaitable)
        {
            _ = ForgetAsync(awaitable);
        }

        public static void Forget<T>(this Awaitable<T> awaitable)
        {
            _ = ForgetAsync(awaitable);
        }

        public static async Awaitable<bool> SuppressCancellationThrow(this Awaitable awaitable)
        {
            try
            {
                await awaitable;
                return false;
            }
            catch (OperationCanceledException)
            {
                return true;
            }
        }

        public static async Awaitable WhenAll(this IReadOnlyList<Awaitable> awaitables)
        {
            List<Exception> exceptions = null;
            var awaitablesAmount = awaitables.Count;

            for (int i = 0; i < awaitablesAmount; i++)
            {
                try
                {
                    await awaitables[i];
                }
                catch (Exception exception)
                {
                    exceptions ??= new List<Exception>();
                    exceptions.Add(exception);
                }
            }

            if (exceptions != null)
            {
                throw new AggregateException(exceptions);
            }
        }

        public static Awaitable WhenAll(params Awaitable[] awaitables)
        {
            return awaitables.WhenAll();
        }

        public static async Awaitable<int> WhenAny(this IReadOnlyList<Awaitable> awaitables, CancellationToken cancellationToken)
        {
            var awaitablesAmount = awaitables.Count;

            if (awaitablesAmount == 0)
            {
                return -1;
            }

            var completionSource = new AwaitableCompletionSource<int>();

            for (int i = 0; i < awaitablesAmount; i++)
            {
                CompleteWhenFinishedAsync(awaitables[i], i, completionSource).Forget();
            }

            return await completionSource.WithCancellation(cancellationToken);
        }

        public static async Awaitable WithTimeout(this Awaitable awaitable, float timeoutInSeconds, CancellationToken cancellationToken)
        {
            var timeoutCancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            try
            {
                timeoutCancellationTokenSource.CancelAfter(TimeSpan.FromSeconds(timeoutInSeconds));
                await awaitable;
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"Awaitable did not complete within {timeoutInSeconds} seconds");
            }
            finally
            {
                timeoutCancellationTokenSource.Dispose();
            }
        }

        public static async Awaitable WithCancellation(this AsyncOperation asyncOperation, CancellationToken cancellationToken)
        {
            while (!asyncOperation.isDone)
            {
                await Awaitable.NextFrameAsync(cancellationToken);
            }
        }

        public static async Awaitable WithCancellation(this AwaitableCompletionSource completionSource, CancellationToken cancellationToken)
        {
            using (cancellationToken.Register(static state => ((AwaitableCompletionSource)state).TrySetCanceled(), completionSource))
            {
                await completionSource.Awaitable;
            }
        }

        public static async Awaitable<T> WithCancellation<T>(this AwaitableCompletionSource<T> completionSource, CancellationToken cancellationToken)
        {
            using (cancellationToken.Register(static state => ((AwaitableCompletionSource<T>)state).TrySetCanceled(), completionSource))
            {
                return await completionSource.Awaitable;
            }
        }

        private static async Awaitable CompleteWhenFinishedAsync(Awaitable awaitable, int index, AwaitableCompletionSource<int> completionSource)
        {
            try
            {
                await awaitable;
                completionSource.TrySetResult(index);
            }
            catch (OperationCanceledException)
            {
                completionSource.TrySetCanceled();
            }
            catch (Exception exception)
            {
                completionSource.TrySetException(exception);
            }
        }

        private static async Awaitable ForgetAsync(Awaitable awaitable)
        {
            try
            {
                await awaitable;
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }

        private static async Awaitable ForgetAsync<T>(Awaitable<T> awaitable)
        {
            try
            {
                await awaitable;
            }
            catch (OperationCanceledException)
            {
            }
            catch (Exception exception)
            {
                Debug.LogException(exception);
            }
        }
    }
}
