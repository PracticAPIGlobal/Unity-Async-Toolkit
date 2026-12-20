// Requires the Unity Addressables package (com.unity.addressables).
using System;
using System.Threading;
using UnityEngine;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace AsyncToolkit.Examples.Integrations
{
    public static class AddressablesAwaitableExtensions
    {
        public static async Awaitable<T> WithCancellation<T>(this AsyncOperationHandle<T> handle, CancellationToken cancellationToken)
        {
            var completionSource = new AwaitableCompletionSource<T>();

            handle.Completed += operation =>
            {
                if (operation.Status == AsyncOperationStatus.Succeeded)
                {
                    completionSource.TrySetResult(operation.Result);
                }
                else
                {
                    completionSource.TrySetException(operation.OperationException ?? new Exception($"Addressables operation failed for {typeof(T).Name}"));
                }
            };

            using (cancellationToken.Register(static state => ((AwaitableCompletionSource<T>)state).TrySetCanceled(), completionSource))
            {
                return await completionSource.Awaitable;
            }
        }
    }
}
